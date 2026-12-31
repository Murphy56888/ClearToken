using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Interop;
using System.Windows.Shell;
using System.Runtime.InteropServices;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

internal partial class Meter {
 [DllImport("dwmapi.dll")]static extern int DwmSetWindowAttribute(IntPtr hwnd,int attr,ref int val,int size);
 [DllImport("dwmapi.dll")]static extern int DwmGetWindowAttribute(IntPtr hwnd,int attr,out int val,int size);
 [DllImport("dwmapi.dll")]static extern int DwmExtendFrameIntoClientArea(IntPtr hwnd,ref Margins m);
 [StructLayout(LayoutKind.Sequential)]struct Margins{public int l,r,t,b;}
 [DllImport("ntdll.dll",CharSet=CharSet.Unicode)]static extern int RtlGetVersion(ref VersionInfo v);
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
 struct VersionInfo{public int size,major,minor,build,platform;[MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)]public string sp;}
 bool capable,native,glass=true;
 int backdropValue;
 static bool Supported(){
  try{VersionInfo v=new VersionInfo{size=Marshal.SizeOf(typeof(VersionInfo))};return RtlGetVersion(ref v)==0&&v.build>=22621;}catch{return false;}
 }
 void InitGlass(){
  capable=Supported();AllowsTransparency=!capable;
  if(!capable)return;
  WindowChrome.SetWindowChrome(this,new WindowChrome{CaptionHeight=0,ResizeBorderThickness=new Thickness(0),GlassFrameThickness=new Thickness(-1),UseAeroCaptionButtons=false,CornerRadius=new CornerRadius(0)});
  SourceInitialized+=(s,e)=>ApplyGlass();
 }
 static int Attr(IntPtr h,int id,int value){return DwmSetWindowAttribute(h,id,ref value,4);}
 void ApplyGlass(){
  native=false;
  if(!capable)return;
  try{
   var h=new WindowInteropHelper(this).Handle;
   if(h==IntPtr.Zero)return;
   var src=HwndSource.FromHwnd(h);src.CompositionTarget.BackgroundColor=Colors.Transparent;
   var m=new Margins{l=-1,r=-1,t=-1,b=-1};
   Attr(h,20,1);Attr(h,33,2);Attr(h,34,unchecked((int)0xFFFFFFFE));
   int frame=DwmExtendFrameIntoClientArea(h,ref m);
   bool use=glass&&!SystemParameters.HighContrast;
   int result=Attr(h,38,use?3:1);
   backdropValue=0;DwmGetWindowAttribute(h,38,out backdropValue,4);
   native=use&&frame==0&&result==0;
  }catch{}
  Paint();
 }
 static Color Col(string hex){return (Color)ColorConverter.ConvertFromString(hex);}
 static LinearGradientBrush Gradient(string a,string b,double degrees){
  return new LinearGradientBrush(Col(a),Col(b),degrees);
 }
 static RadialGradientBrush Halo(string color,double x,double y,double sx,double sy){
  return new RadialGradientBrush(Col(color),Col("#00000000")){Center=new Point(x,y),GradientOrigin=new Point(x,y),RadiusX=sx,RadiusY=sy};
 }
 static ImageBrush grain;
 static ImageBrush Grain(){
  if(grain!=null)return grain;
  var r=new Random(387);byte[] data=new byte[128*128];
  r.NextBytes(data);
  var image=BitmapSource.Create(128,128,96,96,PixelFormats.Gray8,null,data,128);
  image.Freeze();
  grain=new ImageBrush(image){Viewport=new Rect(0,0,110,110),ViewportUnits=BrushMappingMode.Absolute,TileMode=TileMode.Tile,Opacity=.006};
  grain.Freeze();return grain;
 }
 // Preserve the large window's material coordinates when the window collapses.
 // Only the visible height changes. The highlights, noise and tint retain their scale.
 static Brush Material(Brush brush,double height){
  if(height<panelH&&brush is GradientBrush)brush.RelativeTransform=new ScaleTransform(1,panelH/height);
  return brush;
 }
 void Surface(double width,double height){
  // Dark translucent tint remains legible over both light and dark wallpapers.
  double radius=capable?8:expand?21:17;
  root.CornerRadius=new CornerRadius(radius);
  root.BorderBrush=Material(Gradient("#628BBAC7","#345D7B9E",62),height);
  bool clear=glass&&!SystemParameters.HighContrast;
  root.Background=Material(Gradient(native&&clear?"#F0020E1F":"#FF051022",native&&clear?"#F5030A1D":"#FF040C20",67),height);
  if(!clear)root.Background=B("#040D1E");
  if(!SystemParameters.HighContrast){
   double w=width-2,h=height-2;
   foreach(Brush brush in new Brush[]{
    Halo("#5E0AC3AC",.008,-.025,.47,.315),
    Halo("#73382EC1",1.02,.124,.43,.485),
    Halo("#292327B1",1.1,.62,.58,.66),
    Halo("#35133A97",-.025,.905,.50,.33),
    Halo("#5E400C9E",1.02,.995,.54,.44),
    Grain()
   }){
    var tint=Rect(0,0,w,h,"#00000000",radius-1);tint.Background=Material(brush,h*panelH/(panelH-2));tint.IsHitTestVisible=false;
   }
  }
 }
 void Brand(){
  var arc=new System.Windows.Shapes.Path{Data=Geometry.Parse("M 20,5 A 10,10 0 1 0 20,19"),Stroke=Gradient("#B6FFF1","#6BCADD",90),StrokeThickness=3.1,StrokeEndLineCap=PenLineCap.Round,StrokeStartLineCap=PenLineCap.Round};
  Add(c,arc,18,17);
  var dash=Rect(30,27,12,3.3,mint,1.6);dash.Background=Gradient("#C9FFFA","#76DBFF",0);
  Rect(34.4,28,3.3,8,ink,1.6);
  Txt(50,16,109,ProductName,16.5,ink,true,en);
 }
}
