using System;
using System.Diagnostics;
using System.Linq;
using System.IO;
using System.Threading;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Interop;
using System.Windows.Threading;

internal sealed partial class Usage {
 internal bool WorkRunning(long ms){
  bool active=false;
  long cut=ms-7200000;
  Query("SELECT 1 FROM sessions WHERE deleted_at IS NULL AND status IN ('working','running','in_progress','generating','processing','streaming','executing') AND max(coalesce(updated_at,0),coalesce(last_activity_at,0)) BETWEEN "+cut+" AND "+(ms+30000)+" LIMIT 1",p=>active=true);
  if(!active)try{Query("SELECT 1 FROM automation_runtime_state WHERE running=1 AND running_started_at BETWEEN "+cut+" AND "+(ms+30000)+" LIMIT 1",p=>active=true);}catch{}
  return active;
 }

}

internal class Activity {
 public static readonly string[] Names={"WorkBuddy","GPT / Codex","Claude"};
 static string[] exe={"WorkBuddy-app","ChatGPT","claude"};
 public BitmapSource[] pics=new BitmapSource[3];
 public string[] state=new string[3];
 DateTime[] until=new DateTime[3];
 int[] probing=new int[3];
 long[] stopSeen=new long[3];
 DateTime nextIcons;
 static string Local {get{return Path.Combine(Usage.Home,@"AppData\Local");}}
 static string Installed(int i){
  string root=i==0?Path.Combine(Local,@"Programs\WorkBuddy\versions"):Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"WindowsApps");
  string mask=i==0?"*":"OpenAI.Codex_*";
  if(i==0&&!Directory.Exists(root)){
   foreach(var drive in DriveInfo.GetDrives())try{
    if(drive.DriveType!=DriveType.Fixed)continue;
    var baseDir=Path.Combine(drive.RootDirectory.FullName,@"Programs\WorkBuddy\versions");
    if(Directory.Exists(baseDir)){root=baseDir;break;}
   }catch{}
  }
  if(!Directory.Exists(root))return null;
  return Directory.GetDirectories(root,mask).OrderByDescending(p=>Directory.GetLastWriteTimeUtc(p)).Select(p=>Path.Combine(p,i==1?"app":"",exe[i]+".exe")).FirstOrDefault(File.Exists);
 }
 static BitmapSource GetIcon(int i,Process[] all){
  string path=null;
  foreach(var p in all)try{
   string f=p.MainModule.FileName;
   if(f.StartsWith(@"\\")||!String.Equals(Path.GetFileName(f),exe[i]+".exe",StringComparison.OrdinalIgnoreCase))continue;
   if(File.Exists(f)){path=f;break;}
  }catch{}
  if(path==null)path=Installed(i);
  if(String.IsNullOrEmpty(path))return null;
  using(var icon=System.Drawing.Icon.ExtractAssociatedIcon(path)){
   var img=Imaging.CreateBitmapSourceFromHIcon(icon.Handle,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());
   img.Freeze();return img;
  }
 }
 // Match only an enabled stop control in this application's own window. Never obtain message text.
 static bool StopButton(IntPtr hwnd){
  var root=AutomationElement.FromHandle(hwnd);if(root==null)return false;
  string[] names={"停止","停止生成","停止响应","停止回答","停止回复","停止任务","停止运行","停止执行","中止生成","停止流式传输","停止输出","停止处理","Stop","Stop generating","Stop generating response","Stop response","Stop streaming","Stop task","Stop running","Stop turn","Stop agent","Interrupt","停止 (Esc)","停止生成 (Esc)","Stop (Esc)","停止生成回應","停止回應","停止執行","生成を停止","中止","중지","생성 중지","Detener","Detener generación","Arrêter","Arrêter la génération","Stopp","Beenden","Generierung stoppen","Parar","Parar de gerar"};
  var cond=names.Select(s=>(System.Windows.Automation.Condition)new PropertyCondition(AutomationElement.NameProperty,s,PropertyConditionFlags.IgnoreCase)).ToList();
  foreach(var id in new[]{"stop-button","stop-generating-button","composer-stop-button","stop-streaming-button"})cond.Add(new PropertyCondition(AutomationElement.AutomationIdProperty,id));
  var match=new AndCondition(new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button),new PropertyCondition(AutomationElement.IsEnabledProperty,true),new OrCondition(cond.ToArray()));
  return root.FindFirst(TreeScope.Descendants,match)!=null;
 }
 void Probe(int i,IntPtr h){
  if(h==IntPtr.Zero||Interlocked.Exchange(ref probing[i],1)!=0)return;
  ThreadPool.QueueUserWorkItem(delegate{
   try{Interlocked.Exchange(ref stopSeen[i],StopButton(h)?DateTime.UtcNow.AddSeconds(5).Ticks:0);}
   catch{}finally{Interlocked.Exchange(ref probing[i],0);}
  });
 }
 internal static bool BusyClaude(string line){
  return Regex.IsMatch(line,"\"status\"\\s*:\\s*\"(working|running|busy|processing|generating|thinking|executing|streaming|in_progress)\"",RegexOptions.IgnoreCase);
 }
 static bool ClaudeRunning(Process[] procs,DateTime now){
  foreach(var p in procs)try{
   string f=Path.Combine(Usage.Home,".claude","sessions",p.Id+".json");
   var meta=new FileInfo(f);
   if(!meta.Exists||meta.Length>65536||meta.LastWriteTimeUtc<now.AddHours(-2)||meta.LastWriteTimeUtc<p.StartTime.ToUniversalTime().AddSeconds(-5))continue;
   using(var fs=new FileStream(f,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
   using(var reader=new StreamReader(fs)){
    if(BusyClaude(reader.ReadToEnd()))return true;
   }
  }catch{}
  return false;
 }
 internal static bool RecentWrite(string folder,string mask,DateTime now){
  if(!Directory.Exists(folder))return false;
  return Directory.EnumerateFiles(folder,mask).Any(f=>{var time=File.GetLastWriteTimeUtc(f);return time>now.AddSeconds(-7)&&time<=now;});
 }
 public void Read(){
  DateTime now=DateTime.UtcNow;long ms=DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

  var all=Process.GetProcesses();
  try{
   int session;using(var me=Process.GetCurrentProcess())session=me.SessionId;
   var local=all.Where(p=>{try{string n=p.ProcessName;return (exe.Contains(n,StringComparer.OrdinalIgnoreCase)||n.StartsWith("codex-command-runner-",StringComparison.OrdinalIgnoreCase))&&p.SessionId==session;}catch{return false;}}).ToList();
   for(int i=0;i<3;i++){
    var procs=local.Where(p=>{try{return String.Equals(p.ProcessName,exe[i],StringComparison.OrdinalIgnoreCase);}catch{return false;}}).ToArray();
    if(i!=2&&pics[i]==null&&now>=nextIcons)try{pics[i]=GetIcon(i,procs);}catch{}
    IntPtr hwnd=IntPtr.Zero;
    foreach(var p in procs)try{hwnd=p.MainWindowHandle;if(hwnd!=IntPtr.Zero)break;}catch{}
    Probe(i,hwnd);
    bool live=procs.Length>0;
    string source=live&&Interlocked.Read(ref stopSeen[i])>now.Ticks?"检测到停止按钮":null;
    if(source==null&&i==0&&live)try{using(var u=new Usage(Path.Combine(Usage.Home,".workbuddy","workbuddy.db")))if(u.WorkRunning(ms))source="任务运行中";}catch{}
    if(source==null&&i==2&&live&&ClaudeRunning(procs,now))source="Claude Code 正在工作";
    if(i==1){
     bool command=false;
     foreach(var p in local)try{if(p.ProcessName.StartsWith("codex-command-runner-",StringComparison.OrdinalIgnoreCase)){command=true;break;}}catch{}
     if(command)until[1]=now.AddSeconds(6);
     if(source==null&&until[1]>now)source="检测到 Codex 工具执行";
     if(source==null)try{
      string sessions=Path.Combine(Usage.Home,".codex","sessions",DateTime.Today.ToString("yyyy/MM/dd",System.Globalization.CultureInfo.InvariantCulture).Replace('/','\\'));
      if(RecentWrite(sessions,"rollout-*.jsonl",now))source="Codex 会话刚有更新";
     }catch{}
    }
    state[i]=source;
   }
   if(now>=nextIcons)nextIcons=now.AddSeconds(30);
  }finally{foreach(var p in all)p.Dispose();}
 }
}

internal partial class Meter {
 readonly Activity activity=new Activity();
 BitmapSource[] icons=new BitmapSource[3];
 string[] signals=new string[3];
 FrameworkElement[] logos=new FrameworkElement[3];
 Border[] lights=new Border[3],plates=new Border[3];
 DispatcherTimer detector;
 bool scanning;
 bool shake=true;
 void StartActivity(){
  detector=Timer(1600,Poll);detector.Start();Poll();
 }
 void Poll(){
  if(scanning)return;scanning=true;
  ThreadPool.QueueUserWorkItem(delegate{
   try{activity.Read();}catch{}
   Dispatch(()=>{
    scanning=false;bool repack=false;
    for(int i=0;i<3;i++)if(icons[i]!=activity.pics[i]){icons[i]=activity.pics[i];repack=true;}
    for(int i=0;i<3;i++){
     if(signals[i]==activity.state[i])continue;
     signals[i]=activity.state[i];if(!repack)SetLight(i);
    }
    if(repack)Paint();
   });
  });
 }
 void Logos(double x,double y,double gap){
  for(int i=0;i<3;i++){
   double a=x+i*gap;
   plates[i]=Rect(a,y,30,30,track,9);
   if(i==2){
    var star=Add(c,new Canvas{Width=23,Height=23},a+3.5,y+3.5);
    double[] angles={-5,24,51,77,105,138,168,197,225,253,289,326};
    double[] lengths={10,11,9.8,10.9,10.7,11,10.2,11.3,10.7,11.3,10.4,11};
    for(int k=0;k<angles.Length;k++){
     var ray=new System.Windows.Shapes.Polygon{Fill=B("#FF936D"),Points=new PointCollection{new Point(10,12.6),new Point(k%3==0?10.2:10.5,11.5-lengths[k]),new Point(12.5,11.7-lengths[k]),new Point(13.1,12.5)},RenderTransform=new RotateTransform(angles[k],11.5,11.5)};
     star.Children.Add(ray);
    }
    logos[i]=star;
   }else if(i==1&&icons[i]!=null){
    var knot=Rect(a+4,y+4,22,22,"#F4F7FF",3);knot.OpacityMask=new ImageBrush(icons[i]);
    logos[i]=knot;
   }else if(icons[i]!=null){
    var image=Add(c,new Image{Source=icons[i],Width=23,Height=23,Stretch=Stretch.Uniform},a+3.5,y+3.5);
    RenderOptions.SetBitmapScalingMode(image,BitmapScalingMode.HighQuality);
    logos[i]=image;
   }else{
    var letter=Txt(a,y+3,30,new[]{"W","G","C"}[i],16,new[]{mint,ink,"#F69C74"}[i],true,en);letter.TextAlignment=TextAlignment.Center;logos[i]=letter;
   }
   logos[i].RenderTransformOrigin=new Point(.5,.55);logos[i].IsHitTestVisible=false;
   lights[i]=Rect(a+22,y+22,9,9,muted,5);lights[i].BorderBrush=B("#182332");lights[i].BorderThickness=new Thickness(1.5);lights[i].IsHitTestVisible=false;
   SetLight(i);
  }
 }
 static DoubleAnimationUsingKeyFrames Wiggle(double amplitude){
  var motion=new DoubleAnimationUsingKeyFrames{Duration=TimeSpan.FromMilliseconds(1030),RepeatBehavior=RepeatBehavior.Forever};
  int[] t={0,55,115,175,235,295,360,445,1030};
  double[] v={0,-.9,1,-1,.9,-.65,.45,0,0};
  for(int j=0;j<t.Length;j++)motion.KeyFrames.Add(new LinearDoubleKeyFrame(amplitude*v[j],KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(t[j]))));
  return motion;
 }
 void SetLight(int i){
  bool on=signals[i]!=null;
  plates[i].Background=B(on?"#401BCAB2":"#1BBDD6FF");
  lights[i].Background=B(on?"#5CFFBD":"#697990");
  logos[i].Opacity=on?1:.95;
  plates[i].ToolTip=Activity.Names[i]+"  ·  "+(signals[i]==null?L.T("未检测到任务"):signals[i]=="demo"||signals[i]=="test"?L.T("任务运行中"):L.T(signals[i]));
  ToolTipService.SetInitialShowDelay(plates[i],260);
  var tr=new TransformGroup();var rot=new RotateTransform();var move=new TranslateTransform();
  tr.Children.Add(rot);tr.Children.Add(move);logos[i].RenderTransform=tr;
  if(on&&shake){
   rot.BeginAnimation(RotateTransform.AngleProperty,Wiggle(8.0));
   move.BeginAnimation(TranslateTransform.XProperty,Wiggle(1.2));
  }
 }
}
