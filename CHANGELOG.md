# Changelog

Format follows Keep a Changelog. Versions follow SemVer for the managed
package and never copy the upstream Minigraf version number.

## [0.1.0-preview.7] - Candidate

- Correct the native attribution to Minigraf and minigraf-c v2.0.12.
  Published preview.5 and preview.6 both carried an older v2.0.5 notice.
- Include the upstream license texts and a third-party notice for native code.
- Attribute the Zig 0.17.1 toolchain runtime code (LLVM libunwind and
  on-demand compiler-rt builtins) statically incorporated into the official
  Linux engine binary by the upstream v2.0.12 release build, with the exact
  license texts from that toolchain release.
- Verify package provenance, native assets, and required notice contents before
  admitting a package for qualification.

## [0.1.0-preview.6] - 2026-12-18

Pin-refresh and requalification release from commission
`MINIGRAFSHARP-UPSTREAM-ALIGNMENT-AND-STORAGE-QUALIFICATION-01`. Published
via the trusted-publishing workflow from the qualified CI run.

### Changed

- Pinned Minigraf core and minigraf-c moved from `v2.0.7` to `v2.0.12`
  (latest published stable v2.x at the commission date; file format v7;
  C header hash-identical to v2.0.5/v2.0.7, 1297 bytes, SHA-256
  `8603C0745EDE143BC9C231E2812E7BCDC2E9B37186CF3E99E8E8F9AE442ADE7D`).
  Five-RID upstream asset hashes and per-RID qualified engine/shim hashes
  refreshed in `native/upstream.json`. No managed public API change and no
  shim ABI change (22 exports, shim ABI `0.1.0`; shim `source_revision`
  moved 1 -> 2 for the new core pin/identity token).
- Owned shim crate pin `minigraf = "=2.0.12"`; `Cargo.lock` refreshed;
  identity token now reports core version `2.0.12` and commit
  `8ef9d46c6b3d0023cea7a9a4613f20032d484866`.
- Upstream v2.0.8-v2.0.12 query/data-integrity fixes adopted through the
  core pin (including >4-element fact `PRS-108`, prepared query limit
  options, `checkpoint`/`prepare`/prepared execution inside an active
  write transaction returning structured `Internal`/`INT-001`).
- Managed tests updated for the v2.0.12 `INT-001` prepared-in-write-tx
  guard and the new runtime identity values. `TransactionQualificationTests`
  gained an explicit-write-transaction retract/re-assert probe pinning
  upstream #477 (still open on v2.0.12); `QualificationTests` gained Q14
  (newer graph beside older WAL) and Q15 (cross-process single-writer
  lock refusal).
- Extended qualification probes run on `win-x64`, `linux-x64`,
  `osx-arm64` for `net8.0`/`net10.0`; documentation updated
  (`docs/compatibility.md`, `docs/v2-qualification.md`,
  `docs/verification.md`, `docs/native-boundary.md`,
  `docs/error-reference.md`, `docs/hardening.md`, `docs/packaging.md`,
  `README.md`, `docs/release-review-0.1.0-preview.6.md`).

### Unchanged limits

- Rules remain session-local; prepared queries execute on committed state
  only (and are refused with `INT-001` inside an active write transaction
  on the same thread); `Synchronous.Normal` makes no crash-durability
  claim.
- Upstream v2 limitations still open on v2.0.12: same-transaction
  multi-values (#371/#287), explicit-tx retract+re-assert (#477),
  valid-time window replacement (#435), overlapping window non-replacement
  (#374), checkpoint crash-atomicity (#374), old graph + newer WAL (#535);
  a newer graph + older WAL is also accepted (Q14).
- `linux-arm64` and `osx-x64` remain unbuilt and unqualified.

## [0.1.0-preview.5] - 2026-10-18

Qualified M3.2 preview release. The owned native surface now covers
explicit write transactions, typed open options, structured native
errors, typed Ref/Keyword values, prepared queries, and verified runtime
identity, on top of the M3.1 surface. Qualified on `win-x64`, `linux-x64`
and `osx-arm64` for `net8.0`/`net10.0` with NativeAOT consumers; frozen at
22 native exports and 24 public managed types (ADR 0003 closed). This
release contains the M3.2 entries listed under Unreleased through M3.2g.
No behavior changed for the release revision: the release revision only
bumps the package version and updates release documentation; the
qualified source baseline is `33bda67` (evidence `1bea537`), and the
released artifact is built by CI from the release commit, downloaded and
verified, never rebuilt. Bounded claims preserved: rules are not
transactional, prepared queries executed inside an open transaction see
committed facts only, `Synchronous.Normal` makes no crash-durability
claim, and `linux-arm64`/`osx-x64` remain unqualified. See
`docs/evidence/m3.2/review.md` (ADR 0003 closure and release-readiness
verdict) and `docs/evidence/m3.2/qualification.md` (integrated
scenarios).

## [0.1.0-preview.4] - 2026-10-17

Freeze and first release of the qualified M3.1 surface. This release
contains the entries listed under Unreleased through M3.1c (typed
`MinigrafDatabase` surface, packaging and CI qualification for
`win-x64`/`linux-x64`/`osx-arm64`, the owned prepared-query shim, and the
provisional `MinigrafPreparedDatabase`/`MinigrafPreparedQuery`/
`MinigrafBindValue` surface with its 26-case managed qualification and
loader identity verification). The public M3.1 surface is frozen for this
line; see `docs/release-review-0.1.0-preview.4.md` for the independent
release review and the exact trusted-publishing procedure (artifact from
the validated CI run, never rebuilt). `linux-arm64`/`osx-x64` remain
unqualified.

- M3.2a native characterization: 16 measured probes against the pinned
  Minigraf 2.0.7 core (
  ative/shim/tests/characterization.rs, run inside
  every dist job via cargo test --locked) covering transaction
  creation/commit/rollback/drop/reentrancy/blocking/failure state, open
  options (wal_checkpoint_threshold, limits, in-memory no-ops), stable
  error categories/codes, and typed Ref/Keyword identity. Evidence in
  docs/evidence/m3.2/characterization.md; design proposal (not yet
  accepted, no public types) in docs/decisions/0003-rich-native-surface.md.

### Fixed

- Release pipeline: `publish.yml` and `verify-published.yml` now download
  the per-RID staging artifacts from the validated CI run before package
  verification, since package verification includes the owned shim's
  chain of custody (staged binary -> qualification manifest -> package
  entry). Release notes now state the actual pinned upstream version.

## [Unreleased]

### Added

- M3.2g integrated qualification and release readiness (ADR 0003 closed):
  no new capability, ABI, or public type. A new integrated harness
  composes the M3.1 prepared surface with the M3.2 rich surface against
  real native state and proves five end-to-end scenarios (open-with-
  options -> transaction -> commit -> prepared query -> reopen; rollback;
  failure recovery with a structured error then a successful commit;
  typed Ref/Keyword write, decode and prepared-bind round trip; native
  identity refusal on every open path before a verified load) and nine
  cross-feature invariants (thread-local transaction guard across
  databases; disposal = rollback; prepared-query committed-only
  visibility; transactional staged + committed reads; rules not
  transactional; failed-staging usability; failed-commit retained
  diagnostics; typed values never ordinary strings; identity before use).
  ADR 0003 closed requirement-by-requirement with the independent release
  review; the frozen surface is 22 native exports and 24 public managed
  types. Verdict: ready for a controlled preview release as a separate
  dispatch. Evidence in `docs/evidence/m3.2/qualification.md` and
  `docs/evidence/m3.2/review.md`. No publication.
- M3.2f runtime identity (ADR 0003): new public
  `MinigrafRuntimeIdentity` (`Current` plus immutable
  `PackageVersion`, `ShimAbiVersion`, `ShimSourceRevision`,
  `CoreVersion`, `CoreCommit`) derived from the existing verified
  `mgs_shim_identity` token and the assembly informational version. No
  native exports or header change (ABI 22); identity is only observable
  through a successfully verified shim, refused candidates do not poison
  later loads, and the token is documented as build-declared
  compatibility/provenance rather than a binary measurement. Internal
  closed-token validation rejects malformed/missing/wrong-typed/empty/
  mismatched tokens. Qualified 14/14 on net8.0/net10.0 with the full
  M3.1-M3.2e regression; public-surface closure now 24 types. Evidence
  in `docs/evidence/m3.2/identity.md`. No publication.
- M3.2e typed Ref/Keyword values (approved bounded change under ADR
  0003): the owned shim serializes `Ref` and `Keyword` as typed
  envelopes (`{"type":"ref"|"keyword","value":...}`), and the managed
  decoder adds `MinigrafValueKind.Ref`/`Keyword` with `GetRef()` (Guid)
  and `GetKeyword()` (exact, case-sensitive). Kind-sensitive
  equality/hash/formatting; ordinary UUID/keyword-looking strings stay
  `String`; invalid envelopes raise `MinigrafResultException` and never
  coerce. The official `MinigrafDatabase` path keeps flattened strings,
  and all other value kinds retain byte-identical serialization; the
  M3.1 byte-parity claim is superseded only for ref/keyword values.
  Qualified on both TFMs with a new 15-case harness, Rust serializer
  tests, 26/26 shim harness (typed shapes + official flattening), and
  full M3.1/M3.2b/M3.2c/M3.2d regression. No new exports (ABI 22), no
  new public type (surface 23). Evidence in
  `docs/evidence/m3.2/values.md`. No publication.
- M3.2d structured-error completion (ADR 0003 accepted amendment): one
  new export `mgs_prepared_last_error_json` (owned JSON, NULL when
  clean, cleared on success, failures replace; total ABI inventory 22,
  with the aggregate count drift corrected across the evidence), and
  centralized native conversion (`core_error_parts` for every core-error
  path; shim failures use `Shim/MGS-*`). Managed `NativeErrorJson` is now
  a pure, defensive parser with the strict approved fallback: absent,
  malformed, wrong-typed or unknown-category metadata yields
  `Unknown`/null; a known category with a missing/invalid code keeps the
  category and null code; codes are never inferred from message text and
  are dropped when the category is unknown. DB `Execute`/`Prepare` and
  prepared slot-name/execute failures now read structured JSON first
  (borrowed text only as an Unknown-classification fallback); exception
  types and messages are unchanged. `docs/error-reference.md` records the
  MGS-001..004 registry, core mapping and unknown rule. Qualification:
  Rust 13 unit tests (6 new) + 18 probes; new
  `tests/MinigrafSharp.StructuredErrorQualificationTests` 19/19 on
  net8.0/net10.0; shim 24/24, transactions 18/18, options 11/11,
  prepared 26/26, full M3.1 matrix green; independent review performed
  (no message parsing, no guessing, no stale errors, no buffer leaks, no
  ABI/surface growth). Evidence in `docs/evidence/m3.2/errors.md`. No
  publication.
- M3.2c typed open options and structured open failures (ADR 0003
  amendment 3): new `mgs_open_with_options` /
  `mgs_open_in_memory_with_options` exports with an owned
  `error_json_out` for open failures (no database handle exists on
  failure), a closed JSON schema (threshold, derivation limits,
  synchronous mode; unknown keys/types refused as `Shim/MGS-003`) and
  live stale-error semantics (NULL on success). Managed surface:
  `MinigrafOpenOptions` (immutable, `Default`, `Unlimited`),
  `MinigrafSyncMode`, `MinigrafPreparedDatabase.Open(path, options)` /
  `OpenMemory(options)`; existing parameterless overloads are untouched
  and default-open behavior is verified unchanged. Open failures keep
  the diagnostic text and carry `NativeCategory`/`NativeCode` when
  reported. Qualification: shim harness 24/24, new
  `tests/MinigrafSharp.OpenOptionsQualificationTests` 11/11 on
  net8.0/net10.0, M3.2b transaction harness 18/18, full M3.1 matrix
  green, public-surface closure now 23 types. Evidence in
  `docs/evidence/m3.2/open-options.md`. No publication.
- M3.2b explicit write transactions (ADR 0003, accepted with amendments):
  `MinigrafPreparedDatabase.BeginWrite()` and
  `MinigrafWriteTransaction` (`ExecuteRaw`/`Execute`/`Commit`/`Rollback`/
  `Dispose`) over eight new `mgs_` exports (header repinned explicitly:
  `D0D4B373...2952`). Ownership follows the M3.1 discipline: one live
  transaction per thread (measured thread-local core guard) and per
  database, database cascade with owner-thread rollback, exactly-once
  native wrapper release via a retaining wrapper (failed-commit
  diagnostics readable after terminalization), Dispose = rollback (never
  commit), deterministic terminal and thread-affinity errors, no
  finalizer teardown. Structured error properties added to
  `MinigrafException` (`NativeCategory`/`NativeCode`) with a new
  `MinigrafNativeErrorCategory` and owned `*_last_error_json` accessors;
  native diagnostics preserved and unknown stays unknown. Qualification:
  Rust probes 18/18, shim harness 20/20 (6 new transaction ABI cases),
  new `tests/MinigrafSharp.TransactionQualificationTests` 18/18 on
  net8.0/net10.0, full M3.1 regression green. Evidence in
  `docs/evidence/m3.2/transactions.md`. No publication.

- M0 repository scaffolding (`net8.0;net10.0`, warnings as errors).
- Pinned upstream baseline: Minigraf core `v2.0.5`, minigraf-c `v2.0.5`.
- Archived `native/include/minigraf.h` with SHA-256 provenance.
- Deterministic native loader (`MINIGRAFSHARP_NATIVE_PATH` override, no PATH probing).
- Internal `LibraryImport` interop for `minigraf_open_in_memory` / `minigraf_close`.
- Public `MinigrafDatabase.OpenMemory()` lifecycle with `SafeHandle` ownership.
- M0 unit, integration and QuickStart verification.
- M1a raw Datalog execution: `MinigrafDatabase.ExecuteRaw(string)` returns
  native JSON as a managed string with exactly-once `minigraf_string_free`
  ownership, immediate borrowed `minigraf_last_error` capture, strict UTF-8
  handling, `MinigrafExecutionException`, and a per-database operation gate.
- M1b typed results: `MinigrafDatabase.Execute(string)` decodes raw JSON
  into an immutable `MinigrafResult` hierarchy (`MinigrafTransactionResult`,
  `MinigrafRetractionResult`, `MinigrafOkResult`, `MinigrafQueryResult` with
  `MinigrafRow`/`MinigrafValue`), failing closed with
  `MinigrafResultException` on malformed shapes.
- M1c file-backed persistence: `MinigrafDatabase.Open(string)` (UTF-8 path
  as supplied, honest `MinigrafOpenException` without a fake native
  diagnostic) and `Checkpoint()` (verified 0/−1 contract, same
  per-database gate, `MinigrafCheckpointException`), with close/reopen
  proof on `win-x64`. Recovery qualification remains deferred.
- M1d v2.0.5 qualification: reproducible recovery, corruption, and temporal
  probes in `tests/MinigrafSharp.QualificationTests` plus
  `docs/v2-qualification.md`. Reproduces and classifies the known v2.0.5
  limitations (same-transaction multi-values #371, valid-time replacement
  #435, old-graph/newer-WAL #535); confirms normal persistence, checkpoint,
  process-kill recovery, truncation fail-closed, and temporal reads. No
  public API change and no wrapper workarounds.
- M2 distribution: `MinigrafSharp` `0.1.0-preview.1` NuGet package
  (`net8.0`/`net10.0` + `runtimes/win-x64/native/minigraf.dll`, no managed
  dependencies), with `eng/Verify-Package.ps1` and a clean package consumer.
  `win-x64` is the only packaged and qualified RID; other RIDs stay deferred.
  No public API change; no NuGet.org publication.
- M2.5 hardening (`docs/hardening.md`): malformed/hostile result corpus,
  bounded fuzz, strict UTF-8 negatives, execute/lifecycle/persistence stress,
  independent- and same-handle concurrency, dispose race, native loader
  negative matrix, PATH/cwd contamination, override matrix, package tamper
  self-test, privacy and legal inventory review. Fixed one fail-closed defect:
  the result decoder now translates `JsonElement.GetString()` reader failures
  (e.g. an unpaired surrogate escape) into `MinigrafResultException` instead
  of leaking `InvalidOperationException`. That content change invalidated
  `0.1.0-preview.1`; the corrected release candidate is `0.1.0-preview.2`,
  requalified end to end. No public API change; no NuGet.org publication.
- Release infrastructure (`0.1.0-preview.3`): multi-RID CI qualification
  (`win-x64`, `linux-x64`, `osx-arm64`) that stages and verifies each pinned
  native asset on its own OS and runs the real-engine suites; the pack job
  assembles the three-RID package from those exact staging artifacts; clean
  package consumers run for 3 OS x net8/net10 with NativeAOT on net10.0; and
  a trusted-publishing `publish.yml` (GitHub OIDC via `NuGet/login@v1`,
  repository secret `NUGET_USER`, no long-lived API key) plus
  `verify-published.yml`. AOT/trimming moved into
  `eng/Test-PackageConsumer.ps1`; `samples/MinigrafSharp.AotSmoke`,
  `eng/Test-AotConsumer.ps1` and `eng/Test-TrimmedConsumer.ps1` were removed.
  No public API change; publication is a separate explicit dispatch.
- Maintenance checkpoint: pinned upstream baseline refreshed from Minigraf
  core/minigraf-c `v2.0.5` to `v2.0.7` (no C ABI change; the additional
  `checkpoint`/`last_error` surface is unchanged). Every 2.0.7 asset and the
  header are hash-recorded in `native/upstream.json`; `win-x64` reran the
  full qualification locally (positive controls for upstream #608/#610 now
  observed fixed; #371/#287, #477, #435, #374, #535 confirmed still open on
  the 2.x line; #554/#555/#558 remain not reachable through the wrapper's
  serialized per-database surface; #603 recorded core-side, managed recheck
  deferred to the M3.1 prepared-query work). Observable consumer change:
  queries hit by #608/#610 now return the upstream-correct rows instead of
  empty or too-few rows. No public API change; managed package version
  unchanged. Identified RIDs other than `win-x64` remain not requalified and
  are never recorded as passed.
- M3.1a native shim: owned prepared-query shim `native/shim/`
  (Cargo `minigrafsharp-shim 0.1.0`, pin `minigraf =2.0.7` with committed
  checksums, no upstream file copied) exposing 12 `mgs_` exports with a
  build-composed identity token (`mgs_shim_identity`; shim ABI 0.1.0 +
  core 2.0.7), the official result-JSON shapes, an official-binary
  rejection gate at the identity level, and `docs/verification.md`
  "M3.1a evidence" on `win-x64` (14/14 both TFMs). `eng/Build-Shim.ps1`
  and `tests/MinigrafSharp.ShimTests` (net8/net10) added. No managed API
  change, no loader/public-surface change, no package change; other RIDs
  not built and remain unqualified.
- M3.1b managed prepared-query surface (provisional, ADR 0002): new
  `MinigrafPreparedDatabase`/`MinigrafPreparedQuery`/`MinigrafBindValue`
  over the owned shim, with deterministic cascade ownership, a
  per-database gate, loader identity verification
  (`MINIGRAFSHARP_SHIM_NATIVE_PATH`, `mgs_shim_identity` checked
  byte-exact against the pinned provenance, official-binary refusal), and
  result decoding through the existing `MinigrafResult` contract.
  `win-x64`/net8+net10 qualification in
  `tests/MinigrafSharp.PreparedQualificationTests` (26 cases) with
  `docs/verification.md` "M3.1b evidence". Also fixed the UTF-8 BOM that
  `eng/Build-Shim.ps1` had left in `native/upstream.json` (marginal to
  `480471e`, caught by the unit harness). Public API is additive;
  `MinigrafDatabase` unchanged; shim package distribution deferred
  (pending, never passed); other RIDs unbuilt and unqualified.
- M3.1c shim packaging and multi-RID qualification: the owned
  prepared-query shim now ships beside the engine in the NuGet package
  for every packaged RID (`win-x64`, `linux-x64`, `osx-arm64`), and the
  full qualification pipeline runs on each RID's own OS: native
  `cargo --locked` tests, shim harness (14/14), managed prepared-query
  harness (26/26), engine suites, staging verification, package assembly,
  package verifier self-test, and package consumption with a prepared
  query plus the `MINIGRAFSHIM_NATIVE_PATH` fail-closed matrix.
  CI run 39038565443 on revision `6b96043` is green across format, three
  `dist` jobs, `pack`, and six `consume` jobs (net8/net10, NativeAOT on
  net10). Evidence in `docs/verification.md` "M3.1c evidence", including
  the qualified artifact hashes and per-RID toolchain records. Fixed
  along the way: POSIX-only shim resolver registration, a Mach-O magic
  comparison bug, CRLF header canonicalization, and a consumer probe
  path/cleanup bug. No public API change since M3.1b; package RID set
  unchanged; `linux-arm64`/`osx-x64` remain unbuilt and unqualified.