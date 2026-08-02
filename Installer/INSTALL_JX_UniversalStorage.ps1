
$ErrorActionPreference = "Stop"

$ModName = "JX_UniversalStorage_450_Paging"
$Source = Join-Path $PSScriptRoot "PAYLOAD\$ModName"
$AppDataCopy = Join-Path $env:APPDATA "7DaysToDie\Mods\$ModName"
$LogFile = Join-Path $PSScriptRoot "INSTALL_RESULT.txt"

function Write-Log([string]$Text = "") {
    $Text | Tee-Object -FilePath $LogFile -Append
}

function Normalize-Path([string]$Path) {
    if ([string]::IsNullOrWhiteSpace($Path)) { return $null }
    return [System.IO.Path]::GetFullPath($Path.Trim().Trim('"'))
}

function Add-GameCandidate {
    param(
        [System.Collections.Generic.List[string]]$List,
        [string]$Path
    )
    if ([string]::IsNullOrWhiteSpace($Path)) { return }
    try {
        $p = Normalize-Path $Path
        if ((Test-Path -LiteralPath (Join-Path $p "7DaysToDie.exe")) -and -not $List.Contains($p)) {
            $List.Add($p)
        }
    } catch {}
}

if (Get-Process -Name "7DaysToDie" -ErrorAction SilentlyContinue) {
    Add-Type -AssemblyName PresentationFramework
    [System.Windows.MessageBox]::Show(
        "請先完整關閉 7 Days to Die，再執行安裝。",
        "JX Universal Storage 安裝程式",
        "OK",
        "Warning"
    ) | Out-Null
    exit 1
}

if (-not (Test-Path -LiteralPath (Join-Path $Source "ModInfo.xml"))) {
    throw "安裝包 PAYLOAD 不完整：$Source"
}

Remove-Item -LiteralPath $LogFile -Force -ErrorAction SilentlyContinue
Write-Log "JX Universal Storage v0.8.3 Installation"
Write-Log "Time: $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')"
Write-Log "Source: $Source"
Write-Log ""

$candidates = New-Object "System.Collections.Generic.List[string]"

# Prefer a game installation that already contains this MOD.
$driveLetters = [System.IO.DriveInfo]::GetDrives() |
    Where-Object { $_.DriveType -eq "Fixed" -and $_.IsReady } |
    ForEach-Object { $_.RootDirectory.FullName.TrimEnd('\') }

foreach ($drive in $driveLetters) {
    Add-GameCandidate $candidates "$drive\SteamLibrary\steamapps\common\7 Days To Die"
    Add-GameCandidate $candidates "$drive\Program Files (x86)\Steam\steamapps\common\7 Days To Die"
    Add-GameCandidate $candidates "$drive\Program Files\Steam\steamapps\common\7 Days To Die"
}

# Steam registry and libraryfolders.vdf.
$steamPath = $null
try {
    $steamPath = (Get-ItemProperty -Path "HKCU:\Software\Valve\Steam" -Name SteamPath).SteamPath
} catch {}

if ($steamPath) {
    Add-GameCandidate $candidates (Join-Path $steamPath "steamapps\common\7 Days To Die")
    $vdf = Join-Path $steamPath "steamapps\libraryfolders.vdf"
    if (Test-Path -LiteralPath $vdf) {
        $vdfText = Get-Content -LiteralPath $vdf -Raw
        foreach ($m in [regex]::Matches($vdfText, '"path"\s+"([^"]+)"')) {
            $library = $m.Groups[1].Value -replace '\\\\','\'
            Add-GameCandidate $candidates (Join-Path $library "steamapps\common\7 Days To Die")
        }
    }
}

# First choice: the Steam game root where the user already has this MOD.
$GameRoot = $candidates |
    Where-Object { Test-Path -LiteralPath (Join-Path $_ "Mods\$ModName\ModInfo.xml") } |
    Select-Object -First 1

# Second choice: any detected 7 Days to Die Steam game root.
if (-not $GameRoot) {
    $GameRoot = $candidates | Select-Object -First 1
}

# Folder picker if auto-detection failed.
if (-not $GameRoot) {
    Add-Type -AssemblyName System.Windows.Forms
    $dialog = New-Object System.Windows.Forms.FolderBrowserDialog
    $dialog.Description = "請選擇包含 7DaysToDie.exe 的 7 Days To Die 遊戲資料夾"
    $dialog.ShowNewFolderButton = $false
    if ($dialog.ShowDialog() -ne [System.Windows.Forms.DialogResult]::OK) {
        throw "使用者取消安裝。"
    }
    $GameRoot = Normalize-Path $dialog.SelectedPath
}

if (-not (Test-Path -LiteralPath (Join-Path $GameRoot "7DaysToDie.exe"))) {
    throw "選取的資料夾沒有 7DaysToDie.exe：$GameRoot"
}

$ModsRoot = Join-Path $GameRoot "Mods"
$Target = Join-Path $ModsRoot $ModName

Write-Log "Detected game root: $GameRoot"
Write-Log "Target MOD folder: $Target"
Write-Log ""

# Avoid a second copy overriding the installed Steam-folder copy.
if (Test-Path -LiteralPath $AppDataCopy) {
    Write-Log "Removing duplicate AppData MOD copy: $AppDataCopy"
    Remove-Item -LiteralPath $AppDataCopy -Recurse -Force
}

if (-not (Test-Path -LiteralPath $ModsRoot)) {
    New-Item -ItemType Directory -Path $ModsRoot -Force | Out-Null
}

if (Test-Path -LiteralPath $Target) {
    Write-Log "Removing existing target MOD folder."
    Remove-Item -LiteralPath $Target -Recurse -Force
}

Write-Log "Installing the complete MOD folder, including DLL, Config and UIAtlases."
Copy-Item -LiteralPath $Source -Destination $Target -Recurse -Force

# Hard verification: this is the exact issue that failed previously.
$RequiredFiles = @(
    "ModInfo.xml",
    "JXUniversalStoragePaging.dll",
    "Config\blocks.xml",
    "UIAtlases\ItemIconAtlas\jxV083XLCabinets.png",
    "UIAtlases\ItemIconAtlas\jxV083XLShelves.png",
    "UIAtlases\ItemIconAtlas\jxV083XLCrates.png",
    "UIAtlases\ItemIconAtlas\jxV083XLSafes.png",
    "UIAtlases\ItemIconAtlas\jxV083XLIndustrial.png",
    "UIAtlases\ItemIconAtlas\jxV083XLCooling.png",
    "UIAtlases\ItemIconAtlas\jxV083XLWasteLaundry.png",
    "UIAtlases\ItemIconAtlas\jxV083XLSupplies.png",
    "UIAtlases\ItemIconAtlas\jxV083XLOtherFurniture.png"
)

$Missing = @()
foreach ($relative in $RequiredFiles) {
    if (-not (Test-Path -LiteralPath (Join-Path $Target $relative))) {
        $Missing += $relative
    }
}

if ($Missing.Count -gt 0) {
    Write-Log ""
    Write-Log "FAILED. Missing installed files:"
    $Missing | ForEach-Object { Write-Log "  $_" }
    throw "安裝失敗：完整圖示資料夾沒有正確複製。請查看 INSTALL_RESULT.txt。"
}

$InstalledBlocks = Get-Content -LiteralPath (Join-Path $Target "Config\blocks.xml") -Raw
$IconNames = @(
    "jxV083XLCabinets",
    "jxV083XLShelves",
    "jxV083XLCrates",
    "jxV083XLSafes",
    "jxV083XLIndustrial",
    "jxV083XLCooling",
    "jxV083XLWasteLaundry",
    "jxV083XLSupplies",
    "jxV083XLOtherFurniture"
)
foreach ($name in $IconNames) {
    if ($InstalledBlocks -notmatch [regex]::Escape('value="' + $name + '"')) {
        throw "安裝失敗：blocks.xml 缺少 $name"
    }
}

try {
    [xml]$InstalledModInfo = Get-Content -LiteralPath (Join-Path $Target "ModInfo.xml") -Raw
    $InstalledVersion = [string]$InstalledModInfo.xml.Version.value
} catch {
    throw "安裝失敗：無法讀取目的地 ModInfo.xml。"
}

if ($InstalledVersion -ne "0.8.3") {
    throw "安裝失敗：目的地版本是 $InstalledVersion，不是 v0.8.3。"
}

Write-Log ""
Write-Log "SUCCESS"
Write-Log "Installed version: 0.8.3"
Write-Log "Installed complete icon folder: $(Join-Path $Target 'UIAtlases\ItemIconAtlas')"
Write-Log "Category PNG count: $((Get-ChildItem -LiteralPath (Join-Path $Target 'UIAtlases\ItemIconAtlas') -Filter 'jxV083XL*.png').Count)"

# Open the installed MOD root so the user can visibly see Config and UIAtlases at the same level.
Start-Process explorer.exe -ArgumentList ('/select,"' + (Join-Path $Target "UIAtlases") + '"')

Add-Type -AssemblyName PresentationFramework
[System.Windows.MessageBox]::Show(
    "安裝完成！`n`n已安裝完整 MOD 本體與九張分類圖示：`n$Target`n`n檔案總管已開啟，請確認 Config 與 UIAtlases 位於同一層。`n重新啟動遊戲後測試。",
    "JX Universal Storage v0.8.3",
    "OK",
    "Information"
) | Out-Null
