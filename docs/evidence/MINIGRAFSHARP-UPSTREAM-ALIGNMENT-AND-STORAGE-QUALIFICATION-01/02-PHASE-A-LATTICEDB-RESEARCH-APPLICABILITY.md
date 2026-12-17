# Phase A - LatticeDB storage research and applicability

Commission: `MINIGRAFSHARP-UPSTREAM-ALIGNMENT-AND-STORAGE-QUALIFICATION-01`

## 1. Sources inspected (read-only, external repositories)

- `C:\Users\Laszlos\source\repos\LatticeDBSharp\docs\durability.md`
- `C:\Users\Laszlos\source\repos\LatticeDBSharp\docs\evidence\LATTICEDB-STORAGE-ARCH-INV-01\`
- `C:\Users\Laszlos\source\repos\LatticeDBSharp\docs\evidence\LATTICEDB-STORAGE-CONTRACT-01\`
- `C:\Users\Laszlos\source\repos\LatticeDBSharp-recovery-01\`

No file in those repositories was modified. No code, asset or dependency was imported.

## 2. What the LatticeDB research established

LatticeDBSharp is also a binding: it inherits the recovery behavior of the pinned native engine and adds no separate durability layer. Its qualified record and its later erratum are directly relevant as a methodological precedent:

1. **Ordinary process-interruption recovery can pass while a narrower storage-alteration defect remains.** LatticeDBSharp 0.3.0 passed process-interruption recovery (close/reopen, kill during writes, locking, bounded repair-or-refusal of an interrupted WAL tail). A later investigation found that if the final WAL frame is truncated, removed, or hidden by a valid header frame-count undercount *after a transaction was acknowledged and synchronized*, the engine can open successfully with fewer acknowledged transactions than the client committed. A multi-frame acknowledged transaction can be omitted entirely.
2. **The engine cannot distinguish that state from a legitimately interrupted unacknowledged tail.** A writable open can repair the family into the shortened state and remove the remaining evidence. The erratum classifies this as **post-acknowledgement persistent-storage alteration**, not ordinary process-interruption recovery.
3. **Binding non-claims that must be copied into any honest wrapper statement:** no comprehensive detection of storage corruption or malicious alteration; no physical power-loss, controller, firmware or media qualification; no reconstruction of data no longer present in persistent storage; a successful open does not prove every previously acknowledged transaction survived a storage incident; read-only mode is not a recovery audit.
4. **Operational guidance:** preserve the complete file family before any writable open after a storage incident; keep an independent backup or business ledger; treat migration, restore and verified import as cutover operations with an independently accepted starting state; do not treat an old-engine open, a missing WAL, or a clean-looking file family as proof of the newest acknowledged state.
5. **Evidence discipline:** distinguish (a) source-level inspection, (b) deterministic probes, (c) bounded randomized crash loops, and (d) process kill versus physical power loss; never upgrade one into another. Record negative results and inconclusive runs; a green process-kill suite is not a power-loss qualification.

## 3. Mapping to MinigrafSharp (v2.0.12)

| LatticeDB lesson | MinigrafSharp v2.0.12 observation | Applicability |
|---|---|---|
| Binding adds no durability layer | Managed wrapper and owned shim call the pinned engine; no separate WAL, fsync or recovery layer is added | Adopt as stated contract boundary |
| Acknowledged write can be lost by tail alteration | v2.0.12 torn WAL: opens, checkpointed base visible, uncheckpointed committed tail lost (C8: base=1, pending=0; storage-edge: BASE only) | Contract must say an interrupted/uncheckpointed tail is not guaranteed; checkpoint cadence is a compensation |
| Successful open does not prove expected state | Zero-length `.graph` opens as empty database (fail-open); old `.graph` + newer `.wal` opens with silent generation loss (#535); newer `.graph` + older stale WAL opens ignoring stale WAL | Independent generation + SHA-256 manifest loader (Policy Store ADR-0004 / E10) is mandatory, not optional |
| Writable open may erase evidence / repair shortened state | Opening a mixed-generation fixture replayed the newer WAL (A,B,F; intermediate committed C lost) and removed the WAL on checkpoint; zero-length opens fresh | Preserve full file family before any writable open; never open a suspect store read-write without backup; record the boundary |
| Checkpoint/save crash-atomicity | Upstream #374 still open on v2.0.12; bounded kill probes (Q4 5/5) reopen cleanly and preserve prior data, but this is bounded evidence, not a proof of atomicity | Mark checkpoint crash-atomicity "qualified with limitation" on process-kill witnesses only |
| Process-kill evidence is not power loss | All crash probes use `Process.Kill` / child termination; no power-loss, block-layer, fsync-fault or hardware fault injection was performed | Explicit non-claim in docs 05, 06, 14, 22 |
| Independent ledger / verified import | Policy Store already models split writes, explicit valid-time closure, manifest generation+SHA-256, explicit checkpoint cadence, single writer | Reuse and re-validate on v2.0.12 (doc 09) |

## 4. Differences that limit direct transfer

- Minigraf persists a single `.graph` file plus a `*.graph.wal` sidecar; LatticeDB uses a database plus `-wal`/`-journal` family. The family-preservation rule transfers, exact file names do not.
- Minigraf v2 format is v7 (`MGRF` + `07 00 00 00`); format v8 with alternating CRC-protected meta pages exists only in v3.0.0-alpha, which is not qualified (doc 16-18).
- LatticeDBSharp's qualification records are an external precedent only. MinigrafSharp claims rest solely on probes executed in this commission and CI qualification of its own binaries.
- No LatticeDB code, schema, test or asset is used by MinigrafSharp; no cross-engine substitution is proposed.

## 5. Conclusions adopted into this commission

1. Use the same explicit vocabulary in the storage correctness contract (doc 05): separate satisfied / qualified-with-limitation / not-satisfied / upstream-defect / not-tested, and keep "process kill" distinct from "power loss".
2. Never infer "the store is at the expected committed state" from a successful open. The consumer qualification (doc 09) verifies the independent manifest generation + SHA-256 compaction boundary.
3. Record the v2.0.12 fail-open and mixed-generation observations as first-class limitations (doc 14), not as notes.
4. Carry the LatticeDB non-claims verbatim in spirit: no corruption-completeness, no power-loss qualification, no reconstruction, no "open proves acknowledged state".
