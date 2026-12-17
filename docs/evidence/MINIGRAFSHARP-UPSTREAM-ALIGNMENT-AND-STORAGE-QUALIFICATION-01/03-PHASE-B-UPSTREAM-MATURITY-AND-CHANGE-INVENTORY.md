# Phase B - Upstream maturity and change inventory

Commission: `MINIGRAFSHARP-UPSTREAM-ALIGNMENT-AND-STORAGE-QUALIFICATION-01`
Research date: 2026-12-17; upstream state checked against project-minigraf/minigraf, project-minigraf/minigraf-c, GitHub releases, and crates.io.

## 1. Maturity decision

| Line | Latest at commission date | Released | Eligibility for Track A | Eligibility for Policy Store |
|---|---|---|---|---|
| v2.x stable | `v2.0.12` | stable patch release | yes - selected target | yes, subject to correctness qualification |
| v3.x | `v3.0.0-alpha` | 2026-12-08 (prerelease) | no - prerelease; upstream advises v2.x users to stay on v2.x until 3.0.0 final | no - experimental, format v8, no qualified wrapper |

Track A therefore pins `v2.0.12` and excludes all v3 refactoring. Track B assessed `v3.0.0-alpha` only on a separate branch and experiment directory.

## 2. v2.0.12 provenance and interface

- Core tag `v2.0.12` commit `8ef9d46c6b3d0023cea7a9a4613f20032d484866`; minigraf-c tag commit `cabe69ad73b523cc1cba29ed1186d773d4c6768b`.
- crates.io tarball `minigraf 2.0.12`: 1,516,885 bytes SHA-256 `C65A2FFAA48374088F02C4D2824EF50B9D5F8705D35A28611674B385B17B290B`.
- C header `minigraf.h` at tag: 1,297 bytes SHA-256 `8603C0745EDE143BC9C231E2812E7BCDC2E9B37186CF3E99E8E8F9AE442ADE7D` - hash-identical to v2.0.5 and v2.0.7. **C ABI and all 8 C functions unchanged.**
- Crate dependencies of the owned shim: `minigraf = "=2.0.12"` (plus the existing pinned serde/serde_json and cbindgen build tool); `Cargo.lock` refreshed; cbindgen pinned 0.29.4; toolchain `rustc 1.100.1 (20ddd0171 2026-11-25)`, `cargo 1.100.1 (3acc79c0c 2026-11-05)`.
- Release assets: windows-x86_64 zip, linux-x86_64 tar.gz, linux-aarch64 tar.gz, macos-universal2 tar.gz. Packaged/qualified RIDs remain `win-x64`, `linux-x64`, `osx-arm64`; `linux-arm64` and `osx-x64` remain pinned but unbuilt/unqualified.
- File format: v7 unchanged (`4D 47 52 46 07 00 00 00`).

## 3. v2.0.8 - v2.0.12 change inventory relevant to the wrapper

All fixes in this range are core query/data-integrity/browser fixes; none changes the C ABI or managed public surface. Confirmed from upstream release notes and issue #421, and pinned by the core version.

| Version | Fixes (upstream issues) | Wrapper relevance |
|---|---|---|
| v2.0.8 | #615 `:db/valid-at` in `not-join`; #617 `:db/valid-at` in rule definitions; #620/#625 `or` expression branches; #628/#633 rules through `not`/`not-join`/`or`; #637 `or` keyword entity matching | improves Datalog query integrity through pinned engine; no wrapper change |
| v2.0.9 | #649 facts with >4 elements fail `PRS-108` instead of dropping trailing elements; #661 pseudo-attributes in rules read stored facts | structured parser error instead of silent data truncation |
| v2.0.10 | #686 transactions with >1,000,000 facts survive WAL replay; #706 float pattern constants use IEEE equality; #679 prepared queries honour database limit options | fixes WAL replay data loss and prepared-option enforcement |
| v2.0.11 | #744 expression `=`/`!=` keyword-ref equivalence; #750 equal zero float hashing; #734 `checkpoint()`/`prepare`/prepared execution inside an active `WriteTransaction` return structured `Internal`/`INT-001` instead of deadlocking | **observable managed behavior change:** `Prepare` and prepared-query execution on the active-write-transaction thread now throw structured `MinigrafExecutionException` with `Internal`/`INT-001`; open transaction stays usable; transactional Datalog reads unaffected; documented in docs/compatibility.md, docs/v2-qualification.md, tests updated |
| v2.0.12 | #894 BrowserDb/IndexedDB flush atomicity and failure handling (STG-046/STG-048 registered for browser surface only) | not reachable through the native C surface; included for completeness |

## 4. Issue investigation (#287, #371, #374, #435, #477, #535)

Upstream fix claims were not accepted as managed-wrapper proof. Each item was probed through the managed surface (or the owned shim where the C surface cannot reach the path) on the v2.0.12 binaries; evidence is in `logs/track-a/*-extended.log`, `logs/consumer/run-*.log`, and `logs/consumer/storage-edge-probe.log`.

| Issue | Upstream area | Measured v2.0.12 behavior | Disposition |
|---|---|---|---|
| #371 / #287 | same-transaction multi-values | One tx with `:e1 :tag "A"` and `:e1 :tag "B"` reads 1 live row; split txs read 2; checkpoint + reopen changes the count from 1 to 2 (hidden value reappears). Explicit `BeginWrite` with two writes is still one engine tx and shows 1. | **open upstream defect**; managed surface reproduces it; split-transaction write protocol required (Policy Store ADR-0004) |
| #477 | retract + re-assert in one explicit `WriteTransaction` | Managed explicit write transaction: retract then re-assert inside the same tx commits with 0 rows (retraction wins). Datalog `retract` then `transact` keeps the fact (Q2 = 1). | **open upstream defect** reachable through owned shim; do not retract+reassert in one explicit tx |
| #435 | valid-time window replacement | Later overlapping window does not replace earlier: overlap query returns 2 rows; before-new and after-old queries each return 1 (both windows visible). | **open upstream defect**; explicit window closure required |
| #374 | overlapping window non-replacement; checkpoint crash atomicity | Overlapping windows both remain visible (Q3); 5/5 kill-during-write/checkpoint-loop probes reopen cleanly and preserve prior data, and post-kill checkpoint never shrinks fact set - bounded process-kill evidence only, upstream still lists checkpoint save as not crash-atomic. | **open upstream limitation**; bounded probe qualification only |
| #535 | old `.graph` + newer `.wal` | Old graph (gen 2: A,B) + newer WAL (F, written on gen 3 graph A,B,C) **opens without error** and yields `F,A,B`: committed intermediate C is silently lost. Newer graph + older WAL (Q14 and storage-edge) also opens without error (`A,B,C`, stale E ignored). | **open critical restore defect in both directions**; fail-closed independent generation + SHA-256 manifest and never mix backups/WAL required |

Additional storage edges measured on v2.0.12 (storage-edge probe): zero-length file opens as new empty database (**fail-open**, F-04 class); all-zero 4,096-byte file refused via `MinigrafOpenException`; 100 / 4,096 / 14,336 / 40,959-byte truncations of a 40,960-byte graph all refused fail-closed; torn WAL opens with checkpointed base only (pending dropped).

## 5. v3.0.0-alpha feasibility summary (Track B pointer)

- Core commit `4f822001e4b0bd5cfbdf97d617663e57ae045007`, minigraf-c `b8fc3712aaabff767f47528ffad8ac3edeb5212`; crate tarball 1,809,901 bytes SHA-256 `C555D390282224FA958EE66C64B880A78DCD87C55E57FCEB79C2D6FF98C49630`; minigraf-c crate absent on crates.io (404).
- Header 23,983 bytes SHA-256 `A508756DC428EF87B2E6B9EFC1B0B0B5AE8B82C5799318DE6C1CB291235AD6EF`; 53 C functions (vs 8 in v2); file format v8 with alternating meta pages and CRC; automatic one-way v7->v8 migration on first read-write open; v2 cannot read v8 (`STG-006`).
- Rust API changes affecting a shim: `Value` is `#[non_exhaustive]` with new `Value::Set`; `OpenOptions::max_results` deprecated.
- Full evidence: doc 16 (feasibility), doc 17 (migration), doc 18 (v3 storage), doc 19 (temporal history/CDC); experiments committed only on `track-b/minigraf-v3-feasibility`.

## 6. Phase B gate result

- v2.0.12 is the correct stable target; C ABI unchanged; wrapper surface unaffected except the upstream `INT-001` guard behavior; six tracked upstream defects remain open on v2.0.12 and must be carried as limitations.
- v3.0.0-alpha is feasible for a future port but is not stable, not ABI-compatible at the managed level without changes, and not eligible for this pin or Policy Store admission.
