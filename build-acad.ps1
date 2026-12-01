# JExporter — AutoCAD 버전별 DLL 빌드
# 사용:
#   .\build-acad.ps1              # 2021+2024 Debug 모두
#   .\build-acad.ps1 -Year 2024   # 2024만
#   .\build-acad.ps1 -Config Release

param(
    [ValidateSet("2021", "2024", "All")]
    [string]$Year = "All",
    [ValidateSet("Debug", "Release")]
    [string]$Config = "Debug"
)

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$msbuildCandidates = @(
    "${env:ProgramFiles}\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe",
    "${env:ProgramFiles}\Microsoft Visual Studio\2022\Professional\MSBuild\Current\Bin\MSBuild.exe",
    "${env:ProgramFiles}\Microsoft Visual Studio\2022\Enterprise\MSBuild\Current\Bin\MSBuild.exe"
)
$msbuild = $msbuildCandidates | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $msbuild) { throw "MSBuild.exe not found (VS 2022 required)" }

$proj = Join-Path $root "JExporter.csproj"
$years = if ($Year -eq "All") { @("2021", "2024") } else { @($Year) }

foreach ($y in $years) {
    $configuration = "${Config}_Acad$y"
    Write-Host "`n===== $configuration | x64 =====" -ForegroundColor Cyan
    & $msbuild $proj /p:Configuration=$configuration /p:Platform=x64 /t:Build /v:m /nologo
    if ($LASTEXITCODE -ne 0) { throw "Build failed: $configuration" }
    $out = Join-Path $root "bin\Acad$y\$Config\JExporter.dll"
    Write-Host "OK → $out" -ForegroundColor Green
}

Write-Host "`nNETLOAD 안내:" -ForegroundColor Yellow
Write-Host "  AutoCAD 2021 → bin\Acad2021\$Config\JExporter.dll"
Write-Host "  AutoCAD 2024 → bin\Acad2024\$Config\JExporter.dll"
Write-Host "  명령: LoadForm 또는 JExporterHub"
Write-Host "  배포: JExporter.dll + Lic\jlab.lic (JLic 형식, 앱 코드 PT/AL)"
