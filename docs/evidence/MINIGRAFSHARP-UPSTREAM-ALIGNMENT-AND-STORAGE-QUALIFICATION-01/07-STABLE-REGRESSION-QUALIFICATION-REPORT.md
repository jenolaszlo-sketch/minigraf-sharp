# Stable regression qualification report (MinigrafSharp 0.1.0-preview.6)

Commission: `MINIGRAFSHARP-UPSTREAM-ALIGNMENT-AND-STORAGE-QUALIFICATION-01`
Qualified combos: `win-x64`, `linux-x64`, `osx-arm64` x `net8.0`, `net10.0` (six combos), plus NativeAOT consumers on `net10.0` for all three RIDs in CI.

## 1. Final CI qualification

- Run: **50152606332**, https://github.com/jenolaszlo-sketch/minigraf-sharp/actions/runs/50152606332
- Head: `5dad5d0d43b1268857f29e9109cfdc09ab09f92a`; created 2026-12-17T20:40:12Z, completed 2026-12-17T21:08:50Z; conclusion `success`.
- Metadata captured in `logs/ci/ci-run-50152606332.json`.

| Job | Result | Role |
|---|---|---|
| `format` | success | `dotnet format --verify-no-changes` |
| `dist (windows-latest, win-x64)` | success | stage/verify official asset, build, real-engine suites net8.0/net10.0, build/verify shim, 8 shim harnesses net8.0/net10.0 |
| `dist (ubuntu-latest, linux-x64)` | success | same on Linux |
| `dist (macos-latest, osx-arm64)` | success | same on macOS arm64 |
| `pack` | success | Verify-NativeStaging, dotnet pack from exact staging artifacts, Verify-Package, Test-PackageVerifier, record hash |
| `consume (windows-latest, win-x64, net8.0)` | success | clean external package consumer + loader hardening |
| `consume (windows-latest, win-x64, net10.0)` | success | clean consumer + NativeAOT + loader hardening |
| `consume (ubuntu-latest, linux-x64, net8.0)` | success | clean consumer |
| `consume (ubuntu-latest, linux-x64, net10.0)` | success | clean consumer + NativeAOT (clang/zlib installed) |
| `consume (macos-latest, osx-arm64, net8.0)` | success | clean consumer |
| `consume (macos-latest, osx-arm64, net10.0)` | success | clean consumer + NativeAOT |

An earlier run `50149647879` on `aa9db19` had 10/11 jobs green; the macOS dist job was cancelled after a 15-minute runner-queue delay, so pack/consume never ran. It is superseded by run `50152606332` and is not counted as qualification evidence. The macOS job in the final run also waited in queue (started 20:59:18Z) and then completed successfully.

## 2. Local win-x64 harness matrix (final revision)

Logs: `logs/track-a/*-net8.0*.log` and `*-net10.0*.log`. Extended logs are the authoritative final runs (including Q14, Q15 and the explicit-tx #477 probe); base logs from before the probe additions are retained for traceability.

| Harness | Checks net8.0 (extended) | Checks net10.0 (extended) | FAIL | SKIP |
|---|---|---|---|---|
| MinigrafSharp.Tests (unit + public surface closure) | 88 | 88 | 0 | 0 |
| MinigrafSharp.IntegrationTests | 76 | 76 | 0 | 0 |
| MinigrafSharp.QualificationTests (extended) | 60 | 60 | 0 | 0 |
| MinigrafSharp.PreparedQualificationTests | 27 | 27 | 0 | 0 |
| MinigrafSharp.TransactionQualificationTests (extended) | 20 | 20 | 0 | 0 |
| MinigrafSharp.OpenOptionsQualificationTests | 12 | 12 | 0 | 0 |
| MinigrafSharp.StructuredErrorQualificationTests | 20 | 20 | 0 | 0 |
| MinigrafSharp.TypedValueQualificationTests | 16 | 16 | 0 | 0 |
| MinigrafSharp.ShimTests | 27 | 27 | 0 | 0 |
| MinigrafSharp.RuntimeIdentityQualificationTests | 15 | 15 | 0 | 0 |
| MinigrafSharp.IntegratedQualificationTests | 14 | 14 | 0 | 0 |
| **Total** | **375** | **375** | **0** | **0** |

Reconciliation: 11 harnesses x 2 TFMs; 750 checks total locally on win-x64; extended probes increased QualificationTests from 53 to 60 checks and TransactionQualificationTests from 19 to 20 checks (pre-probe retained logs show 367 per TFM). All prior checks remain; none removed or weakened. CI runs the same harness suite on linux-x64 and osx-arm64 via `eng/Test-Dist.ps1` and reports green dist jobs. Linux/macOS per-check log text is not downloaded in this commission; the authoritative CI evidence is the green job conclusion plus the staging artifacts packed into the verified package.

## 3. Displayed behavior changes validated

- Runtime identity reports package `0.1.0-preview.6`, shim ABI `0.1.0`, shim source revision `2`, core `2.0.12`, core commit `8ef9d46c6b3d0023cea7a9a4613f20032d484866` on net8.0 and net10.0 (`RuntimeIdentityQualificationTests`, consumer C1).
- Prepared query on a thread holding an active write transaction is refused with structured `Internal`/`INT-001` per upstream v2.0.11 #734; transaction remains usable; prepared execution after rollback sees committed facts only (`PreparedQualificationTests`, `TransactionQualificationTests`).
- Structured errors, typed values, open options, raw escape hatch and explicit write transactions remain green; no managed public API break.

## 4. Negative controls exercised during qualification

- NC-01 identity mismatch (v3.0.0-alpha shim swapped into managed harness) refused at load: exit 1 (`logs/quality/NC-01-identity-mismatch.log`).
- NC-02 tampered package native entry detected by Verify-Package: 1 check failed, exit 1 (`logs/quality/NC-02-tampered-package.log`).
- NC-03 tampered staging qualification manifest detected by Verify-Package: 2 checks failed, exit 1 (`logs/quality/NC-03-tampered-staging-manifest.log`).
- NC-04 loader hardening in every CI consume job: missing native, corrupt asset and wrong-architecture cross-RID asset fail closed (Test-PackageConsumer).
- Details and correlation: `NEGATIVE_CONTROL_REPORT.md`.

## 5. Phase D regression verdict

All 11 harnesses pass on both TFMs on win-x64; CI reports all 11 jobs green across format, three RIDs, pack and six consumers. No regression, no skipped test, no unresolved count. Storage correctness limits are recorded separately in doc 06.
