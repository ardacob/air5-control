$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$test=Join-Path $root ('artifacts\update-'+[Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $test | Out-Null
$driver=@"
using System;
using System.IO;
using System.Threading;
using Air5Control;
[assembly:System.Reflection.AssemblyVersion("VERSION")]
class Driver {
 static int Main(string[] args) {
  if(args[0]=="--apply") return Updates.Apply(args);
  if(args[0]=="--exercise") {
   var c=new Updates.Candidate { Version=new Version(2,1,0,0) };
   File.Copy("test.zip",c.FilePath(".zip"));
   File.Copy("test.sig",c.FilePath(".sig"));
   Updates.Begin(c,false); return 0;
  }
  if(Updates.Restored(args)) { Updates.Log("RECOVERED v"+Updates.Display); Thread.Sleep(3000); return 0; }
  if(File.Exists("crash")) return 1;
  Updates.SignalReady(args); Thread.Sleep(4000); return 0;
 }
}
"@
$csc=Join-Path ([Runtime.InteropServices.RuntimeEnvironment]::GetRuntimeDirectory()) 'csc.exe'
$source=Join-Path $root 'src\Updates.cs'
$key=[Security.Cryptography.RSACryptoServiceProvider]::new(3072,[Security.Cryptography.CspParameters]::new(24))
$key.PersistKeyInCsp=$false
try {
 [IO.File]::WriteAllText("$test\public.xml",$key.ToXmlString($false))
 foreach($v in @('2.0.99','2.1.0')) {
  $dir="$test\$v\Air5-Control"
  New-Item -ItemType Directory -Path $dir | Out-Null
  [IO.File]::WriteAllText("$dir\Driver.cs",$driver.Replace('VERSION',"$v.0"))
  & $csc /nologo /target:winexe /codepage:65001 /r:System.Web.Extensions.dll /r:System.IO.Compression.dll /r:System.Security.dll "/resource:$test\public.xml,UpdatePublicKey" "/out:$dir\Air5-Control.exe" "$dir\Driver.cs" $source
  if($LASTEXITCODE){ throw 'Cannot compile test host' }
 }
 Compress-Archive -LiteralPath "$test\2.1.0\Air5-Control" -DestinationPath "$test\test.zip"
 [IO.File]::WriteAllBytes("$test\test.sig",$key.SignData([IO.File]::ReadAllBytes("$test\test.zip"),'SHA256'))
} finally { $key.Dispose() }
$old="$test\2.0.99\Air5-Control\Air5-Control.exe"
$new="$test\2.1.0\Air5-Control\Air5-Control.exe"
foreach($mode in @('success','crash','tamper')) {
 $dir="$test\$mode"
 New-Item -ItemType Directory -Path $dir | Out-Null
 Copy-Item -LiteralPath $old,"$test\test.zip","$test\test.sig" -Destination $dir
 if($mode -eq 'crash'){[IO.File]::WriteAllText("$dir\crash",'1')}
 if($mode -eq 'tamper'){[IO.File]::AppendAllText("$dir\test.zip",'1')}
 $process=Start-Process -FilePath "$dir\Air5-Control.exe" -WorkingDirectory $dir -ArgumentList '--exercise' -WindowStyle Hidden -Wait -PassThru
 if($process.ExitCode){throw "Cannot start $mode"}
 $log=Get-Content -LiteralPath "$dir\update.log" -Raw -Encoding UTF8
 $log
 $expected=$old
 if($mode -eq 'success') {
  if(!$log.Contains('INSTALLED v2.1.0') -or (Get-FileHash "$dir\Air5-Control.exe.previous").Hash -ne (Get-FileHash $old).Hash){throw 'Installation failed'}
  $expected=$new
 } else {
  if(!$log.Contains('RECOVERED v2.0.99')){throw 'Recovery failed'}
  if(($mode -eq 'crash') -ne $log.Contains('ROLLBACK v2.0.99')){throw 'Unexpected rollback state'}
 }
 if((Get-FileHash "$dir\Air5-Control.exe").Hash -ne (Get-FileHash $expected).Hash){throw 'Unexpected EXE'}
 if(Get-ChildItem -LiteralPath $dir -Filter '.air5-*' -Force){throw 'Temporary files left behind'}
 "PASS $mode"
}
