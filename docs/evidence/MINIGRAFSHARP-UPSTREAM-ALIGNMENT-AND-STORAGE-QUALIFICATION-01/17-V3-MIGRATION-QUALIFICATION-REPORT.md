# Phase G — Minigraf v3 migration qualification report

Experimental Track B evidence. Host: win-x64, Windows, rustc/cargo 1.99.1. Engines built from
crates.io tarballs: `minigraf = "=2.0.7"` (baseline fixtures), `minigraf = "=2.0.12"` (Track A
baseline fixtures), `minigraf = "=3.0.0-alpha"` (migration target). Helper sources are in
`experiments/v3/fixture-v207`, `experiments/v3/fixture-v212`, `experiments/v3/probe`.

## 1. Fixture construction (format v7, one-way migration inputs)

Each fixture program opens a file database, runs five transactions (names for alice/bob,
valid-time window `2023-01-01..2023-06-30` for alice, carol assertion, carol retraction),
checkpoints, and for `-wal` variants reopens with `wal_checkpoint_threshold(usize::MAX)` and
commits `[:dave :name "Dave"]` leaving an uncheckpointed `.wal` sidecar.

| Fixture | Graph bytes | Graph SHA-256 | WAL bytes | WAL SHA-256 |
|---|---|---|---|---|
| v207-basic | 24,576 | `9761F668F7200D5A883728D2310AC128FFDBABF68BF6C5A7222374CB596CB814` | — | — |
| v207-wal | 24,576 | `4D39A6AD6CD76B18E996195A43AE55CDE28ADF56CC1E5DB1F3773C02E100A5E4` | 109 | `FCD8387B04EE70F140CB15455CBF10BE297BB05CE2B2A50DC66FD0E0E408B841` |
| v212-basic | 24,576 | `332870D395E1DE7EEEB57F46CB235FE8CD22EC8E8432D1D456115EC7C02CCDA2` | — | — |
| v212-wal | 24,576 | `7D5CBA535B8E0B959087E6558F2FD5ED9B4C15DB2F1FBC9580AD96C2115A8AA8` | 109 | `2D3EAD2FD1BD9B422199620DA0F4AE431A18EFA3C6D58C8B2EA8F67749CC3DCD` |

All four files start with magic `4D 47 52 46 07 00 00 00` (format v7).

## 2. Observed migration behavior (`probe-v3 migrate`)

Each fixture was copied to a fresh victim path, so source fixtures were never modified.

| Check | v207-basic | v207-wal | v212-basic | v212-wal |
|---|---|---|---|---|
| Read-only open (`read_only(true)`), names | 2 | 3 | 2 | 3 |
| Read-only window inside/outside query (`valid-at "2023-03-01"`) | 1 | 1 | 1 | 1 |
| Graph bytes unchanged after read-only open | true | true | true | true |
| WAL bytes unchanged after read-only open | true (n/a) | true | true (n/a) | true |
| Read-write open succeeds | tx_count=5 | tx_count=6 | tx_count=5 | tx_count=6 |
| Post-migration names / alice roles / window inside / after / any-valid-time | 2 / 1 / 1 / 0 / 1 | 3 / 1 / 1 / 0 / 1 | 2 / 1 / 1 / 0 / 1 | 3 / 1 / 1 / 0 / 1 |
| `dave` from pre-migration WAL survives | 0 (no WAL) | 1 | 0 (no WAL) | 1 |
| `verify()` after migration | ok, facts=6, pages=6 | ok, facts=6, pages=6 | ok, facts=6, pages=6 | ok, facts=6, pages=6 |
| Format after migration | v8 (`… 08 00 00 00`) | v8 | v8 | v8 |
| File bytes changed / size after | true, 53,248 | true, 53,248 | true, 53,248 | true, 53,248 |
| WAL present after migration+checkpoint | false | false | false | false |

Key findings:

- Read-only open of a v7 graph **does not write** the graph or WAL, yet it sees a v2 WAL's
  uncheckpointed facts (`names=3` for WAL fixtures) by replaying in memory.
- First read-write open **automatically and irreversibly converts** the file to format v8
  (magic byte 07→08; 24,576 → 53,248 bytes), including replay of the v2 WAL (`dave=1`). No
  explicit migration API is required or exposed by the Rust API.
- Bitemporal facts survived: retracted `carol` absent, valid-time window inside=1, after=0,
  `:any-valid-time`=1, `:alice :role :admin` preserved.
- `verify()` reports integrity OK (`facts=6`, `pages=6`) on all four migrated files.

## 3. Backward incompatibility of migrated files

Both v2 engines refuse a v8-migrated file:

```
v2.0.12 open mig-final-v212-basic/victim.graph -> V2_OPEN_ERR code=STG-006 category=Storage msg=[STG-006] Unsupported format version: 8 (supported: 1-7)
v2.0.7  open mig-final-v212-basic/victim.graph -> V2_OPEN_ERR code=STG-006 msg=[STG-006] Unsupported format version: 8 (supported: 1-7)
v2.0.12 open mig-final-v207-basic/victim.graph -> V2_OPEN_ERR code=STG-006 category=Storage msg=[STG-006] Unsupported format version: 8 (supported: 1-7)
v2.0.7  open mig-final-v207-basic/victim.graph -> V2_OPEN_ERR code=STG-006 msg=[STG-006] Unsupported format version: 8 (supported: 1-7)
```

The migration is one-way. There is no v8→v7 downgrade path observed.

## 4. Explicit migration contract proposed for any future v3 wrapper release

1. **No silent migration in a published wrapper open.** Before opening a v7 file read-write (or
   before upgrading the package), the wrapper must either require an explicit opt-in migration API
   or emit a documented version-gate/migration flow; a plain `MinigrafDatabase.Open` must not
   silently mutate a user's only copy. (The v3 Rust/C core migrates automatically on RW open;
   the wrapper must control when that call is made or document it prominently and fail closed.)
2. **Mandatory backup first.** Copy `.graph` and `.wal` (if present) to a durable backup location
   and verify byte hashes before the first RW open.
3. **Read-only preflight.** Open read-only (v7 loads in memory, no writes) and run expected
   queries; report detected format version.
4. **Migrate once**, then run `verify()` and report integrity counts; fail closed if `verify()`
   fails or if migration leaves a residual `.wal`.
5. **No downgrade.** After migration, older wrapper/engine versions will refuse the file
   (`STG-006`). Surface this clearly; never attempt to reverse-migrate.
6. **Read-only v7 support.** If read-only v7 support is retained, ensure it never opens a file
   RW for queries and never leaves WAL side effects.
7. **Migration tests** must include v2.0.7 and v2.0.12 fixtures, with and without WAL, plus crash
   during/after migration and power-loss/fault-injection evidence; only process-kill evidence
   exists here. This report is source-level and host-local (win-x64); no cross-RID or managed
   package migration qualification was performed, and v3.0.0-alpha is not releasable.
