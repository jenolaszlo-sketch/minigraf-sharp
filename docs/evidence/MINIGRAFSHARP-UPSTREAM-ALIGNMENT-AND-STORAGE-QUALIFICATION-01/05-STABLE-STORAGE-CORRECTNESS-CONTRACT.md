# Stable storage correctness contract (MinigrafSharp 0.1.0-preview.6 / Minigraf core 2.0.12, format v7)

Commission: `MINIGRAFSHARP-UPSTREAM-ALIGNMENT-AND-STORAGE-QUALIFICATION-01`
Scope: file-backed storage through the managed surface (`MinigrafDatabase` on official `minigraf-c`; `MinigrafPreparedDatabase` / `MinigrafWriteTransaction` on the owned shim over core `2.0.12`). Qualified RIDs: `win-x64`, `linux-x64`, `osx-arm64`; frameworks `net8.0`, `net10.0`.

This contract is derived for Minigraf, not copied from another engine. It states what MinigrafSharp may claim, what is bounded or defective on the pinned upstream v2.0.12 binaries, and what a consumer (Policy Store) must compensate. Wrapper-level statements are limited by the upstream engine: MinigrafSharp adds no separate WAL, fsync or recovery layer.

## 1. Status vocabulary (used in this contract and all qualification reports)

| Status | Meaning |
|---|---|
| **SATISFIED** | Verified by passing deterministic and bounded crash probes on the qualified combos; claim is scoped to the tested conditions. |
| **SATISFIED-BOUNDED** | Verified only inside a stated envelope (for example process kill, bounded loop, host-local fault injection); do not generalize beyond it. |
| **FAIL-CLOSED** | The negative input is refused with a managed exception instead of silently returning wrong/empty data; refusal behavior itself is qualified. |
| **NOT-SATISFIED (upstream defect)** | Reproduced defect in pinned core 2.0.12; the property is violated; compensation or upstream fix is required. |
| **NOT-TESTED / UNSUPPORTED** | No evidence or explicitly out of scope (for example physical power loss, hardware faults); never reported as passed. |
| **NOT-APPLICABLE** | Property does not apply to this surface. |

Process-kill evidence is never reported as power-loss evidence. No power-loss, block-layer, fsync-fault or media-fault injection was performed.

## 2. The 12 properties

| ID | Property | Required behavior | v2.0.12 status | Evidence |
|---|---|---|---|---|
| **P01** | Committed persistence | A committed transaction in a file-backed database is visible in the same open and after clean dispose/reopen. | SATISFIED | Q1, C1, C2, C14, IntegrationTests |
| **P02** | Explicit checkpoint | `MinigrafDatabase.Checkpoint()` returns success, persists committed facts into the `.graph` file and removes/truncates the WAL as documented. | SATISFIED | Q1/Q3 checkpoint stability, C2, C8/C10 construction, verification harness |
| **P03** | WAL replay of committed transactions | Committed transactions not yet checkpointed (sidecar `<db>.wal` present with `WalCheckpointThreshold = Unlimited`) are recovered on reopen. | SATISFIED | C2 (2 facts recovered from WAL), Q1 checkpoint/reopen restores hidden value |
| **P04** | Abrupt process termination after returned commit | After a write call returns and the process is killed (not clean dispose), committed facts are recovered on reopen. | SATISFIED-BOUNDED | C7 child killed after commit -> fact recovered; Q4 5/5 kill-during-write/checkpoint loop reopened, prior data preserved, post-kill checkpoint never shrunk fact set. Process kill only; `Synchronous.Normal` makes no crash-durability claim; power loss NOT-TESTED |
| **P05** | Crash during write/checkpoint loop | Bounded repeated kills during an active write+checkpoint loop reopen cleanly with acknowledged prior data intact and no shrink. | SATISFIED-BOUNDED | Q4 (5/5), v2-qualification matrix. Upstream #374 (checkpoint save crash-atomicity) remains open upstream; bounded witnesses are not a proof |
| **P06** | Torn/truncated WAL tail | If the WAL is truncated mid-tail, open succeeds, the checkpointed generation is preserved, and an incomplete/uncheckpointed pending transaction is not reported as committed. | SATISFIED-BOUNDED (data-loss boundary) | C8 (base=1, pending=0), storage-edge (109->54 bytes: BASE only). This is an explicit permitted-loss boundary for uncheckpointed tail, not a guarantee that every acknowledged uncheckpointed write survives tail alteration |
| **P07** | Corrupt/truncated/empty graph handling | Truncated or all-zero graph files fail closed; a zero-length file must not silently present itself as the expected committed state. | PARTIAL: truncations/all-zero FAIL-CLOSED; zero-length **NOT-SATISFIED (upstream limitation)** | storage-edge: 100/4096/14336/40959 of 40960 bytes and all-zero 4096 refused with `MinigrafOpenException`; zero-length opens as new empty database (rows=0). Consumer must verify independent generation+digest manifest |
| **P08** | Mixed-generation graph/WAL rejection | A `.graph` and `.wal` from different generations must be rejected (fail closed), never silently applied. | **NOT-SATISFIED (upstream defect #535)** | storage-edge: old graph (gen2 A,B) + newer WAL (F on gen3 A,B,C) opens without error, yields F,A,B (committed intermediate C lost); newer graph + older stale WAL also opens without error (A,B,C; stale E ignored). C10, Q14 |
| **P09** | Temporal read consistency and window semantics | `:valid-at` before/inside/after/any and `:as-of N` return consistent views across checkpoint/reopen; a later valid-time assertion replaces/closes the earlier window as documented. | PARTIAL: basic temporal reads SATISFIED; window replacement **NOT-SATISFIED (upstream #435/#374)** | Q3 (overlap=2; both windows visible; before/after each 1), Q10 (before/inside/after/any = 0/1/0/1; `:as-of 1` first-tx view, stable across checkpoint/reopen), C4, C5. Consumer must model window closure explicitly |
| **P10** | Same-transaction multi-value integrity | Two values for the same entity/attribute written in one transaction must both be visible immediately and after reopen with the same cardinality. | **NOT-SATISFIED (upstream #371/#287)** | Q1/C3: live view 1 row (split-tx control 2); after checkpoint+reopen 2 rows - live view and reopened view disagree. Explicit `BeginWrite` with two writes is still one engine tx. Consumer must split writes: one attribute value per transaction |
| **P11** | Explicit write-transaction retract/re-assert | Retracting and re-asserting the same fact inside one explicit write transaction must preserve the re-assertion at commit. | **NOT-SATISFIED (upstream #477)** | TransactionQualificationTests #477 probe: committed rows = 0 (retraction wins). Datalog `retract` + `transact` keeps the fact (Q2 = 1). Consumer must not retract+reassert in one explicit tx |
| **P12** | Fail-closed access, locking and identity | One writer per store enforced; same-process second open refused; cross-process contender refused without hang; lock released after holder death with data intact; loaded native identities match pinned version/ABI/commit; independent generation+SHA-256 manifest rejects tampering. | SATISFIED | Q15/C6 (same-process refused; cross-process contender refused `MinigrafOpenException`; holder killed -> reopen rows=1); C11 manifest intact accepted / tampered rejected; NC-01 identity mismatch refused; CI consume loader hardening (missing/corrupt/wrong-arch assets) |

## 3. Derived Minigraf-specific correctness statement

MinigrafSharp 0.1.0-preview.6 over Minigraf 2.0.12 is **qualified as a persistence and temporal-fact store inside the following bounded envelope**:

1. Process-kill recovery on the qualified RIDs/TFMs, with explicit checkpoint cadence, not physical power-loss durability.
2. Single-writer access; fail-closed on missing/wrong native identity; fail-closed on non-empty truncated/corrupt graph files.
3. **Not** a self-verifying store: P07 (zero-length fail-open) and P08 (mixed generation/WAL silent acceptance) require an independent generation + SHA-256 manifest loader and a preservation/restore runbook; P09, P10 and P11 require the Policy Store compensations (explicit valid-time closure, split writes, no in-tx retract+reassert).

**Consumer admission rule:** any requirement that depends on P08, P09 (window replacement), P10 or P11 is **not satisfied by the native engine alone**; a consumer may be admitted only with demonstrated compensations covering each affected property, or after the upstream fixes ship and a new qualification commission re-verifies them. This is the basis for the Policy Store verdict in doc 09.

## 4. Explicit non-claims

- No physical power-loss, controller, firmware, media or malicious corruption completeness claim (same non-claim class as the LatticeDBSharp erratum; doc 02).
- A successful open does not prove the expected committed generation loaded (P07/P08 counterexamples).
- Read-only open is not a recovery audit.
- No claim beyond the three packaged RIDs and two TFMs; `linux-arm64` and `osx-arm64`-unpackaged variants (e.g. `osx-x64`) are unqualified.
- No claim about upstream v3.0.0-alpha (separate Track B feasibility; format v8; NOT RELEASABLE).
- Rules are session-local; prepared queries execute on committed state only; `Synchronous.Normal` makes no crash-durability claim.
