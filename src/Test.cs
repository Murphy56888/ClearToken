using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Web.Script.Serialization;
using System.IO;
using Map=System.Collections.Generic.Dictionary<string,object>;
internal partial class Meter {
 void Render(string name){
  Paint();
  root.Measure(new Size(Width,Height));root.Arrange(new Rect(0,0,Width,Height));root.UpdateLayout();
  var a=new RenderTargetBitmap((int)Width*2,(int)Height*2,192,192,PixelFormats.Pbgra32);
  a.Render(root);var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(a));
  using(var s=File.Create("test\\"+name+".png"))encoder.Save(s);
 }
 void Sample(){
  d=new Data{month=162.55m,files=15};d.monthly.usd=d.month;q=new Quota{five=new Limit{left=76,reset=DateTime.Now.AddHours(2)},week=new Limit{left=58,reset=DateTime.Now.AddDays(3)}};
  decimal[] last={9.67m,16.26m,11.85m,21.48m,19.85m,13.24m};for(int i=0;i<6;i++)d.week[i].usd=last[i];
  string[] names={"claude-opus-5-6","gpt-6.3-astra","kimi-k3.1-pro","claude-sonnet-5","gpt-6.2"};
  decimal[] amounts={12.40m,7.14m,3.37m,1.52m,.32m};
  for(int i=0;i<5;i++)d.Today.Record(i==0?"Claude Code":i==1?"Codex":"WorkBuddy",names[i],new Total{usd=amounts[i],requests=72,read=11100000,fresh=880000,output=352800});
  for(int i=0;i<5;i++){
   string key="sample-"+i;d.sessions[key]=d.Today.models[names[i]];
   d.sessionNames[key]=(i==0?"Claude Code":i==1?"Codex":"WorkBuddy")+"  ·  11:0"+i+":08";
  }
  signals=new string[]{null,"demo",null};shake=false;model=true;
 }
 void CheckRows(){
  foreach(var v in c.Children){
   var sc=v as System.Windows.Controls.ScrollViewer;
   if(sc==null)continue;
   Console.WriteLine("Detail viewport={0} total={1} offset={2}",sc.ViewportHeight,sc.ExtentHeight,sc.VerticalOffset);
   if(Math.Abs(sc.ViewportHeight-156)>1||sc.VerticalOffset>0)throw new Exception("Four visible rows required");
   if(sc.ExtentHeight>156){
    sc.ScrollToVerticalOffset(39);sc.UpdateLayout();
    if(Math.Abs(sc.VerticalOffset-39)>1)throw new Exception("Scroll test");modelY=0;
   }
   return;
  }
  throw new Exception("Missing scrollable details");
 }
 void Preview(string name,string color,bool ambient){
  Paint();root.Measure(new Size(Width,Height));root.Arrange(new Rect(0,0,Width,Height));root.UpdateLayout();
  var r=new DrawingVisual();int border=ambient?24:0;int w=(int)Width+2*border,h=(int)Height+2*border;
  using(var g=r.RenderOpen()){
   Rect area=new Rect(0,0,w,h),panel=new Rect(border,border,Width,Height);
   g.DrawRectangle(B(color),null,area);
   if(ambient){
    g.DrawRectangle(Halo("#FF50A99F",.02,.13,.76,.44),null,area);g.DrawRectangle(Halo("#FA8261AD",.88,.5,.65,.65),null,area);
    g.DrawRectangle(Halo("#DD449BDD",.04,1,.84,.65),null,area);
    for(int k=1;k<=16;k++)g.DrawRoundedRectangle(new SolidColorBrush(Color.FromArgb((byte)(15-k*.85),4,5,22)),null,new Rect(border-k,border+5-k,Width+2*k,Height+2*k),9+k,9+k);
   }
   g.DrawRectangle(new VisualBrush(root){Stretch=Stretch.Fill},null,panel);
  }
  var a=new RenderTargetBitmap(w*2,h*2,192,192,PixelFormats.Pbgra32);a.Render(r);
  var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(a));
  using(var s=File.Create("test\\"+name+".png"))encoder.Save(s);
 }
 RenderTargetBitmap Snapshot(bool large,bool surfaceOnly){
  expand=large;Paint();
  if(surfaceOnly){c.Children.Clear();Surface(Width,Height);}
  root.Measure(new Size(Width,Height));root.Arrange(new Rect(0,0,Width,Height));root.UpdateLayout();
  var bmp=new RenderTargetBitmap((int)Width*2,(int)Height*2,192,192,PixelFormats.Pbgra32);
  bmp.Render(root);bmp.Freeze();return bmp;
 }
 void CheckMaterial(){
  var a=Snapshot(true,true);var b=Snapshot(false,true);
  int worst=0;
  for(int i=1;i<=9;i++)for(int yy=6;yy<=48;yy+=6){
   byte[] p=new byte[4],s=new byte[4];
   a.CopyPixels(new Int32Rect((int)(a.PixelWidth*i*.1),yy*2,1,1),p,4,0);
   b.CopyPixels(new Int32Rect((int)(b.PixelWidth*i*.1),yy*2,1,1),s,4,0);
   for(int k=0;k<4;k++)worst=Math.Max(worst,Math.Abs(p[k]-s[k]));
  }
  Console.WriteLine("72 material samples, peak channel difference "+worst);
  if(worst>10)throw new Exception("Material mismatch");
  foreach(bool money in new[]{false,true}){
   rmb=money;Snapshot(true,false);bool footer=false;
   foreach(var child in c.Children){
    var txt=child as System.Windows.Controls.TextBlock;
    if(txt==null)continue;

    if(txt.Text.StartsWith("Clear Token  ·  ")&&txt.Text.Contains(L.T("本地读取")))footer=true;
   }
   if(!footer)throw new Exception("Missing update text");
  }
  rmb=false;
 }
 void Pair(){
  var small=Snapshot(false,false);var full=Snapshot(true,false);
  var pair=new DrawingVisual();
  using(var g=pair.RenderOpen()){
   var area=new Rect(0,0,436,802);
   g.DrawRectangle(B("#313650"),null,area);
   g.DrawRectangle(Halo("#FF50A99F",.02,.13,.76,.44),null,area);
   g.DrawRectangle(Halo("#FA8261AD",.88,.5,.65,.65),null,area);
   g.DrawRectangle(Halo("#DD449BDD",.04,1,.84,.65),null,area);
   foreach(var img in new[]{small,full}){
    double x=(436-img.Width)/2,y=img==small?24:100;
    for(int k=1;k<=16;k++)g.DrawRoundedRectangle(new SolidColorBrush(Color.FromArgb((byte)(15-k*.85),4,5,22)),null,new Rect(x-k,y+5-k,img.Width+2*k,img.Height+2*k),9+k,9+k);
    g.DrawImage(img,new Rect(x,y,img.Width,img.Height));
   }
  }
  var a=new RenderTargetBitmap(872,1604,192,192,PixelFormats.Pbgra32);a.Render(pair);
  var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(a));
  using(var s=File.Create(@"test\pair.png"))encoder.Save(s);
 }
 static void Tap(System.Windows.Controls.Button b){b.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent,b));}
 void MenuTest(){
  expand=true;shake=true;locked=false;rmb=false;glass=true;Paint();
  ShowMenu();
  if(menu==null)throw new Exception("Menu opening failed");
  menu.UpdateLayout();
  var card=(FrameworkElement)menu.Content;
  var picture=new RenderTargetBitmap(2*mw,2*mh,192,192,PixelFormats.Pbgra32);picture.Render(card);
  var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(picture));using(var fs=File.Create("test\\settings.png"))enc.Save(fs);
  var full=Snapshot(true,false);var small=Snapshot(false,false);
  var v=new DrawingVisual();
  using(var g=v.RenderOpen()){
   var area=new Rect(0,0,760,726);
   g.DrawRectangle(B("#111A32"),null,area);g.DrawRectangle(Halo("#B32C777C",.2,.1,.63,.42),null,area);
   g.DrawRectangle(Halo("#955747A9",.84,.51,.65,.74),null,area);g.DrawRectangle(Halo("#9233458E",.03,1,.61,.44),null,area);
   var images=new[]{full,small,picture};int[] xx={24,378,450},yy={24,114,190};
   // Draw the compact mode in its own column.
   xx[1]=378;
   for(int i=0;i<3;i++){
    var bmp=images[i];double l=xx[i],top=yy[i],w=bmp.Width,h=bmp.Height;
    if(i==1){w=286;h=54*w/358;l=450;top=120;}
    for(int k=1;k<17;k++)g.DrawRoundedRectangle(new SolidColorBrush(Color.FromArgb((byte)(15-k*.85),0,3,22)),null,new Rect(l-k,top+4-k,w+2*k,h+2*k),10+k,10+k);
    g.DrawImage(bmp,new Rect(l,top,w,h));
   }
  }
  var design=new RenderTargetBitmap(1520,1452,192,192,PixelFormats.Pbgra32);design.Render(v);
  enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(design));using(var fs=File.Create("test\\overview.png"))enc.Save(fs);
  File.Copy(@"test\overview.png",@"test\overview-"+L.Codes[L.index]+".png",true);
  Tap(menuExpanded);if(!expand||!locked)throw new Exception("Lock failed");Tap(menuExpanded);if(locked||expand)throw new Exception("Unlock failed");
  Tap(menuGlass);if(glass)throw new Exception("Glass toggle");Tap(menuGlass);
  Tap(menuMotion);if(shake)throw new Exception("Motion toggle");Tap(menuMotion);
  Tap(cnyButton);if(!rmb)throw new Exception("Currency CNY");Tap(usdButton);if(rmb)throw new Exception("Currency USD");
  price.Text="7.039";if(!AcceptPrice(true)||rate!=7.039m)throw new Exception("Valid rate");
  price.Text="abc";if(AcceptPrice(true)||price.Text!=RateLabel())throw new Exception("Invalid rate");
  bool oldTop=Topmost;Tap(menuPin);if(Topmost==oldTop)throw new Exception("Pin failed");Tap(menuPin);
  if(menu==null||!menuOpen)throw new Exception("Unexpected dismissal");
  FinishSettings();if(menuOpen)throw new Exception("Close failed");
  ShowMenu();Activate();Dispatcher.Invoke(System.Windows.Threading.DispatcherPriority.ApplicationIdle,new Action(()=>{}));
  if(menuOpen){
   var ev=new System.Windows.Input.MouseButtonEventArgs(System.Windows.Input.Mouse.PrimaryDevice,Environment.TickCount,System.Windows.Input.MouseButton.Left);
   ev.RoutedEvent=System.Windows.Input.Mouse.PreviewMouseDownEvent;RaiseEvent(ev);
  }
  if(menuOpen)throw new Exception("Outside click failed");
  Console.WriteLine("Menu controls, rate validation, toggles, reopen OK");
 }
 void Demo(){
  d=new Data{files=3};d.Today.usd=12.38m;q=new Quota{five=new Limit{left=76},week=new Limit{left=55}};
  Directory.CreateDirectory(@"test\frames");
  for(int k=0;k<4;k++){
   signals=new string[3];
   if(k<3)signals[k]="demo";
   Paint();
   for(int j=0;j<3;j++){
    var tr=(TransformGroup)logos[j].RenderTransform;

    if(((RotateTransform)tr.Children[0]).HasAnimatedProperties!=(j==k))throw new Exception("motion state");
   }
   root.Measure(new Size(Width,Height));root.Arrange(new Rect(0,0,Width,Height));root.UpdateLayout();
   int frames=k==3?14:52;
   for(int t=0;t<frames;t++){
    if(k<3){
     var group=(TransformGroup)logos[k].RenderTransform;
     var rot=(RotateTransform)group.Children[0];var move=(TranslateTransform)group.Children[1];
     rot.BeginAnimation(RotateTransform.AngleProperty,null);move.BeginAnimation(TranslateTransform.XProperty,null);
     var sequence=Wiggle(1).KeyFrames;
     double ms=t*40%1030;int ix=1;while(sequence[ix].KeyTime.TimeSpan.TotalMilliseconds<ms)ix++;
     var first=sequence[ix-1];var second=sequence[ix];
     double amount=second.InterpolateValue(first.Value,(ms-first.KeyTime.TimeSpan.TotalMilliseconds)/(second.KeyTime.TimeSpan-first.KeyTime.TimeSpan).TotalMilliseconds);
     rot.Angle=amount*8;move.X=amount*1.2;
    }
    var a=new RenderTargetBitmap((int)Width*2,(int)Height*2,192,192,PixelFormats.Pbgra32);
    a.Render(root);var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(a));
    using(var s=File.Create(@"test\frames\"+(k*52+t).ToString("000")+".png"))enc.Save(s);
   }
  }
  signals=new[]{"test","test","test"};Paint();
  for(int i=0;i<3;i++){
   if(!((TransformGroup)logos[i].RenderTransform).Children[0].HasAnimatedProperties)throw new Exception("simultaneous");
   signals[i]=null;SetLight(i);
   if(((TransformGroup)logos[i].RenderTransform).Children[0].HasAnimatedProperties)throw new Exception("stop");
  }
  Console.WriteLine("Start, concurrent tasks and stop tests passed");
 }
 [STAThread]static void Main(string[] args){
  try{RunTests(args);}catch(Exception e){
   for(;e!=null;e=e.InnerException){Console.WriteLine(e.GetType().Name);Console.WriteLine(e.Message);Console.WriteLine(e.StackTrace);}
   Environment.ExitCode=1;
  }
 }
 static void RunTests(string[] args){
  if(args.Length>0&&args[0]=="--sample"){
   if(!Console.ReadLine().Contains("\"initialize\""))return;
   Console.WriteLine(@"{""id"":1,""result"":{}}");
   if(!Console.ReadLine().Contains("\"initialized\"")||!Console.ReadLine().Contains("\"account/rateLimits/read\""))return;
   Console.WriteLine(@"{""method"":""example""}");
   Console.WriteLine(@"{""id"":2,""result"":{""rateLimits"":{""primary"":{""usedPercent"":100,""windowDurationMins"":300,""resetsAt"":1},""secondary"":{""usedPercent"":0,""windowDurationMins"":10080,""resetsAt"":4102444800}}}}");
   return;
  }
  if(args.Length>0&&args[0]=="--local"){Regression.Run();return;}
  var sim=Quota.Fake();
  if(sim.five.Valid||Pct(sim.five)!="—"||sim.five.left!=0||Pct(sim.week)!="100%")throw new Exception("Quota reset");
  Console.WriteLine("Quota transport test passed");
  try{Quota.Parse(new Map());throw new InvalidOperationException();}catch(Exception e){if(e.GetType()!=typeof(Exception))throw;}
  if(new Total().Hit!=null)throw new Exception("empty cache");
  var app=new Application();var m=new Meter();
  if(!Activity.BusyClaude("{\"status\":\"working\"}")||Activity.BusyClaude("{\"status\":\"idle\"}"))throw new Exception("Claude state");
  m.activity.Read();
  for(int j=0;j<3;j++){m.icons[j]=m.activity.pics[j];m.signals[j]=m.activity.state[j];Console.WriteLine(Activity.Names[j]+" icon="+(m.icons[j]!=null)+" state="+(m.signals[j]??"quiet"));}
  if(args.Length>0&&args[0]=="--languages"){
   if(L.Match("zh-HK")!=2||L.Match("zh-SG")!=0||L.Match("de-AT")!=7||L.Match("es-MX")!=5||L.Match("it-IT")!=1)throw new Exception("Language selection");
   m.Sample();m.expand=true;m.Paint();m.Show();m.UpdateLayout();
   m.ShowMenu();m.menu.UpdateLayout();
   for(int i=0;i<L.Codes.Length;i++){
    Tap(m.pickLanguage);m.menu.UpdateLayout();
    if(i==1){
     var bmp=new RenderTargetBitmap(mw*2,mh*2,192,192,PixelFormats.Pbgra32);
     bmp.Render((FrameworkElement)m.menu.Content);
     var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(bmp));
     using(var s=File.Create(@"test\languages.png"))enc.Save(s);
    }
    Tap(m.languageButtons[i+1]);m.menu.UpdateLayout();
    if(L.index!=i||L.Choice!=L.Codes[i])throw new Exception("Picker");
    m.price.Text="7,1234";if(!m.AcceptPrice(true)||m.rate!=7.1234m)throw new Exception("Comma");
    m.price.Text="7.25";if(!m.AcceptPrice(true)||m.rate!=7.25m)throw new Exception("Decimal");
   }
   Tap(m.pickLanguage);m.menu.UpdateLayout();Tap(m.languageButtons[0]);m.menu.UpdateLayout();if(L.Choice!="auto")throw new Exception("Auto");
   m.FinishSettings();
   foreach(string code in L.Codes){
    L.Select(code);m.rate=7.25m;m.sessionView=m.units=false;m.Sample();m.expand=true;
    m.Preview("panel-"+code,"#313650",true);m.CheckRows();
    m.MenuTest();Console.WriteLine("PASS "+code+" "+L.Count+" labels");
   }
   m.Close();return;
  }
  if(args.Length>0&&args[0]=="--design"){
   m.ApplySettings(new[]{"1337","70","1","0","0","0","1","7.25","1"},true);
   if(!m.model||m.anchorX!=1337||m.anchorY!=70||m.rate!=7.25m||!m.shake||!m.glass)throw new Exception("Migration");
   m.ApplySettings(new[]{"1337","70","1","0","0","0","1","7.25","1","0"},false);
   if(m.model||m.glass)throw new Exception("Settings");
   Console.WriteLine("Settings migration OK");
   L.Select(args.Length>1?args[1]:"en-US");m.glass=true;m.Sample();m.expand=true;m.Paint();m.Show();m.UpdateLayout();
   Console.WriteLine("Window="+m.ActualWidth+"x"+m.ActualHeight+" content="+m.root.ActualWidth+"x"+m.root.ActualHeight);
   var handle=new System.Windows.Interop.WindowInteropHelper(m).EnsureHandle();m.ApplyGlass();
   Console.WriteLine("Native capability "+m.capable+" accepted "+m.native+" DWM value "+m.backdropValue);
   m.CheckMaterial();m.Pair();m.Preview("ClearToken","#313650",true);m.CheckRows();
   m.Preview("light","#FFFFFF",false);m.Preview("dark","#05070E",false);
   m.sessionView=true;m.units=true;m.Preview("sessions","#313650",true);m.CheckRows();
   m.sessionView=m.units=false;m.sessionY=m.modelY=0;
   m.d.week[2].requests=m.d.week[2].unpriced=1;m.d.week[2].usd=0;m.Preview("partial","#313650",true);m.Sample();
   m.glass=false;m.ApplyGlass();m.Preview("solid","#141D30",false);
   m.glass=true;m.ApplyGlass();m.expand=false;m.Preview("mini","#313650",true);m.MenuTest();
   m.Close();return;
  }
  if(args.Length>0&&args[0]=="--preview"){
   L.Select("en-US");m.Demo();return;
  }
  m.d=m.local.Load(DateTime.Now);if(args.Length>0&&args[0]=="--audit"){Regression.Report(m.d);return;}
  var t=m.d.Today;Console.WriteLine("Today {0} month {1} requests {2} tokens {3} rate {4}",t.usd,m.d.month,t.requests,t.Tokens,t.Hit);
  m.expand=true;
  try{m.q=Quota.Read();Console.WriteLine("Live: "+Pct(m.q.five)+" / "+Pct(m.q.week));}catch(Exception e){Console.WriteLine(e.GetType()+": "+e.Message);m.problem=e.Message;}
  m.Render("actual");
  string example=@"{""rateLimitsByLimitId"":{""codex"":{""limitId"":""codex"",""secondary"":{""usedPercent"":18,""windowDurationMins"":300},""primary"":{""usedPercent"":39,""windowDurationMins"":10080}}}}";
  m.q=Quota.Parse(new JavaScriptSerializer().Deserialize<Map>(example));
  if(m.q.five.left!=82||m.q.week.left!=61)throw new Exception("quota");
  m.q.five.reset=DateTime.Now.AddHours(3);m.q.week.reset=DateTime.Now.AddDays(4);
  m.signals=new string[]{"demo",null,"demo"};
  m.Render("expanded");m.expand=false;m.Render("compact");m.expand=true;m.model=true;m.rmb=true;m.Render("models");
  m.d=null;m.q=null;m.Render("offline");
  new System.Windows.Interop.WindowInteropHelper(m).EnsureHandle();m.SetOpen(false);m.SetOpen(true);m.Close();Console.WriteLine("Window lifecycle OK");
 }
}