# Security Review

This document describes all security-relevant behavior in the v0.8.3 package.

## Compiled DLL

File: `Mod/JX_UniversalStorage_450_Paging/JXUniversalStoragePaging.dll`

The DLL is loaded by 7 Days to Die as an `IModApi` implementation and installs Harmony patches inside the game process.

### Runtime capabilities used

- Harmony method patching and reflection against game UI/container types.
- Reads and writes in-memory `ItemStack[]` storage arrays.
- Updates the game's looting UI and page selector.
- Reads `GlobalStorageLocalization.tsv` from the same directory as the DLL.
- Writes diagnostic messages through the game's `Log` API.

### Capabilities not used

Static source review confirms no use of:

- HTTP, web clients, sockets or any network API
- process creation or shell execution
- Windows Registry access
- P/Invoke, native DLL imports or unmanaged code
- file download or update mechanisms
- credential, browser, email or personal-data access
- arbitrary file writes or deletions

The only direct file operation in the C# source is a read-only load of the bundled multilingual TSV file.

## Installer scripts

Files:

- `Installer/INSTALL_JX_UniversalStorage.cmd`
- `Installer/INSTALL_JX_UniversalStorage.ps1`

The CMD file starts the packaged PowerShell script with `-NoProfile -ExecutionPolicy Bypass`. This bypass applies only to launching the local script from the extracted package; it does not modify the machine's persistent execution policy.

The PowerShell installer:

1. Refuses to run while `7DaysToDie.exe` is active.
2. Searches fixed drives and Steam's local registry/library configuration for the game path.
3. Allows the user to select the game folder if automatic detection fails.
4. Removes a duplicate copy of this same mod under `%APPDATA%\7DaysToDie\Mods` when present.
5. Removes the previous target folder for this same mod under the selected game's `Mods` directory.
6. Copies the bundled `PAYLOAD/JX_UniversalStorage_450_Paging` folder into the game `Mods` directory.
7. Verifies the DLL, XML and nine category icon files.
8. Writes `INSTALL_RESULT.txt` beside the installer.
9. Opens Windows Explorer to the installed mod folder and displays a completion message.

The installer does not contact the internet, download files, request elevation or modify game executables.

## Third-party and game references

The DLL references:

- `Assembly-CSharp` 0.0.0.0
- `0Harmony` 2.13.0.0
- `LogLibrary` 0.0.0.0
- `UnityEngine.CoreModule` 0.0.0.0
- .NET Framework `mscorlib` and `System.Core` 4.0.0.0

Those assemblies are not redistributed in this source repository.
