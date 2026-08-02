[CmdletBinding()]
param(
    [string]$GameDir = $env:SEVEN_DAYS_TO_DIE_DIR,
    [ValidateSet("Debug", "Release")]
    [string]$Configuration = "Release",
    [switch]$SkipBuild
)

$ErrorActionPreference = "Stop"
$RepoRoot = Split-Path -Parent $PSScriptRoot

if (-not $SkipBuild) {
    & (Join-Path $PSScriptRoot "Build.ps1") -GameDir $GameDir -Configuration $Configuration
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}

$builtDll = Join-Path $RepoRoot "artifacts\bin\$Configuration\JXUniversalStoragePaging.dll"
if (-not (Test-Path -LiteralPath $builtDll)) { throw "Built DLL not found: $builtDll" }

$stageRoot = Join-Path $RepoRoot "artifacts\package-stage"
$stageMod = Join-Path $stageRoot "JX_UniversalStorage_450_Paging"
$outDir = Join-Path $RepoRoot "artifacts\packages"
$outZip = Join-Path $outDir "JX_UniversalStorage_450_Paging_v0.8.3_Rebuilt.zip"

Remove-Item -LiteralPath $stageRoot -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Path $stageRoot -Force | Out-Null
New-Item -ItemType Directory -Path $outDir -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $RepoRoot "Mod\JX_UniversalStorage_450_Paging") -Destination $stageMod -Recurse -Force
Copy-Item -LiteralPath $builtDll -Destination (Join-Path $stageMod "JXUniversalStoragePaging.dll") -Force
Remove-Item -LiteralPath $outZip -Force -ErrorAction SilentlyContinue
Compress-Archive -LiteralPath $stageMod -DestinationPath $outZip -CompressionLevel Optimal

Write-Host "Package created: $outZip"
Write-Host "SHA-256: $((Get-FileHash -LiteralPath $outZip -Algorithm SHA256).Hash)"
