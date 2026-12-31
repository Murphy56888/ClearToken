using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

// The scanner keeps only selected scalar metadata. No prompt, completion, tool output or
// free-form content is deserialized. A record is discarded before the next line is read.
internal sealed class Fields {
 static readonly HashSet<string> nodes=new HashSet<string>("message usage providerData rawUsage prompt_tokens_details payload info total_token_usage last_token_usage rate_limits primary secondary".Split(' '));
 static readonly HashSet<string> names=new HashSet<string>("type timestamp model sessionId session_id id uuid requestId requestRef request_id turn_id input_tokens inputTokens outputTokens output_tokens total_tokens cache_read_input_tokens cache_creation_input_tokens cache_write_input_tokens cached_input_tokens cached_tokens prompt_tokens completion_tokens prompt_cache_hit_tokens prompt_cache_write_tokens limit_id window_minutes window_duration_mins used_percent resets_at".Split(' '));
 readonly Dictionary<string,string> map=new Dictionary<string,string>();
 int pos;string line;
 public Fields(string l){line=l;Space();Object("",0);Space();if(pos!=line.Length)throw new FormatException();line=null;}
 void Space(){while(pos<line.Length&&line[pos]<=' ')pos++;}
 string Quoted(int max){
  if(line[pos++]!='"')throw new FormatException();
  int start=pos;
  while(pos<line.Length){
   char ch=line[pos++];
   if(ch=='"'){int n=pos-start-1;return max==0||n>max?null:line.Substring(start,n);}
   if(ch=='\\')pos++;
  }
  throw new FormatException();
 }
 void Skip(){
  int level=0;
  do{
   char x=line[pos];
   if(x=='"'){Quoted(0);if(level==0)return;continue;}
   if(x=='{'||x=='[')level++;
   if(x=='}'||x==']'){if(level==0)return;level--;}
   else if(level==0&&x==',')return;
   pos++;
   if(level==0&&(x=='}'||x==']'))return;
  }while(pos<line.Length);
  throw new FormatException();
 }
 void Object(string prefix,int depth){
  if(depth>8||line[pos++]!='{')throw new FormatException();
  Space();if(line[pos]=='}'){pos++;return;}
  while(true){
   string key=Quoted(48);Space();if(line[pos++]!=':')throw new FormatException();Space();
   if(key!=null&&line[pos]=='{'&&nodes.Contains(key))Object(prefix+key+".",depth+1);
   else if(key!=null&&names.Contains(key)&&line[pos]!='{'&&line[pos]!='['){
    string v;
    if(line[pos]=='"')v=Quoted(180);
    else{int start=pos;while(pos<line.Length&&line[pos]!=','&&line[pos]!='}')pos++;v=pos-start>55?null:line.Substring(start,pos-start).Trim();}
    if(v!=null&&v!="null")map[prefix+key]=v;
   }else Skip();
   Space();char ch=line[pos++];if(ch=='}')return;if(ch!=',')throw new FormatException();Space();
  }
 }
 public string S(params string[] paths){string v;foreach(string k in paths)if(map.TryGetValue(k,out v)&&v.Length>0)return v;return null;}
 public long N(params string[] paths){long n;return long.TryParse(S(paths),NumberStyles.Integer,CultureInfo.InvariantCulture,out n)&&n>=0&&n<=10000000000000L?n:0;}
 public DateTime Time(){
  long num=N("timestamp");if(num>0)return (num>100000000000?DateTimeOffset.FromUnixTimeMilliseconds(num):DateTimeOffset.FromUnixTimeSeconds(num)).LocalDateTime;
  DateTimeOffset stamp;if(DateTimeOffset.TryParse(S("timestamp"),CultureInfo.InvariantCulture,DateTimeStyles.AssumeUniversal,out stamp))return stamp.LocalDateTime;
  return DateTime.MinValue;
 }
}
internal sealed class Entry {
 public string app,model,key,session;
 public long fresh,read,write,output;
 public bool unsplit;public DateTime time;
}
internal sealed class LocalLogs {
 readonly string home,codex,claude,pricePath;
 static string EnvRoot(string env,string fallback){
  var val=Environment.GetEnvironmentVariable(env);
  return String.IsNullOrWhiteSpace(val)||!Path.IsPathRooted(val)?fallback:val;
 }
 internal LocalLogs():this(Usage.Home,Rates.FilePath,true){}
 internal LocalLogs(string root,string rates,bool useEnv=false){
  home=root;pricePath=rates;
  codex=Path.Combine(home,".codex");claude=Path.Combine(home,".claude");
  if(useEnv){codex=EnvRoot("CODEX_HOME",codex);claude=EnvRoot("CLAUDE_CONFIG_DIR",claude);}
 }
 internal const string WB="WorkBuddy", CL="Claude Code", CX="Codex";
 sealed class Chunk{
  public long length;public DateTime stamp;public List<Entry> rows=new List<Entry>();
  public Quota quota;public int malformed;
 }
 readonly Dictionary<string,Chunk> cache=new Dictionary<string,Chunk>(StringComparer.OrdinalIgnoreCase);
 static readonly Regex modelName=new Regex(@"^[a-zA-Z0-9][a-zA-Z0-9_.:/+@-]{0,110}$",RegexOptions.CultureInvariant);
 static string Model(string name){return name!=null&&modelName.IsMatch(name)?name:"[unknown]";}
 static Limit SnapshotLimit(Fields f,string k,long duration){
  string p="payload.rate_limits."+k+".";
  if(f.N(p+"window_minutes",p+"window_duration_mins")!=duration)return null;
  double used;long reset=f.N(p+"resets_at");
  if(!double.TryParse(f.S(p+"used_percent"),NumberStyles.Float,CultureInfo.InvariantCulture,out used)||double.IsNaN(used)||used<0||used>100||reset==0)return null;
  return new Limit{left=100-used,reset=DateTimeOffset.FromUnixTimeSeconds(reset).LocalDateTime};
 }
 static void Quotas(Chunk chunk,Fields f,DateTime time){
  if((f.S("payload.rate_limits.limit_id")??"codex")!="codex")return;
  var q=new Quota{time=time,five=SnapshotLimit(f,"primary",300)??SnapshotLimit(f,"secondary",300),week=SnapshotLimit(f,"secondary",10080)??SnapshotLimit(f,"primary",10080)};
  if((q.five!=null||q.week!=null)&&(chunk.quota==null||time>chunk.quota.time))chunk.quota=q;
 }
 static Entry ParseWB(Fields f){
  const string U="message.usage.",R="providerData.rawUsage.";
  long n=f.N(U+"input_tokens",R+"prompt_tokens",R+"inputTokens");
  var e=new Entry{model=Model(f.S("providerData.model","message.model","model")),key=f.S("id","uuid","requestId"),
   output=f.N(U+"output_tokens",R+"completion_tokens",R+"outputTokens")};
  e.read=Math.Min(n,Math.Max(f.N(U+"cache_read_input_tokens"),Math.Max(f.N(R+"prompt_cache_hit_tokens"),f.N(R+"prompt_tokens_details.cached_tokens",R+"cache_read_input_tokens",R+"cached_tokens"))));
  e.write=Math.Min(n-e.read,Math.Max(f.N(U+"cache_creation_input_tokens"),Math.Max(f.N(R+"cache_creation_input_tokens"),f.N(R+"prompt_cache_write_tokens"))));
  e.fresh=n-e.read-e.write;
  e.unsplit=n>0&&f.S(R+"inputTokens")!=null&&f.S(U+"cache_read_input_tokens",R+"prompt_cache_hit_tokens",R+"prompt_tokens_details.cached_tokens")==null;
  return e;
 }
 static Entry ParseCL(Fields f){
  if(f.S("type")!="assistant"||f.S("message.model")=="<synthetic>")return null;
  const string U="message.usage.";
  return new Entry{key=f.S("message.id","requestId","requestRef","uuid"),model=Model(f.S("message.model")),
   fresh=f.N(U+"input_tokens"),read=f.N(U+"cache_read_input_tokens"),write=f.N(U+"cache_creation_input_tokens"),output=f.N(U+"output_tokens")};
 }
 sealed class Roll {
  public string model,session;
  public long input,output,read,write;
  public Entry Parse(Fields f){
   const string T="payload.info.total_token_usage.",L="payload.info.last_token_usage.";
   bool totals=f.S(T+"input_tokens",T+"output_tokens")!=null;
   string pre=totals?T:L;
   long i=f.N(pre+"input_tokens"),o=f.N(pre+"output_tokens"),r=f.N(pre+"cached_input_tokens"),w=f.N(pre+"cache_write_input_tokens");
   if(i+o==0)return null;
   string id=totals?String.Join("/",i,o,r,w):f.S("payload.request_id","request_id","id");
   if(totals){
    long ii=i,oo=o,rr=r,ww=w;
    if(i>=input&&o>=output){
     i-=input;o-=output;r=Math.Max(0,r-read);w=Math.Max(0,w-write);
    }else if(f.S(L+"input_tokens")!=null){
     i=f.N(L+"input_tokens");o=f.N(L+"output_tokens");r=f.N(L+"cached_input_tokens");w=f.N(L+"cache_write_input_tokens");
    }
    input=ii;output=oo;read=rr;write=ww;
   }
   r=Math.Min(i,r);w=Math.Min(i-r,w);
   return new Entry{model=Model(f.S("payload.model")??model),key=id,fresh=i-r-w,read=r,write=w,output=o};
  }
 }
 static Chunk ParseFile(FileInfo fi,string app){
  var chunk=new Chunk{length=fi.Length,stamp=fi.LastWriteTimeUtc};var roll=new Roll();
  string baseId=Path.GetFileNameWithoutExtension(fi.Name);
  if(app==CX&&baseId.StartsWith("rollout-")&&baseId.Length>36)baseId=baseId.Substring(baseId.Length-36);
  using(var fs=new FileStream(fi.FullName,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete,65536,FileOptions.SequentialScan))
  using(var reader=new StreamReader(fs,Encoding.UTF8,true,65536)){
   string line;int seq=0;
   while((line=reader.ReadLine())!=null){
    seq++;
    if(line.Length<4)continue;
    if(app==CX){
     if(line.IndexOf("\"token_count\"",StringComparison.Ordinal)<0&&line.IndexOf("\"turn_context\"",StringComparison.Ordinal)<0&&line.IndexOf("\"session_meta\"",StringComparison.Ordinal)<0)continue;
    }else if(line.IndexOf("\"usage\"",StringComparison.Ordinal)<0&&line.IndexOf("\"rawUsage\"",StringComparison.Ordinal)<0)continue;
    try{
     var f=new Fields(line);string type=f.S("type");
     if(app==CX&&type=="session_meta"){roll.session=f.S("payload.id");continue;}
     if(app==CX&&type=="turn_context"){roll.model=f.S("payload.model");continue;}
     if(app==CX&&(type!="event_msg"||f.S("payload.type")!="token_count"))continue;
     var stamp=f.Time();if(stamp==DateTime.MinValue)continue;
     if(app==CX)Quotas(chunk,f,stamp);
     var e=app==CX?roll.Parse(f):app==WB?ParseWB(f):ParseCL(f);
     if(e==null||e.fresh+e.read+e.write+e.output==0)continue;
     e.time=stamp;e.app=app;
     string sid=roll.session??f.S("sessionId","session_id")??baseId;
     var folder=fi.Directory;
     if(folder!=null&&folder.Name=="subagents"&&folder.Parent!=null)sid=folder.Parent.Name;
     e.session=app+"|"+sid;
     e.key=(app==CL?app:e.session)+"|"+(e.key??(baseId+":"+seq));
     chunk.rows.Add(e);
    }catch(Exception ex){
     if(ex is FormatException||ex is IndexOutOfRangeException||ex is ArgumentException||ex is OverflowException)chunk.malformed++;
     else throw;
    }
   }
  }
  return chunk;
 }
 static IEnumerable<FileInfo> Find(string folder,string pattern,Data data){
  var queue=new Stack<DirectoryInfo>();queue.Push(new DirectoryInfo(folder));
  while(queue.Count>0){
   var dir=queue.Pop();FileInfo[] list;
   try{
    list=dir.GetFiles(pattern);
    foreach(var sub in dir.GetDirectories())if((sub.Attributes&FileAttributes.ReparsePoint)==0)queue.Push(sub);
   }catch(DirectoryNotFoundException){continue;}catch(Exception){data.errors++;continue;}
   foreach(var file in list)if((file.Attributes&FileAttributes.ReparsePoint)==0)yield return file;
  }
 }
 public Data Load(DateTime now){
  DateTime month=now.Date.AddDays(1-now.Day),week=now.Date.AddDays(-6);
  DateTime first=week<month?week:month;
  var data=new Data{time=now};var rates=new Rates(pricePath);data.priceErrors=rates.errors;
  var entries=new Dictionary<string,Entry>();var known=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  var apps=new HashSet<string>();
  string[] dirs={Path.Combine(home,".workbuddy","projects"),Path.Combine(claude,"projects"),Path.Combine(codex,"sessions"),Path.Combine(codex,"archived_sessions")};
  for(int idx=0;idx<dirs.Length;idx++){
   string app=idx==0?WB:idx==1?CL:CX;
   foreach(var f in Find(dirs[idx],idx>=2?"rollout-*.jsonl":"*.jsonl",data)){
    try{
     if(f.LastWriteTime<first)continue;
     string path=f.FullName;known.Add(path);Chunk chunk;
     if(!cache.TryGetValue(path,out chunk)||chunk.stamp!=f.LastWriteTimeUtc||chunk.length!=f.Length)cache[path]=chunk=ParseFile(f,app);
     data.files++;data.malformed+=chunk.malformed;
     if(chunk.quota!=null&&chunk.quota.time<=now&&(data.snapshot==null||data.snapshot.time<chunk.quota.time))data.snapshot=chunk.quota;
     foreach(var e in chunk.rows){
      if(e.time<first||e.time>now)continue;
      Entry other;
      if(!entries.TryGetValue(e.key,out other)||e.output>other.output)entries[e.key]=e;
     }
    }catch(IOException){data.errors++;}catch(UnauthorizedAccessException){data.errors++;}
   }
  }
  foreach(string path in cache.Keys.Where(k=>!known.Contains(k)).ToList())cache.Remove(path);
  foreach(var e in entries.Values.OrderBy(e=>e.time)){
   var t=rates.Price(e);apps.Add(e.app);data.latest[e.app]=e.time;
   if(e.time>=month){data.monthly.Add(t);data.month+=t.usd;Day.AddTo(data.byApp,e.app,t);}
   int n=(e.time.Date-week).Days;
   if(n>=0&&n<7)data.week[n].Record(e.app,e.model,t);
   if(n==6){
    if(!data.sessionNames.ContainsKey(e.session))data.sessionNames.Add(e.session,e.app+"  ·  "+e.time.ToString("HH:mm:ss"));
    Day.AddTo(data.sessions,e.session,t);
   }
  }
  data.sources=apps.Count;
  return data;
 }
}
