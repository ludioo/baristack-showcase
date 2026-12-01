#Requires -Version 5.1
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
if (-not $root) { $root = (Resolve-Path "$PSScriptRoot\..").Path }
Set-Location $root

$proj = Join-Path $root "tools\CoreTests\CoreTests.csproj"
Write-Host "== dotnet format (verify) =="
dotnet format $proj --verify-no-changes
if ($LASTEXITCODE -ne 0) {
    Write-Host "dotnet format gagal (ada perubahan format)."
    exit $LASTEXITCODE
}

Write-Host "== dotnet test =="
dotnet test $proj --nologo
exit $LASTEXITCODE
