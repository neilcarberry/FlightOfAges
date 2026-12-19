<#
.SYNOPSIS  Runs the Sky Ages automated tests in batch mode and prints a summary.
.EXAMPLE   .\RunTests.ps1                      # EditMode + PlayMode, on a side copy (safe while the editor is open)
.EXAMPLE   .\RunTests.ps1 -Mode EditMode       # fast checks only (~30s)
.EXAMPLE   .\RunTests.ps1 -Filter "Boss"       # only tests whose full name matches
.EXAMPLE   .\RunTests.ps1 -InPlace             # run on the real project (editor must be closed)
Results: TestResults\EditMode.xml, TestResults\PlayMode.xml (NUnit) and a Unity log per run.
Exit code: 0 = all passed, 1 = failures or Unity error.
#>
param(
  [ValidateSet("All","EditMode","PlayMode")] [string]$Mode = "All",
  [string]$Filter = "",
  [switch]$InPlace,
  [switch]$NoGraphics,
  [string]$Unity = "C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe"
)
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$results = Join-Path $root "TestResults"; New-Item -ItemType Directory -Force $results | Out-Null

if ($InPlace) { $project = $root }
else {
  $project = Join-Path (Split-Path -Parent $root) "SkyAges_testcopy"
  New-Item -ItemType Directory -Force $project | Out-Null
  foreach ($d in "Assets","Packages","ProjectSettings") {
    robocopy (Join-Path $root $d) (Join-Path $project $d) /MIR /NFL /NDL /NJH /NJS /NP | Out-Null   # Library is kept between runs for speed
    if ($LASTEXITCODE -ge 8) { throw "robocopy failed for $d" }
  }
  $global:LASTEXITCODE = 0
}

function Invoke-Run($platform) {
  $xml = Join-Path $results "$platform.xml"; $log = Join-Path $results "$platform.log"
  Remove-Item $xml -ErrorAction SilentlyContinue
  $ua = @("-batchmode","-projectPath",$project,"-runTests","-testPlatform",$platform,"-testResults",$xml,"-logFile",$log)
  if ($NoGraphics -or $platform -eq "EditMode") { $ua += "-nographics" }
  if ($Filter) { $ua += @("-testFilter",$Filter) }
  Write-Host "== $platform ==" -ForegroundColor Cyan
  $p = Start-Process -FilePath $Unity -ArgumentList $ua -Wait -PassThru
  if (-not (Test-Path $xml)) {
    Write-Host "No result file (Unity exit $($p.ExitCode)). Last compile errors / log tail:" -ForegroundColor Red
    Select-String -Path $log -Pattern "error CS" | Select-Object -First 15 | ForEach-Object { Write-Host $_.Line }
    Get-Content $log -Tail 15 | ForEach-Object { Write-Host $_ }
    return @($false)
  }
  [xml]$doc = Get-Content $xml; $run = $doc."test-run"
  $color = if ([int]$run.failed -eq 0) { "Green" } else { "Red" }
  Write-Host ("{0}: {1} passed, {2} failed, {3} skipped of {4}  ({5:N1}s)" -f $platform,$run.passed,$run.failed,$run.skipped,$run.total,[double]$run.duration) -ForegroundColor $color
  foreach ($c in $doc.SelectNodes("//test-case[@result='Failed']")) {
    Write-Host "  FAIL $($c.fullname)" -ForegroundColor Red
    $msg = $c.failure.message.InnerText; if ($msg) { ($msg -split "`n" | Select-Object -First 3) | ForEach-Object { Write-Host "       $_" } }
  }
  return ([int]$run.failed -eq 0)
}

$ok = $true
if ($Mode -in "All","EditMode") { $ok = ([bool](Invoke-Run "EditMode" | Select-Object -Last 1)) -and $ok }
if ($Mode -in "All","PlayMode") { $ok = ([bool](Invoke-Run "PlayMode" | Select-Object -Last 1)) -and $ok }
if ($ok) { Write-Host "ALL TESTS PASSED" -ForegroundColor Green; exit 0 } else { Write-Host "TESTS FAILED" -ForegroundColor Red; exit 1 }