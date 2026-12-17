# Policy Store consumer requirements (recovered read-only)

Commission: `MINIGRAFSHARP-UPSTREAM-ALIGNMENT-AND-STORAGE-QUALIFICATION-01`
Authoritative Policy Store repository: private `jenolaszlo-sketch/policy-store-sharp`, read-only inspection clone at `C:\Users\Laszlos\AppData\Local\Temp\opencode\policy-store-sharp`. No Policy Store file was modified, no branch or issue was created.

Sources recovered: `docs/architecture/adr/ADR-0002-minigraf-role.md`, `ADR-0003-temporal-model.md`, `ADR-0004-fail-closed-compensations.md`, `docs/investigation/minigraf-limitations.md`, `docs/investigation/findings.md`, `docs/investigation/component-inventory.md`, `research/POLICY-STORE-ARCH-01/terminal-report.md` and experiments E4-E11, `research/POLICY-STORE-G1-01/protocol-spec.md`, `research/POLICY-STORE-RELEASE-QUAL-01/D-A322-terminal-report.md`.

## 1. Role of Minigraf in Policy Store

- ADR-0002 assigns Minigraf the role of embedded bi-temporal **fact and revision store** behind a fail-closed boundary; it is not the policy evaluation engine (CedarSharp/DogwoodSharp evaluate; Minigraf stores facts/revision history).
- ADR-0003 defines the temporal model: explicit valid-time windows, transaction-time via transaction count, and an explicit revision protocol rather than relying on engine semantics that are known incomplete.
- ADR-0004 and its G1 "qualified protocol" amendment define mandatory fail-closed compensations for Minigraf v2 limitations. The Policy Store commission at G1/G2 left findings open pending owner review; its D-A322 terminal report records the store's own publication as CONDITIONALLY READY on its engineering gates.

## 2. Mandatory requirements and their origin

| ID | Requirement | Origin | MinigrafSharp v2.0.12 check |
|---|---|---|---|
| R1 | Persist policy revisions across process restart; close/reopen returns committed facts | ADR-0002/0004, E4 | C2, C14, Q10, IntegrationTests |
| R2 | Explicit checkpoint cadence; checkpoint before manifest; never rely on implicit close-time flush for backup | ADR-0004, E4 | C2 (Unlimited WAL sidecar then explicit official Checkpoint), Q4 bounded kill loop |
| R3 | Split writes: every attribute value in its own transaction; **no attribute written twice** (staged/published revision attributes accumulate, never overwritten in the same attribute) | ADR-0004 amendment, E5 | C3 split-tx 2 values; same-tx live=1/reopen=2 confirms why split required |
| R4 | Explicit valid-time window closure/precedence modelled by the store; do not rely on the engine to replace/close a window | ADR-0003/0004, E6 | C4 overlap=2, beforeNew=1, afterOld=1; Q3 |
| R5 | Transaction time coordinate is the store's own ordinal/manifest generation; `:as-of` is ordinal-based, `TransactionId` is Unix-ms wall clock and not an ordinal anchor | ADR-0003, F-09, E7 | C5 `:as-of 1` + `:valid-at :any-valid-time` returns first-tx view; `tx1=1,797,541,...` ms confirmed not ordinal |
| R6 | `:db/tx-count`, `:db/tx-id`, `:db/valid-from/to` queries require `:any-valid-time`; store protocol must supply it | minigraf-limitations.md item 11, E7 | C5 |
| R7 | Abrupt termination after returned commit must not lose the acknowledged transaction (process-kill envelope) | ADR-0002, E8 | C7 recovered fact; Q4 5/5 loop |
| R8 | Torn WAL must not lose the last checkpointed generation; uncheckpointed tail may be lost; loader must verify after reopen | ADR-0004, E8, F-05 | C8 base=1 pending=0; storage-edge |
| R9 | Fail-closed loader: independently persisted generation + SHA-256 manifest must reject missing/short/tampered/wrong-generation files; a successful Minigraf open is not proof of expected generation | ADR-0004, F-03/F-04, E8/E10 | C11 manifest accept/reject; storage-edge zero-length fail-open and #535 silent acceptance prove necessity |
| R10 | Never copy/back up a live or uncheckpointed database; backup = quiesce -> checkpoint -> copy -> hash; restore verifies content digest | ADR-0004, E8 | runbook requirement; C2/C8/Q4 storage behavior |
| R11 | Single writer per store; serialize activation; cross-process contender must be refused without hang; lock holder crash must release lock and preserve data | ADR-0004, F-10, E9 | C6 same-process and cross-process refusal, holder kill -> rows=1 |
| R12 | Old `.graph` beside newer `.wal` (and stale older WAL beside newer graph) must never silently lose/ignore committed data; forbid graph/WAL mixing | F-03, E8, E5 #535 | **violated by v2.0.12** (C10, storage-edge) -> only the R9 manifest + R10 runbook can compensate on v2 |
| R13 | Bounded derivation / query limits must fail structurally | F-07/F-08 area, E11, INT-020 | C12 `MinigrafExecutionException` code `INT-020` with MaxDerivedFacts/MaxResults |
| R14 | Rules are session-local; re-declare per open; do not assume persisted rules | F-12, component docs | docs/v2-qualification; QualificationTests rules probes |
| R15 | Runtime identity is provenance, not a signature; release signing is separate | F-13 | RuntimeIdentity / NC-01 identity mismatch refusal; no signature claim |
| R16 | Explicit write transaction groups distinct attributes atomically; retract+reassert in one explicit tx is unreliable; prepared queries inside an active tx are refused (`INT-001` on v2.0.12) | ADR-0002/0004, F-01, E5, TransactionTests | TransactionQualificationTests (20 checks), #477 probe rows=0, prepared quarantine checks |

## 3. Experiment mapping (Policy Store E4-E11 -> isolated fixture)

| Policy Store experiment | Question | Fixture scenario |
|---|---|---|
| E4 | persistence / checkpoint / WAL sidecar | C2, C14 |
| E5 | split-tx vs same-tx multi-value | C3, C13 |
| E6 | valid-time window closure explicit | C4, C14 |
| E7 | `:as-of` ordinal vs Unix-ms `TransactionId`; `:any-valid-time` | C5 |
| E8 | crash / torn WAL / #535 / zero-length & truncated files | C7, C8, C9, C10, storage-edge probe |
| E9 | lock / transaction conflict | C6, TransactionQualificationTests |
| E10 | fail-closed generation+SHA-256 manifest loader | C11 |
| E11 | INT-020 bounded query | C12 |
| ADR-0004 write discipline | one attribute value per tx, never twice; distinct attributes atomic in explicit tx | C3, C13, C14 |
| RELEASE-QUAL-01 consumer checks | clean package reference from feed, identity asserts, structured errors, raw + typed parity | C1, C13, restore/build logs |

## 4. Findings register relevance (Policy Store, read-only)

| Finding | Relevance to MinigrafSharp v2.0.12 | Status carried |
|---|---|---|
| F-01 same-tx multi-values (#371/#287) | reproduced on v2.0.12 (C3/Q1) | open; compensation split writes still required |
| F-02 valid-time windows do not close/replace (#435/#374) | reproduced on v2.0.12 (C4/Q3) | open; explicit closure still required |
| F-03 old graph + newer WAL silent generation loss (#535) | reproduced on v2.0.12; newer graph + stale older WAL also accepted (C10/storage-edge) | open, critical for restore; manifest+runbook compensation still required |
| F-04 zero-length opens as empty (#370/observed) | reproduced on v2.0.12 (storage-edge zero-length rows=0) | open, critical for load; fail-closed manifest still required |
| F-05 torn WAL partial uncheckpointed loss | reproduced on v2.0.12 (C8/storage-edge) | open; checkpoint cadence + verify-after-reopen |
| F-09 `:as-of` ordinal vs Unix-ms tx id | confirmed on v2.0.12 (C5) | accepted; store uses own ordinal/manifest generation |
| F-10 single writer / file lock | confirmed on v2.0.12 (Q15/C6) | accepted; one writer per store |
| F-12 rules session-local | confirmed | accepted; re-declare per open |
| F-13 identity token provenance not signature | unchanged | accepted |
| F-06/F-14 (Cedar/Dogwood), F-15 (Ubuntu host props), F-16 (Cedar upstream) | outside MinigrafSharp scope; not re-tested | unaffected; no claim made |

## 5. Obligations derived for this commission

1. Build an isolated consumer that references the packed candidate package from a local feed only (no `ProjectReference`), restores/builds clean, and exercises R1-R16 / E4-E11 scenarios on both TFMs.
2. Confirm whether v2.0.12 changed any Policy Store-relevant behavior (it did not fix F-01/F-02/F-03/F-04/F-05; it added the #734 `INT-001` guard and query fixes).
3. Withhold Policy Store admission if any mandatory correctness property remains unsupported by the engine without a demonstrated compensation; document what compensation would be required and what owner decision could change the verdict.
4. Do not modify Policy Store.
