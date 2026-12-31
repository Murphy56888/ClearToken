using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;

internal sealed class Rates {
 // Reference USD per million tokens. Exact model IDs only. Zero is an explicit rate.
 const string defaults=@"model,input,output,cache_read,cache_write
claude-opus-5-6,4,20,0.2,5
claude-opus-5-5,4,20,0.2,5
claude-sonnet-5-6,2,10,0.1,2.5
claude-opus-4-6,5,25,0.5,6.25
claude-sonnet-4-6,3,15,0.3,3.75
claude-haiku-4-5-20251001,1,5,0.1,1.25
deepseek-v4.1-flash,0.3,1.2,0.006,0
glm-5.3-flash,0.15,0.5,0.03,0
glm-5.4,1.4,4.4,0.26,0
hy4,0.834,2.501,0.042,0
hy4-flash-free,0,0,0,0
hy4.1-flash-free,0,0,0,0
hy3,0.14,0.56,0.035,0
kimi-k3.1-pro,2,10,0.2,2
kimi-k3.2-flash,0.3,1.2,0.006,0.3
step-5,1,2.7,0.1,0
gpt-6.1-sol,2,10,0.1,2.5
gpt-6.1-terra,1,5,0.05,1.25
gpt-6.2-sol,2,10,0.1,2.5
gpt-6.2-astra,8,40,0.4,10
gpt-6.3-astra,8,40,0.4,10
gpt-6-astra,10,50,1,12.5
gpt-6-sol,2,10,0.2,2.5
gpt-6-luna,0.1,0.5,0.01,0.125
gpt-5,1.25,10,0.125,0
gpt-5-codex,1.25,10,0.125,0
gpt-5.1,1.25,10,0.125,0
gpt-5.2,1.75,14,0.175,0
gpt-5.3-codex,1.75,14,0.175,0
gpt-5.4,2.5,15,0.25,0
gpt-5.5,5,30,0.5,0";
 public static string FilePath {get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ClearToken","prices.csv");}}
 public static void Export(){
  Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
  if(!File.Exists(FilePath))using(var s=new StreamWriter(new FileStream(FilePath,FileMode.CreateNew,FileAccess.Write)))s.WriteLine(defaults);
 }
 Dictionary<string,decimal[]> prices=new Dictionary<string,decimal[]>(StringComparer.OrdinalIgnoreCase);
 internal int errors;
 internal Rates(string file){
  Load(defaults.Split('\n'));
  if(file!=null&&File.Exists(file))try{Load(File.ReadLines(file));}catch{errors++;}
 }
 void Load(IEnumerable<string> lines){
  foreach(var v in lines){
   string s=v.Trim();if(s==""||s[0]=='#'||s.StartsWith("model,"))continue;
   var row=s.Split(',');var nums=new decimal[4];bool ok=row.Length==5&&row[0].Trim()!="";
   for(int i=0;ok&&i<4;i++)ok=decimal.TryParse(row[i+1].Trim(),NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out nums[i])&&nums[i]>=0&&nums[i]<1000000;
   if(ok)prices[row[0].Trim()]=nums;else errors++;
  }
 }
 public Total Price(Entry e){
  var t=new Total{requests=1,fresh=e.fresh,read=e.read,write=e.write,output=e.output};
  decimal[] p;
  if(e.unsplit)t.uncertain=t.fresh;
  if(e.unsplit||!prices.TryGetValue(e.model,out p)){t.unpriced=1;return t;}
  t.usd=(p[0]*t.fresh+p[1]*t.output+p[2]*t.read+p[3]*t.write)/1000000m;
  return t;
 }
}