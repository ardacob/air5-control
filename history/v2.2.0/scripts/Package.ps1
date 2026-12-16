param([Parameter(Mandatory=$true)][string]$Destination)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$dest=[IO.Path]::GetFullPath($Destination)
$dir=Join-Path $dest 'Air5-Control'
$zip=Join-Path $dest 'Air5-Control-win-portable.zip'
if((Test-Path $dir) -or (Test-Path $zip)){throw 'Choose a fresh output directory.'}
$exe=Join-Path $root 'Air5-Control.exe'
$ver=[Reflection.AssemblyName]::GetAssemblyName($exe).Version
if($ver.Revision -ne 0 -or [Reflection.AssemblyName]::GetAssemblyName("$root\Air5-Demo.exe").Version -ne $ver){throw 'Check assembly versions'}
$key=[Security.Cryptography.CngKey]::Open('Air5Control-Release-Signing-v1',[Security.Cryptography.CngProvider]::MicrosoftSoftwareKeyStorageProvider)
$rsa=[Security.Cryptography.RSACng]::new($key)
try {
 if($rsa.ToXmlString($false) -cne [IO.File]::ReadAllText("$root\src\UpdatePublicKey.xml").Trim()){throw 'Signing key mismatch'}
 New-Item -ItemType Directory -Path "$dir\src" | Out-Null
 foreach($name in 'Air5-Control.exe','Air5-Demo.exe','Derle.ps1','LICENSE','docs\KULLANIM.txt'){
  Copy-Item -LiteralPath (Join-Path $root $name) -Destination $dir
 }
 foreach($name in 'Air5.cs','Updates.cs','AudioOutput.cs','UpdatePublicKey.xml','MainWindow.xaml','Air5.ico','Air5-White.png','app.manifest'){
  Copy-Item -LiteralPath (Join-Path "$root\src" $name) -Destination "$dir\src"
 }
 Compress-Archive -LiteralPath $dir -DestinationPath $zip -CompressionLevel Optimal
 $data=[IO.File]::ReadAllBytes($zip)
 if($data.Length -gt 32MB){throw 'Archive too large'}
 $hash=[Security.Cryptography.HashAlgorithmName]::SHA256
 $padding=[Security.Cryptography.RSASignaturePadding]::Pkcs1
 $sig=$rsa.SignData($data,$hash,$padding)
 if($sig.Length -ne 384 -or !$rsa.VerifyData($data,$sig,$hash,$padding)){throw 'Signature verification failed'}
 [IO.File]::WriteAllBytes("$zip.sig",$sig)
 $sums=foreach($file in $zip,"$zip.sig","$dir\Air5-Control.exe","$dir\Air5-Demo.exe"){
  (Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash.ToLowerInvariant()+'  '+$file.Substring($dest.TrimEnd('\').Length+1).Replace('\','/')
 }
 [IO.File]::WriteAllLines("$dest\SHA256SUMS.txt",[string[]]$sums,[Text.Encoding]::ASCII)
 "Signed v$($ver.ToString(3))"
 $sums
} finally { $rsa.Dispose(); $key.Dispose() }
