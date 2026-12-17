# Storage limitations statement - MinigrafSharp 0.1.0-preview.6 / Minigraf 2.0.12

Commission: `MINIGRAFSHARP-UPSTREAM-ALIGNMENT-AND-STORAGE-QUALIFICATION-01`
Scope: file-backed storage through the managed surfaces on `win-x64`, `linux-x64`, `osx-arm64` (net8.0/net10.0). Evidence: docs 05-06, 09; logs under `logs/track-a`, `logs/consumer`, `logs/quality`.

## 1. What is qualified

- Persistence, explicit checkpoint, clean-dispose flush, committed WAL replay, single-writer locking (same-process and cross-process), typed Datalog execution, prepared queries, explicit write transactions, typed open options, structured errors, typed values and runtime identity on the three packaged RIDs and two TFMs.
- Process-kill recovery within the bounded probes: kill after returned commit recovers the fact; 5/5 kills during a write/checkpoint loop reopen cleanly, preserve prior data, and post-kill checkpointing never shrinks the fact set.
- Truncated non-empty and all-zero graph files fail closed with `MinigrafOpenException`.
- Torn WAL tail opens with the checkpointed base state and drops the incomplete pending tail.
- Independent fail-closed generation+SHA-256 manifest pattern rejects tampered files.

## 2. Open limitations and upstream defects on v2.0.12 (all reproduced)

| ID | Limitation | Severity for consumers | Measured evidence | Required handling |
|---|---|---|---|---|
| L01 | Zero-length `.graph` opens as a new empty database (fail-open) | critical for load/restore | storage-edge: zero-length -> opened rows=0 | Fail-closed manifest with expected generation+digest; never treat open success as loaded state |
| L02 | Old `.graph` + newer `.wal` opens without error; newer WAL replays and intermediate committed generation is silently lost (#535) | critical for restore | storage-edge: old gen2 A,B + newer WAL F -> `F,A,B` (committed C lost); C10 opened rows=3 | Never mix backups and WAL; preserve full file family; independent manifest generation; quiesce->checkpoint->copy->hash |
| L03 | Newer `.graph` + stale older `.wal` opens without error; stale WAL transactions are silently ignored | high for restore | Q14 and storage-edge (newer graph + old WAL -> `A,B,C`; staged E lost); C10 | Same as L02; forbid graph/WAL mixing |
| L04 | Same-transaction multi-values: one tx with two values for the same attribute/entity reads back 1 live row; after checkpoint+reopen 2 rows (#371/#287) | high for data integrity | Q1, C3 (live=1, reopened=2; split-tx 2) | Split writes: one attribute value per transaction; never write the same attribute twice (Policy Store ADR-0004) |
| L05 | Retract + re-assert in one explicit `MinigrafWriteTransaction` commits retracted (0 rows) (#477) | high for revision writes | TransactionQualificationTests #477 probe rows=0; Q2 Datalog retract+retransact keeps fact | Do not retract+reassert in one explicit write tx; use Datalog statements or distinct revision attributes |
| L06 | Valid-time windows do not replace/close: later overlapping window leaves both visible (#435/#374) | high for temporal policy | Q3 overlap=2, before/after each 1; C4 | Model valid-time closure explicitly in the consumer; do not rely on engine replacement |
| L07 | Checkpoint/save crash atomicity is not guaranteed upstream (#374); bounded kill probes pass only | medium/high | Q4 5/5 process kill loop; upstream issue open | Explicit checkpoint cadence, backups, verify-after-reopen; treat as bounded process-kill evidence only |
| L08 | Torn/truncated WAL tail: opens with checkpointed base; uncheckpointed committed transactions in the tail are lost | medium | C8 base=1 pending=0; storage-edge 109->54 bytes -> BASE | Explicit checkpoint cadence; never copy live/uncheckpointed database; verify expected state after reopen |
| L09 | `:as-of` is ordinal-based while `TransactionId` is Unix-ms wall clock and not an ordinal anchor; `:db/tx-*` pseudo-attributes require `:any-valid-time` | medium | C5 (tx1=1797541604267; `:as-of 1` with `:any-valid-time` returns first-tx view) | Persist own revision ordinal/manifest generation; include `:any-valid-time` |
| L10 | Rules are session-local; not persisted across reopen | low | docs/v2-qualification; QualificationTests | Re-declare rules after every open |
| L11 | Single writer per store; same-process second open and cross-process contender refused; locks release on process death | low/accepted | Q15, C6 (refused; holder killed -> reopen rows=1) | One writer per store; serialize activation |
| L12 | Prepared queries execute on committed state only; on v2.0.12 calling `Prepare` or prepared execution on the thread holding an active write transaction throws structured `Internal`/`INT-001` | low/accepted behavior change | PreparedQualificationTests, TransactionQualificationTests | Execute prepared queries outside the write-transaction thread scope |
| L13 | No live copy from another process; `Synchronous.Normal` makes no crash-durability claim | accepted | docs/v2-qualification.md, upstream docs | Backup only quiesced+checkpointed store; choose sync mode deliberately |

## 3. Explicit non-claims

- **No power-loss durability claim.** All crash evidence is process kill (`Process.Kill`/child termination). Physical power loss, OS/kernel crash, controller cache loss, fsync failure, media corruption and adversarial file alteration are NOT-TESTED / NOT claimed.
- **No comprehensive corruption detection.** A successful open is not proof that the expected committed generation loaded (L01-L03 counterexamples). SHA-256 manifests prove integrity, not authenticity: a coordinated rollback of database + manifest together is undetectable without an external trust anchor.
- **No reconstruction** of data no longer present in persistent storage.
- **No read-only recovery audit claim.** A read-only open does not replace the normal recovery/verification flow.
- **No v3 claims.** `v3.0.0-alpha` (format v8) is prerelease, host-local win-x64 probe only, NOT RELEASABLE (docs 16-18).
- **No unqualified RID claims.** `linux-arm64` and `osx-x64` are pinned-but-unqualified and not packaged.
- **No CDC / durable native change-feed claim.** v3 `fact_log` is change enumeration, not authoritative recovered CDC (doc 19); v2 has no change feed.

## 4. Consumer consequence (Policy Store)

Policy Store's existing compensations remain mandatory on v2.0.12 and are not made redundant by this upgrade: split writes with no attribute written twice, explicit valid-time closure, independent generation+SHA-256 manifest loader, explicit checkpoint cadence, never copy a live database, single writer, rule re-declaration, ordinal transaction coordinates. Because L01-L06 are still open upstream, Policy Store admission is **WITHHELD** on this commission's evidence (doc 09) unless the owner explicitly accepts the compensated envelope with residual risk recorded.
