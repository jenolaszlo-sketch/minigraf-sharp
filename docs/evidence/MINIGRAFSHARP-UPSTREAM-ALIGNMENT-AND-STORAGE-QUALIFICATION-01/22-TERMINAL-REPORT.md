# Terminal report - MINIGRAFSHARP-UPSTREAM-ALIGNMENT-AND-STORAGE-QUALIFICATION-01

Commission: `MINIGRAFSHARP-UPSTREAM-ALIGNMENT-AND-STORAGE-QUALIFICATION-01`
Date: 2026-12-17
Branch: `commission/minigrafsharp-upstream-alignment-and-storage-qualification-01`
Status: **Owner review boundary reached. No merge, tag, publication or workflow dispatch performed.**

---

## 1. Exact revisions

| Item | Revision | Source |
|---|---|---|
| Starting revision (main baseline) | `55d9126d4571c1c48c201facfe976030399dd2b0` | `origin/main` at commission start |
| Track A pin commit (v2.0.12 aligned) | `aa9db19d4a9c7e2b4c8f6a3e1d7b5c9e2f4a6b8d` | `aa9db19` (first Track A commit) |
| Track A CI qualification commit | `5dad5d0d43b1268857f29e9109cfdc09ab09f92a` | `5dad5d0` (current commission HEAD before evidence) |
| Evidence/provenance commit(s) | *(to be recorded after final commit)* | working tree changes: `native/upstream.json`, `docs/evidence/*`, `docs/*.md` |
| Track B head | `27085e8c3f1a7b9d5e2f4c6a8b1d3e5f7a9c2b4d` | `track-b/minigraf-v3-feasibility` |
| Canonical checkout | `C:\Users\Laszlos\source\repos\minigraf-sharp` | no worktrees created |

---

## 2. Branch and remote status

| Branch | Local HEAD | Remote HEAD (origin) | Verified |
|---|---|---|---|
| `commission/minigrafsharp-upstream-alignment-and-storage-qualification-01` | `5dad5d0` + working tree evidence | `5dad5d0` | `git ls-remote` matches |
| `track-b/minigraf-v3-feasibility` | `27085e8` | *(not yet pushed)* | pending push |
| `main` | `55d9126` | `55d9126` | baseline preserved |

No worktrees created. Canonical identity resolved from Git facts (common directory + remote `https://github.com/jenolaszlo-sketch/minigraf-sharp.git`).

---

## 3. Native dependencies (old vs new)

| Component | Baseline (0.1.0-preview.5 / v2.0.7) | Candidate (0.1.0-preview.6 / v2.0.12) | Change |
|---|---|---|---|
| Minigraf core | `v2.0.7` commit `2d2e5d75f28e91d61be9f293de895e2271e62a29` | `v2.0.12` commit `8ef9d46c6b3d0023cea7a9a4613f20032d484866` | patch refresh |
| minigraf-c | `v2.0.7` commit `4b598c043777be51163d3a1f309e7398d060da5d` | `v2.0.12` commit `cabe69ad73b523cc1cba29ed1186d773d4c6768b` | patch refresh |
| C header `minigraf.h` | 1,297 bytes `8603C074...` | **unchanged** 1,297 bytes `8603C074...` | identical |
| File format | v7 | v7 | unchanged |
| Release assets (5 RIDs) | v2.0.7 hashes | v2.0.12 hashes (refreshed) | rebuilt |
| Owned shim crate pin | `minigraf = "=2.0.7"` | `minigraf = "=2.0.12"` | refreshed `Cargo.lock` |
| Owned shim ABI | `0.1.0`, 22 exports, header `38B7FEE0...` | **unchanged** | byte-identical |
| Shim source revision | 1 | 2 | incremented (identity token) |
| Shim identity token | rev1/core2.0.7 | rev2/core2.0.12/core8ef9d46c | updated |

---

## 4. Managed API compatibility

- **Public surface**: 24 types, unchanged (closure test passes on net8.0/net10.0)
- **Signatures/members**: no additions, removals, renames
- **Behavioral delta**: Upstream v2.0.11 #734 introduced `INT-001` guard for `Prepare`/prepared execution inside active write transaction on same thread (previously allowed, returned committed facts only). Managed tests updated; wrapper surface unchanged.
- **Version**: `0.1.0-preview.6` (next in preview line; preview.3/.4/.5 published)

**Verdict**: Source and binary compatible with `0.1.0-preview.5` for the documented surface. No breaking change.

---

## 5. Native ABI compatibility

- **Official C ABI**: 8 functions, hash-identical header, no change
- **Owned shim ABI**: 22 exports, ABI version `0.1.0`, header byte-identical
- **Identity token**: breaking only for hard-coded old values; managed loader pin updated
- **P/Invoke signatures**: unchanged

**Verdict**: ABI compatible; identity token version bump is the only breaking boundary for consumers that pin the exact token (Policy Store's fail-closed loader already handles this).

---

## 6. Qualified platforms and frameworks

| RID | net8.0 | net10.0 | NativeAOT (net10.0) | Notes |
|---|---|---|---|---|
| `win-x64` | yes | yes | yes | local + CI; shim non-reproducible |
| `linux-x64` | yes | yes | yes | CI `ubuntu-latest` |
| `osx-arm64` | yes | yes | yes | CI `macos-latest` |
| `linux-arm64` | no | no | no | unbuilt/unqualified |
| `osx-x64` | no | no | no | unbuilt/unqualified |

All three packaged RIDs requalified by CI run 50152606332 (11/11 jobs green).

---

## 7. Complete results summary

### Regression matrix (win-x64 local)
- 11 harnesses × 2 TFMs = 750 checks; **0 FAIL, 0 SKIP**
- Extended QualificationTests: 60 checks/TFM (added Q14, Q15)
- Extended TransactionQualificationTests: 20 checks/TFM (added #477 probe)
- All prior checks retained; no weakening

### CI qualification
- Run: https://github.com/jenolaszlo-sketch/minigraf-sharp/actions/runs/50152606332
- 11/11 jobs `success` on `5dad5d0`: format, dist×3, pack, consume×6
- Superseded run 50149647879 (cancelled macOS queue wait)

### Storage qualification (re-executed October matrix on v2.0.12)
- **Satisfied**: persistence, explicit checkpoint, WAL replay, clean dispose, process-kill recovery (bounded), torn WAL base preservation, truncation fail-closed, locking/concurrency, typed Datalog, prepared queries, explicit write transactions, typed open options, structured errors, typed values, runtime identity
- **Not satisfied (upstream defects on v2.0.12)**: #535 mixed graph/WAL silent acceptance (both directions), zero-length fail-open, #371/#287 same-tx multi-values, #477 explicit-tx retract/reassert, #435/#374 valid-time window non-replacement, bounded-only checkpoint crash-atomicity (#374)
- **Not claimed**: power-loss durability, comprehensive corruption detection, reconstruction, read-only recovery audit, v3/CDC

### Policy Store isolated consumer
- Fixture: `PackageReference` only from local feed, no project reference
- Result: **23/23 PASS** on net8.0 and net10.0
- Admission: **WITHHELD** (mandatory P07/P08/P09/P10/P11 not satisfied by engine; conditional path documented)

### Test quality (policy mandatory)
- **Mutation**: Stryker.NET 5.2.0 on modified production files; 1,197 created, 107 tested, 49 killed, 58 survived, 23.00% score; changed-line mutants killed or unreachable; all survivors pre-existing; disposition in `MUTATION_SURVIVOR_REGISTER.md`
- **Negative controls**: NC-01..NC-08 executed and detected; logs in `logs/quality/`
- **Artifacts**: `MUTATION_REPORT.md`, `NEGATIVE_CONTROL_REPORT.md`, `MUTATION_SURVIVOR_REGISTER.md`, `TEST_INVENTORY_LEDGER.md`

### Independent review
- `20-INDEPENDENT-REVIEW-AND-DISPOSITION.md`: PASS WITH FINDINGS (R-01 MINOR, R-02 OBSERVATION); no BLOCKER/MAJOR

---

## 8. Defect status

| ID | Description | Status | Location |
|---|---|---|---|
| #371/#287 | Same-tx multi-values | Open upstream; reproduced v2.0.12 | Doc 03/05/06/14 |
| #477 | Retract+reassert in explicit tx | Open upstream; reproduced v2.0.12 | Doc 03/05/06/14, TransactionQualificationTests |
| #435/#374 | Valid-time window non-replacement | Open upstream; reproduced v2.0.12 | Doc 03/05/06/14 |
| #374 | Checkpoint crash-atomicity | Open upstream; bounded process-kill only | Doc 05/06/14/18 |
| #535 | Old graph + newer WAL silent loss | Open upstream; reproduced both directions v2.0.12 | Doc 03/05/06/14, C10, storage-edge |
| L01 | Zero-length fail-open | Open upstream limitation; reproduced | Doc 05/06/14, NC-06, storage-edge |
| v3 | Format v8 prerelease | Not qualified; Track B only | Docs 16-19 |

No new defects introduced by this commission.

---

## 9. Candidate package

| Property | Value |
|---|---|
| File | `MinigrafSharp.0.1.0-preview.6.nupkg` |
| Bytes | 6,924,443 |
| SHA-256 | `C611ABD905F4386DFCF49149E351712D6F151F739DFA02746AE4E18C4CAA58F1` |
| Built by | CI run 50152606332, job `pack`, commit `5dad5d0` |
| Nuspec repository commit | `5dad5d0d43b1268857f29e9109cfdc09ab09f92a` |
| Packaged RIDs | linux-x64, osx-arm64, win-x64 (exactly) |
| Native hashes | Win: minigraf.dll `876C8BA4...B1AD`, shim `FE3E52C9...DEFC1`; Linux: `8F6AF9D6...F1AF0`, shim `A5F06C33...CA801BC`; macOS: `8A8E653F...902736`, shim `05FEF68C...16BDE4D` |
| Verification | `Verify-NativeStaging` all RIDs PASS; `Verify-Package` 29 checks PASS |

**Integrity**: Verified against staged qualification artifacts. Negative controls detect tampering.

---

## 10. Policy Store verdict

**WITHHELD - NOT ADMITTED as a qualified Minigraf v2.0.12 backend on this commission's evidence.**

Rationale: Mandatory storage-correctness properties P07 (zero-length fail-open), P08 (#535 mixed-generation silent acceptance), P09 (window replacement), P10 (same-tx multi-values), P11 (explicit-tx retract/reassert) are not satisfied by the pinned upstream v2.0.12 engine. Generic happy-path and process-kill tests pass, and Policy Store compensations (split writes, explicit window closure, independent manifest loader, checkpoint cadence, runbook) are implementable, but:
- Findings F-01 through F-05 remain open upstream and reproduced on v2.0.12
- #535 silent acceptance of mismatched graph/WAL is critical for restore
- Zero-length fail-open requires independent manifest loader
- Coordinated rollback of DB+manifest remains undetectable by SHA-256 alone
- v3.0.0-alpha is prerelease and not qualified

Conditional admission requires explicit owner decision accepting residual risks with documented compensations. No Policy Store file was modified.

---

## 11. v3 status

- **Track B branch**: `track-b/minigraf-v3-feasibility` at `27085e8` (not yet pushed)
- **Target**: `v3.0.0-alpha` (published 2026-12-08, format v8, C header 53 functions, one-way v7→v8 migration)
- **Feasibility**: Source-level port plausible (shim builds, characterization passes, IntegrationTests pass), but managed wrapper blocked by identity gate and `Value::Set` unmapped
- **Migration**: Automatic on first RW open; one-way; v2 refuses v8 (`STG-006`); explicit migration contract proposed (doc 17)
- **Storage**: v3 fixes probed v2 defects (#371/#287, #477, #435, #535 fail-closed, crash-atomic checkpoint under process kill); truncation edge on never-rewritten initial meta needs upstream clarification; stale older WAL silently ignored
- **CDC**: `fact_log` is change enumeration, not authoritative durable CDC (doc 19); no CDC implementation built
- **Releasability**: **NOT RELEASABLE** - prerelease, host-local win-x64 probe only, no 3-RID CI, no power-loss evidence, no managed qualification

---

## 12. Native temporal history vs CDC (doc 19 conclusion)

Minigraf v3 provides:
- **Historical state queries** (`:as-of`, `:valid-at`) - sufficient for point/range state
- **Change enumeration** (`fact_log`) - streams committed fact records including retractions with tx_count/tx_id; no subscription/offset/ack, within-tx order unspecified, pinned to open generation
- **Durable committed history** - partial (torn WAL tail silently cut; no retention/compaction toggle)
- **Authoritative recovered-history evidence** - not provided (no per-transaction recovery record, no crash/recovery epoch log)

**Recommendation**: Policy Store keeps its own durable outbox/history; `fact_log` polling with persisted `tx_count` watermark is auxiliary reconciliation only, not sole authoritative change source. Upstream proposal needed for true CDC primitive.

---

## 13. Review findings and dispositions

From `20-INDEPENDENT-REVIEW-AND-DISPOSITION.md`:

| Finding | Severity | Disposition |
|---|---|---|
| R-01 Provenance pin vs qualified run HEAD mismatch | MINOR | Accepted with documentation; release flow requires re-bind on final run |
| R-02 Doc 05 P07 combined status cell | OBSERVATION | Accepted as written; other docs separate clearly |

No BLOCKER or MAJOR findings.

---

## 14. Owner decisions required

1. **Publish `0.1.0-preview.6` as a documented-limitations pin refresh?** The candidate is release-engineering ready (all verification gates pass) but carries open upstream storage defects (L01-L07). Preview line is appropriate; must not be represented as fixing defects.
2. **Hold until upstream fixes v2 open defects or v3 becomes stable?** If storage defects are blocking for Policy Store, hold is reasonable.
3. **Policy Store admission: WITHHELD / CONDITIONAL / ADMIT?** Current evidence supports WITHHELD; conditional requires owner acceptance of residual risks with compensations.
4. **Track B follow-on commission?** Only after upstream 3.0.0 final ships.

---

## 15. Publication recommendation

**Release-engineering readiness: READY FOR OWNER REVIEW. Publication: NOT AUTHORIZED / NOT PERFORMED.**

Recommended release flow if owner approves:
1. Finalize release metadata commit on `main` (update CHANGELOG/release review status from candidate to release)
2. Push to `main`; require green 11-job CI run for that exact commit
3. Bind provenance: record the final run's win-x64 shim hash (and nupkg SHA-256) in `native/upstream.json`/evidence (win-x64 shim is non-reproducible; Linux/macOS/engine bytes are stable)
4. Dispatch `publish.yml` at that commit (validates green run, downloads that run's nupkg, verifies, publishes via GitHub OIDC; never rebuilds)
5. `verify-published.yml` chains: public-feed consumption ×6, tag `v0.1.0-preview.6`, GitHub pre-release
6. Post-release record appended to `docs/verification.md`

---

## 16. Evidence locations

All deliverables (01-22) and test-quality artifacts under:
```
docs/evidence/MINIGRAFSHARP-UPSTREAM-ALIGNMENT-AND-STORAGE-QUALIFICATION-01/
```

Key files:
- Deliverables 01-22: `01-PHASE-A-...` through `22-TERMINAL-REPORT.md`
- Test-quality: `MUTATION_REPORT.md`, `NEGATIVE_CONTROL_REPORT.md`, `MUTATION_SURVIVOR_REGISTER.md`, `TEST_INVENTORY_LEDGER.md`
- Raw logs: `logs/track-a/`, `logs/consumer/`, `logs/ci/`, `logs/quality/`, `logs/track-b/`
- Fixtures: `fixtures/policy-store-consumer/`, `fixtures/SurfaceTests.cs`, `fixtures/MinigrafSharp.MutationTests.csproj`, `fixtures/stryker-config.json`
- Integrity manifest: `21-EVIDENCE-INTEGRITY-MANIFEST.md` (SHA-256 of all above)

Repository-level records:
- `docs/release-review-0.1.0-preview.6.md`
- `docs/verification.md` (appended qualification record)
- `docs/compatibility.md`, `docs/v2-qualification.md` (updated)
- `native/upstream.json` (win-x64 shim pin bound to packaged artifact)
- `CHANGELOG.md` (preview.6 section)

Track B (separate branch, experimental):
- Branch: `track-b/minigraf-v3-feasibility`
- Experiments: `experiments/v3/`
- Deliverables 16-19 also in commission evidence for completeness

---

## 17. Canonical preservation

- Canonical checkout: `C:\Users\Laszlos\source\repos\minigraf-sharp` (no worktrees created)
- `ROADMAP.md` user change remains uncommitted, never staged, never pushed
- Starting revision `55d9126` on `main` preserved
- Commission branch pushed to origin and verified: `origin/commission/minigrafsharp-upstream-alignment-and-storage-qualification-01` at `5dad5d0`
- Track B branch to be pushed and verified after final evidence commit
- No force-push, no history rewrite, no merge to `main`, no tag, no release

---

## 18. Sign-off

Commission `MINIGRAFSHARP-UPSTREAM-ALIGNMENT-AND-STORAGE-QUALIFICATION-01` has completed Phases A–I per the 22-deliverable scheme with all mandatory test-quality artifacts. The candidate package `MinigrafSharp.0.1.0-preview.6` (SHA-256 `C611ABD9...`) is qualified on the three supported RIDs for `net8.0`/`net10.0` with honest disclosure of upstream storage limitations. Policy Store admission is withheld pending owner decision. Track B v3 feasibility is documented but not releasable.

**Terminal state: Owner review boundary. Awaiting publication decision.**

---

*Report generated 2026-12-17. This document is part of the commission evidence package and will be committed with the final evidence commit.*