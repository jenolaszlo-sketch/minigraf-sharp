# Phase G2 - Minigraf v3.0.0-alpha storage requalification (experimental)

Experimental Track B evidence, host win-x64, `minigraf = "=3.0.0-alpha"` built from crates.io.
All observations are **source-level probe logs** from `experiments/v3/probe` on a local SSD-class
filesystem. Process kill is used as the crash model; **no power-loss, fsync-failure, or
fault-injection harness was executed**, so no power-loss durability claim is made for v3 alpha.

## 1. Data-integrity defect probes

| Probe | Observed v3.0.0-alpha result | Disposition |
|---|---|---|
| #371/#287 same-tx multi-values | `same_tx_live_rows=2`; after checkpoint+reopen `reopened_rows=2`; after `rebuild_indexes()` `after_rebuild=2`; `verify_ok=true facts=2` | Probed shape fixed |
| #477 retract+reassert in explicit WriteTransaction | inside transaction read = 1 row; after commit = 1 row | Probed shape fixed |
| #435 overlapping valid-time window replacement | `overlap_rows=1 before_new_window=0 after_old_window=1 old_window_as_of_tx1=1` | New window covers old; old window preserved at `:as-of 1` |
| #535 old graph + newer WAL | refused `STG-047` (Storage): WAL generation 4 vs file generation 3 | Fixed (fail closed) |
| Companion: newer graph + older WAL | opens OK; graph rows 3 (`:gen` 3 rows); stale older WAL's pending fact was not replayed | Observation: stale older WAL silently ignored, graph intact; document as residual operator hazard, not data loss of graph |
| #374 checkpoint crash atomicity | 5/5 process kills during write+checkpoint loop: reopen succeeded with `base_rows=1`, `verify_ok=true`, `facts` matched reported rows | Crash-atomic under process kill; not power-loss proof |

## 2. Crash and torn-file probes

- **Kill after a returned write**: child commits `[:k :v "committed"]`, signals ready, is killed;
  reopen sees `reopened_rows=1`, `verify_ok=true`. (Process kill after commit return only; fsync
  behavior not faulted.)
- **Kill during continuous write+checkpoint loop**: 5 rounds with increasing delay; every reopen
  succeeded, `base_rows=1`, `loop_rows` 50/78/103/134/145 with matching `facts` 51/79/103/135/145,
  `verify_ok=true` in all rounds. No torn meta or abandoned page was exposed by `verify()`.
- **Torn WAL**: a 112-byte uncheckpointed WAL was truncated to 56 bytes; reopen OK, base fact
  preserved (`base=1`), uncheckpointed pending fact dropped (`pending=0`), `tx_count=1`. Torn tail
  is cut; consistent with documented "damaged WAL entry ends replay" limitation.
- **Truncated/zero DB** (fresh single-checkpoint v8 file, 28,672 bytes, pages 0 and 1 are meta
  slots; page 0 empty-db meta generation 1, page 1 active generation 2):
  - truncated to 100 bytes or 4,096 bytes (only page 0 / partial page 0): `OPEN_OK names=0
    tx_count=0` - treated as fresh/empty (initial meta is torn/absent full page; the file is
    reinitialized on RW open). This silently discards the prior data if truncation removed the
    active meta page; it is a data-loss-on-truncation edge, not a false OK over surviving data.
  - truncated to 14,336 bytes (half): refused `STG-044` "File is shorter than its meta page: meta
    counts 7 pages but file holds 3".
- **Two-checkpoint file** (49,152 bytes; both meta slots have been rewritten): truncated to 100
  bytes → refused `STG-045` "File is 100 bytes, shorter than one page, and is not a new Minigraf
  database"; truncated to 4,096 bytes → refused `STG-044` (meta counts 12 pages, file holds 1).
  Once the initial-meta pattern is gone, truncation fails closed.
- **Zero-length and all-zero 4,096-byte file**: open OK as empty database (fresh initialization),
  expected for a new database path.
- **Locking**: same-process second open refused `STG-025` ("Database is already open in this
  process"); cross-process contender refused `STG-026` ("locked by another process"); after
  killing the holder, reopen succeeds and held data (`rows=1`) is intact. Lock is released on
  holder exit and no stale lock file remains.

## 3. Durability vocabulary

Observed v3 behavior is consistent with crash-atomic metadata commit (alternating meta slots)
and WAL replay truncation at first bad entry. Evidence is **process-kill only**; statement
"survives abrupt process termination on this host" is supported; "survives power loss" is
**not verified** for v3.0.0-alpha. The upstream `docs/DURABILITY.md` limitations remain
applicable: damaged WAL entry ends replay, single writer, no online backup from another process,
rules/functions not stored, uncheckpointed transactions and pinned fact-log/cursor pages held in
memory.

## 4. G2 storage requalification disposition

v3.0.0-alpha demonstrates source-level fixes for the probed v2 storage defects and crash-atomic
checkpoint behavior under process kill. It is nevertheless **NOT RELEASABLE**:
- prerelease upstream (`3.0.0-alpha`, upstream advises staying on v2.x until final);
- host-local win-x64 Rust probe only; no qualified 3-RID CI build, no packaged candidate;
- no power-loss/fault-injection evidence, no managed wrapper qualification (identity gate
  blocks; `Set` value unmapped);
- edge behavior on truncation of a never-rewritten initial meta needs explicit contract/upstream
  discussion before v3 storage claims;
- companion stale-older-WAL observation needs documentation.
