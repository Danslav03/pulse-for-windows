param([string]$Binary = (Join-Path (Split-Path -Parent $PSScriptRoot) 'Pulse.exe'))
$ErrorActionPreference = 'Stop'
if (!(Test-Path -LiteralPath $Binary -PathType Leaf)) { throw 'Build Pulse.exe first' }
$dir=Join-Path (Split-Path -Parent $PSScriptRoot) ('qa-data-'+[guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $dir | Out-Null
Copy-Item -LiteralPath $Binary -Destination (Join-Path $dir 'Pulse.exe')
$fx=Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319'
foreach($test in @('SafetyTests','CollectionTest')){
    $target=Join-Path $dir ($test+'.exe')
    & (Join-Path $fx 'csc.exe') '/nologo' '/utf8output' '/codepage:65001' '/target:exe' '/platform:x64' ('/r:'+(Join-Path $dir 'Pulse.exe')) ('/r:'+(Join-Path $fx 'System.Web.Extensions.dll')) ('/out:'+$target) (Join-Path $PSScriptRoot ($test+'.cs'))
    if ($LASTEXITCODE -ne 0) { throw 'Test source compilation failed' }
    & $target | Tee-Object -FilePath (Join-Path $dir ($test+'.txt'))
    if ($LASTEXITCODE -ne 0) { throw "Review failed tests in $dir" }
}
$boot=Join-Path $dir 'GuardStartup.exe'
& (Join-Path $fx 'csc.exe') '/nologo' '/target:exe' '/platform:x64' ('/r:'+$fx+'\WPF\PresentationFramework.dll') ('/r:'+$fx+'\WPF\PresentationCore.dll') ('/r:'+$fx+'\WPF\WindowsBase.dll') ('/r:'+$fx+'\System.Xaml.dll') ('/out:'+$boot) (Join-Path $PSScriptRoot 'GuardStartup.cs')
if ($LASTEXITCODE -ne 0) { throw 'Guard startup test compilation failed' }
& $boot (Join-Path $dir 'Pulse.exe') | Tee-Object -FilePath (Join-Path $dir 'GuardStartup.txt')
if ($LASTEXITCODE -ne 0) { throw 'Unexpected window visibility on protected startup' }
Write-Output "Reports in $dir"
