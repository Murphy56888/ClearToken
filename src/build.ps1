param([switch]$Test)
$ErrorActionPreference='Stop'
Push-Location -LiteralPath $PSScriptRoot
try {
$fx="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$opts=@('/nologo','/optimize+','/platform:x64','/r:System.Xaml.dll','/r:System.Web.Extensions.dll','/r:System.Windows.Forms.dll','/r:System.Drawing.dll')
foreach($dep in @('WindowsBase','PresentationCore','PresentationFramework','UIAutomationClient','UIAutomationTypes')){ $opts+="/r:$fx\WPF\$dep.dll" }
if($Test){
 [void][IO.Directory]::CreateDirectory("$PSScriptRoot\test")
 $opts+=@('/target:exe','/define:TEST','/out:test\Check.exe','Test.cs','Regression.cs')
}else{
 [void][IO.Directory]::CreateDirectory("$PSScriptRoot\dist")
 Add-Type -AssemblyName System.Drawing
 $bmp=New-Object System.Drawing.Bitmap 64,64
 $g=[Drawing.Graphics]::FromImage($bmp)
 $g.SmoothingMode='AntiAlias'
 $bg=[Drawing.Drawing2D.LinearGradientBrush]::new([Drawing.Point]::new(0,0),[Drawing.Point]::new(64,64),[Drawing.Color]::FromArgb(35,95,112),[Drawing.Color]::FromArgb(38,25,80))
 $g.FillEllipse($bg,0,0,64,64)
 $bg.Dispose()
 $pen=[Drawing.Pen]::new([Drawing.Color]::FromArgb(133,248,222),6.2)
 $pen.StartCap=$pen.EndCap=[Drawing.Drawing2D.LineCap]::Round
 $g.DrawArc($pen,11,11,42,42,42,276)
 $pen.Color=[Drawing.Color]::White
 $g.DrawLine($pen,31,32,51,32)
 $g.DrawLine($pen,41,32,41,44)
 $pen.Dispose()
 $g.Dispose()
 $mem=[IO.MemoryStream]::new()
 $bmp.Save($mem,[Drawing.Imaging.ImageFormat]::Png)
 $bmp.Dispose()
 $wr=[IO.BinaryWriter]::new([IO.File]::Create("$PSScriptRoot\dist\meter.ico"))
 try{
   $wr.Write([byte[]](0,0,1,0,1,0,64,64,0,0,1,0,32,0))
   $wr.Write([int]$mem.Length)
   $wr.Write([int]22)
   $wr.Write($mem.ToArray())
 }finally{$wr.Dispose();$mem.Dispose()}
 $opts+=@('/target:winexe','/win32icon:dist\meter.ico','/out:dist\ClearToken-2.1.exe')
}
& "$fx\csc.exe" @opts Usage.cs MeterUI.cs Activity.cs Glass.cs Settings.cs LocalLogs.cs Rates.cs Language.cs /resource:strings.txt,strings.txt
if($LASTEXITCODE -ne 0){throw 'Build failed'}

} finally {Pop-Location}
