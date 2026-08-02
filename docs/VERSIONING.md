# Versioning Explanation

## Package version

The Nexus package and `ModInfo.xml` version are **0.8.3**.

## Runtime assembly label

The released C# source contains:

```text
Harmony ID: jx.7dtd.storage.universal.450.globalcraftable.v077
Log text: Loaded v0.7.7
```

`BUILD_INFO.txt` also identifies the compiled runtime core as `0.7.7-Beta`.

## Why both labels are correct

The v0.7.7 release introduced the final runtime paging/shape-recovery DLL used in the v0.8.3 package. Subsequent package revisions v0.7.8 through v0.8.3 changed installer paths, category icons, icon sizing/cache refresh and release packaging. The project changelog explicitly states that these revisions did not change DLL logic, capacity, paging, save format or recipes.

Therefore:

- **0.8.3** identifies the complete distributed mod package.
- **0.7.7** identifies the unchanged compiled runtime core contained in that package.

## Exact released runtime hash

```text
A5DBCAA53AA1BFAA79B84DCFE468448A9B2079C848709898F0ED8581FD13FDCD
```

The repository intentionally preserves the source version strings exactly as released rather than changing them after compilation.
