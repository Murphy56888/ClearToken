using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;

// Column order matches strings.txt. Simplified Chinese source labels are the keys.
internal static class L {
 internal static readonly string[] Codes={"zh-CN","en-US","zh-TW","ja-JP","ko-KR","es-ES","fr-FR","de-DE","pt-BR"};
 internal static readonly string[] Names={"简体中文","English","繁體中文","日本語","한국어","Español","Français","Deutsch","Português (BR)"};
 static readonly Dictionary<string,string[]> strings=new Dictionary<string,string[]>();
 static readonly CultureInfo system=CultureInfo.CurrentUICulture;
 static readonly CultureInfo region=CultureInfo.CurrentCulture;
 internal static CultureInfo Format=region;
 internal static volatile int index=1;
 internal static string Choice="auto";
 internal static int Count {get{return strings.Count;}}
 static L(){
  using(var r=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("strings.txt"))){
   string line;
   while((line=r.ReadLine())!=null){
    if(line.Length==0||line[0]=='#')continue;
    var a=line.Split('|');
    if(a.Length!=Codes.Length||Array.Exists(a,String.IsNullOrWhiteSpace))throw new InvalidDataException(line);
    strings.Add(a[0],a);
   }
  }
  Select("auto");
 }
 internal static int Match(string code){
  var lower=code.ToLowerInvariant().Replace('_','-');
  if(lower.StartsWith("zh-hant")||lower=="zh-cht"||lower=="zh-tw"||lower=="zh-hk"||lower=="zh-mo")return 2;
  var n=lower.Split('-')[0];
  for(int k=0;k<Codes.Length;k++)if(Codes[k].StartsWith(n+"-",StringComparison.Ordinal))return k;
  return 1;
 }
 internal static void Select(string code){
  Choice=Array.IndexOf(Codes,code)<0?"auto":code;
  index=Match(Choice=="auto"?system.Name:Choice);
  Format=Choice=="auto"?region:CultureInfo.GetCultureInfo(Codes[index]);
 }
 internal static string T(string key){return strings[key][index];}
 internal static string Face(string name){
  if(name!="Microsoft YaHei UI")return name;
  switch(index){
   case 0:return name;
   case 2:return "Microsoft JhengHei UI, Microsoft YaHei UI";
   case 3:return "Yu Gothic UI, Meiryo UI, Microsoft YaHei UI";
   case 4:return "Malgun Gothic, Segoe UI";
   default:return "Segoe UI";
  }
 }
 internal static string Date(DateTime d){
  return d.ToString(Format.DateTimeFormat.ShortDatePattern.IndexOf('d')<Format.DateTimeFormat.ShortDatePattern.IndexOf('M')?"d'/'M":"M'/'d",Format);
 }
 internal static string Reset(DateTime stamp){
  var day=stamp.Date==DateTime.Today?T("今天"):stamp.Date==DateTime.Today.AddDays(1)?T("明天"):Date(stamp);
  string time=stamp.ToString("HH:mm",Format);
  if(index==0||index==2||index==3||index==4)return day+" "+time+" "+T("重置");
  string label=T("重置")+" "+day.ToLower(Format)+" "+time;
  return label.Length<=21?label:T("重置")+" "+Date(stamp)+" "+time;
 }
}