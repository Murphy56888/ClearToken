using System;
using System.Threading;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
using System.IO;
using System.Collections.Generic;
using System.Reflection;
using System.Windows.Shapes;
using Path=System.IO.Path;
[assembly: AssemblyTitle("Clear Token")]
[assembly: AssemblyDescription("Clear Token · AI usage and quota")]
[assembly: AssemblyVersion("2.1.0.0")]
[assembly: System.Runtime.InteropServices.DefaultDllImportSearchPaths(System.Runtime.InteropServices.DllImportSearchPath.System32)]
internal partial class Meter:Window {
 const string ProductName="Clear Token";
 const string ink="#F9FBFF",sub="#DCE8FA",mint="#54F5CD",lilac="#D8B5FF",track="#2ED2E4FF",muted="#B1C5E5",gold="#FFBE76";
 const string cn="Microsoft YaHei UI",en="Segoe UI",sym="Segoe MDL2 Assets";
 static Brush B(string hex){var b=new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));b.Freeze();return b;}
 static readonly string ini=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ClearToken","settings.txt");
 const string run=@"Software\Microsoft\Windows\CurrentVersion\Run";
 static string cmd="\""+Assembly.GetExecutingAssembly().Location+"\"";
 bool expand,locked,rmb,model=true,online=true,reading,checking,dragged,down,menuOpen;
 decimal rate=7m;
 double anchorX,anchorY;
 Point mouse;
 readonly LocalLogs local=new LocalLogs();
 bool sessionView,units;
 double sessionY;
 Data d;Quota q;
 string issue="",problem="";
 DateTime lastCheck;
 Border root;
 Canvas c;
 DispatcherTimer hide,hover,refresh;
 Window menu;
 double appY,modelY;
#if !TEST
 System.Windows.Forms.NotifyIcon tray;
 void InstallTray(){
  try{
   tray=new System.Windows.Forms.NotifyIcon{Text=L.T("Clear Token · 左键展开，右键设置"),Icon=System.Drawing.Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location),Visible=true};
   tray.MouseClick+=(s,e)=>{
    if(e.Button==System.Windows.Forms.MouseButtons.Right){ShowMenu();return;}
    bool pin=Topmost;
    Topmost=true;locked=true;SetOpen(true);Paint();Activate();Topmost=pin;Save();
   };
  }catch{}
 }
#endif
 static DispatcherTimer Timer(int ms,Action action){
  var t=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(ms)};t.Tick+=(s,e)=>action();return t;
 }
 public Meter(){
  WindowStyle=WindowStyle.None;InitGlass();Background=Brushes.Transparent;ShowInTaskbar=false;Topmost=true;ShowActivated=false;
  ResizeMode=ResizeMode.NoResize;WindowStartupLocation=WindowStartupLocation.Manual;Title=ProductName;
  FontFamily=new FontFamily(cn);UseLayoutRounding=true;
  TextOptions.SetTextFormattingMode(this,TextFormattingMode.Display);
  var wa=SystemParameters.WorkArea;anchorX=wa.Right-20;anchorY=wa.Top+64;
  root=new Border{BorderThickness=new Thickness(1),SnapsToDevicePixels=true};
  Content=root;
  hide=Timer(440,()=>{hide.Stop();if(!menuOpen&&!locked&&!IsMouseOver&&!down)SetOpen(false);});
  hover=Timer(190,()=>{hover.Stop();if(IsMouseOver&&!down&&!menuOpen)SetOpen(true);});
  refresh=Timer(30000,()=>{Fetch(false);});
  PreviewMouseDown+=(s,e)=>{if(menuOpen&&menu!=null&&!changingOption){FinishSettings();e.Handled=true;}};
  MouseEnter+=(s,e)=>{hide.Stop();if(!expand)hover.Start();};
  MouseLeave+=(s,e)=>{hover.Stop();if(!down&&!menuOpen&&!locked)hide.Start();};
  MouseLeftButtonDown+=(s,e)=>{
   if(expand&&e.GetPosition(this).Y>57)return;
   down=true;dragged=false;hover.Stop();mouse=e.GetPosition(this);CaptureMouse();
  };
  MouseMove+=(s,e)=>{
   if(!down||e.LeftButton!=MouseButtonState.Pressed)return;
   Vector v=e.GetPosition(this)-mouse;
   if(!dragged&&v.Length<4)return;dragged=true;
   anchorX=Left+Width+v.X;anchorY=Top+v.Y;Place();
  };
  MouseLeftButtonUp+=(s,e)=>{
   if(!down)return;down=false;ReleaseMouseCapture();
   if(!dragged){locked=!locked;SetOpen(locked);Paint();}else if(!locked&&!IsMouseOver)hide.Start();
   Save();
  };
  LostMouseCapture+=(s,e)=>{if(e.OriginalSource==this)down=false;};
  MouseRightButtonUp+=(s,e)=>{ShowMenu();e.Handled=true;};
  KeyDown+=(s,e)=>{if(e.Key==Key.Escape){locked=false;SetOpen(false);Save();}};
#if !TEST
  Restore();expand=locked;
  Loaded+=(s,e)=>{ApplyGlass();InstallTray();StartActivity();Fetch(false);refresh.Start();};
  Closed+=(s,e)=>{refresh.Stop();if(detector!=null)detector.Stop();if(tray!=null){tray.Visible=false;tray.Dispose();}Save();};
#endif
  Paint();
 }
 void Place(){
#if TEST
  Left=-16000;Top=-16000;
#else
  var a=SystemParameters.WorkArea;
  Left=Math.Max(a.Left,Math.Min(a.Right-Width,anchorX-Width));
  Top=Math.Max(a.Top,Math.Min(a.Bottom-Height,anchorY));
#endif
 }
 void Restore(){try{
  bool migrated=!File.Exists(ini);
  string[] x=File.ReadAllLines(migrated?Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CCMeter","settings.txt"):ini);
  ApplySettings(x,migrated);
 }catch{}}
 void ApplySettings(string[] x,bool migrated){
  L.Select(x.Length>12?x[12]:"auto");
  units=x.Length>=11&&x[10]=="1";sessionView=x.Length>=12&&x[11]=="1";
  glass=x.Length<10||x[9]=="1";
  if(x.Length<8)return;shake=x.Length==8||x[8]=="1";
  double ax=double.Parse(x[0],CultureInfo.InvariantCulture),ay=double.Parse(x[1],CultureInfo.InvariantCulture);
  if(Math.Abs(ax)<100000&&Math.Abs(ay)<100000){anchorX=ax;anchorY=ay;}
  Topmost=x[2]=="1";locked=x[3]=="1";rmb=x[4]=="1";model=migrated||x[5]=="1";online=x[6]=="1";
  decimal val;if(decimal.TryParse(x[7],NumberStyles.Number,CultureInfo.InvariantCulture,out val)&&val>0&&val<=100)rate=val;
 }
 static string Yes(bool x){return x?"1":"0";}
 void Save(){try{
#if !TEST
  Directory.CreateDirectory(Path.GetDirectoryName(ini));
  File.WriteAllLines(ini,new[]{anchorX.ToString(CultureInfo.InvariantCulture),anchorY.ToString(CultureInfo.InvariantCulture),Yes(Topmost),Yes(locked),Yes(rmb),Yes(model),Yes(online),rate.ToString(CultureInfo.InvariantCulture),Yes(shake),Yes(glass),Yes(units),Yes(sessionView),L.Choice});
#endif
 }catch{}}
 void Fetch(bool force){
  if(!reading){
   reading=true;ThreadPool.QueueUserWorkItem(delegate{
    Data a=null;string err="";
    try{a=local.Load(DateTime.Now);}
    catch(Exception ex){err=ex.GetType()==typeof(Exception)?ex.Message:L.T("用量读取失败");}
    Dispatch(()=>{d=a;issue=err;reading=false;Paint();});
   });
  }
  bool expired=q!=null&&lastCheck<q.time&&((q.five!=null&&q.five.reset>q.time&&!q.five.Valid)||(q.week!=null&&q.week.reset>q.time&&!q.week.Valid));

  if(online&&!checking&&(force||expired||(DateTime.Now-lastCheck).TotalMinutes>=3)){
   checking=true;lastCheck=DateTime.Now;
   ThreadPool.QueueUserWorkItem(delegate{
    Quota a=null;string err="";
    try{a=Quota.Read();}catch(Exception ex){err=ex.GetType()==typeof(Exception)?ex.Message:L.T("请检查 Codex 登录和网络");}
    Dispatch(()=>{checking=false;if(online){q=a;problem=err;}Paint();});
   });
  }
  Paint();
 }
 void Dispatch(Action work){try{if(!Dispatcher.HasShutdownStarted)Dispatcher.BeginInvoke(work);}catch{}}
 void SetOpen(bool show){if(show!=expand){expand=show;Paint();}}
 static T Add<T>(Canvas panel,T elem,double x,double y)where T:FrameworkElement{
  Canvas.SetLeft(elem,x);Canvas.SetTop(elem,y);panel.Children.Add(elem);return elem;
 }
 Border Rect(double x,double y,double w,double h,string color,double r=0){
  return Add(c,new Border{Width=w,Height=h,Background=B(color),CornerRadius=new CornerRadius(r)},x,y);
 }
 TextBlock Txt(double x,double y,double w,string str,double size,string color=ink,bool bold=false,string face=cn,bool right=false){
  var t=new TextBlock{Text=str,FontSize=size,FontFamily=new FontFamily(L.Face(face)),Foreground=B(color),Width=w,
    FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,TextAlignment=right?TextAlignment.Right:TextAlignment.Left,TextTrimming=TextTrimming.CharacterEllipsis};
  if(str!=null&&str.Length>=3&&face!=sym){
   t.Width=double.NaN;
   t.Measure(new Size(double.PositiveInfinity,60));
   if(t.DesiredSize.Width>w-1){
    t.FontSize=Math.Max(size*.78,Math.Floor(size*(w-1)/t.DesiredSize.Width*4)/4);
    t.ToolTip=str;
   }
   t.Width=w;
  }
  return Add(c,t,x,y);
 }
 void Hit(double x,double y,double w,double h,string tip,Action action){
  var b=Rect(x,y,w,h,"#01000000",6);b.Cursor=Cursors.Hand;b.ToolTip=tip;
  b.MouseEnter+=(s,e)=>b.Background=B("#19FFFFFF");b.MouseLeave+=(s,e)=>b.Background=Brushes.Transparent;
  b.MouseLeftButtonDown+=(s,e)=>{e.Handled=true;};b.MouseLeftButtonUp+=(s,e)=>{e.Handled=true;action();};
 }
 string Money(decimal amount){var n=rmb?amount*rate:amount;return (rmb?"¥":"$")+(n>0&&n<0.01m?"<"+0.01m.ToString("0.00",L.Format):n.ToString("0.00",L.Format));}
 static string Tokens(long n){return n>=1000000000?(n/1e9).ToString("0.00",L.Format)+"B":n>=1000000?(n/1e6).ToString("0.00",L.Format)+"M":n>=1000?(n/1000.0).ToString("0.0",L.Format)+"K":n.ToString();}
 static string Pct(Limit v){return v==null||!v.Valid?"—":v.left.ToString("0.#",L.Format)+"%";}
 static string Tone(Limit v,string normal){return v==null||!v.Valid?muted:v.left<=10?gold:normal;}
 static string Reset(Limit v){
  if(v==null||!v.Valid||v.reset==DateTime.MinValue)return "";
  return L.Reset(v.reset);
 }
 const int panelW=388,panelH=678;
 internal static Quota Choose(Quota live,Quota snapshot,DateTime now){
  if(live!=null&&live.time<=now&&(now-live.time).TotalMinutes<=6&&(live.five!=null&&live.five.Valid||live.week!=null&&live.week.Valid))return live;
  if(snapshot==null||now<snapshot.time||(now-snapshot.time).TotalMinutes>15)return null;
  return (snapshot.five!=null&&snapshot.five.reset>now||snapshot.week!=null&&snapshot.week.reset>now)?snapshot:null;
 }
 string Estimate(Total t){
  if(t==null)return "—";
  if(t.unpriced>0&&t.unpriced==t.requests)return L.T("未计价");
  return Money(t.usd)+(t.unpriced>0?"*":"");
 }
 string Detail(Total t){
  return L.T("请求次数")+"  "+t.requests+"  ·  "+t.Tokens.ToString("N0",L.Format)+" Tokens\n"+Estimate(t)+"  ·  "+L.T("参考价估算")+(t.unpriced>0?"\n* "+t.unpriced+"  ·  "+L.T("缺少价格或缓存拆分，仅计 Token"):"");
 }
 string Sources(){
  if(d==null)return issue;
  var lines=new List<string>();
  foreach(string name in new[]{LocalLogs.WB,LocalLogs.CL,LocalLogs.CX}){
   Total a;lines.Add(name+"  ·  "+(d.byApp.TryGetValue(name,out a)?a.requests+" "+ L.T("请求次数")+"  /  "+Tokens(a.Tokens)+" Tokens  /  "+Estimate(a):L.T("本月没有可读用量")));
  }
  lines.Add(L.T("日志文件")+"  "+d.files+"  ·  "+L.T("参考价估算"));
  if(d.monthly.unpriced>0)lines.Add("* "+d.monthly.unpriced+"  ·  "+L.T("缺少价格或缓存拆分，仅计 Token"));
  if(d.errors+d.malformed+d.priceErrors>0)lines.Add(L.T("读取异常")+" "+d.errors+"  ·  "+L.T("忽略记录")+" "+d.malformed+"  ·  "+L.T("无效价格")+" "+d.priceErrors);
  return String.Join("\n",lines);
 }
 void Paint(){
  double width=expand?panelW:online?358:225,height=expand?panelH:54;
  double scale=Math.Min(1,Math.Min((SystemParameters.WorkArea.Height-4)/height,(SystemParameters.WorkArea.Width-4)/width));
  Width=width*scale;Height=height*scale;
  root.Width=width;root.Height=height;root.LayoutTransform=new ScaleTransform(scale,scale);
  c=new Canvas{Background=Brushes.Transparent};root.Child=c;
  Surface(width,height);
  Place();bool noData=d==null||d.files==0;string cost=noData?"—":Estimate(d.Today);
  var showing=online?Choose(q,d==null?null:d.snapshot,DateTime.Now):null;
  bool fromDisk=showing!=null&&showing!=q;
  Limit f=showing==null?null:showing.five,w=showing==null?null:showing.week;
  if(!expand){
   Logos(11,11,36);Rect(121,12,1,28,track);Txt(136,5,84,L.T("今日估算"),11,sub);Txt(135,18,87,cost,cost.Length>7?15:19,ink,true,en);
   if(online){
    Rect(222,12,1,28,track);Txt(235,6,58,fromDisk?L.T("5h 快照"):L.T("5 小时"),11,sub);Txt(238,19,55,Pct(f),17,Tone(f,mint),true,en);
    Txt(296,6,60,fromDisk?L.T("周快照"):L.T("每周"),11,sub);Txt(299,19,54,Pct(w),17,Tone(w,lilac),true,en);
   }
   root.ToolTip=fromDisk?"¹ "+L.T("本地快照可能延迟")+" · "+showing.time.ToString("HH:mm",L.Format):null;return;
  }
  root.ToolTip=null;Brand();Logos(152,13,35);
  Rect(266,16,47,24,"#1DFFFFFF",8);
  Txt(277,19,38,rmb?"CNY":"USD",12,ink,true,en);Hit(266,16,47,24,L.T("切换币种")+" · 1 USD ≈ "+RateLabel()+" CNY",()=>{rmb=!rmb;Save();Paint();});
  Txt(325,20,22,locked?"\uE77A":"\uE718",15,locked?mint:sub,false,sym);Hit(317,12,30,32,locked?L.T("取消固定展开"):L.T("固定展开"),()=>{locked=!locked;Save();Paint();});
  Txt(355,20,22,"\uE712",16,sub,false,sym);Hit(348,12,30,32,L.T("设置与退出"),ShowMenu);
  Rect(20,56,346,1,track);
  Txt(21,72,188,L.T("今日费用估算"),12.5,sub);
  Txt(18,85,203,cost,cost.Length>9?28:36,ink,true,en).ToolTip=d==null?null:Detail(d.Today);
  Txt(220,75,145,L.T("本月累计"),12.5,sub,false,cn,true);Txt(204,96,162,noData?"—":Estimate(d.monthly),22,ink,true,en,true).ToolTip=Sources();
  Day t=noData?null:d.Today;
  Metric(21,"Tokens",t==null?"—":Tokens(t.Tokens),t==null?null:L.T("合计")+" "+t.Tokens.ToString("N0",L.Format)+"\n"+L.T("新输入")+" "+(t.fresh-t.uncertain).ToString("N0",L.Format)+(t.uncertain>0?"  ·  "+L.T("未拆分输入")+" "+t.uncertain.ToString("N0",L.Format):"")+"  ·  "+L.T("输出")+" "+t.output.ToString("N0",L.Format)+"\n"+L.T("缓存读取")+" "+t.read.ToString("N0",L.Format)+"  ·  "+L.T("写入")+" "+t.write.ToString("N0",L.Format));
  Metric(156,L.T("请求次数"),t==null?"—":t.requests.ToString("N0",L.Format),L.T("今日请求总数"));
  Metric(273,L.T("缓存命中率"),t==null||!t.Hit.HasValue?"—":t.Hit.Value.ToString("0.0",L.Format)+"%",L.T("读取缓存占已知输入的比例，排除缺少缓存拆分的请求"));
  Rect(128,145,1,31,track);Rect(252,145,1,31,track);
  var quotaPanel=Rect(17,196,352,109,track,15);
  quotaPanel.Background=Gradient("#18ABDCDD","#0CAAA7F8",18);
  quotaPanel.BorderBrush=Gradient("#458CCACF","#226787CA",40);quotaPanel.BorderThickness=new Thickness(1);
  Txt(32,208,163,L.T("GPT 剩余额度"),13.5,ink,true);
  string status=!online?L.T("已关闭"):showing==null?(checking?L.T("查询中…"):L.T("未连接")):(fromDisk?L.T("本地快照")+"  ·  ":"Codex  ·  ")+showing.time.ToString("HH:mm",L.Format);
  Txt(177,209,176,status,11.5,fromDisk?gold:sub,false,cn,true).ToolTip=fromDisk?L.T("日志快照可能延迟，账号以产生日志的客户端为准"):problem;
  if(showing!=null){
   Gauge(238,L.T("5 小时"),f,mint);Gauge(269,L.T("每周"),w,lilac);
  }else{
   Txt(32,240,315,!online?L.T("右键可开启 Codex 额度查询"):checking?L.T("正在通过本机 Codex 获取额度…"):problem==""?L.T("等待 Codex 返回额度"):problem,13,sub);
   Txt(32,265,315,L.T("订阅额度与调用费用分开统计"),11.5,muted);
  }
  Chart();Breakdown();
  Rect(20,632,346,1,track);
  bool caution=noData||d.errors+d.malformed+d.priceErrors>0;
  Rect(22,652,6,6,caution?gold:mint,3);
  Txt(36,646,290,d==null?(issue==""?L.T("正在读取用量…"):issue):ProductName+"  ·  "+(noData?L.T("未找到本地用量日志"):d.time.ToString("HH:mm:ss",L.Format)+(caution?"  ·  "+L.T("部分异常"):d.Today.unpriced>0?"  ·  "+L.T("* 部分未计价"):"  ·  "+L.T("本地读取"))),11.5,caution?gold:sub).ToolTip=Sources();
  Txt(349,647,22,"\uE72C",15,sub,false,sym);Hit(340,638,32,32,L.T("立即刷新"),()=>Fetch(true));
 }
 void Metric(double x,string label,string value,string tip){
  Txt(x,137,100,label,12,sub);Txt(x,154,103,value,18,ink,true,en).ToolTip=tip;
 }
 void Gauge(int y,string name,Limit a,string color){
  Txt(32,y,50,name,12,sub);Txt(79,y-3,54,Pct(a),16,Tone(a,color),true,en);
  Rect(134,y+6,95,6,"#37C3D7EF",3);
  if(a!=null&&a.Valid&&a.left>0)Rect(134,y+6,95*a.left/100,6,Tone(a,color),3).Background=Gradient(a.left<=10?gold:color==mint?"#0AC4B8":"#A67AFF",Tone(a,color),0);
  Txt(230,y,123,Reset(a),11.5,sub,false,cn,true).ToolTip=a!=null&&a.Valid&&a.reset!=DateTime.MinValue?L.T("重置")+" · "+a.reset.ToString("g",L.Format):null;
 }
 void Chart(){
  Txt(21,322,165,L.T("近 7 天费用"),13.5,ink,true);
  if(d==null||d.files==0)return;
  var wk=new Total();foreach(var val in d.week)wk.Add(val);
  var max=d.week.Max(v=>v.usd);Txt(180,322,185,L.T("合计")+"  "+Estimate(wk),12.5,sub,false,cn,true).ToolTip=Detail(wk);
  for(int i=0;i<3;i++)Rect(23,355+21*i,340,1,"#1ED3EDFF");
  Point[] pts=new Point[7];
  for(int i=0;i<7;i++)pts[i]=new Point(39+i*51.3,397-(max<=0?0:Math.Max(0,(double)(d.week[i].usd/max))*42));
  var known=d.week.Select(day=>day.requests==0||day.requests>day.unpriced).ToArray();
  for(int start=0;start<pts.Length;start++){
   if(!known[start])continue;
   int end=start;while(end+1<pts.Length&&known[end+1])end++;
   if(end==start)continue;
   var fig=new PathFigure{StartPoint=pts[start],IsClosed=false};
   for(int i=start+1;i<=end;i++){
   Point a=pts[i-1],b=pts[i];double mid=(a.X+b.X)/2;
   fig.Segments.Add(new BezierSegment(new Point(mid,a.Y),new Point(mid,b.Y),b,true));
  }
  var fill=fig.Clone();fill.Segments.Add(new LineSegment(new Point(pts[end].X,401),false));fill.Segments.Add(new LineSegment(new Point(pts[start].X,401),false));fill.IsClosed=true;
  Add(c,new System.Windows.Shapes.Path{Data=new PathGeometry(new[]{fill}),Fill=Gradient("#4A29DFCB","#0071DFE0",90)},0,0);
  Add(c,new System.Windows.Shapes.Path{Data=new PathGeometry(new[]{fig}),Stroke=Gradient("#AE83FF",mint,0),StrokeThickness=2,StrokeLineJoin=PenLineJoin.Round},0,0);
   start=end;
  }
  for(int i=0;i<7;i++){
   var a=d.week[i];var pt=pts[i];double x=pt.X;
   if(!known[i])Txt(x-6,369,20,"—",11,muted);
   else{
   if(i==6)Rect(x-8,pt.Y-8,16,16,"#347CFFE1",8);
   Rect(x-3,pt.Y-3,6,6,i==6?mint:"#C4E9FC",3);
   }
   DateTime day=d.time.Date.AddDays(i-6);
   var tx=Txt(x-21,406,42,i==6?L.T("今天"):L.Date(day),11.5,i==6?mint:sub);tx.TextAlignment=TextAlignment.Center;
   Rect(x-23,346,46,78,"#01000000").ToolTip=day.ToString("M",L.Format)+"   "+Detail(a);
  }
 }
 const int rowH=39,rowsOnScreen=4;
 void Breakdown(){
  Txt(19,439,39,L.T("今日"),13,ink,true);
  Rect(58,435,111,28,"#2B020B1D",10);
  Rect(203,435,163,28,"#2B020B1D",10);
  for(int i=0;i<2;i++){
   bool byTokens=i==1;int x=60+i*54;
   if(units==byTokens)Rect(x,437,53,24,"#25A9CCFC",8);
   var label=Txt(x,440,53,byTokens?"Tokens":L.T("费用"),12,units==byTokens?mint:sub,units==byTokens);
   label.TextAlignment=TextAlignment.Center;
   Hit(x,437,53,24,byTokens?L.T("按 Token 排序"):L.T("按估算费用排序"),()=>{units=byTokens;modelY=appY=sessionY=0;Save();Paint();});
  }
  for(int i=0;i<3;i++){
   int tab=i,x=205+i*53;bool active=tab==2?sessionView:!sessionView&&model==(tab==0);
   if(active)Rect(x,437,53,24,"#25A9CCFC",8);
   var label=Txt(x,440,53,new[]{L.T("模型"),L.T("应用"),L.T("会话")}[tab],12,active?ink:sub,active);
   label.TextAlignment=TextAlignment.Center;
   Hit(x,437,53,24,new[]{L.T("按模型"),L.T("按应用"),L.T("按本地会话，时间为今日首次调用")}[tab],()=>{sessionView=tab==2;if(!sessionView)model=tab==0;Save();Paint();});
  }
  if(d==null||d.Today.requests==0){Txt(21,497,344,d==null?L.T("正在读取本地用量…"):d.files==0?L.T("尚未发现可用的本地会话日志"):L.T("今天还没有调用记录"),13,sub);Txt(21,525,344,"WorkBuddy  /  Claude Code  /  Codex",12,muted,false,en);return;}
  var rows=(sessionView?d.sessions:model?d.Today.models:d.Today.apps).OrderByDescending(a=>units?(decimal)a.Value.Tokens:a.Value.usd).ThenByDescending(a=>a.Value.Tokens).ToList();
  var outer=c;var scroll=Add(c,new ScrollViewer{Width=346,Height=rowH*rowsOnScreen,VerticalScrollBarVisibility=ScrollBarVisibility.Hidden,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled},20,473);
  c=new Canvas{Width=346,Height=rows.Count*rowH,Background=Brushes.Transparent,HorizontalAlignment=HorizontalAlignment.Left};
  scroll.Content=c;
  int j=0;string[] colors={mint,"#72ABFF",lilac,"#FFB778"};
  foreach(var row in rows){
   int y=j*rowH;var a=row.Value;string title=sessionView?d.sessionNames[row.Key]:row.Key=="[unknown]"?L.T("未知模型"):row.Key;bool known=units||d.Today.usd>0&&a.unpriced<a.requests;
   double share=units?(double)a.Tokens/Math.Max(1,d.Today.Tokens):d.Today.usd>0?(double)(a.usd/d.Today.usd):0;string color=colors[j%4];
   Txt(1,y+1,196,title,13.5,ink,false,en);Txt(198,y+2,55,known?(share>0&&share<.005?"<1%":share.ToString("0%",L.Format)):"—",12.5,sub,false,en,true);Txt(252,y,93,units?Tokens(a.Tokens):Estimate(a),14.5,ink,true,en,true);
   Rect(1,y+26,344,3,"#32D4DCFF",1.5);if(share>0)Rect(1,y+26,Math.Max(3,344*Math.Min(1,share)),3,color,1.5);
   Rect(0,y,345,35,"#01000000").ToolTip=title+"\n"+Detail(a);j++;
  }
  c=outer;
  if(rows.Count>rowsOnScreen){
   bool byModel=model,bySession=sessionView;
   double rail=rowH*rowsOnScreen-8;
   Rect(375,475,3,rail,track,1.5);var thumb=Rect(375,475,3,Math.Max(12,rail*rowsOnScreen/rows.Count),muted,1.5);
   scroll.ScrollChanged+=(s,e)=>{
    Canvas.SetTop(thumb,475+(rail-thumb.Height)*scroll.VerticalOffset/Math.Max(1,scroll.ScrollableHeight));
    if(bySession)sessionY=scroll.VerticalOffset;else if(byModel)modelY=scroll.VerticalOffset;else appY=scroll.VerticalOffset;
   };
   scroll.PreviewMouseWheel+=(s,e)=>{scroll.ScrollToVerticalOffset(scroll.VerticalOffset-Math.Sign(e.Delta)*rowH);e.Handled=true;};
   scroll.ScrollToVerticalOffset(bySession?sessionY:byModel?modelY:appY);
  }
 }
#if !TEST
 [STAThread] static void Main(){
  try{var cfg=File.ReadAllLines(ini);if(cfg.Length>12)L.Select(cfg[12]);}catch{}
  bool first;using(var m=new Mutex(true,@"Local\CCMeter.Widget.1",out first)){
   if(!first){MessageBox.Show(L.T("请先右键退出正在运行的旧版，再启动 Clear Token。"),"Clear Token");return;}
   try{new Application().Run(new Meter());}finally{m.ReleaseMutex();}
  }
 }
#endif
}
