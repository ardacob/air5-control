$ErrorActionPreference='Stop'
$framework=[Runtime.InteropServices.RuntimeEnvironment]::GetRuntimeDirectory()
$parameters=New-Object System.CodeDom.Compiler.CompilerParameters
$parameters.GenerateExecutable=$true
$parameters.GenerateInMemory=$false
$parameters.OutputAssembly=Join-Path $PSScriptRoot 'Air5-Control.exe'
$parameters.CompilerOptions='/target:winexe /optimize+ /resource:"' + (Join-Path $PSScriptRoot 'src\MainWindow.xaml') + '",Air5UI'
$parameters.CompilerOptions += ' /win32icon:"' + (Join-Path $PSScriptRoot 'src\Air5.ico') + '" /win32manifest:"' + (Join-Path $PSScriptRoot 'src\app.manifest') + '"'
$references=@('System.dll','System.Core.dll','System.Windows.Forms.dll','System.Drawing.dll','System.Xaml.dll','System.Xml.dll', (Join-Path $framework 'WPF\PresentationFramework.dll'),(Join-Path $framework 'WPF\PresentationCore.dll'),(Join-Path $framework 'WPF\WindowsBase.dll'),(Join-Path $framework 'System.Runtime.WindowsRuntime.dll'),"$env:WINDIR\System32\WinMetadata\Windows.Devices.winmd","$env:WINDIR\System32\WinMetadata\Windows.Foundation.winmd","$env:WINDIR\System32\WinMetadata\Windows.Storage.winmd")
$parameters.CompilerOptions += ' /resource:"' + (Join-Path $PSScriptRoot 'src\Air5-White.png') + '",Air5Photo'
$parameters.CompilerOptions += ' /resource:"' + (Join-Path $PSScriptRoot 'src\UpdatePublicKey.xml') + '",UpdatePublicKey'
$references+=@('System.Web.Extensions.dll','System.IO.Compression.dll','System.Security.dll')
foreach($name in @('System.Runtime','System.Runtime.InteropServices.WindowsRuntime','System.Threading.Tasks','System.ObjectModel')) { $references+=[Reflection.Assembly]::Load($name+', Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a').Location }
$parameters.ReferencedAssemblies.AddRange([string[]]$references)
$provider=New-Object Microsoft.CSharp.CSharpCodeProvider
$result=$provider.CompileAssemblyFromFile($parameters,[string[]]@((Join-Path $PSScriptRoot 'src\Air5.cs'),(Join-Path $PSScriptRoot 'src\AudioOutput.cs'),(Join-Path $PSScriptRoot 'src\Updates.cs')))
$result.Errors | ForEach-Object { $_.ToString() }
if($result.Errors.HasErrors){throw 'Derleme basarisiz.'}
$parameters.OutputAssembly=Join-Path $PSScriptRoot 'Air5-Demo.exe'
$parameters.CompilerOptions+=' /define:AIR5_DEMO'
$result=$provider.CompileAssemblyFromFile($parameters,[string[]]@((Join-Path $PSScriptRoot 'src\Air5.cs'),(Join-Path $PSScriptRoot 'src\AudioOutput.cs'),(Join-Path $PSScriptRoot 'src\Updates.cs')))
$result.Errors | ForEach-Object { $_.ToString() }
if($result.Errors.HasErrors){throw 'Demo derlenemedi.'}
'Build OK'