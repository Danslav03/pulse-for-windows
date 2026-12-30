param([string]$Binary = (Join-Path $PSScriptRoot 'Pulse.exe'))
$ErrorActionPreference = 'Stop'
if (!(Test-Path -LiteralPath $Binary -PathType Leaf)) {
    throw 'Build the application first with .\Build.ps1 .\Pulse.exe'
}
$Binary = (Resolve-Path -LiteralPath $Binary).Path
$dirName = 'qa-' + [guid]::NewGuid().ToString('N')
$report = Join-Path $PSScriptRoot $dirName
$program = Start-Process -FilePath $Binary -ArgumentList '--check',$dirName -WorkingDirectory $PSScriptRoot -WindowStyle Hidden -PassThru
if (!$program.WaitForExit(90000)) { throw "Timeout. Check $report" }
$log = Join-Path $report 'qa.txt'
if (!(Test-Path -LiteralPath $log)) { throw "Missing verification report. See $report" }
$lines = Get-Content -LiteralPath $log -Encoding utf8
$lines | Write-Output
if ($program.ExitCode -ne 0 -or $lines[-1] -ne 'PASS') { throw "Verification failed. See $report" }
Write-Output ("Checks {0} | views {1}" -f @($lines | Where-Object { $_ -like 'OK *' }).Count, @(Get-ChildItem -LiteralPath $report -File -Filter '*.png').Count)
Write-Output "Report at $report"
