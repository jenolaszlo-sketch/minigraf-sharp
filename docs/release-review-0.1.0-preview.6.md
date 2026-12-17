# Release review - 0.1.0-preview.6 (Minigraf v2.0.12 pin refresh)

Status: review performed 2026-12-17 on commission branch
`commission/minigrafsharp-upstream-alignment-and-storage-qualification-01`.
Decision: **unpublished candidate, owner review pending.** The commission
does not merge, tag, publish or dispatch any workflow. Publication, if
approved, must go through the trusted-publishing pipeline from the exact
artifact produced by CI for the release revision.

## Reviewed inputs

- Commission evidence package
  `docs/evidence/MINIGRAFSHARP-UPSTREAM-ALIGNMENT-AND-STORAGE-QUALIFICATION-01/`:
  deliverables 01-22 plus `MUTATION_REPORT.md`, `NEGATIVE_CONTROL_REPORT.md`,
  `MUTATION_SURVIVOR_REGISTER.md`, `TEST_INVENTORY_LEDGER.md`, `logs/` and
  `fixtures/`.
- Track A commits `aa9db19` and `5dad5d0` on the commission branch from
  baseline `55d9126d4571c1c48c201facfe976030399dd2b0`; evidence commit(s)
  follow (`native/upstream.json` win-x64 shim pin correction, docs/evidence).
- Qualification CI run
  https://github.com/jenolaszlo-sketch/minigraf-sharp/actions/runs/50152606332
  on `5dad5d0d43b1268857f29e9109cfdc09ab09f92a`: all 11 jobs green
  (format, three on-OS `dist`, `pack`, six `consume`).
- Candidate artifact from that run: `MinigrafSharp.0.1.0-preview.6.nupkg`,
  6,924,443 bytes, SHA-256
  `C611ABD905F4386DFCF49149E351712D6F151F739DFA02746AE4E18C4CAA58F1`.
- Upstream provenance: Minigraf/minigraf-c `v2.0.12` (core commit
  `8ef9d46c6b3d0023cea7a9a4613f20032d484866`, minigraf-c commit
  `cabe69ad73b523cc1cba29ed1186d773d4c6768b`); `minigraf.h` hash-identical
  to v2.0.5/v2.0.7 (`8603C074...`, 1,297 bytes); format v7 unchanged.
- Isolated Policy Store-shaped consumer (`fixtures/policy-store-consumer`):
  23/23 PASS on net8.0 and net10.0 against the packed candidate (no project
  reference); storage-edge probe log.
- Test-quality artifacts: Stryker.NET baseline (49 killed / 58 survived,
  23.00% on minimal fixture; changed-line mutants killed or unreachable),
  negative controls NC-01..NC-08, survivor register, test inventory ledger.
- Independent fresh-context review: see
  `20-INDEPENDENT-REVIEW-AND-DISPOSITION.md` and the disposition summary in
  the terminal report.

## Freeze declaration

- Managed public surface: **24 types**, unchanged from `0.1.0-preview.5`
  (closure test on both TFMs). No public member added, removed or renamed.
- Owned shim ABI: **22 exports**, `0.1.0` unchanged; generated header
  6,745 bytes SHA-256 `38B7FEE0FD4A1454D63E12E0CEEBCD22B756316E342E719D88E95C20570FBA92`
  byte-identical. Shim `source_revision` moved 1 -> 2 and core identity
  values moved to `2.0.12` / `8ef9d46c...` in the pinned identity token.
- Official C ABI `minigraf.h`: unchanged hash and 8 functions.
- File format: v7 unchanged; v7 files open without migration.
- Bounded claims preserved: process-kill evidence only (no power-loss
  claim); rules session-local; prepared queries on committed state only and
  refused with `INT-001` inside an active write transaction on the same
  thread (v2.0.11 upstream behavior change); `Synchronous.Normal` makes no
  crash-durability claim.

## Independent checks performed

1. **Surface vs baseline.** `git diff 55d9126..5dad5d0 -- src` is 10 files,
   16 insertions / 16 deletions: package version, version/commit constants,
   3 open-failure diagnostic strings, XML doc comments. No logic change.
   Public-surface closure passes on net8.0 and net10.0 (24 types).
2. **ABI.** Generated shim header is byte-identical to the preview.5 pin;
   upstream `minigraf.h` is hash-identical to v2.0.7; no export/signature
   change. Shim crate pin `minigraf = "=2.0.12"` with refreshed `Cargo.lock`.
3. **Behavioral delta.** Upstream v2.0.8-v2.0.12 fixes adopted through the
   pin; documented observable change is `INT-001` for prepare/prepared
   execution inside an active write transaction (v2.0.11 #734). Tests
   updated without removal or weakening; Q14, Q15 and #477 probe added.
4. **Regression matrix.** Local win-x64: 11 harnesses x 2 TFMs = 750
   checks, 0 FAIL, 0 SKIP (375/TFM; QualificationTests 60, Transaction
   QualificationTests 20 extended). CI run `50152606332`: 11/11 jobs green,
   including shim `cargo --locked` tests, on-OS managed suites, package
   pack/verify and six clean consumers with NativeAOT on net10.0.
5. **Storage qualification.** October storage matrix re-executed on
   v2.0.12. Persistence, checkpoint, WAL replay, clean dispose, process-kill
   recovery (bounded), torn WAL base preservation, truncation fail-closed,
   locking and manifest loader pass. Upstream defects remain open and are
   reproduced: #535 old graph + newer WAL (and newer graph + older WAL)
   silent acceptance, zero-length fail-open, #371/#287 same-tx multi-values,
   #477 explicit-tx retract/reassert, #435/#374 valid-time window
   non-replacement, #374 checkpoint crash-atomicity bounded only.
6. **Provenance and packaging.** `eng/Verify-NativeStaging.ps1` and
   `eng/Verify-Package.ps1` pass against the downloaded run artifacts.
   **Win-x64 shim is byte-non-reproducible across CI runs** (24 bytes of PE
   timestamp/debug identity differ; Linux/macOS shims and all engine
   binaries are byte-identical between runs). `native/upstream.json` is
   updated in the evidence commit to pin the packaged win-x64 shim hash
   `FE3E52C951DBA35A1868523FC2A208B389382F9999EDF7FC6932A787982DEFC1`
   instead of the superseded run `50149647879` hash. The candidate nupkg
   contains that exact binary. Any later release rebuild will change the
   win-x64 shim/nupkg hash and must re-bind provenance before publication.
7. **Policy Store.** Read-only requirements recovered from its ADRs and
   investigation records; isolated package consumer exercises E4-E11 /
   R1-R16. Admission recommended **WITHHELD** (doc 09) because P07-P11
   (and bounded P05) are unsupported by v2.0.12; conditional admission
   requires explicit owner acceptance of the compensated envelope and
   residual risks. No Policy Store file was modified.
8. **Repository state.** Pre-existing user change `ROADMAP.md` remains
   uncommitted and is excluded from every commit, push and release. Track B
   work lives only on branch `track-b/minigraf-v3-feasibility`.

## Findings

No release-engineering blocker in the candidate package itself. Open items
are owner decisions and upstream limitations, not defects introduced by
this commission:

- Upstream storage correctness defects L01-L07 remain on v2.0.12; the
  release notes, compatibility matrix and storage limitations statement
  disclose them. Preview.6 must not be described as fixing them.
- Win-x64 shim non-reproducibility requires the release flow below to
  re-bind the hash to the final run's artifact; do not publish the
  `5dad5d0` package hash under a different commit.
- Independent review findings are recorded and dispositioned in
  `20-INDEPENDENT-REVIEW-AND-DISPOSITION.md`.

## Release procedure (exact artifact, no rebuild)

1. Owner review of the evidence package and decisions: publish / hold,
   Policy Store admission (withheld vs conditional), acceptance of residual
   storage risks.
2. If approved: finalize a release metadata commit on `main` after merge
   authorization (version stays `0.1.0-preview.6`; CHANGELOG/release review
   status updated from candidate to release).
3. Push to `main`; require the full 11-job `ci.yml` run for that exact
   commit to be green.
4. Bind provenance: record the final run's win-x64 shim hash (and resulting
   nupkg SHA-256) in `native/upstream.json`/evidence if the run differs
   from the recorded artifact due to win-x64 shim timestamp bytes. If the
   provenance file changes, its own commit requires a green CI run before
   publication because `publish.yml` validates the run for its own commit.
5. Dispatch `publish.yml` at that commit: it validates the green run,
   downloads that run's `MinigrafSharp.0.1.0-preview.6.nupkg`, verifies it
   (including shim chain of custody), and publishes via GitHub OIDC
   trusted publishing; it never rebuilds.
6. `verify-published.yml` runs chained: public-feed consumption on
   Windows/Linux/macOS x net8.0/net10.0 (NativeAOT included), then tag
   `v0.1.0-preview.6` and the GitHub pre-release.
7. Post-release record appended to `docs/verification.md` (release SHA,
   CI/publish/verify run identities, package SHA-256, tag).

## Exclusions

- `linux-arm64` and `osx-x64` remain unbuilt and unqualified.
- `v3.0.0-alpha` work (Track B, format v8) is not part of this package; v3
  experiments are on a separate branch and are NOT RELEASABLE.
- `0.1.0-preview.3`, `.4`, `.5` are published and immutable; this is a new
  version from qualified source, not a republish.
- No managed API or shim ABI change; packaging layout and RID set unchanged.
