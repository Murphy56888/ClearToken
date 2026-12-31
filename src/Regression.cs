using System;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Diagnostics;
using System.Text;
internal class Regression {
 static void Check(bool good,string what){if(!good)throw new Exception("Failed: "+what);}
 static void Save(string path,string[] lines){Directory.CreateDirectory(Path.GetDirectoryName(path));File.WriteAllLines(path,lines,new UTF8Encoding(false));}
 public static void Report(Data a){
  Console.WriteLine("Files={0} invalid={1} errors={2} sessions today={3} price errors={4}",a.files,a.malformed,a.errors,a.sessions.Count,a.priceErrors);
  Console.WriteLine("today={0} tokens={1} requests={2} hit={3} month={4}, unpriced={5} today / {6} month",a.Today.usd,a.Today.Tokens,a.Today.requests,a.Today.Hit,a.month,a.Today.unpriced,a.monthly.unpriced);
  foreach(var r in a.byApp)Console.WriteLine("{0} {1} calls, {2} uncached/unknown input, {3} output, {4} read, {5} write, {6} USD, {7} unpriced",r.Key,r.Value.requests,r.Value.fresh,r.Value.output,r.Value.read,r.Value.write,r.Value.usd,r.Value.unpriced);
  Console.WriteLine("snapshot eligible = "+(Meter.Choose(null,a.snapshot,DateTime.Now)!=null));
 }
 public static void Run(){
  var dir=Path.Combine(Path.GetTempPath(),"ClearToken-tests-"+Guid.NewGuid().ToString("N"));
  var wb=Path.Combine(dir,".workbuddy","projects","p","a.jsonl");
  var cl=Path.Combine(dir,".claude","projects","c","b.jsonl");
  var cx=Path.Combine(dir,".codex","sessions","test","rollout-one.jsonl");
  var csv=Path.Combine(dir,"prices.csv");
  var logs=new LocalLogs(dir,csv);
  var now=DateTime.Now;string time=new DateTimeOffset(now).ToString("o",CultureInfo.InvariantCulture);
  var ms=new DateTimeOffset(now).ToUnixTimeMilliseconds();time=DateTimeOffset.FromUnixTimeMilliseconds(ms).ToString("o",CultureInfo.InvariantCulture);
  string sec=(ms/1000+600).ToString(CultureInfo.InvariantCulture);
  string w=@"{""timestamp"":"+ms+@",""id"":""w1"",""type"":""message"",""sessionId"":""work"",""providerData"":{""model"":""kimi-k3.1-pro"",""rawUsage"":{""prompt_tokens"":102,""completion_tokens"":3,""prompt_cache_hit_tokens"":82}},""message"":{""usage"":{""input_tokens"":102,""output_tokens"":3,""cache_read_input_tokens"":82}}}";
  string summary=@"{""timestamp"":"+ms+@",""id"":""w2"",""providerData"":{""usage"":{""inputTokens"":999999999}}}";
  string a=@"{""timestamp"":"""+time+@""",""type"":""assistant"",""message"":{""id"":""m1"",""model"":""claude-opus-5-6"",""content"":[{""type"":""text"",""text"":""ignore \""usage\"" {junk}""}],""usage"":{""input_tokens"":5,""cache_read_input_tokens"":20,""cache_creation_input_tokens"":10,""output_tokens"":7}}}";
  string context=@"{""type"":""turn_context"",""payload"":{""model"":""gpt-6.1-sol""}}";
  string b=@"{""type"":""event_msg"",""timestamp"":"""+time+@""",""payload"":{""type"":""token_count"",""info"":{""total_token_usage"":{""input_tokens"":90,""cached_input_tokens"":10,""output_tokens"":4,""reasoning_output_tokens"":2}},""rate_limits"":{""limit_id"":""codex"",""primary"":{""used_percent"":32,""window_minutes"":300,""resets_at"":"+sec+@"},""secondary"":{""used_percent"":44,""window_minutes"":10080,""resets_at"":"+sec+@"}}}}";
  try{
   Check(logs.Load(now).files==0,"empty profile");
   Save(wb,new[]{w,w,summary,"{\"usage\":{"});
   Save(cl,new[]{a,a,a.Replace("assistant","user")});Save(cx,new[]{context,b,b,b.Replace(":90,",":125,").Replace(":10,",":40,")});
   var d=logs.Load(now);
   Check(d.Today.requests==4&&d.Today.Tokens==105+42+129&&d.Today.read==82+20+40&&d.Today.write==10,"split, dedup, summary skip, cumulative counters");
   Check(d.malformed==1&&d.files==3&&d.sessions.Count==3&&d.sources==3,"files, malformed tail, sessions");
   Check(d.snapshot.five.left==68&&d.snapshot.week.left==56&&Meter.Choose(null,d.snapshot,now)!=null,"fresh local snapshot");
   Check(Meter.Choose(null,d.snapshot,now.AddMinutes(18))==null&&Meter.Choose(null,new Quota{five=new Limit{left=80,reset=now.AddDays(-1)}},now)==null,"stale and expired snapshots");
   Check(logs.Load(now).Today.Tokens==d.Today.Tokens,"refresh");
   string z=w.Replace("w1","w3").Replace("kimi-k3.1-pro","custom-test");
   File.AppendAllText(wb,z+Environment.NewLine);
   Check(logs.Load(now).Today.unpriced==1,"append, unknown price");
   Save(csv,new[]{"custom-test,3,5,0.25,1"});
   var repriced=logs.Load(now);Check(repriced.Today.unpriced==0&&repriced.Today.usd-d.Today.usd==0.0000955m,"reprice cached data");
   Save(wb,new[]{w.Replace("w1","w4").Replace("prompt_tokens","inputTokens").Replace("prompt_cache_hit_tokens","unknown").Replace("cache_read_input_tokens","unknown")});
   Check(logs.Load(now).Today.uncertain==102,"unknown cache split");
   Save(wb,new[]{summary});Check(logs.Load(now).Today.requests==3,"rewrite invalidation");
   Console.WriteLine("PASS: isolated profile, metadata, dedup, costs, rates, sessions, malformed records and snapshots");
  }finally{
   foreach(var f in new[]{wb,cl,cx,csv})if(File.Exists(f))File.Delete(f);
   foreach(var file in new[]{wb,cl,cx}){
    var parent=Path.GetDirectoryName(file);
    while(parent.StartsWith(dir+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)&&Directory.Exists(parent)){Directory.Delete(parent,false);parent=Path.GetDirectoryName(parent);}
   }
   if(Directory.Exists(dir))Directory.Delete(dir,false);
  }
 }
}