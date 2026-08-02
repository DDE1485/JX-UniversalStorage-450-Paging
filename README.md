# JX Universal Storage 450 Paging

Public source and security-review repository for the **7 Days to Die V3.0.1(b4)** mod released as package version **v0.8.3**.

## What the mod does

- Adds 511 craftable player-storage variants using official searchable storage appearances.
- Uses a 450-slot backend split into five pages of 90 visible slots.
- Adds protected page mapping, full-container sorting, stack-count validation and multilingual runtime localization.
- Includes nine original category icons and a Windows installer.

## Repository contents

- `Source/` — complete C# source and a Visual Studio/MSBuild project.
- `Mod/` — exact extracted v0.8.3 mod payload, including the released DLL, XML, localization data and icons.
- `Installer/` — exact CMD/PowerShell installer scripts included in the Nexus package.
- `Release/` — exact v0.8.3 archives supplied for review.
- `scripts/` — reproducible build, packaging and integrity-verification scripts.
- `docs/` — build references, security behavior and package/runtime version explanation.

## Build

See [`BUILDING.md`](BUILDING.md). The repository does **not** redistribute game assemblies or Harmony. Reviewers must reference those files from their own 7 Days to Die installation.

Quick command from a Visual Studio Developer PowerShell:

```powershell
.\scripts\Build.ps1 -GameDir "C:\Path\To\7 Days To Die"
```

## Released binary

`Mod/JX_UniversalStorage_450_Paging/JXUniversalStoragePaging.dll`

SHA-256:

```text
A5DBCAA53AA1BFAA79B84DCFE468448A9B2079C848709898F0ED8581FD13FDCD
```

The exact uploaded archives and hashes are documented in [`docs/RELEASE_INTEGRITY.md`](docs/RELEASE_INTEGRITY.md).

## Package version versus runtime log version

The package is v0.8.3. The C# runtime still logs v0.7.7 and uses a Harmony identifier ending in `v077` because releases v0.7.8 through v0.8.3 changed installer behavior, icons, cache refresh and package data only; they did not alter the compiled paging logic. See [`docs/VERSIONING.md`](docs/VERSIONING.md).

## Security summary

- No networking code.
- No external process execution from the DLL.
- No registry access from the DLL.
- No native/PInvoke calls.
- The DLL only reads `GlobalStorageLocalization.tsv` from its own mod folder.
- The installer performs local Steam-path detection, copies/removes mod folders, validates files and opens Explorer after success.

Full details: [`docs/SECURITY_REVIEW.md`](docs/SECURITY_REVIEW.md).

## License

Source is published for transparency and security review. See [`LICENSE.md`](LICENSE.md).
