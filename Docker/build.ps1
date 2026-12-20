<#
  Builds Sky Ages for the browser and packages it as a Docker image (nginx).
    .\Docker\build.ps1              # Unity WebGL build + docker image "skyages-web"
    .\Docker\build.ps1 -Run         # ...and start it on http://localhost:8080
    .\Docker\build.ps1 -SkipUnity   # re-package the existing Builds/WebGL only
  The Unity build runs on the side copy used by RunTests.ps1, so it works while the editor has the project open.
#>
param([switch]$Run, [switch]$SkipUnity, [int]$Port = 8080, [string]$Tag = "skyages-web:latest",
      [string]$Unity = "C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe")
$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot -Parent
$copy = Join-Path (Split-Path $root -Parent) "SkyAges_testcopy"
$out = Join-Path $root "Builds\WebGL"

if (-not $SkipUnity) {
    Write-Host "== syncing project to $copy"
    foreach ($x in "Assets", "Packages", "ProjectSettings") { robocopy "$root\$x" "$copy\$x" /MIR /NFL /NDL /NJH /NJS /NP | Out-Null }
    $log = Join-Path $root "TestResults\webgl.log"; New-Item -ItemType Directory -Force (Split-Path $log) | Out-Null
    Write-Host "== Unity WebGL build (several minutes; log: $log)"
    $p = Start-Process -FilePath $Unity -ArgumentList @("-batchmode", "-quit", "-nographics", "-projectPath", $copy, "-buildTarget", "WebGL",
        "-executeMethod", "SkyAges.Editor.ProjectSetup.BuildWebGL", "-logFile", $log) -Wait -PassThru
    if ($p.ExitCode -ne 0) { throw "Unity build failed (exit $($p.ExitCode)); see $log" }
    if (Test-Path $out) { Remove-Item $out -Recurse -Force }
    robocopy "$copy\Builds\WebGL" $out /MIR /NFL /NDL /NJH /NJS /NP | Out-Null
}
if (-not (Test-Path "$out\index.html")) { throw "No WebGL build at $out - run without -SkipUnity first." }

Write-Host "== docker build $Tag"
docker build -f "$root\Docker\Dockerfile" -t $Tag $root
if ($LASTEXITCODE -ne 0) { throw "docker build failed" }

if ($Run) {
    docker rm -f skyages 2>$null | Out-Null
    docker run -d --name skyages --restart unless-stopped --read-only --tmpfs /tmp -p "${Port}:8080" $Tag | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "docker run failed" }
    Write-Host "== running: http://localhost:$Port   (stop with: docker rm -f skyages)"
}