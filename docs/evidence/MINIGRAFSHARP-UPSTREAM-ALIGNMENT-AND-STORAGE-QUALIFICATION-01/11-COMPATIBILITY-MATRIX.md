# Compatibility matrix - MinigrafSharp 0.1.0-preview.6 candidate

Commission: `MINIGRAFSHARP-UPSTREAM-ALIGNMENT-AND-STORAGE-QUALIFICATION-01`

## 1. Upstream baseline

| Component | Baseline 0.1.0-preview.5 | Candidate 0.1.0-preview.6 | Compatible? |
|---|---|---|---|
| Minigraf core | `v2.0.7` | `v2.0.12` (commit `8ef9d46c6b3d0023cea7a9a4613f20032d484866`) | wrapper-compatible: C ABI unchanged, format v7 unchanged; upstream fixes adopted; #734 behavior change documented |
| minigraf-c | `v2.0.7` | `v2.0.12` (commit `cabe69ad73b523cc1cba29ed1186d773d4c6768b`) | C header hash-identical (1,297 bytes `8603C074...`) |
| File format | v7 (`4D 47 52 46 07 00 00 00`) | v7 unchanged | existing v7 database files open without migration; candidate writes v7 |
| Upstream v3.0.0-alpha | n/a | not supported | format v8; v2 refuses v8 `STG-006`; v3 alpha not qualified |

## 2. Platform / framework matrix

| RID | Upstream asset | Packaged | Qualified on v2.0.12 | net8.0 | net10.0 | NativeAOT (net10.0) | Notes |
|---|---|---|---|---|---|---|---|
| `win-x64` | windows x86_64 zip | yes | yes (local + CI run 50152606332) | yes | yes | yes (CI consume) | shim build byte-non-reproducible across runs (PE timestamp/debug id); pinned to packaged artifact hash |
| `linux-x64` | linux x86_64 tar.gz | yes | yes (CI run 50152606332) | yes | yes | yes (CI consume) | shim hash identical across runs |
| `osx-arm64` | macos universal2 tar.gz | yes | yes (CI run 50152606332) | yes | yes | yes (CI consume) | shim hash identical across runs |
| `linux-arm64` | linux aarch64 tar.gz | no | no | - | - | - | officially signed asset present in `native/upstream.json`, unbuilt/unqualified |
| `osx-x64` | macos universal2 tar.gz | no | no | - | - | - | asset shared with universal2 but unbuilt/unqualified |

No .NET 11 target is added; TFMs remain `net8.0;net10.0`.

## 3. Native ABI compatibility

| Surface | Baseline | Candidate | Compatibility |
|---|---|---|---|
| Official C ABI `minigraf.h` | 8 functions, 1,297 bytes `8603C074...` | unchanged | identical hash and functions |
| Owned shim ABI | 22 exports, `0.1.0`, header 6,745 bytes `38B7FEE0...` | unchanged | header byte-identical; `mgs_shim_identity` token changes values (`source_revision` 1->2, core 2.0.12/commit) |
| Identity token | rev 1 / 2.0.7 | rev 2 / 2.0.12 / 8ef9d46c... | breaking only for a consumer that hard-codes old identity values; managed loader pin updated |
| Managed P/Invoke | official 8-symbol subset + owned shim exports | unchanged | no signature change |

## 4. Managed API compatibility

| Aspect | Change | Compatibility |
|---|---|---|
| Public types | 24 types unchanged (closure test on both TFMs) | source and binary compatible |
| Public methods/properties/records | none added/removed/renamed | source and binary compatible |
| `MinigrafDatabase`, `MinigrafPreparedDatabase`, `MinigrafPreparedQuery`, `MinigrafWriteTransaction` | signatures unchanged | compatible |
| Typed results / values / ranges / exceptions / options / sync mode | unchanged | compatible |
| `MinigrafRuntimeIdentity` | values now 0.1.0-preview.6 / ABI 0.1.0 / rev 2 / core 2.0.12 / commit 8ef9d46c | shape unchanged; version-dependent assertions updated |
| Error behavior | prepared query on active-write-tx thread now throws structured `Internal`/`INT-001` (upstream #734) | intentional upstream behavior change; documented; tests updated |
| Error message text | open failure strings name `minigraf-c v2.0.12` | message text changed; exception types/codes unchanged |

## 5. Consumer data compatibility

- v2.0.7/v2.0.12 v7 database files are forward-compatible with the candidate (same format). v8 files (created by v3.0.0-alpha) are refused by v2.0.12 (`STG-006 Unsupported format version: 8 (supported: 1-7)`).
- Mixed-version WAL/graph pairs remain unsafe (P08/#535); consumers must use backups/manifests with matching generations.
- No migration required from preview.5 stores; upgrade in place is file-format-safe, but existing limitations P07-P11 remain.

## 6. Toolchain / package

| Item | Candidate |
|---|---|
| Rust toolchain | rustc 1.100.1 (20ddd0171 2026-11-25), cargo 1.100.1 (3acc79c0c 2026-11-05) |
| cbindgen | 0.29.4 |
| Package TFMs | net8.0, net10.0 |
| Package managed dependencies | none (nuspec has empty dependency groups) |
| License | Apache-2.0 (LICENSE + NOTICE present) |
| Packaged RIDs | exactly linux-x64, osx-arm64, win-x64 |
