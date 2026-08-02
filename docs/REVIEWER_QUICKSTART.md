# Reviewer Quick Start

1. Inspect `Source/JXUniversalStoragePaging/JXUniversalStoragePaging.cs`.
2. Read `docs/SECURITY_REVIEW.md` for all file-system and installer behavior.
3. Verify the exact submitted artifacts:

```powershell
.\scripts\Verify-Release.ps1
```

4. Install Visual Studio 2022 with the .NET Framework 4.8 targeting pack.
5. Use a local 7 Days to Die V3.0.1(b4) installation for game references.
6. Build:

```powershell
.\scripts\Build.ps1 -GameDir "C:\Path\To\7 Days To Die"
```

7. Build the complete mod package:

```powershell
.\scripts\Package.ps1 -GameDir "C:\Path\To\7 Days To Die"
```

No game binaries, Harmony binaries or Unity binaries are redistributed by this repository.
