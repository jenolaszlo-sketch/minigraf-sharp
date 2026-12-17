# Phase A - Baseline reconstruction

Commission: `MINIGRAFSHARP-UPSTREAM-ALIGNMENT-AND-STORAGE-QUALIFICATION-01`
Branch: `commission/minigrafsharp-upstream-alignment-and-storage-qualification-01`
Recorded: 2026-12-17 (UTC).

## 1. Starting repository state

| Item | Value |
|---|---|
| Starting revision (`main` == `origin/main`) | `55d9126d4571c1c48c201facfe976030399dd2b0` |
| Starting revision subject | Post-release record: 0.1.0-preview.5 released (release revision 700bcf5, package SHA-256 28732C04...FE11, tag v0.1.0-preview.5) |
| Canonical checkout | `C:\Users\Laszlos\source\repos\minigraf-sharp` (no worktrees created) |
| Remote | `https://github.com/jenolaszlo-sketch/minigraf-sharp.git` |
| Pre-existing uncommitted user change | `ROADMAP.md` (left untouched; never staged or committed) |
| Earlier v2.0.7 baseline | pinned Minigraf core `v2.0.7` (commit `2d2e5d75f28e91d61be9f293de895e2271e62a29`), minigraf-c `v2.0.7` (commit `4b598c043777be51163d3a1f309e7398d060da5d`) |

## 2. NuGet inventory (authoritative history)

| Version | Status | Notes |
|---|---|---|
| `0.1.0-preview.3` | published and immutable | earlier preview |
| `0.1.0-preview.4` | published and immutable | M3.1 surface; qualified source `418e9fc`; package SHA-256 `D1F22A7D98CC50B3711572927BCC03F236391A87A2758D210B989E4CCC875D86` |
| `0.1.0-preview.5` | published and immutable | M3.2 native surface; release revision `700bcf5`; 6,898,055 bytes, SHA-256 `28732C044910A8CCEC5CB96A03FBBA38246255C5AE925AF4524E20E8F599FE11` |
| `0.1.0-preview.6` | candidate, unpublished | selected as the next version (no preview.6 published at commission date; owner review pending) |

## 3. Managed public surface at baseline (frozen preview line, 24 types)

- Lifecycle / execution: `MinigrafDatabase` (`OpenMemory`, `Open`, `Execute`, `ExecuteRaw`, `Checkpoint`, `Dispose`), `MinigrafPreparedDatabase` (`OpenMemory`, `Open`, `Open(path, options)`, `Prepare`, `Execute`, `ExecuteRaw`, `BeginWrite`, `Dispose`), `MinigrafPreparedQuery`, `MinigrafWriteTransaction` (`Execute`, `ExecuteRaw`, `Commit`, `Rollback`, `Dispose`).
- Configuration and identity: `MinigrafOpenOptions` (`WalCheckpointThreshold`, `MaxDerivedFacts`, `MaxResults`, `Synchronous`, `Default`, `Unlimited`), `MinigrafSyncMode`, `MinigrafBindValue`, `MinigrafRuntimeIdentity` (`PackageVersion`, `ShimAbiVersion`, `ShimSourceRevision`, `CoreVersion`, `CoreCommit`, `Current`).
- Results and values: `MinigrafResult` and typed records (`MinigrafQueryResult`, `MinigrafTransactionResult`, `MinigrafRetractionResult`, `MinigrafOkResult`), `MinigrafRow`, `MinigrafValue`, `MinigrafValueKind`, `MinigrafRange`.
- Errors: `MinigrafException`, `MinigrafOpenException`, `MinigrafNativeLoadException`, `MinigrafExecutionException`, `MinigrafCheckpointException`, `MinigrafResultException`, `MinigrafNativeErrorCategory`.
- Public-surface closure test in `tests/MinigrafSharp.Tests` enforces 24 types on both TFMs; no Interop/Native type is public and no `nint`/`IntPtr`/`SafeHandle` is exposed.

## 4. Native provenance at baseline (v2.0.7)

- Official C ABI: `minigraf.h` 1,297 bytes SHA-256 `8603C0745EDE143BC9C231E2812E7BCDC2E9B37186CF3E99E8E8F9AE442ADE7D`, 8 exported C functions.
- Owned shim: `native/shim` crate `minigraf = "=2.0.7"`; shim ABI `0.1.0`, source revision 1; generated header `native/include/minigrafsharp_shim.h` 6,745 bytes SHA-256 `38B7FEE0FD4A1454D63E12E0CEEBCD22B756316E342E719D88E95C20570FBA92`, 22 exports (owned ABI frozen at M3.2g).
- Identity token: `{"shim_abi":"0.1.0","shim_source_revision":1,"core_version":"2.0.7","core_commit":"2d2e5d75f28e91d61be9f293de895e2271e62a29"}`.
- Packaged RIDs: `win-x64`, `linux-x64`, `osx-arm64`. Official assets also exist for `linux-arm64` and `osx-x64`, pinned but never built, packaged or qualified.

## 5. Authoritative specifications and records inspected

- `docs/architecture.md`, `docs/product-spec.md`, `docs/error-reference.md`, `docs/hardening.md`, `docs/native-boundary.md`, `docs/packaging.md`, `docs/verification.md`, `docs/v2-qualification.md`, `docs/compatibility.md`, `docs/m3-1a-shim-abi-proposal.md`, `docs/m3-1b-prepared-managed-proposal.md`, `docs/m3-1c-shim-packaging-proposal.md`, `docs/m3-checkpoint-1-proposal.md`.
- Release records in `docs/verification.md` and `docs/release-review-0.1.0-preview.4.md` / `.5.md`.
- October storage qualification evidence: `docs/evidence/m3.2/characterization.md`, `errors.md`, `identity.md`, `open-options.md`, `plan.md`, `qualification.md`, `review.md`, `transactions.md`, `values.md`; CI run `39093197042` (2026-10-18, 11/11 jobs green).
- Native sources: `native/upstream.json`, `native/shim/Cargo.toml`, `Cargo.lock`, `identity.json`, `build.rs`, `src/lib.rs`, `tests/characterization.rs`, `native/include/*.h`; `eng/*.ps1`; `.github/workflows/ci.yml`, `publish.yml`, `verify-published.yml`.

## 6. Workflows at baseline

- `ci.yml`: `format`; `dist` matrix (windows-latest/win-x64, ubuntu-latest/linux-x64, macos-latest/osx-arm64) running `eng/Test-Dist.ps1` (stage+verify official asset, build, real-engine suites net8.0/net10.0, build+verify shim, shim harnesses net8.0/net10.0); `pack` (download 3 staging artifacts, Verify-NativeStaging, dotnet pack, Verify-Package, Test-PackageVerifier); `consume` matrix (3 RIDs x net8.0/net10.0, NativeAOT on net10.0).
- `publish.yml`: `workflow_dispatch` only, validates a green 11-job CI push run for its own commit, downloads that run's immutable nupkg and staging artifacts, re-verifies, publishes via GitHub OIDC trusted publishing; never rebuilds.
- `verify-published.yml`: post-publication revalidation, indexing wait, six fresh-feed consumers, tag and GitHub pre-release.

## 7. Outstanding defects and limitations carried into the commission (v2.0.7)

All measured on 0.1.0-preview.5 / core 2.0.7 in `docs/v2-qualification.md` and recorded in Policy Store `docs/investigation/minigraf-limitations.md`:

1. `#371/#287` same-transaction multi-values: one transaction with two values of one attribute reads back 1 live row; checkpoint/reopen restores 2.
2. `#477` retract + re-assert in one explicit `MinigrafWriteTransaction` commits retracted (0 rows); Datalog retract+transact keeps the fact.
3. `#435/#374` valid-time windows do not replace; overlapping windows both remain visible.
4. `#374` checkpoint/save is not crash-atomic upstream (bounded kill-during-checkpoint probes only).
5. `#535` old `.graph` + newer `.wal` accepted, WAL replays over restored graph with silent intermediate-generation loss.
6. Stale older `.graph.wal` beside a newer `.graph` is accepted without refusal.
7. Zero-length file opens as a new empty database (fail-open).
8. Torn WAL opens with partial uncheckpointed loss.
9. Rules are session-local (re-declare per open); no live copy from another process; single writer.
10. `Synchronous.Normal` makes no crash-durability claim; process kill evidence is not power-loss evidence.

## 8. Obligation classification (Phase A gate)

| Obligation | Class | Disposition |
|---|---|---|
| Track A pin refresh to latest stable v2.x | mandatory | execute on commission branch |
| Managed API / shim ABI preservation | mandatory constraint | verified unchanged |
| Rebuild natives through qualified pipeline, exact payload verification | mandatory | executed by CI dist/pack |
| Storage correctness re-qualification and contract derivation | mandatory | Phase D, docs 05-07 |
| Policy Store read-only requirements recovery and isolated consumer qualification | mandatory (no Policy Store modification) | Phase E, docs 08-09 |
| Package candidate, provenance, release notes, compatibility, independent review | mandatory | Phase F/I, docs 10-15, 20-22 |
| v3 feasibility / migration / storage reassessment | Track B only, separate branch | docs 16-19, `track-b/minigraf-v3-feasibility` |
| Native temporal history / CDC sufficiency | assessment only, no CDC implementation | doc 19 |
| Canonical integration, merge, tag, publication | owner decision only | not performed |

Gate result: baseline reconstructed; no unresolved baseline ambiguity; proceed to Phase B/C.
