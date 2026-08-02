# Building JX Universal Storage 450 Paging

## Requirements

- Windows 10 or Windows 11
- 7 Days to Die V3.0.1(b4), Steam PC version
- Visual Studio 2022 or Visual Studio Build Tools 2022
- .NET Framework 4.8 Developer/Targeting Pack
- PowerShell 5.1 or later

## Required local references

The released assembly references these managed assemblies:

| Assembly | Expected location |
|---|---|
| `Assembly-CSharp.dll` | `<GAME>/7DaysToDie_Data/Managed/Assembly-CSharp.dll` |
| `LogLibrary.dll` | `<GAME>/7DaysToDie_Data/Managed/LogLibrary.dll` |
| `UnityEngine.CoreModule.dll` | `<GAME>/7DaysToDie_Data/Managed/UnityEngine.CoreModule.dll` |
| `0Harmony.dll` v2.13.0.0 | `<GAME>/7DaysToDie_Data/Managed/0Harmony.dll` or the installed TFP Harmony mod |

The source also uses framework assemblies `mscorlib` 4.0.0.0 and `System.Core` 4.0.0.0.

No copyrighted game assemblies are included in this repository.

## Reference build fingerprint

The original build used an `Assembly-CSharp.dll` with SHA-256:

```text
323981A7CF9B54C22452BD94EB90A128B5D91E311409D9EF04FE6EDBAFF5D4C4
```

A different game build may change methods, fields or types used by the Harmony patches.

## Automated build

Open a Visual Studio Developer PowerShell in the repository root:

```powershell
.\scripts\Build.ps1 -GameDir "C:\SteamLibrary\steamapps\common\7 Days To Die"
```

Optional explicit Harmony path:

```powershell
.\scripts\Build.ps1 `
  -GameDir "C:\SteamLibrary\steamapps\common\7 Days To Die" `
  -HarmonyPath "C:\SteamLibrary\steamapps\common\7 Days To Die\7DaysToDie_Data\Managed\0Harmony.dll"
```

Output:

```text
artifacts\bin\Release\JXUniversalStoragePaging.dll
```

## Visual Studio build

1. Open `JXUniversalStoragePaging.sln` in Visual Studio 2022.
2. Set an environment variable named `SEVEN_DAYS_TO_DIE_DIR` to the game root, or pass `SevenDaysToDieDir` as an MSBuild property.
3. Confirm `0Harmony.dll` exists in one of the paths listed above.
4. Select **Release / Any CPU**.
5. Build the solution.

Direct MSBuild example:

```cmd
msbuild JXUniversalStoragePaging.sln /t:Rebuild /p:Configuration=Release /p:SevenDaysToDieDir="C:\Path\To\7 Days To Die"
```

## Build a mod package

```powershell
.\scripts\Package.ps1 -GameDir "C:\Path\To\7 Days To Die"
```

Output:

```text
artifacts\packages\JX_UniversalStorage_450_Paging_v0.8.3_Rebuilt.zip
```

## Hash note

The released DLL hash is:

```text
A5DBCAA53AA1BFAA79B84DCFE468448A9B2079C848709898F0ED8581FD13FDCD
```

Different Visual Studio/C# compiler versions can produce a different binary hash from functionally identical source because PE headers and compiler-generated metadata may differ. The exact released DLL and source file are both preserved in this repository for direct review.
