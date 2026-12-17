# Phase G - Minigraf v3.0.0-alpha feasibility and compatibility report

Branch: `track-b/minigraf-v3-feasibility` (created from Track A qualified source commit `5dad5d0`).
Experimental only. Track A / `commission/minigrafsharp-upstream-alignment-and-storage-qualification-01`
remains pinned to stable `minigraf 2.0.12` / format v7. Nothing in this report is a publication or
admission claim.

## 1. Upstream maturity

| Item | v2.0.12 (Track A) | v3.0.0-alpha (Track B target) |
|---|---|---|
| Release channel | stable patch of v2 line | first v3 prerelease, published 2026-12-08 |
| Core tag commit | `8ef9d46c6b3d0023cea7a9a4613f20032d484866` | `4f822001e4b0bd5cfbdf97d617663e57ae045007` |
| minigraf-c tag commit | `cabe69ad73b523cc1cba29ed1186d773d4c6768b` | `b8fc3712aaabff767f47528ffad8ac3edeb5212` |
| crates.io tarball | 1,516,885 bytes, SHA-256 `C65A2FFA…17B290B` | 1,809,901 bytes, SHA-256 `C555D390282224FA958EE66C64B880A78DCD87C55E57FCEB79C2D6FF98C49630` |
| File format | v7 (`MGRF` + `07 00 00 00`) | v8 (`MGRF` + `08 00 00 00`), crash-atomic checkpoints |
| C header | 1,297 bytes, SHA-256 `8603C074…2ADE7D` | 23,983 bytes, SHA-256 `A508756DC428EF87B2E6B9EFC1B0B0B5AE8B82C5799318DE6C1CB291235AD6EF` |
| C functions | 8 | 53 |
| Release assets | windows-x86_64, linux-x86_64, linux-aarch64, macos-universal2 | same four assets (new names with `minigraf-c-v3.0.0-alpha-` prefix) |
| minigraf-c crate on crates.io | n/a (C artifacts only) | absent (404); C bindings are release assets/header only |

Upstream explicitly states v2.x users should stay on v2.x until `3.0.0` final. v3.0.0-alpha is
therefore **not eligible** as a Track A pin or as a Policy Store dependency.

## 2. Upstream change inventory relevant to this wrapper

Starting from the v2.0.12 `docs/DURABILITY.md`, `CHANGELOG.md`, C header, and extracted crate
`minigraf-3.0.0-alpha`:

- **Format v8 / storage**: alternating meta pages (pages 0 and 1) with generation numbers, CRC,
  `MetaPage::decode` requiring a full 4096-byte page, `check_fits` STG-044 and torn-initial-meta
  STG-045, crash-atomic checkpoints (meta slots replace in-place file rewrite), `verify()` and
  `rebuild_indexes()` public APIs, streaming query cursor, bounded-memory large transactions.
- **Migration**: v7 read-only open loads in memory without writing; first read-write open migrates
  v7→v8 automatically and replays a v2 WAL after migration; one-way (v2 refuses v8 with STG-006);
  upgrade instructions require a backup before opening and `verify()` after upgrade.
- **C API**: 53 functions including new opaque types `MiniGrafCursor`, `MiniGrafFactLog`,
  `MiniGrafIncomingRefs`, `MiniGrafLogWriter`, `MiniGrafPrepared`, `MiniGrafTx`,
  `MiniGrafUdfContext`; new `minigraf_open_with_options`, `minigraf_query`, `minigraf_prepare`,
  streaming `minigraf_cursor_*`, `minigraf_fact_log`/`next_batch`, `minigraf_begin_write`,
  `minigraf_tx_*`, `minigraf_log_writer_*`, `minigraf_incoming_refs_*`,
  `minigraf_current_tx_count`, `minigraf_overridable_default*`, UDF registration. The legacy 8
  symbols are still present.
- **Rust API changes affecting the shim**: `Value` is now `#[non_exhaustive]` and adds
  `Value::Set(ValueSet)`; `OpenOptions::max_results` is deprecated in favour of
  `max_derived_facts` (lower of the two applies). All other shim-used API surfaces compiled
  without change.
- **Direct crate dependencies** (from `Cargo.toml.orig`): `serde`, `postcard`, `crc32fast`,
  `anyhow`, `uuid`, `regex-lite`, optional `serde_json`; plus `num-traits`, `pest`, `pest_derive`,
  `pest_meta`. No new native system dependency was introduced for the desktop shim build.

## 3. Issue investigation (#287, #371, #374, #435, #477, #535)

Upstream fix claims were treated only as hypotheses until observed in the actual
`minigraf = "=3.0.0-alpha"` binary built from the crates.io tarball on this host.

| Issue | v2.0.12 observed (Track A) | v3.0.0-alpha observed (Track B probe) | Assessment |
|---|---|---|---|
| #371 / #287 same-tx multi-values | same-tx multi-value limited in v2 | `same_tx_live_rows=2`; after checkpoint + reopen `reopened_rows=2`; after `rebuild_indexes()` `after_rebuild=2`; `verify().is_ok()=true`, `facts=2` | Fixed in v3.0.0-alpha for the probed shape |
| #477 retract + re-assert in one explicit WriteTransaction | retraction wins after commit (`rows=0`) on v2.0.12 | inside-tx read `inside_rows=1`, after commit `after_commit_rows=1` | Fixed in v3.0.0-alpha for the probed shape |
| #435 valid-time window non-replacement | second overlapping window of same fact does not cover old window on v2.0.12 | `overlap_rows=1 before_new_window=0 after_old_window=1 old_window_as_of_tx1=1` | Replaced window takes effect; old window reachable at `:as-of 1` |
| #535 old graph + newer WAL | old graph + newer WAL accepted silently (v2) | refused `STG-047` category Storage: "WAL is from a later checkpoint … generation 4 but file is at generation 3" | Fixed in v3.0.0-alpha; see storage report for companion newer-graph + older-WAL observation |
| #374 checkpoint crash-atomicity | v2 rewrites in place; kill during checkpoint on v2 loses/corrupts risk (Oct evidence) | kill during write+checkpoint loop 5/5 reopened, `verify_ok=true`, base row preserved, loop rows consistent with fact count | Indirect crash-atomic evidence via process kill; not a power-loss proof |
| #287 broader scope | - | same-tx multi-value shape observed fixed; no exhaustive claim beyond probe | Partial verification |

## 4. Experimental shim port (not Track A)

Source under `experiments/v3/shim/` (Rust crate copied from Track A shim):

- `Cargo.toml`: `minigraf = "=3.0.0-alpha"`.
- `experiments/v3/upstream.json`: experimental pin metadata, header hash, crate hash.
- `identity.json`: `shim_abi` unchanged `0.1.0`, `source_revision: 3` (experimental), core version
  `3.0.0-alpha`, core commit `4f822001e4b0bd5cfbdf97d617663e57ae045007`.
- `src/lib.rs` changes (only compile-required):
  1. `value_to_json` handles `Value::Set(items)` by emitting
     `{"type":"set","value":[…]}` and has a `_ => Json::Null` arm for `#[non_exhaustive]`.
  2. No other source change; `OpenOptions::max_results` remains with a deprecation warning.
- Build (`cargo build --release`, rustc 1.99.1, host win-x64): success, 1 deprecation warning.
  DLL `minigrafsharp_shim.dll`: 2,653,184 bytes, SHA-256
  `BAE19F948A35DBE9AD6C6E09AC8C58234574BAD84013D8F623931D22F1090CD0`.
- Shim unit + characterization tests: `cargo test --release` → 14 lib tests passed, 18
  characterization tests passed, 0 failed. (Characterization expectations for v2-specific
  semantics still passed.)
- C shim header: shim ABI signatures unchanged; the wrapper-facing shim header is not regenerated
  or committed on Track B. Any future v3 shim would need its own ABI review and provenance record.

### Managed wrapper compatibility probe (experimental, identity gate active)

Existing built managed harnesses (net10.0, release) were copied to a scratch directory and their
`runtimes/win-x64/native/minigrafsharp_shim.dll` replaced with the experimental v3 shim:

- `MinigrafSharp.IntegrationTests`: **all passed** (includes persistence, double-open, 10,000-op
  soak, lifecycle, concurrency, dispose race).
- `MinigrafSharp.QualificationTests`: Q1–Q15 probes all passed except the two explicit version
  gates `gate Minigraf 2.0.12` and `gate minigraf-c 2.0.12` (expected: shim reports 3.0.0-alpha and
  pilot identity is pinned to 2.0.12). 2 failed total.
- `MinigrafSharp.TransactionQualificationTests` (19 cases) and
  `MinigrafSharp.TypedValueQualificationTests` (15 cases): guarded prepared/transaction/typed
  values paths failed up-front on the pinned runtime identity check (`loaded shim identity token
  … core_version 3.0.0-alpha` vs pinned `2.0.12`, `source_revision 3` vs `2`). No behavior verdict
  can be inferred from these runs; they show the existing identity guard correctly refuses an
  unpinned native swap.

This is evidence that the managed wrapper can plausibly be ported to v3 with an identity/pin bump
plus explicit handling for the new `Set` value, but **no v3 managed candidate is produced**.
Risks that remain for a future v3 port: new value type `Set` has no managed representation or
typed-value envelope decision; streaming cursor semantics vs returned `QueryResult::QueryResults`
assumption; `max_results` deprecation/`max_derived_facts` option mapping; automatic one-way v7→v8
migration on RW open; 3 new platforms/RIDs still need qualified CI builds; and the wrapper cannot
claim v3 stability until 3.0.0 final ships and a full qualification cycle is run on a dedicated
commission. No v3 refactoring is mixed into Track A.

## 5. Verdict

- v3.0.0-alpha is **feasible** for a future wrapper port at the source/shim level and fixes the
  probed v2 data-integrity defects, but remains **experimental and unqualified** for publication
  or Policy Store admission.
- Recommended Track B follow-on only after upstream 3.0.0 final: new commission, v3 pin, probe
  result-schema/Set mapping, regenerate C/shim headers, 3-RID CI, migration contract/backup UX,
  and qualification with power-loss/fault-injection evidence.
