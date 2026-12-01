#Requires -Version 5.1
param([switch]$Graphics)
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
if (-not $root) { $root = (Resolve-Path "$PSScriptRoot\..").Path }
Set-Location $root

$lock = Join-Path $root "Temp\UnityLockfile"
if (Test-Path $lock) {
    $unityProc = Get-Process -Name "Unity" -ErrorAction SilentlyContinue
    if ($unityProc) {
        Write-Host "Unity masih terbuka (Temp/UnityLockfile). Tutup Unity (File → Exit) lalu jalankan lagi."
        exit 2
    }
    Remove-Item -Force $lock -ErrorAction SilentlyContinue
}

function Resolve-UnityExe {
    if ($env:UNITY_EXE -and (Test-Path $env:UNITY_EXE)) { return $env:UNITY_EXE }
    $candidates = @(
        "C:\Program Files\Unity\Hub\Editor\6000.3.16f1\Editor\Unity.exe"
    )
    foreach ($c in $candidates) {
        if (Test-Path $c) { return $c }
    }
    throw "Unity.exe tidak ditemukan. Set UNITY_EXE atau install 6000.3.16f1."
}

$unity = Resolve-UnityExe
$resultsDir = Join-Path $root "artifacts\test-results"
New-Item -ItemType Directory -Force -Path $resultsDir | Out-Null
$logDir = Join-Path $root "artifacts\unity-test-logs"
New-Item -ItemType Directory -Force -Path $logDir | Out-Null

function Invoke-UnityTests([string]$platform) {
    $xml = Join-Path $resultsDir "$platform.xml"
    $log = Join-Path $logDir "$platform.log"
    Write-Host "== Unity $platform =="
    $args = @(
        "-batchmode",
        "-projectPath", $root,
        "-runTests",
        "-testPlatform", $platform.ToLowerInvariant(),
        "-testResults", $xml,
        "-logFile", $log
    )
    if (-not $Graphics -or $platform -ne "PlayMode") { $args += "-nographics" }
    $p = Start-Process -FilePath $unity -ArgumentList $args -WindowStyle Hidden -PassThru
    $p.WaitForExit()
    if (-not (Test-Path $xml)) {
        Write-Host "Tidak ada hasil tes: $xml (lihat $log)"
        exit 1
    }
    [xml]$doc = Get-Content $xml
    $run = $doc.SelectSingleNode("//test-run")
    $passed = $run.passed
    $failed = $run.failed
    $total = $run.total
    Write-Host "$platform : passed=$passed failed=$failed total=$total result=$($run.result)"
    if ([int]$failed -gt 0 -or $p.ExitCode -ne 0) {
        exit 1
    }
}

Invoke-UnityTests "EditMode"
Invoke-UnityTests "PlayMode"
Write-Host "Semua Unity tests hijau."
exit 0
