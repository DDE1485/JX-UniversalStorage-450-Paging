[CmdletBinding()]
param([string]$GameDir = "")

$ErrorActionPreference = "Stop"
$RepoRoot = Split-Path -Parent $PSScriptRoot

$checks = @(
    @{ Path = "Mod\JX_UniversalStorage_450_Paging\JXUniversalStoragePaging.dll"; Hash = "A5DBCAA53AA1BFAA79B84DCFE468448A9B2079C848709898F0ED8581FD13FDCD" },
    @{ Path = "Source\JXUniversalStoragePaging\JXUniversalStoragePaging.cs"; Hash = "55F3697B14E6B366DC50EC280F69E764B8CDDD976090B70786E9681773C4160C" },
    @{ Path = "Release\JX_UniversalStorage_450_Paging_v0.8.3_Nexus_Release.zip"; Hash = "2F25E63C8AEB648F72CED49EA90D9C1F1D3669A77E7E4CBE18392A4DDDE22B3F" },
    @{ Path = "Release\JX_UniversalStorage_450_Paging_v0.8.3_CacheRefresh_Installer.zip"; Hash = "D6B66136C13BCD41122E03550871E11FCCA1A8C95FC77A1E90FC0C7F97FD66C7" }
)

$failed = $false
foreach ($check in $checks) {
    $path = Join-Path $RepoRoot $check.Path
    if (-not (Test-Path -LiteralPath $path)) {
        Write-Host "MISSING $($check.Path)" -ForegroundColor Red
        $failed = $true
        continue
    }
    $actual = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash
    if ($actual -ne $check.Hash) {
        Write-Host "MISMATCH $($check.Path)" -ForegroundColor Red
        Write-Host "  expected $($check.Hash)"
        Write-Host "  actual   $actual"
        $failed = $true
    } else {
        Write-Host "OK $($check.Path)"
    }
}

if ($GameDir) {
    $assembly = Join-Path $GameDir "7DaysToDie_Data\Managed\Assembly-CSharp.dll"
    if (Test-Path -LiteralPath $assembly) {
        $actual = (Get-FileHash -LiteralPath $assembly -Algorithm SHA256).Hash
        $expected = "323981A7CF9B54C22452BD94EB90A128B5D91E311409D9EF04FE6EDBAFF5D4C4"
        if ($actual -eq $expected) { Write-Host "OK Assembly-CSharp.dll matches the original V3.0.1(b4) build reference." }
        else { Write-Warning "Assembly-CSharp.dll differs from the original build reference. Expected $expected, got $actual." }
    }
}

$source = Get-Content -LiteralPath (Join-Path $RepoRoot "Source\JXUniversalStoragePaging\JXUniversalStoragePaging.cs") -Raw
$forbidden = @("System.Net", "HttpClient", "WebClient", "Socket", "DllImport", "Microsoft.Win32.Registry", "Process.Start")
foreach ($token in $forbidden) {
    if ($source.Contains($token)) {
        Write-Warning "Security scan token found: $token"
        $failed = $true
    }
}

if ($failed) { exit 1 }
Write-Host "All release-integrity and source security checks passed."
