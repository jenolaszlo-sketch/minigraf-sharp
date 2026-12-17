# Compatibility

| Layer | Pinned |
| --- | --- |
| Minigraf core | `v2.0.12` (`8ef9d46c`) |
| minigraf-c | `v2.0.12` (`cabe69ad`) |
| C header | `native/include/minigraf.h`, SHA-256 `8603C0745EDE143BC9C231E2812E7BCDC2E9B37186CF3E99E8E8F9AE442ADE7D` (unchanged since v2.0.5) |
| MinigrafSharp | `0.1.0-preview.6` (qualified release candidate, unpublished; owner review pending) |
| Managed TFMs | `net8.0`, `net10.0` |
| Packaged + qualified RIDs | `win-x64`, `linux-x64`, `osx-arm64` |
| Upstream file format | v7 (`src/storage/mod.rs`: `FORMAT_VERSION = 7`) |

## RID status

Three states are distinguished: **qualified** (executed on that platform by
the `ci.yml` `dist`/`consume` jobs), **packaged** (shipped in the NuGet
package), and **unsupported** (neither). The package ships exactly the RIDs
that CI qualified on their own OS, so qualified = packaged.

| RID | Asset source | Packaged | Qualified | NativeAOT | Notes |
| --- | --- | --- | --- | --- | --- |
| `win-x64` | upstream windows x86_64 zip | yes | yes (v2.0.12 + M3.2 requalification: CI run 50152606332, 2026-12-17; initial 2.0.7 + M3.2 qualification run 39093197042, 2026-10-18) | yes (net10.0) | lifecycle + execution + persistence + v2 qualification + M3 prepared/transaction/options/error/value/identity + shim packaging + extended storage matrix |
| `linux-x64` | upstream linux x86_64 | yes | yes (v2.0.12 + M3.2 requalification: CI run 50152606332, 2026-12-17; initial 2.0.7 + M3.2 qualification run 39093197042, 2026-10-18) | yes (net10.0) | CI-qualified on `ubuntu-latest`; engine suites + shim harnesses + package consumption + extended storage matrix |
| `osx-arm64` | upstream macos universal2 | yes | yes (v2.0.12 + M3.2 requalification: CI run 50152606332, 2026-12-17; initial 2.0.7 + M3.2 qualification run 39093197042, 2026-10-18) | yes (net10.0) | CI-qualified on `macos-latest`; engine suites + shim harnesses + package consumption + extended storage matrix |
| `linux-arm64` | upstream linux aarch64 | no | no | unqualified | deferred: no runner yet |
| `osx-x64` | upstream macos universal2 | no | no | unqualified | deferred: universal2 asset matches, no runner yet |

Every packaged asset is hash-recorded in `native/upstream.json` (engine
release bytes; owned shim artifacts with per-RID toolchain versions),
staged and re-verified by `eng/Verify-NativeStaging.ps1`, and re-checked
inside the package by `eng/Verify-Package.ps1`. The owned prepared-query
shim ships beside the engine for every packaged RID; its per-run
qualification (native `cargo --locked` tests, shim harness, managed
prepared harness, package consumption) is executed on each RID's own OS.
Per-run results are in [verification.md](verification.md). See
[packaging.md](packaging.md).

## Upgrade rules

Per `docs/product-spec.md` §30: every upstream upgrade re-pins versions and
commits, diffs `minigraf.h`, refreshes `native/upstream.json`, re-verifies
asset hashes and exports, reruns the full matrix per RID, and updates this
file, `verification.md` and `CHANGELOG.md`. Managed package versions follow
public API impact, never the upstream number.

## Minigraf v2.0.5 qualification (historical M1d evidence)

Measured on the v2.0.5 binaries; the facts below were recorded at the
v2.0.5 pin and are kept verbatim. The v2.0.7 requalification status of each
item is in the next section and in [v2-qualification.md](v2-qualification.md).

Full evidence and per-probe results: [v2-qualification.md](v2-qualification.md).

### Safe / qualified

- Normal file-backed operation, returned committed transactions, normal
  close/reopen, explicit `Checkpoint()`.
- Clean dispose flushes the WAL (close-time checkpoint).
- Committed writes recover after abrupt process termination (process kill,
  not power loss).
- `:valid-at` window reads and `:as-of` transaction-time reads not
  intersecting the issues below.
- Point lookups (`[?e :attr literal]`) and scans.

### Known limitations (reproduced on v2.0.5)

- Same-transaction multi-valued facts read back as one value until a
  checkpoint/reopen index rebuild (#371).
- A later valid-time assertion does not replace an earlier window (#435).
- Restoring an older `.graph` beside a newer `.wal` is accepted and the
  newer WAL replays (#535).
- Truncated files fail closed; a torn WAL loses uncheckpointed entries.

### Avoid on v2.0.5 (advice, not enforced by the wrapper)

- Multiple same-transaction values for one attribute when all must be
  immediately queryable.
- Depending on valid-time window replacement.
- Restoring a `.graph` while a newer `.wal` is present.
- Assuming recursive rules survive reopen (re-declare per open).

## Minigraf v2.0.7 requalification (2026-10-17, win-x64)

The pin moved from v2.0.5 to v2.0.7 with no C ABI change (the v2.0.6 and
v2.0.7 `minigraf.h` are hash-identical to the archived v2.0.5 header).
Observed on the v2.0.7 binaries; exact checks in
[v2-qualification.md](v2-qualification.md):

- Observed fixed by the pin bump (upstream release-note fixes, reproduced
  here as positive controls): #608 (rule calls with literal arguments) and
  #610 (`or` without shared variables now joins as a cross product). Caller
  behavior change: queries that previously returned empty or missing rows
  now return the upstream-correct rows; stored data was never affected.
- Not reachable through the wrapper's serialized per-database surface, so
  no wrapper-observable change up to 2.0.7: #554/#555/#558 (upstream fixed
  them engine-side in v2.0.6; the wrapper cannot interleave execute and
  checkpoint on one handle, so the wrapper surface never exhibited them).
- Not reachable through the official C surface: #603 (prepared queries
  dropped a literal `:as-of`/`:valid-at` when binding slots; fixed in
  v2.0.7 core, but no prepared-statement function exists in minigraf-c).
  Managed recheck scheduled with the M3.1 prepared-query shim.
- Still open on the 2.x line (unchanged from v2.0.5): same-transaction
  multi-valued facts (#371/#287), WriteTransaction retract/re-assert (#477),
  valid-time window replacement (#435), overlapping window non-replacement
  (#374), old-graph/newer-WAL acceptance (#535). The "avoid" guidance above
  carries forward unchanged on v2.0.7.
- Qualified RID for this requalification: `win-x64` locally; all three
  packaged RIDs requalified on v2.0.7 by CI run 39038565443 (2026-10-17,
  `dist` + `pack` + six `consume` jobs green, including the owned shim's
  native/managed harnesses and package consumption). No unqualified RID
  is recorded as passed.

## Minigraf v2.0.12 requalification (2026-12-17, win-x64 local + CI)

The pin moved from v2.0.7 to v2.0.12 - the latest published stable v2.x
release at the commission date (2026-11-18; v3.0.0-alpha is a separate
prerelease line and is not mixed into this baseline). The C ABI is unchanged:
the v2.0.12 `minigraf.h` is hash-identical to the v2.0.5/v2.0.7 header
(`8603C0745EDE143BC9C231E2812E7BCDC2E9B37186CF3E99E8E8F9AE442ADE7D`,
1297 bytes), so the managed P/Invoke surface and the owned shim header are
unchanged; the owned shim source revision moved from 1 to 2 because its
composed identity token changes with the core version/commit and its binary
links the new core.

Upstream v2.0.8-v2.0.12 fixes adopted by this pin refresh (file format stays
v7; no C API change; verified from the upstream release notes and issue #421):

- v2.0.8: seven query data-integrity fixes - #615 (`:db/valid-at` in
  `not-join` bodies), #617 (`:db/valid-at` in rule definitions), #620/#625
  (`or` expression branches), #628/#633 (rules calling/recurring through
  `not`/`not-join`/`or`), #637 (`or` keyword entity matching).
- v2.0.9: #649 (facts with more than four elements fail `PRS-108` instead of
  dropping trailing elements), #661 (pseudo-attributes in rules read stored
  facts).
- v2.0.10: #686 (transactions with more than 1,000,000 facts survive WAL
  replay), #706 (float pattern constants use IEEE equality), #679 (prepared
  queries honour the database's limit options).
- v2.0.11: #744 (expression `=`/`!=` keyword-ref equivalence), #750 (equal
  zero float hashing), #734 (`checkpoint()` inside a `WriteTransaction`
  returns `INT-001` instead of deadlocking; `prepare` and prepared execution
  enforce the same write-transaction guard).
- v2.0.12: #894 (BrowserDb/IndexedDB flush atomicity and failure handling;
  not reachable through the native C surface, which is unaffected; error codes
  `STG-046`/`STG-048` are registered for that browser surface only).

Observed managed-surface behavior change on v2.0.12: prepared-query
execution (and `Prepare`) on the thread that holds an active write
transaction is now refused with structured `Internal`/`INT-001`, where
v2.0.7 allowed the prepared query and returned committed facts only. The
managed tests assert the structured refusal, that the open transaction stays
usable, and that prepared execution after rollback sees committed facts only.
Transactional Datalog reads (`tx.Execute`) still see committed and staged
facts. This is an upstream core behavior change, not a wrapper change.

Still open on the v2 line (upstream known-issues tracker #421 and measured on
v2.0.12 binaries; see [v2-qualification.md](v2-qualification.md)):

- Same-transaction multi-valued facts read back as one value (#371/#287);
  split transactions keep both; checkpoint/reopen restores the hidden value.
- A retracted and re-asserted fact in one explicit `WriteTransaction` is
  retracted at commit (#477); Datalog retract/retransact works.
- A later valid-time assertion does not replace an earlier window (#435/#374).
- Checkpoint/save is not crash-atomic (#374); old `.graph` beside a newer
  `.wal` is accepted and the WAL replays (#535); a newer `.graph` beside an
  older `.wal` is accepted and does not remove newer checkpointed facts
  (extended matrix probe Q14).
- A zero-length file opens as a new empty database (torn first write
  tolerance, measured on v2.0.12); a non-zero truncated file fails closed
  (`minigraf_open` NULL -> `MinigrafOpenException`; all-zero 4096 bytes and
  100/4096/14336/40959-byte truncations refused in the 2026-12-17 probe).

Qualified RIDs for this requalification: `win-x64`, `linux-x64` and
`osx-arm64`, executed on their own OSes by CI run 50152606332 (2026-12-17,
all 11 jobs green; format, three `dist`, `pack`, six `consume` including
NativeAOT on net10.0) after local win-x64 qualification. No unqualified RID
is recorded as passed; `linux-arm64` and `osx-x64` remain unqualified.
Per-RID engine and shim artifact hashes/toolchains are recorded in
`native/upstream.json`. Historical v2.0.5/v2.0.7 sections above are kept
verbatim.
