# Minigraf v2.0.5 qualification

Reliability boundary of MinigrafSharp when using the pinned engine.
M1d reproduces, classifies, and documents behavior; it adds no wrapper
workarounds and no public API. Probes live in
`tests/MinigrafSharp.QualificationTests` and run the real engine on
`win-x64`.

- Engine: Minigraf `2.0.5` / minigraf-c `2.0.5`, file format `v7`
  (`src/storage/mod.rs: pub const FORMAT_VERSION: u32 = 7`).
- Platform: `win-x64`, Windows 10.0.26200, .NET 8 and .NET 10.
- Evidence and commit identity: `docs/verification.md` (M1d evidence).

Status vocabulary:

- **qualified** â€” deterministic, asserted by a passing test.
- **observed** â€” reported by a probe; not asserted as a guarantee.
- **upstream limitation** â€” reproduced engine behavior the wrapper does
  not and cannot repair.
- **not reachable** â€” the issue exists in the core but the v2.0.5
  minigraf-c surface cannot express it.

## Matrix

| Area | v2.0.5 result | Status | User impact | v3 requalification |
| --- | --- | --- | --- | --- |
| Normal committed persistence | works | qualified | normal use supported | rerun |
| Explicit `Checkpoint()` | works (0 = success) | qualified | supported | rerun |
| Clean dispose flush | WAL present while open, removed on dispose (close-time checkpoint) | qualified | supported | rerun |
| Abrupt exit after returned write | committed write recovered 5/5 | qualified/limited | process kill, not power loss | rerun |
| Abrupt exit during write/checkpoint loop | reopens cleanly, prior data survives, post-kill checkpoint never shrinks the fact set (5/5) | qualified/limited | no exact in-checkpoint crash point claimed | verify COW/atomic save |
| Same-tx multi-valued facts (#371) | 2 values in one transact read back as 1; split transactions read 2; checkpoint+reopen rebuild restores both | upstream limitation | avoid same-tx multi-values | must verify fixed |
| Retract then re-assert in one tx (#477) | Datalog `retract`+`transact` keeps the fact | not reachable | no impact via minigraf-c | must verify if C API grows write txs |
| Valid-time replacement (#435) | overlapping windows both remain visible (no replacement) | upstream limitation | history accumulates; no window closing | must verify fixed |
| Old graph + newer WAL (#535) | accepted; newer WAL replays over the restored graph | upstream limitation | restoring `.graph` is unsafe while a `.wal` exists | must verify refusal |
| Truncated/short file | 100 bytes of a valid file â†’ open fails (`MinigrafOpenException`); never a silent empty DB | qualified | corrupt files fail closed | rerun |
| Torn WAL | half-truncated WAL â†’ opens; checkpointed generation visible, uncheckpointed entries lost | observed/limited | last uncheckpointed tx may be lost | rerun |
| `:valid-at` window reads | before/inside/after/any = 0/1/0/1 | qualified | supported | rerun |
| `:as-of` transaction time | `:as-of 1` returns the first-transaction view | qualified | supported | rerun |
| Recursive rules | derive correctly; rules are session-local (re-register after reopen) | observed/qualified | re-declare rules per opened database | rerun |
| Point lookup (`[?e :attr literal]`) | works (single and multi-valued, in-memory and after reopen) | qualified | supported | rerun |
| WAL-sidecar naming | `<db>.wal` beside the database path | qualified | supported | rerun |

## Details

### Multi-valued facts (#371)

```
(transact [[:e1 :tag "A"] [:e1 :tag "B"]])   ; same tx
-> current view: 1 row

(transact [[:e2 :tag "A"]])
(transact [[:e2 :tag "B"]])                  ; split tx
-> current view: 2 rows

checkpoint + reopen, then query e1
-> 2 rows
```

The live index view loses one value written in the same transaction; the
data is intact and the checkpoint/reopen index rebuild restores both. The
probe asserts `1 -> 2` and fails with a requalify message if either side
changes.

### Valid-time windows (#435)

```
transact {:valid-from 2023-01-01 :valid-to 2023-06-30} status :active
transact {:valid-from 2023-03-01 :valid-to 2023-09-30} status :inactive
:valid-at 2023-04-01 -> 2 rows
```

A later overlapping window does not replace the earlier one. Observations
are identical before and after `Checkpoint()`.

### Old graph + newer WAL (#535)

Choreography: advance the graph to generation B, then restore the
generation-A file over it while retaining the generation-C WAL. v2.0.5
opens the mismatched pair and replays the WAL. The probe logs a manifest
(name, size, SHA-256) of the fixtures it manipulates. All file
manipulation happens under the test-owned temp root, guarded by an
assertion that refuses any path outside it, and the probe fails with a
requalify message if a future engine refuses the mismatch.

### Checkpoint window

The native checkpoint is synchronous and opaque, so a probe cannot be
interrupted *inside* it. The Q4 probe runs a long write/checkpoint loop,
kills the child at a random point between managed operations, and then
asserts the deterministic property: the database reopens, prior
checkpointed data survives, and a post-kill checkpoint never reduces the
visible fact set. Observed kills landed between 78 and 279 iterations
into the loop. No exact in-checkpoint crash point is claimed.

## What callers should avoid on v2.0.5

These are engine behaviors, not wrapper preferences. MinigrafSharp does
not enforce them.

- Do not assert multiple values of one attribute for one entity in a
  single transaction if all values must be immediately queryable; write
  each value in its own transaction.
- Do not rely on a later valid-time assertion closing/replacing an earlier
  window; both remain visible.
- Do not restore an older `.graph` while a newer `<db>.wal` is present.
- Do not assume recursive rules survive reopen; re-declare them per open.

## Deferred to the v3 upgrade gate

- Confirm the same-transaction multi-value fix.
- Confirm valid-time window replacement rules.
- Confirm WAL-generation mismatch refusal.
- Confirm crash-atomic save/checkpoint behavior.
- Re-run this whole matrix against the v3 engine and update this file.

## v2.0.7 rerun (2026-10-17, win-x64)

Pin refresh maintenance checkpoint: Minigraf/minigraf-c moved from v2.0.5
to v2.0.7 (`native/upstream.json` carries the exact commits, header hash
and all five RID asset hashes). The C ABI is unchanged: the upstream
v2.0.7 `minigraf.h` is hash-identical (`8603C074â€¦ADE7D`) to the archived
v2.0.5 header. Environment: Windows 11 x64, .NET SDK 10.0.401, TFMs
net8.0/net10.0, staged `minigraf.dll` binary SHA-256
`5FB9B8C8â€¦0B607` (2150400 bytes). All three harnesses (unit, integration,
qualification) passed on both TFMs. Evidence
doc: `docs/verification.md` ("Maintenance checkpoint (2.0.7 pin refresh)
evidence" section, commit-bound).

Statuses, in the M1d vocabulary:

- `observed fixed` â€” #608 (rule calls with a literal argument): the exact
  upstream `magic_sets_test.rs` fixtures at v2.0.7 ran as the upstream
  Q-rule probe group. `(chain ?x :c)` returned exactly the producers
  (rows `:a,:b`); `(link ?x :c) (link ?p ?q)`, `(link :a ?y) (link ?p ?q)`
  and `(link ?y :c) (any ?p ?q)` all kept every edge (rows `:b|:a|:b` and
  `:b|:b|:c`); the `or`-branch and `not`-branch call shapes and a fully
  bound call beside a free call behaved as upstream asserts. Keyword
  entities were normalized through the upstream UUIDv5(OID, `":kw"`)
  convention (verified against the engine before use).
- `observed fixed` â€” #610 (`or` sharing no variable with earlier clauses):
  the exact upstream `disjunction_test.rs` fixtures at v2.0.7 ran as the
  Q-or probe group. Cross products of 4 rows, order-independent; the
  matched-branch case returns 2 rows with the one `?p` value joined
  against 2 `?z` values; the no-match branch pair returns 0 rows; the
  `not`-branch seeded path and the rule-body `or` cross product; the
  `:db/tx-count` pseudo-attribute probe joins. Caller-visible change vs
  v2.0.5: these queries previously returned empty or too-few rows; stored
  data was never affected (upstream statement).
- `not reachable through the wrapper's serialized per-database surface` â€”
  #554, #555, #558 (cross-thread partial-transaction visibility, mixed
  state across query patterns, facts missing during checkpoint). The
  wrapper serializes execute and checkpoint per handle (per-database
  `_sync` gate), so the public managed surface cannot interleave them; the
  M1d runs did not observe them and the wrapper surface still cannot
  express the racing interleaving. Engine-side fact from the upstream
  v2.0.6 release notes: all three were fixed in engine v2.0.6; this pin
  bump adopts that engine state. Not measured through any wrapper surface;
  recorded as adopted core-side facts, not wrapper-surface observations.
- `not reachable` through the official C surface â€” #603 (prepared queries
  dropping a literal `:as-of`/`:valid-at`/`:any-valid-time` when binding
  slots; fixed in v2.0.7 core): no prepared-statement function exists in
  any published minigraf-c, including v2.0.7, so this cannot be reached
  through the wrapper today. Core-side facts recorded from exact v2.0.7
  source (`src/query/datalog/prepared.rs` compared against v2.0.5: the
  delta is the #603 fix) and the release notes. The managed-surface
  recheck is scheduled inside M3.1 through the prepared-query shim.
- `upstream limitation` (reconfirmed still open on 2.0.7 binaries, same
  probe results and status text as the v2.0.5 measurements): #371/#287
  (one of two same-transaction multi-values visible until
  checkpoint/reopen), #477 (not reachable via minigraf-c Datalog; core
  WriteTransaction-level issue), #435 (later window does not replace),
  #374 (overlapping windows both visible), #535 (older `.graph` accepted
  beside newer `.wal`; exact staged fixture SHA-256 checked). The
  "avoid" guidance in this file carries forward unchanged on v2.0.7.
- `upstream limitation` (fail-closed paths reconfirmed unchanged):
  truncated `.graph` fails open, zero/short files open as new empty,
  torn WAL on a copy opens with the checkpointed generation and loses the
  uncheckpointed entries, abrupt-termination kills preserve the database
  and prior checkpointed data (Q4 5/5, Q7 5/5).

RIDs: this rerun qualifies `win-x64` only. `linux-x64`, `linux-arm64`,
`osx-x64` and `osx-arm64` stay pending; nothing here re-marks them passed.
M1d v2.0.5 content above is historical evidence, kept verbatim.
## v2.0.12 requalification (2026-12-17, win-x64 local + CI)

Pin refresh from v2.0.7 to v2.0.12 (latest published stable v2.x at the
commission date 2026-11-18; v3.0.0-alpha is a separate prerelease line and
is not mixed into this baseline). File format remains v7; the upstream
`minigraf.h` is hash-identical to v2.0.5/v2.0.7 (`8603C0745EDE...ADE7D`,
1297 bytes). The owned shim source revision moved 1 -> 2 for the identity
token (core `2.0.12`, commit `8ef9d46c6b3d0023cea7a9a4613f20032d484866`);
shim ABI remains `0.1.0` and the generated shim header is unchanged.

Upstream v2.0.8-v2.0.12 fixes adopted by the core pin are recorded in
`docs/compatibility.md` and the upstream change inventory. One managed
surface behavior change is observable: `Prepare` and prepared-query
execution on the thread holding an active write transaction now return
structured `Internal`/`INT-001` (upstream #734 in v2.0.11). Transactional
Datalog reads still see committed and staged facts; prepared execution
after rollback sees committed facts only.

Measured matrix on the v2.0.12 engine (probe source:
`tests/MinigrafSharp.QualificationTests` and
`tests/MinigrafSharp.TransactionQualificationTests`, `win-x64`,
`net8.0` + `net10.0`; the same harnesses execute on `linux-x64` and
`osx-arm64` in CI run 50152606332):

| Area | v2.0.12 result | Status |
| --- | --- | --- |
| Normal committed persistence | commit + reopen returns committed facts | qualified |
| Explicit `Checkpoint()` | 0 = success; clears WAL as documented | qualified |
| Clean dispose flush | close-time checkpoint removes WAL; facts survive | qualified |
| Abrupt termination after returned write | recovered 5/5 | qualified/limited (process kill, not power loss) |
| Abrupt termination during write/checkpoint loop | reopens cleanly, prior data survives, post-kill checkpoint never shrinks fact set (5/5) | qualified/limited |
| Same-tx multi-values (#371/#287) | 2 values in one tx read back as 1; split tx reads 2; checkpoint+reopen restores both | upstream limitation |
| Explicit-tx retract then re-assert (#477) | Datalog retract+transact keeps the fact; explicit `MinigrafWriteTransaction` retract+re-assert commits with 0 rows (retraction wins) | upstream limitation (reached through owned shim) |
| Valid-time replacement (#435) | later overlapping window does not replace earlier window | upstream limitation |
| Overlapping window non-replacement (#374) | both windows remain visible | upstream limitation |
| Old graph + newer WAL (#535) | accepted; newer WAL replays over restored graph | upstream limitation |
| Newer graph + older WAL (Q14) | accepted; observed values gen1,gen2,gen3 (stale WAL does not delete newer checkpointed facts, accepted without refusal) | upstream limitation |
| Truncated/short file | 100 bytes of valid file -> `MinigrafOpenException`; never silent empty | qualified |
| Zero-length file | opens as new empty database (torn-first-write tolerance; fail-open limitation) | upstream limitation/observed |
| All-zero 4096-byte file | refused (`minigraf_open` NULL -> `MinigrafOpenException`), fail-closed on v2.0.12 | qualified |
| Other truncations (100 / 4096 / 14336 / 40959 of 40960 bytes) | all refused fail-closed | qualified |
| Torn WAL | opens; checkpointed generation visible, uncheckpointed entries lost | observed/limited |
| Temporal reads (`:valid-at` / `:as-of`) | before/inside/after/any = 0/1/0/1; `:as-of 1` first-tx view | qualified |
| Recursive rules | derive correctly; session-local, re-declare per open | observed/qualified |
| Point lookup | works single/multi-valued, memory and reopened | qualified |
| WAL sidecar naming | `<db>.wal` beside database path | qualified |
| Cross-process locking (Q15) | second process open fails closed (`minigraf_open` NULL -> `MinigrafOpenException`); holder data survives kill and reopens after lock release | qualified/limited |
| Same-process concurrent write transaction | second writer blocks until first commits/rolls back | qualified (TransactionQualificationTests) |

Q14/Q15 details: Q14 stages an uncheckpointed gen2 WAL in a killed child,
advances a separate copy to gen1+gen2+gen3 with checkpoints, swaps the
older WAL beside the newer graph, and records the observed values. Q15
holds a database open in a killed child and asserts a second process open
is refused without hanging; it also records that minigraf-c v2.0.12 exposes
no error handle for failed opens. Both probes log fixture manifests and
only touch the test-owned temp root.

Power-loss distinction: all abrupt-termination probes use `Process.Kill`
on a child process. They demonstrate process-kill recovery (OS page cache
and filesystem state still alive), not power-loss durability. No probe
asserts fsync/power-loss atomicity; `Synchronous.Normal` makes no
crash-durability claim, and checkpoint crash-atomicity (#374) remains an
upstream limitation on v2.

Status vocabulary additions used by the commission correctness contract:
`qualified`, `qualified/limited`, `observed`, `observed/limited`,
`upstream limitation`, `not reachable`, `withheld` (see
`docs/evidence/MINIGRAFSHARP-UPSTREAM-ALIGNMENT-AND-STORAGE-QUALIFICATION-01/MINIGRAF-STORAGE-CORRECTNESS-CONTRACT.md`).
Historical v2.0.5/v2.0.7 content above is kept verbatim.
