using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.IO;
using System.Text;
using System.Globalization;
using System.Linq;
using System.Diagnostics;
using System.Security.Cryptography.X509Certificates;
using System.Web.Script.Serialization;
using Map=System.Collections.Generic.Dictionary<string,object>;

internal class Total {
 public decimal usd;
 public long fresh,read,write,output,requests,unpriced,uncertain;
 public long Tokens {get{return fresh+read+write+output;}}
 public double? Hit {get{return Tokens>output+uncertain ? (double?)(100.0*read/(Tokens-output-uncertain)) : null;}}
 public void Add(Total t){unpriced+=t.unpriced;uncertain+=t.uncertain;usd+=t.usd;fresh+=t.fresh;read+=t.read;write+=t.write;output+=t.output;requests+=t.requests;}
}
internal class Day:Total {
 public Dictionary<string,Total> apps=new Dictionary<string,Total>(),models=new Dictionary<string,Total>();
 public static void AddTo(Dictionary<string,Total> a,string k,Total t){
  if(!a.ContainsKey(k)) a[k]=new Total(); a[k].Add(t);
 }
 public void Record(string app,string model,Total t){Add(t);AddTo(apps,app,t);AddTo(models,model,t);}
}
internal class Data {
 public DateTime time=DateTime.Now;
 public Day[] week=Enumerable.Range(0,7).Select(i=>new Day()).ToArray();
 public decimal month;
 public Total monthly=new Total(); public int files,errors,malformed,sources,priceErrors;
 public Quota snapshot; public readonly Dictionary<string,Total> byApp=new Dictionary<string,Total>();
 public readonly Dictionary<string,Total> sessions=new Dictionary<string,Total>();
 public readonly Dictionary<string,string> sessionNames=new Dictionary<string,string>();
 public readonly Dictionary<string,DateTime> latest=new Dictionary<string,DateTime>();
 public Day Today {get{return week[6];}}
}
internal sealed partial class Usage:IDisposable {
 const string Lib="winsqlite3.dll";
 [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int sqlite3_open_v2(byte[] path,out IntPtr db,int flags,IntPtr vfs);
 [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int sqlite3_close(IntPtr db);
 [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int sqlite3_busy_timeout(IntPtr db,int ms);
 [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int sqlite3_prepare_v2(IntPtr db,byte[] sql,int len,out IntPtr stmt,IntPtr tail);
 [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int sqlite3_step(IntPtr stmt);
 [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int sqlite3_finalize(IntPtr stmt);
 [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern IntPtr sqlite3_column_text16(IntPtr stmt,int i);
 [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern long sqlite3_column_int64(IntPtr stmt,int i);
 [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern double sqlite3_column_double(IntPtr stmt,int i);
 IntPtr db;
 static byte[] Z(string s){return Encoding.UTF8.GetBytes(s+"\0");}
 public static string Home { get { return Environment.GetEnvironmentVariable("USERPROFILE")??Environment.GetFolderPath(Environment.SpecialFolder.UserProfile); } }
 public Usage(string path){
  if(!File.Exists(path)) throw new Exception("未找到本地用量库");
  // SQLITE_OPEN_READONLY. Keep WAL tracking; immutable would hide live entries.
  if(sqlite3_open_v2(Z(path),out db,1,IntPtr.Zero)!=0){Dispose();throw new Exception("无法只读打开用量库");}
  sqlite3_busy_timeout(db,900);
 }
 public void Dispose(){if(db!=IntPtr.Zero){sqlite3_close(db);db=IntPtr.Zero;}}
 static string S(IntPtr p,int i){return Marshal.PtrToStringUni(sqlite3_column_text16(p,i))??"";}
 void Query(string query,Action<IntPtr> row){
  IntPtr p;
  if(sqlite3_prepare_v2(db,Z(query),-1,out p,IntPtr.Zero)!=0)throw new Exception("用量表暂不可用");
  try{int code;while((code=sqlite3_step(p))==100)row(p);if(code!=101)throw new Exception("数据库忙，请稍后刷新");}
  finally{sqlite3_finalize(p);}
 }
}
internal class Limit {
 public double left; public DateTime reset;
 public bool Valid {get{return reset==DateTime.MinValue || reset>DateTime.Now;}}
}
internal class Quota {
 public Limit five,week; public DateTime time=DateTime.Now;
 public static Map Dict(Map x,string k){return x!=null&&x.ContainsKey(k)?x[k] as Map:null;}
 public static Quota Parse(Map result){
  Map l=Dict(Dict(result,"rateLimitsByLimitId"),"codex")??Dict(result,"rateLimits");
  if(l==null|| (l.ContainsKey("limitId") && l["limitId"]!=null && (string)l["limitId"]!="codex"))throw new Exception(L.T("未返回 Codex 额度"));
  var q=new Quota();
  foreach(string name in new[]{"primary","secondary"}){
   var a=Dict(l,name);if(a==null||!a.ContainsKey("usedPercent")||a["usedPercent"]==null||!a.ContainsKey("windowDurationMins"))continue;
   var v=new Limit{left=Math.Max(0,Math.Min(100,100-Convert.ToDouble(a["usedPercent"])))};
   if(a.ContainsKey("resetsAt")&&a["resetsAt"]!=null)v.reset=DateTimeOffset.FromUnixTimeSeconds(Convert.ToInt64(a["resetsAt"])).LocalDateTime;
   switch(Convert.ToInt32(a["windowDurationMins"])){case 300:q.five=v;break;case 10080:q.week=v;break;}
  }
  if(q.five==null&&q.week==null)throw new Exception(L.T("未返回对应额度"));return q;
 }
 static string Find(){
  var root=Path.Combine(Usage.Home,@"AppData\Local\OpenAI\Codex\bin");
  if(Directory.Exists(root))foreach(string folder in Directory.GetDirectories(root).OrderByDescending(f=>File.GetLastWriteTimeUtc(Path.Combine(f,"codex.exe")))){
   var file=Path.Combine(folder,"codex.exe");if(!File.Exists(file))continue;
   try{
    using(var cert=new X509Certificate2(X509Certificate.CreateFromSignedFile(file))){
     if(cert.GetNameInfo(X509NameType.SimpleName,false).Equals("OpenAI OpCo, LLC",StringComparison.OrdinalIgnoreCase)&&Signed.Valid(file))return file;
    }
   }catch{}
  }
  throw new Exception(L.T("未找到已签名的官方 Codex"));
 }
 public static Quota Read(){
  return Request(Find(),"app-server --stdio");
 }
#if TEST
 public static Quota Fake(){return Request(System.Reflection.Assembly.GetExecutingAssembly().Location,"--sample");}
#endif
 static Quota Request(string exe,string args){
  var i=new ProcessStartInfo(exe,args){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=Path.GetDirectoryName(exe),RedirectStandardInput=true,RedirectStandardError=true,RedirectStandardOutput=true,StandardOutputEncoding=Encoding.UTF8};
  using(var p=new Process{StartInfo=i}){
   p.Start();
   try{
    p.ErrorDataReceived+=(s,e)=>{};p.BeginErrorReadLine();
    using(var writer=new StreamWriter(p.StandardInput.BaseStream,new UTF8Encoding(false),1024,true){AutoFlush=true}){
     writer.WriteLine(@"{""id"":1,""method"":""initialize"",""params"":{""clientInfo"":{""name"":""clear_token"",""title"":""Clear Token"",""version"":""2.1.0""}}}");
     var clock=Stopwatch.StartNew();var js=new JavaScriptSerializer();bool sent=false;
     while(clock.ElapsedMilliseconds<18000){
      var read=p.StandardOutput.ReadLineAsync();
      if(!read.Wait(Math.Max(1,18000-(int)clock.ElapsedMilliseconds)))break;
      if(read.Result==null)throw new Exception(L.T("未连上本机 Codex，请检查登录状态"));
      var m=js.Deserialize<Map>(read.Result);
      if(m==null||!m.ContainsKey("id")||m.ContainsKey("method"))continue;
      if(m.ContainsKey("error"))throw new Exception(L.T("请检查 Codex 登录和网络"));
      if(Convert.ToString(m["id"])=="1"&&!sent){
       writer.WriteLine(@"{""method"":""initialized""}");writer.WriteLine(@"{""id"":2,""method"":""account/rateLimits/read""}");sent=true;
      }else if(Convert.ToString(m["id"])=="2"&&sent)return Parse(Dict(m,"result"));
     }
     throw new Exception(L.T("查询超时，稍后重试"));
    }
   }finally{
    try{p.StandardInput.Close();}catch{}
    try{if(!p.WaitForExit(1200))p.Kill();}catch{}
   }
  }
 }
}
// Authenticate the installed client without fetching online certificate metadata.
internal static class Signed {
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)] struct Info{public uint size;[MarshalAs(UnmanagedType.LPWStr)]public string path;public IntPtr handle,subject;}
 [StructLayout(LayoutKind.Sequential)] struct Trust{public uint size;public IntPtr policy,sip;public uint ui,revoke,choice;public IntPtr file;public uint action;public IntPtr state,url;public uint flags,ctx;public IntPtr settings;}
 [DllImport("wintrust.dll",ExactSpelling=true)]static extern int WinVerifyTrust(IntPtr w,ref Guid id,ref Trust trust);
 public static bool Valid(string path){
  Info f=new Info{size=(uint)Marshal.SizeOf(typeof(Info)),path=path};
  var ptr=Marshal.AllocHGlobal((int)f.size);
  try{Marshal.StructureToPtr(f,ptr,false);
   var t=new Trust{size=(uint)Marshal.SizeOf(typeof(Trust)),ui=2,choice=1,file=ptr,flags=0x1010};
   var g=new Guid("00AAC56B-CD44-11d0-8CC2-00C04FC295EE");
   return WinVerifyTrust(new IntPtr(-1),ref g,ref t)==0;
  }finally{Marshal.DestroyStructure(ptr,typeof(Info));Marshal.FreeHGlobal(ptr);}
 }
}
