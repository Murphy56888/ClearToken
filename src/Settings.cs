using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Shapes;
using Microsoft.Win32;

internal partial class Meter {
 const int mw=286,mh=496;
 TextBox price;
 Border priceEdge;
 Button menuRefresh,menuPin,menuGlass,menuMotion,menuExpanded,menuExit,usdButton,cnyButton;
 bool changingOption;
 static TextBlock Label(string text,double size,string tint,string face=cn,bool semibold=false){
  return new TextBlock{Text=text,FontFamily=new FontFamily(L.Face(face)),FontSize=size,Foreground=B(tint),FontWeight=semibold?FontWeights.SemiBold:FontWeights.Normal,VerticalAlignment=VerticalAlignment.Center};
 }
 static System.Windows.Shapes.Path Symbol(string data,string tint){
  return new System.Windows.Shapes.Path{Data=Geometry.Parse(data),Stroke=B(tint),StrokeThickness=1.45,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,StrokeLineJoin=PenLineJoin.Round,Width=20,Height=20,Stretch=Stretch.None,VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Left};
 }
 static Button ActionButton(string title,double width,double height,UIElement content,Action runAction){
  var shell=new FrameworkElementFactory(typeof(Border));
  shell.SetValue(Border.CornerRadiusProperty,new CornerRadius(8));
  shell.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(Button.BackgroundProperty));
  shell.SetValue(Border.BorderBrushProperty,new TemplateBindingExtension(Button.BorderBrushProperty));
  shell.SetValue(Border.BorderThicknessProperty,new Thickness(1));
  var body=new FrameworkElementFactory(typeof(ContentPresenter));
  body.SetValue(ContentPresenter.ContentProperty,new TemplateBindingExtension(Button.ContentProperty));
  body.SetValue(ContentPresenter.VerticalAlignmentProperty,VerticalAlignment.Center);
  body.SetValue(ContentPresenter.HorizontalAlignmentProperty,HorizontalAlignment.Center);
  shell.AppendChild(body);
  var tpl=new ControlTemplate(typeof(Button)){VisualTree=shell};
  foreach(var key in new[]{Button.IsMouseOverProperty,Button.IsKeyboardFocusedProperty,Button.IsPressedProperty}){
   var trigger=new Trigger{Property=key,Value=true};
   trigger.Setters.Add(new Setter(Button.BackgroundProperty,B(key==Button.IsPressedProperty?"#2C8CC8F8":"#16BDD3F7")));
   if(key==Button.IsKeyboardFocusedProperty)trigger.Setters.Add(new Setter(Button.BorderBrushProperty,B("#776DF2D6")));
   tpl.Triggers.Add(trigger);
  }
  var style=new Style(typeof(Button));style.Setters.Add(new Setter(Button.BackgroundProperty,Brushes.Transparent));style.Setters.Add(new Setter(Button.BorderBrushProperty,Brushes.Transparent));
  var button=new Button{Width=width,Height=height,Content=content,Style=style,Template=tpl,FocusVisualStyle=null,Cursor=Cursors.Hand};
  System.Windows.Automation.AutomationProperties.SetName(button,title);
  button.Click+=(s,e)=>{e.Handled=true;runAction();};return button;
 }
 const string pinPath="M6,3 L14,3 M7,3 L7,9 4,12 4,13 16,13 16,12 13,9 13,3 M10,13 L10,18";
 const string expandPath="M3,8 L3,4 7,4 M13,4 L17,4 17,8 M3,12 L3,16 7,16 M13,16 L17,16 17,12 M7,10 L13,10";
 const string glassPath="M2,7 L10,3 18,7 10,11 Z M2,10 L10,14 18,10 M2,13 L10,17 18,13";
 const string wavePath="M2,10 L5,10 8,4 11,16 14,8 16,10 18,10";
 const string powerPath="M10,2.5 L10,9 M5.5,5 A7,7 0 1 0 14.5,5";
 const string launchPath="M3.5,9 A7,7 0 1 0 7,4 M3,4 L3,9 8,9 M9,7 L13,10 9,13 Z";
 const string quotaPath="M3,14 A8,8 0 1 1 17,14 M10,11 L14,7 M9,11 A1,1 0 1 0 11,11 1,1 0 1 0 9,11 M6,16 L14,16";
 const string fxPath="M3,6 L17,6 13.5,2.5 M17,14 L3,14 6.5,17.5";
 const string moneyPath="M3,4 L17,4 Q18,4 18,5 L18,15 Q18,16 17,16 L3,16 Q2,16 2,15 L2,5 Q2,4 3,4 Z M2,8 L18,8 M5,12 L9,12";
 const string refreshPath="M16,7 A6.7,6.7 0 1 0 16.4,12 M16.2,3 L16.2,7.5 11.8,7.5";
 static Canvas RowContent(string glyph,string title,string tint=ink){
  var line=new Canvas{Width=244,Height=24};
  Add(line,Symbol(glyph,tint==ink?"#ACC3DB":tint),0,2);
  Add(line,Label(title,13,tint),30,2);
  return line;
 }
 Button Pref(Canvas panel,int y,string glyph,string name,Func<bool> read,Action write){
  var row=RowContent(glyph,name);
  var slider=Add(row,new Border{Width=32,Height=18,CornerRadius=new CornerRadius(9)},212,3);
  var knob=new Border{Width=12,Height=12,Margin=new Thickness(3),CornerRadius=new CornerRadius(6)};
  slider.Child=knob;
  Button b=null;
  Action sync=()=>{
   bool on=read();slider.Background=on?(Brush)Gradient("#34C9BB","#62F5CD",0):B("#37455D");
   knob.HorizontalAlignment=on?HorizontalAlignment.Right:HorizontalAlignment.Left;
   knob.Background=B(on?"#07182A":"#CDDAED");
   if(b!=null)System.Windows.Automation.AutomationProperties.SetItemStatus(b,on?L.T("已开启"):L.T("已关闭"));
  };
  b=ActionButton(name,266,34,row,()=>{
   try{changingOption=true;write();sync();Paint();Save();}
   finally{changingOption=false;}
  });
  sync();return Add(panel,b,9,y);
 }
 static void Rule(Canvas panel,int y){
  Add(panel,new Border{Width=244,Height=1,Background=B("#20C5E3FF")},20,y);
 }
 static bool IsStartup(){
  try{return String.Equals(Registry.GetValue(@"HKEY_CURRENT_USER\"+run,ProductName,"") as string,cmd,StringComparison.OrdinalIgnoreCase);}catch{return false;}
 }
 void Startup(){
#if !TEST
  try{using(var k=Registry.CurrentUser.CreateSubKey(run)){
   if(IsStartup())k.DeleteValue(ProductName,false);
   else{
    k.SetValue(ProductName,cmd);
    string old=k.GetValue("CCMeter") as string;
    if(old!=null&&System.Text.RegularExpressions.Regex.IsMatch(old.Trim('"'),@"(?i)\\CCMeter(-1\.1)?\.exe$"))k.DeleteValue("CCMeter",false);
   }
  }}catch{MessageBox.Show(L.T("无法修改当前用户的启动项。"),ProductName);}
#endif
 }
 string RateLabel(){return rate.ToString("0.####",L.Format);}
 bool AcceptPrice(bool restore){
  if(price==null)return true;
  decimal n;
  bool ok=decimal.TryParse(price.Text.Trim().Replace(',','.'),NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out n)&&n>=.0001m&&n<=100m&&Math.Round(n,4)==n;
  priceEdge.BorderBrush=B(ok?"#42BAE3FF":"#FF988E");
  if(ok&&n!=rate){rate=n;Save();Paint();}
  if(restore)price.Text=RateLabel();
  return ok;
 }
 bool closingPanel;
 void FinishSettings(){
  if(menu==null||closingPanel)return;
  closingPanel=true;
  try{AcceptPrice(true);menu.Close();}finally{closingPanel=false;}
 }
 FrameworkElement MakePanel(){
  var card=new Border{Width=mw,Height=mh,CornerRadius=new CornerRadius(17),BorderThickness=new Thickness(1),
   BorderBrush=Gradient("#6684C4D2","#393E6497",60),Background=Gradient("#FF061626","#FF070B20",67),SnapsToDevicePixels=true};
  TextOptions.SetTextFormattingMode(card,TextFormattingMode.Display);
  KeyboardNavigation.SetTabNavigation(card,KeyboardNavigationMode.Cycle);
  var a=new Canvas{Background=Brushes.Transparent};
  card.Child=a;
  foreach(Brush b in new[]{Halo("#4408C4AB",.02,.01,.58,.36),Halo("#562F2BC2",1,.14,.59,.48),Halo("#442D1281",.98,.99,.7,.51)}){
   Add(a,new Border{Background=b,Width=mw-2,Height=mh-2,CornerRadius=new CornerRadius(16),IsHitTestVisible=false},0,0);
  }
  var header=Add(a,new Canvas{Width=150,Height=54},1,-1);
  var original=c;c=header;Brand();c=original;
  var top=new Canvas{Width=103,Height=24};
  Add(top,Symbol(refreshPath,mint),0,2);Add(top,Label(L.T("刷新"),12.5,mint),26,3);
  menuRefresh=Add(a,ActionButton(L.T("刷新费用与额度"),108,30,top,()=>{FinishSettings();Fetch(true);}),167,12);
  Rule(a,53);
  menuPin=Pref(a,60,pinPath,L.T("窗口置顶"),()=>Topmost,()=>Topmost=!Topmost);
  menuExpanded=Pref(a,94,expandPath,L.T("保持展开"),()=>locked,()=>{locked=!locked;SetOpen(locked);});
  menuGlass=Pref(a,128,glassPath,L.T("毛玻璃效果"),()=>glass,()=>{glass=!glass;ApplyGlass();});
  menuMotion=Pref(a,162,wavePath,L.T("任务运行时图标颤动"),()=>shake,()=>shake=!shake);
  Rule(a,203);
  var currency=Add(a,RowContent(moneyPath,L.T("显示币种")),20,218);
  var strip=Add(currency,new Border{Width=101,Height=28,Background=B("#17BCD7FF"),CornerRadius=new CornerRadius(9)},143,-2);
  var active=Add(currency,new Border{Width=49,Height=24,Background=B("#3548DECA"),CornerRadius=new CornerRadius(7)},145,0);
  var usd=Label("USD",12,mint,en,true);var cny=Label("CNY",12,sub,en,true);
  Action setCurrency=()=>{Canvas.SetLeft(active,rmb?193:145);usd.Foreground=B(rmb?sub:mint);cny.Foreground=B(rmb?mint:sub);};
  usdButton=Add(currency,ActionButton(L.T("显示美元"),49,24,usd,()=>{rmb=false;setCurrency();Paint();Save();}),145,0);
  cnyButton=Add(currency,ActionButton(L.T("显示人民币估算"),49,24,cny,()=>{rmb=true;setCurrency();Paint();Save();}),193,0);setCurrency();
  var fx=Add(a,RowContent(fxPath,L.T("美元兑人民币")),20,256);
  priceEdge=Add(fx,new Border{Width=101,Height=27,Background=B("#83041224"),BorderThickness=new Thickness(1),BorderBrush=B("#42BAE3FF"),CornerRadius=new CornerRadius(7)},143,-1);
  price=new TextBox{Text=RateLabel(),MaxLength=9,Width=92,Height=23,BorderThickness=new Thickness(0),Background=Brushes.Transparent,Foreground=B(ink),CaretBrush=B(mint),SelectionBrush=B("#387D94"),FontFamily=new FontFamily(en),FontSize=13,TextAlignment=TextAlignment.Center,VerticalContentAlignment=VerticalAlignment.Center,FocusVisualStyle=null,ContextMenu=null};
  var host=new FrameworkElementFactory(typeof(ScrollViewer),"PART_ContentHost");host.SetValue(ScrollViewer.VerticalScrollBarVisibilityProperty,ScrollBarVisibility.Hidden);host.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty,ScrollBarVisibility.Hidden);
  price.Template=new ControlTemplate(typeof(TextBox)){VisualTree=host};
  priceEdge.Child=price;price.ToolTip=L.T("手动汇率，最多四位小数，按回车保存");
  System.Windows.Automation.AutomationProperties.SetName(price,L.T("1 美元可兑换的人民币金额"));
  price.GotKeyboardFocus+=(s,e)=>{priceEdge.BorderBrush=B(mint);price.SelectAll();};
  price.LostKeyboardFocus+=(s,e)=>{AcceptPrice(true);priceEdge.BorderBrush=B("#42BAE3FF");};
  price.PreviewKeyDown+=(s,e)=>{
   if(e.Key==Key.Enter){e.Handled=true;if(AcceptPrice(false))FinishSettings();else price.SelectAll();}
   if(e.Key==Key.Escape){e.Handled=true;price.Text=RateLabel();FinishSettings();}
  };
  var edit=RowContent(fxPath,L.T("模型单价"));
  var editLink=Add(edit,Label(L.T("编辑 CSV  ↗"),11.5,mint),138,4);editLink.Width=106;editLink.TextAlignment=TextAlignment.Right;
  Add(a,ActionButton(L.T("编辑模型单价"),266,34,edit,()=>{
   FinishSettings();
   try{
    Rates.Export();
    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(System.IO.Path.Combine(Environment.SystemDirectory,"notepad.exe"),"\""+Rates.FilePath+"\""){UseShellExecute=false});
   }catch{MessageBox.Show(L.T("无法打开单价表，请检查文件权限。"),ProductName);}
  }),9,289);
  Rule(a,328);
  Pref(a,335,quotaPath,L.T("查询 GPT 额度"),()=>online,()=>{online=!online;q=null;problem="";if(online)Fetch(true);}).ToolTip=L.T("通过本机 Codex 查询");
  Pref(a,369,launchPath,L.T("登录 Windows 时启动"),IsStartup,Startup);
  var languages=RowContent("M10,2 A8,8 0 1 1 9.99,2 M2,10 L18,10 M10,2 C5,6 5,14 10,18 C15,14 15,6 10,2",L.T("语言"));
  var option=Add(languages,Label((L.Choice=="auto"?L.T("跟随系统"):L.Names[L.index])+"   ›",12,mint),103,2);
  option.Width=141;option.TextAlignment=TextAlignment.Right;
  pickLanguage=Add(a,ActionButton("Language / "+L.T("语言"),266,34,languages,()=>LanguagePanel(card,a)),9,403);
  pickLanguage.ToolTip="Language · "+L.Names[L.index];
  Rule(a,446);
  var end=RowContent(powerPath,L.T("退出 Clear Token"),"#FFA9A5");
  Add(end,Label("2.1",11,muted,en),224,4);
  menuExit=Add(a,ActionButton(L.T("退出 Clear Token"),266,34,end,()=>{FinishSettings();Close();}),9,453);
  return card;
 }
 Button pickLanguage;
 Button[] languageButtons;
 void LanguagePanel(Border card,Canvas back){
  var list=new Canvas{Background=Brushes.Transparent};
  card.Child=list;
  Add(list,ActionButton("‹  "+L.T("语言"),248,36,Label("‹   "+L.T("语言")+(L.index==1?"":"   /   Language"),14,mint),()=>{card.Child=back;pickLanguage.Focus();}),17,11);
  Rule(list,55);
  languageButtons=new Button[L.Codes.Length+1];
  for(int i=0;i<languageButtons.Length;i++){
   string id=i==0?"auto":L.Codes[i-1];
   string name=i==0?L.T("跟随系统"):L.Names[i-1];
   bool selected=id==L.Choice;
   var row=new Canvas{Width=230,Height=24};
   var item=Add(row,Label(name,14,selected?mint:ink,en,selected),1,2);
   if(i>0)item.FontFamily=new FontFamily(i==1?"Microsoft YaHei UI":i==3?"Microsoft JhengHei UI, Microsoft YaHei UI":i==4?"Yu Gothic UI, Meiryo UI, Microsoft YaHei UI":i==5?"Malgun Gothic, Segoe UI":en);
   var langTag=Add(row,Label(selected?"✓":id,12,selected?mint:muted,en),145,3);
   langTag.Width=84;langTag.TextAlignment=TextAlignment.Right;
   languageButtons[i]=Add(list,ActionButton(name,258,40,row,()=>{
    AcceptPrice(true);L.Select(id);problem=issue="";Save();
    menu.Title=L.T("Clear Token 设置");
    var next=MakePanel();next.LayoutTransform=card.LayoutTransform;menu.Content=next;Paint();
#if !TEST
    if(tray!=null)tray.Text=L.T("Clear Token · 左键展开，右键设置");
#endif
    menu.UpdateLayout();pickLanguage.Focus();
   }),13,63+42*i);
  }
  languageButtons[0].Focus();
 }
 void ShowMenu(){
  if(menuOpen){FinishSettings();return;}
  hide.Stop();hover.Stop();menuOpen=true;
  try{
   var m=new Window{WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,ShowInTaskbar=false,ShowActivated=true,AllowsTransparency=true,Background=Brushes.Transparent,WindowStartupLocation=WindowStartupLocation.Manual,SizeToContent=SizeToContent.Manual,Title=L.T("Clear Token 设置"),UseLayoutRounding=true};
   menu=m;m.Owner=this;
   var pos=System.Windows.Forms.Cursor.Position;var area=System.Windows.Forms.Screen.FromPoint(pos).WorkingArea;
   Matrix scale=PresentationSource.FromVisual(this).CompositionTarget.TransformFromDevice;
   double dx=scale.M11,dy=scale.M22;
   double factor=Math.Min(1,Math.Min((area.Width*dx-16)/mw,(area.Height*dy-16)/mh));
   m.Width=mw*factor;m.Height=mh*factor;
   var panel=MakePanel();panel.LayoutTransform=new ScaleTransform(factor,factor);m.Content=panel;
   double x=(pos.X+4)*dx,y=(pos.Y+4)*dy;
   if(x+m.Width>area.Right*dx-5)x=pos.X*dx-m.Width-4;
   m.Left=Math.Max(area.Left*dx+4,Math.Min(area.Right*dx-m.Width-4,x));
   m.Top=Math.Max(area.Top*dy+4,Math.Min(area.Bottom*dy-m.Height-4,y));
   m.KeyDown+=(s,e)=>{if(e.Key==Key.Escape){e.Handled=true;FinishSettings();}};
   m.Deactivated+=(s,e)=>{if(!changingOption&&menu==m)FinishSettings();};
   m.Closed+=(s,e)=>{menuOpen=false;menu=null;price=null;if(!locked&&!IsMouseOver)hide.Start();};
#if TEST
   m.Left=-14500;m.Top=-14500;
#endif
   m.Show();m.Activate();
  }catch{menuOpen=false;menu=null;
#if TEST
    throw;
#else
    MessageBox.Show(L.T("设置面板暂时无法打开。"),ProductName);
#endif
  }
 }
}