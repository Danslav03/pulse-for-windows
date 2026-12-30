param([string]$Destination="Pulse.exe")
$ErrorActionPreference='Stop'
$fx=Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319'
$meta=Join-Path $env:windir 'System32\WinMetadata'
$argsBuild=@('/nologo','/utf8output','/platform:x64','/optimize+','/target:winexe','/codepage:65001',('/out:'+$Destination),('/win32manifest:'+(Join-Path $PSScriptRoot 'Island.manifest')))
$argsBuild+=('/resource:'+(Join-Path $PSScriptRoot 'Presets.png')+',Island.Presets.png')
$argsBuild+=('/win32icon:'+(Join-Path $PSScriptRoot 'Island.ico'))
foreach ($lib in 'WPF\PresentationFramework','WPF\PresentationCore','WPF\WindowsBase','WPF\UIAutomationClient','WPF\UIAutomationTypes','System.Xaml','System.Windows.Forms','System.Drawing','System.Web.Extensions','System.Runtime','System.Runtime.InteropServices.WindowsRuntime','System.Net.Http','System.Core','System.Management','System.Xml','System.Data','System.IO.Compression.FileSystem','System.Numerics') {
 $argsBuild+=('/r:'+(Join-Path $fx ($lib+'.dll')))
}
foreach ($ns in 'Foundation','Storage','Media','UI','ApplicationModel','Data','System','Devices','Graphics','Networking','Security','Globalization','Web') {
 $argsBuild+=('/r:'+(Join-Path $meta ('Windows.'+$ns+'.winmd')))
}
foreach ($src in 'SystemBridge.cs','Features.cs','Island.cs','Views.cs','Tools.cs','Checks.cs','Verify.cs','WindowMode.cs','Personal.cs','Audio.cs','Signals.cs','Capture.cs','Effects.cs','Language.cs','Glyphs.cs','Sizing.cs','UiTests.cs','Navigation.cs','NavigationTests.cs','Modes.cs','Today.cs','UsabilityTests.cs','PulseSound.cs','PulseDesign.cs','PulseTests.cs','Motion.cs','MotionTests.cs') { $argsBuild+=(Join-Path $PSScriptRoot $src) }
& (Join-Path $fx 'csc.exe') @argsBuild
if ($LASTEXITCODE) {throw 'Build failed'}
