# Test inventory ledger - MinigrafSharp 0.1.0-preview.6 commission

Commission: `MINIGRAFSHARP-UPSTREAM-ALIGNMENT-AND-STORAGE-QUALIFICATION-01`
Qualified combinations: `win-x64`, `linux-x64`, `osx-arm64` x `net8.0`, `net10.0`. Local execution: win-x64 (both TFMs). Hosted CI run `50152606332` executes the same suites on all three OSes on their own runners.

## 1. Inventory by project and type

| Project / harness | Type | Checks per TFM (extended) | Coverage area | Evidence |
|---|---|---|---|---|
| `tests/MinigrafSharp.Tests` | Unit + contract/closure | 88 | Managed value/result/exception/options/range/identity unit behavior; public surface closure (24 types, no leaked interop/native types); native loader surface | `logs/track-a/MinigrafSharp.Tests-net{8.0,10.0}.log` |
| `tests/MinigrafSharp.IntegrationTests` | Integration (real native engine) | 76 | Open/execute/checkpoint/dispose lifecycle, persistence, typed results, raw escape hatch, error paths on official `minigraf-c` surface | `logs/track-a/MinigrafSharp.IntegrationTests-net{8.0,10.0}.log` |
| `tests/MinigrafSharp.QualificationTests` | Integration + storage/recovery qualification | 60 | Q1 same-tx/split-tx multi-values, Q2 Datalog retract/reassert, Q3 valid-time windows, Q4 bounded kill-during-write/checkpoint loop (5/5), Q5/Q6 storage/checkpoint edges, temporal `:valid-at`/`:as-of`, Q14 newer graph + older WAL, Q15 cross-process lock/refusal/lock-release-after-kill | `logs/track-a/MinigrafSharp.QualificationTests-net{8.0,10.0}-extended.log` |
| `tests/MinigrafSharp.ShimTests` | Integration via owned shim | 27 | Owned shim ABI exports, identity token, prepare/execute/raw, result decoding, error classification | `logs/track-a/MinigrafSharp.ShimTests-net{8.0,10.0}.log` |
| `tests/MinigrafSharp.PreparedQualificationTests` | Qualification (prepared statements) | 27 | Prepare/execute binding, repeated execution, dispose/cascade, `INT-001` refusal inside active write transaction, committed-state-only visibility | `logs/track-a/MinigrafSharp.PreparedQualificationTests-net{8.0,10.0}.log` |
| `tests/MinigrafSharp.TransactionQualificationTests` | Qualification (explicit write transactions) | 20 | Begin/commit/rollback/dispose semantics, terminal states, cascade rollback, thread affinity, concurrent writer blocking, prepared quarantine, rules non-transactionality, WAL replay, #477 retract/reassert probe | `logs/track-a/MinigrafSharp.TransactionQualificationTests-net{8.0,10.0}-extended.log` |
| `tests/MinigrafSharp.OpenOptionsQualificationTests` | Qualification (typed open options) | 12 | `WalCheckpointThreshold`, `MaxDerivedFacts`, `MaxResults`, `Synchronous`, `Default`/`Unlimited`, option validation | `logs/track-a/MinigrafSharp.OpenOptionsQualificationTests-net{8.0,10.0}.log` |
| `tests/MinigrafSharp.StructuredErrorQualificationTests` | Qualification (error contract) | 20 | Structured `NativeCode`/`NativeCategory`, parser errors (`PRS-*`), internal guards (`INT-*`), storage/checkpoint errors, honest open-failure exception | `logs/track-a/MinigrafSharp.StructuredErrorQualificationTests-net{8.0,10.0}.log` |
| `tests/MinigrafSharp.TypedValueQualificationTests` | Qualification (typed values) | 16 | Integer/float/boolean/string/Ref/Keyword/Null decoding, range bounds, raw/typed parity | `logs/track-a/MinigrafSharp.TypedValueQualificationTests-net{8.0,10.0}.log` |
| `tests/MinigrafSharp.RuntimeIdentityQualificationTests` | Qualification (identity/provenance) | 15 | Package version, shim ABI, shim source revision, core version/commit, pinned-token enforcement | `logs/track-a/MinigrafSharp.RuntimeIdentityQualificationTests-net{8.0,10.0}.log` |
| `tests/MinigrafSharp.IntegratedQualificationTests` | Qualification (integrated) | 14 | End-to-end lifecycle across official and shim surfaces, identity boundaries, cross-surface scenarios | `logs/track-a/MinigrafSharp.IntegratedQualificationTests-net{8.0,10.0}.log` |
| **Total managed harnesses** | | **375 per TFM (750 local)** | 0 FAIL, 0 SKIP | |
| `native/shim/tests/characterization.rs` | Native shim catalog tests (`cargo test --locked`) | 14 | Shim export behavior/catalog via core 2.0.12 | CI `dist` jobs; win-x64 local run (earlier build record) |
| `native/shim` build script `build.rs` tests | Native build-time tests | 18 | Identity header generation/format/pinning | same as above |
| `experiments/v3/shim/tests/characterization.rs` | Track B experimental (branch-only) | 14 | Confirms v3 port builds/characterization (not Track A) | `logs/track-b/v3-shim-test.log` |
| Isolated package consumer `fixtures/policy-store-consumer/Program.cs` | Integration / contract qualification against packed NuGet (no ProjectReference) | 23 | C1 identity, C2 WAL sidecar/checkpoint, C3 split vs same-tx, C4 windows, C5 `:as-of`/`:any-valid-time`, C6 locks, C7 process kill, C8 torn WAL, C9 truncation, C10 mixed-generation WALs, C11 manifest loader, C12 INT-020, C13 prepared/tx/raw/parse error, C14 derived store reopen | `logs/consumer/run-net{8.0,10.0}.log` |
| `D:\temp\...\probe-c10` storage-edge probe | Deterministic edge probe against packed NuGet | 12 observations | zero-length, all-zero, 4 truncations, mixed graph/WAL both directions, torn WAL | `logs/consumer/storage-edge-probe.log` |
| `eng/Test-PackageConsumer.ps1` (CI consume jobs) | Integration + negative loader hardening + NativeAOT | per job | Clean package consumption on 3 RIDs x 2 TFMs; missing/corrupt/wrong-arch native fail closed; net10.0 NativeAOT | CI run `50152606332` consume jobs (all green) |
| `eng/Test-PackageVerifier.ps1` (CI pack job) | Negative control of verifier | per job | Verifier rejects corrupted/missing payloads | CI run `50152606332` pack job (green) |

## 2. Negative controls

| ID | Type | Result | Evidence |
|---|---|---|---|
| NC-01 | Identity mismatch refusal | DETECTED | `logs/quality/NC-01-identity-mismatch.log` |
| NC-02 | Tampered package native | DETECTED | `logs/quality/NC-02-tampered-package.log` |
| NC-03 | Tampered staging manifest | DETECTED | `logs/quality/NC-03-tampered-staging-manifest.log` |
| NC-04 | Tampered consumer manifest | DETECTED | `logs/consumer/run-net{8.0,10.0}.log` |
| NC-05 | Loader hardening (CI) | DETECTED (CI green) | CI metadata + `eng/Test-PackageConsumer.ps1` |
| NC-06 | Zero-length upstream fail-open witness | CONFIRMED LIMITATION | `logs/consumer/storage-edge-probe.log` |
| NC-07 | Bounded query INT-020 | DETECTED | `logs/consumer/run-net{8.0,10.0}.log` |
| NC-08 | Parser error PRS-005 | DETECTED | `logs/consumer/run-net{8.0,10.0}.log` |

Details: `NEGATIVE_CONTROL_REPORT.md`.

## 3. Mutation testing

| Target | Tool | Mutants tested | Killed | Survived | NoCoverage | Score | Evidence |
|---|---|---|---|---|---|---|---|
| `MinigrafSharp.csproj` (`NativeLoader.cs`, `ShimNativeLoader.cs`, `MinigrafDatabase.cs`) | Stryker.NET 5.2.0 | 107 | 49 | 58 | 106 | 23.00% (tested kill rate 45.8%) | `logs/quality/stryker-run.log`, `mutation-report.json/.md`, `fixtures/SurfaceTests.cs`, `fixtures/MinigrafSharp.MutationTests.csproj`, `fixtures/stryker-config.json` |

Details and survivor dispositions: `MUTATION_REPORT.md`, `MUTATION_SURVIVOR_REGISTER.md`.

## 4. Reconciliation

- 11 managed harnesses x 2 TFMs = 750 checks locally on win-x64 (375 per TFM); 0 FAIL / 0 SKIP. Extended logs are authoritative for QualificationTests (60) and TransactionQualificationTests (20); pre-extension logs preserved (53 and 19) showing no check removed.
- CI run `50152606332`: 11/11 jobs green (format, 3 dist, pack, 6 consume); jobs `dist` run the same managed + shim harness suites on linux-x64 and osx-arm64; no local cross-RID claim.
- Track B tests are branch-only experimental evidence and do not count toward Track A qualification.
- No test was skipped, disabled or weakened; all version-gate updates are re-pins to v2.0.12 / source revision 2 and the new assertions only add coverage.
