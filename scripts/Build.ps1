[CmdletBinding()]
param(
    [string]$GameDir = $env:SEVEN_DAYS_TO_DIE_DIR,
    [ValidateSet("Debug", "Release")]
    [string]$Configuration = "Release",
    [string]$HarmonyPath = ""
)

$ErrorActionPreference = "Stop"
$RepoRoot = Split-Path -Parent $PSScriptRoot
$Project = Join-Path $RepoRoot "Source\JXUniversalStoragePaging\JXUniversalStoragePaging.csproj"

function Resolve-GameDir([string]$Candidate) {
    if ($Candidate -and (Test-Path -LiteralPath (Join-Path $Candidate "7DaysToDie.exe"))) {
        return (Resolve-Path -LiteralPath $Candidate).Path
    }

    $candidates = @(
        "${env:ProgramFiles(x86)}\Steam\steamapps\common\7 Days To Die",
        "$env:ProgramFiles\Steam\steamapps\common\7 Days To Die",
        "C:\SteamLibrary\steamapps\common\7 Days To Die",
        "D:\SteamLibrary\steamapps\common\7 Days To Die",
        "E:\SteamLibrary\steamapps\common\7 Days To Die",
        "F:\SteamLibrary\steamapps\common\7 Days To Die",
        "G:\SteamLibrary\steamapps\common\7 Days To Die",
        "H:\SteamLibrary\steamapps\common\7 Days To Die",
        "I:\SteamLibrary\steamapps\common\7 Days To Die",
        "J:\SteamLibrary\steamapps\common\7 Days To Die"
    )

    foreach ($path in $candidates) {
        if ($path -and (Test-Path -LiteralPath (Join-Path $path "7DaysToDie.exe"))) {
            return (Resolve-Path -LiteralPath $path).Path
        }
    }

    throw "7 Days to Die was not found. Pass -GameDir or set SEVEN_DAYS_TO_DIE_DIR."
}

function Resolve-MSBuild {
    $command = Get-Command msbuild.exe -ErrorAction SilentlyContinue
    if ($command) { return $command.Source }

    $vswhere = Join-Path ${env:ProgramFiles(x86)} "Microsoft Visual Studio\Installer\vswhere.exe"
    if (Test-Path -LiteralPath $vswhere) {
        $path = & $vswhere -latest -products * -requires Microsoft.Component.MSBuild -find MSBuild\**\Bin\MSBuild.exe | Select-Object -First 1
        if ($path) { return $path }
    }

    throw "MSBuild was not found. Install Visual Studio 2022 or Build Tools with the .NET Framework 4.8 targeting pack."
}

$GameDir = Resolve-GameDir $GameDir
$ManagedDir = Join-Path $GameDir "7DaysToDie_Data\Managed"

if (-not $HarmonyPath) {
    $harmonyCandidates = @(
        (Join-Path $ManagedDir "0Harmony.dll"),
        (Join-Path $GameDir "Mods\0_TFP_Harmony\0Harmony.dll"),
        (Join-Path $GameDir "Mods\0_TFP_Harmony\Harmony\0Harmony.dll")
    )
    $HarmonyPath = $harmonyCandidates | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
}

if (-not $HarmonyPath) {
    throw "0Harmony.dll was not found. Pass -HarmonyPath with the exact file location."
}

$msbuild = Resolve-MSBuild
Write-Host "Game directory : $GameDir"
Write-Host "Managed folder : $ManagedDir"
Write-Host "Harmony        : $HarmonyPath"
Write-Host "MSBuild        : $msbuild"

& $msbuild $Project /nologo /t:Rebuild "/p:Configuration=$Configuration" "/p:Platform=AnyCPU" "/p:SevenDaysToDieDir=$GameDir" "/p:ManagedDir=$ManagedDir" "/p:HarmonyPath=$HarmonyPath"
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

$output = Join-Path $RepoRoot "artifacts\bin\$Configuration\JXUniversalStoragePaging.dll"
if (-not (Test-Path -LiteralPath $output)) { throw "Expected build output was not created: $output" }

$hash = (Get-FileHash -LiteralPath $output -Algorithm SHA256).Hash
Write-Host ""
Write-Host "Build succeeded: $output"
Write-Host "SHA-256: $hash"
Write-Host ""
Write-Host "The released v0.8.3 DLL hash is A5DBCAA53AA1BFAA79B84DCFE468448A9B2079C848709898F0ED8581FD13FDCD."
Write-Host "A different compiler or build environment may produce a different binary hash even from identical source."
