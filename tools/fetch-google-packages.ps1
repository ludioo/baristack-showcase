#Requires -Version 5.1
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$destination = Join-Path $root 'GooglePackages'
New-Item -ItemType Directory -Force -Path $destination | Out-Null
foreach ($line in Get-Content -LiteralPath (Join-Path $PSScriptRoot 'google-packages.sha256')) {
    if ($line -notmatch '^([0-9a-f]{64})  ((com\.google\.[a-z.-]+)-\d+\.\d+\.\d+\.tgz)$') {
        throw 'Invalid Firebase package pin.'
    }

    $expected = $Matches[1]
    $filename = $Matches[2]
    $package = $Matches[3]
    $path = Join-Path $destination $filename
    if (Test-Path -LiteralPath $path) {
        if ((Get-FileHash -Algorithm SHA256 -LiteralPath $path).Hash -ine $expected) {
            throw "SHA-256 check failed for $filename. Replace the corrupt local archive and rerun."
        }
        Write-Host "Verified $filename"
        continue
    }

    $temporary = Join-Path $destination ([System.IO.Path]::GetRandomFileName())
    try {
        Invoke-WebRequest -UseBasicParsing -Uri "https://dl.google.com/games/registry/unity/$package/$filename" -OutFile $temporary
        if ((Get-FileHash -Algorithm SHA256 -LiteralPath $temporary).Hash -ine $expected) {
            throw "SHA-256 check failed for the downloaded $filename."
        }
        Move-Item -LiteralPath $temporary -Destination $path
        Write-Host "Downloaded and verified $filename"
    } finally {
        if (Test-Path -LiteralPath $temporary) {
            Remove-Item -LiteralPath $temporary
        }
    }
}
