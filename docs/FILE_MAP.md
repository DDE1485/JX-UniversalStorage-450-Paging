# Repository File Map

- `Source/JXUniversalStoragePaging/JXUniversalStoragePaging.cs` — exact C# source distributed inside v0.8.3.
- `Source/JXUniversalStoragePaging/JXUniversalStoragePaging.csproj` — reproducible Visual Studio/MSBuild project added for review.
- `Mod/JX_UniversalStorage_450_Paging/` — exact extracted mod payload.
- `Installer/` — exact installer scripts and user-facing package documentation.
- `Release/` — exact v0.8.3 archives.
- `scripts/Build.ps1` — resolves local game references and compiles the DLL.
- `scripts/Package.ps1` — copies the built DLL into the payload and produces a ZIP.
- `scripts/Verify-Release.ps1` — verifies release hashes and checks source for high-risk API tokens.
