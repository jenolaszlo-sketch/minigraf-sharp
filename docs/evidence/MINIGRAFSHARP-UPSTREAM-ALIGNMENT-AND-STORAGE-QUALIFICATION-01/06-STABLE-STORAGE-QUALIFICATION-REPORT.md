# Stable storage qualification report (MinigrafSharp 0.1.0-preview.6 / Minigraf 2.0.12)

Commission: `MINIGRAFSHARP-UPSTREAM-ALIGNMENT-AND-STORAGE-QUALIFICATION-01`
Evidence: `logs/track-a/*-extended.log`, `logs/consumer/*`, `logs/ci/*`; probes in `tests/MinigrafSharp.QualificationTests`, `tests/MinigrafSharp.TransactionQualificationTests`, and isolated consumer fixture `fixtures/policy-store-consumer`.

## 1. October storage matrix re-execution on v2.0.12

The matrix carried from the October 2026 `m3.2` qualification/release record was re-executed against the v2.0.12 binaries through the managed surfaces. "Process kill" = child process terminated by `Process.Kill`; no power-loss test was performed.

| Scenario | Result on v2.0.12 | Status | Evidence |
|---|---|---|---|
| Normal persistence | committed facts visible after reopen | SATISFIED | C1, C2, C14; IntegrationTests net8.0+net10.0 |
| Explicit checkpoint | Checkpoint persists facts and removes WAL | SATISFIED | C2, Q3, storage-edge fixture construction |
| Clean dispose | close-time checkpoint flushes; reopen sees facts | SATISFIED | IntegrationTests, C2, RuntimeIdentity/Prepared harnesses |
| Abrupt termination after returned commit | child killed after commit; fact recovered on reopen | SATISFIED-BOUNDED (process kill) | C7 (fact=1) |
| Commit recovery from WAL | 2 committed facts in WAL recovered on reopen with `WalCheckpointThreshold = Unlimited` | SATISFIED | C2 (sidecar exists, recovered=2) |
| Abrupt termination during write+checkpoint loop | 5/5 kill rounds reopened; prior data intact; post-kill checkpoint never shrank fact set | SATISFIED-BOUNDED (process kill) | Q4 (5/5), Track A extended log |
| Torn WAL | base checkpoint preserved; pending uncheckpointed tx dropped (109->54 bytes -> BASE only) | SATISFIED-BOUNDED (data-loss boundary) | C8 (base=1, pending=0), storage-edge |
| Truncated graph | 100 / 4096 / 14336 / 40959 of 40960 bytes refused `MinigrafOpenException`; all-zero 4096 refused | FAIL-CLOSED | storage-edge probe |
| Zero-length graph | opens as new empty database (rows=0) | **NOT-SATISFIED (upstream limitation, fail-open)** | storage-edge probe |
| Old graph + newer WAL (#535) | opens without error; newer WAL replays onto restored graph; committed intermediate generation silently lost (expected A,B,C,F -> observed F,A,B) | **NOT-SATISFIED (upstream defect)** | storage-edge; Q5/Q6 area; consumer C10 |
| Newer graph + older WAL | opens without error; stale older WAL accepted, observed A,B,C (staged E ignored) | **NOT-SATISFIED (stale WAL not refused)** | Q14; consumer C10; storage-edge |
| Temporal consistency (`:valid-at`, `:as-of`) | before/inside/after/any = 0/1/0/1; `:as-of 1` shows first-tx view; stable across checkpoint/reopen; 2 current assertions kept | SATISFIED (base reads) | Q10, C5, C14 |
| Valid-time window replacement (#435/#374) | overlapping later window does not replace earlier; overlap=2, beforeNew=1, afterOld=1 | **NOT-SATISFIED (upstream defect)** | Q3, C4 |
| Same-tx multi-value (#371/#287) | live read 1 row; split tx 2 rows; checkpoint+reopen 2 rows | **NOT-SATISFIED (upstream defect)** | Q1, C3 |
| Retract/reassert in explicit write tx (#477) | committed rows=0; Datalog retract+retransact keeps fact | **NOT-SATISFIED (upstream defect via owned shim)** | TransactionQualificationTests #477 probe, Q2 |
| Locking / concurrency | same-process second open refused; cross-process contender refused `MinigrafOpenException`; holder killed -> lock released, data survives rows=1; same-thread second tx refused; other db on other thread allowed; concurrent writer blocks until commit; thread-affine | SATISFIED | Q15, C6, TransactionQualificationTests (net8.0/net10.0) |
| Rules and limits | recursive rules derive transitively; session-local (re-declare after reopen); `MaxResults`/`MaxDerivedFacts` exceeded -> structured `INT-020` | OBSERVED/QUALIFIED with documented limit | QualificationTests, C12 (`INT-020`), docs/v2-qualification.md |

## 2. Consumer-visible scenario outcomes (isolated package consumer)

`logs/consumer/run-net8.0.log` and `run-net10.0.log`: **23 PASS / 0 FAIL** on each TFM. Observed values:

- identity: package `0.1.0-preview.6`, shim ABI `0.1.0`, shim source revision `2`, core `2.0.12`, commit `8ef9d46c...`.
- C2 WAL sidecar exists with Unlimited threshold; reopened facts=2; checkpoint + reopen facts=2.
- C3 split-tx 2 values; same-tx live=1, reopened=2 (limitation confirmed).
- C4 overlap=2, beforeNew=1, afterOld=1 (non-replacement confirmed).
- C5 `:as-of 1` with `:valid-at :any-valid-time` returns old state; current=1.
- C6/C7/C8 storage edges as above.
- C9 truncated graph refused `MinigrafOpenException`.
- C10 #535 old graph+newer WAL opened rows=3; newer graph+older WAL opened rows=3.
- C11 fail-closed generation+SHA-256 manifest accepts intact, rejects tampered (`hash_or_size_mismatch`).
- C12 bounded recursive query throws `MinigrafExecutionException` with code `INT-020`.
- C13 prepared query + explicit write tx + raw escape hatch + structured parser error `PRS-005/Parser`.
- C14 derived multi-attribute store with explicit valid-time windows survives reopen (`idRows=1`).

## 3. Counting and reconciliation

- Track A extended harnesses on win-x64: **375 PASS / 0 FAIL / 0 SKIP** per TFM on net8.0 and net10.0 (see doc 07).
- CI run `50152606332`: all 11 jobs green; each `dist` job runs real-engine suites (Tests, IntegrationTests, QualificationTests) and shim harnesses (ShimTests, Prepared, Transaction, Options, Errors, Values, Identity, Integrated) on net8.0 and net10.0 on its own OS; each `consume` job runs the package consumer including loader hardening and NativeAOT on net10.0. Earlier run `50149647879` was cancelled while the macOS runner queue was empty; it is superseded and not counted.
- No test was skipped or weakened. No cross-RID local execution was claimed: non-win-x64 evidence comes only from the hosted CI run.

## 4. Process kill versus power loss (mandatory distinction)

- **Demonstrated:** abrupt process termination (child killed after commit; repeated kills during write/checkpoint loop; killed lock holder) preserves acknowledged data on reopen on the qualified combos. Torn WAL opens with base state and drops uncheckpointed tail.
- **NOT demonstrated / NOT claimed:** physical power loss, kernel/OS crash before storage flush, disk-controller cache loss, fsync failure, media corruption, or adversarial file alteration. `Synchronous` modes were not used as a power-loss qualification; no fault injection at the OS/storage layer exists in this commission.
- Therefore P04/P05/P06 are SATISFIED-BOUNDED to process kill, and the wrapper makes no power-loss durability claim.

## 5. Conclusion

The stable v2.0.12 surface keeps all previously qualified persistence/recovery/locking behavior and adopts upstream v2.0.8-v2.0.12 data-integrity fixes, but five storage-correctness defects remain reproduced on the pinned binaries: P08 (#535 mixed-generation silent acceptance in both directions), P07 zero-length fail-open, P09 window replacement (#435/#374), P10 same-tx multi-values (#371/#287), P11 explicit-tx retract/reassert (#477), plus bounded-only P05 checkpoint crash-atomicity (#374). These are upstream limitations, not wrapper regressions, and are stated in `14-STORAGE-LIMITATIONS-STATEMENT.md`.
