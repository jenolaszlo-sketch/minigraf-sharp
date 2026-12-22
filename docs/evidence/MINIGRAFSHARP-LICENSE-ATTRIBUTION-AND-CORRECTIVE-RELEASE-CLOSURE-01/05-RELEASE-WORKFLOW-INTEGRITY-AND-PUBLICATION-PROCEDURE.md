# 04 - Release Workflow Integrity and Exact-Artifact Publication Procedure

Commission: `MINIGRAFSHARP-LICENSE-ATTRIBUTION-AND-CORRECTIVE-RELEASE-CLOSURE-01`
Date: 2026-12-21
Deliverables: D10, D11

## 1. Existing publication mechanics (D10)

`publish.yml` (workflow_dispatch, `environment: nuget-production`, OIDC via
`NuGet/login@v1` — no long-lived API key):

1. Resolves the release identity from the dispatching commit (`context.sha`)
   and selects the newest successful **`ci.yml` push run for that exact SHA on
   branch `main`**; hard-fails otherwise.
2. Re-validates the CI run (11 jobs, all successful, same SHA, push event,
   main branch).
3. Downloads the `nupkg` artifact **from that run** — never rebuilds.
4. Downloads the run's `staging-<rid>` artifacts and runs
   `eng/Verify-Package.ps1` (chain of custody: staged binary → staged manifest
   → package entry; repository commit check).
5. Exchanges GitHub OIDC for a short-lived NuGet key and pushes.

`verify-published.yml` runs after publish: revalidates, waits for nuget.org
indexing, runs 6 fresh consumers from the public feed, then creates the
`v<version>` tag at the release SHA and the GitHub pre-release (idempotent).

Security properties observed: repository/ref pinning, SHA-pinned CI-run
selection, no rebuild in publish, immutable artifact retrieval, OIDC-only
credentials, concurrency group, 11-job gate. **No controls are weakened by
this commission.**

## 2. Why the sealed candidate cannot flow through unchanged

The sealed candidate `5CA3D5EB…` was built by run 50642126353 — a push run on
the **commission branch** at `0333228`. Publication requires:

- `publish.yml` dispatch from `refs/heads/main` (workflow-level `if`), and
- a green `ci.yml` push run for the release SHA **on branch `main`**.

Two independent blockers:

1. **Branch topology.** `0333228` is not on `main` (`main` = `7dfdd01`). The
   commission branch must be integrated (fast-forward) so the release SHA
   exists on `main`.
2. **Native rebuild on main.** In `ci.yml` as sealed, `REUSE_QUALIFIED_NATIVE`
   is true only for the commission-branch ref. A main push run at `0333228`
   would therefore **rebuild all three shim binaries** with the current
   toolchain. The win-x64 shim is known not to be byte-reproducible across CI
   runs (predecessor docs; PE timestamp/debug metadata), and all three shims
   in fact differ between preview.6 CI runs (doc 01 §4). A rebuilt package
   would (a) break byte-for-byte native preservation, and (b) never equal the
   sealed package hash. Additionally, publishing the *sealed* artifact is
   impossible without a main CI run at the exact release SHA, because the
   publish workflow downloads its `nupkg` artifact from that run.

Since any workflow-file change necessarily creates a new commit (and hence a
new release SHA and package identity), the exact sealed artifact
`5CA3D5EB…` **cannot** be published by the existing workflow. This is the
commission's anticipated case ("If the existing workflow cannot publish a
previously qualified artifact, prepare the smallest necessary workflow
correction"), and it transitions the release to the corrective-successor path
of doc 04 (deliverable D07). The sealed candidate remains preserved
unchanged; the successor does not inherit its identity automatically.

## 3. Smallest necessary workflow correction (applied)

1. `ci.yml` — `REUSE_QUALIFIED_NATIVE` extended to the `main` release run, so
   the release CI run re-admits the qualified preview.6 staging instead of
   rebuilding natives. The admission step remains fail-closed: it re-verifies
   `git diff 7a73070…HEAD -- native/shim native/include` is empty and that
   every staged binary hash-matches `native/upstream.json` before reuse; any
   native-source change must requalify and re-pin the gate explicitly.
2. `verify-published.yml` — generated GitHub release notes corrected from the
   stale "Uses Minigraf/minigraf-c v2.0.7" to v2.0.12 (the historical
   preview.6 GitHub release carries the same stale sentence; see doc 07).

No other workflow changes; no permission or gate relaxations.

## 4. Publication procedure (D11) — successor artifact

1. **Prepare** (commission branch, no publication): commit the attribution
   correction (doc 03) and the workflow corrections; push; observe the green
   full-matrix CI run at the successor SHA (with staging reuse, 11/11).
2. **Seal the successor**: download the run's `nupkg` artifact, compute
   SHA-256, run `eng/Verify-Package.ps1` with the run's staging artifacts,
   reconcile entry-level against the sealed `5CA3D5EB…` candidate (doc 04).
3. **Authorize** (owner checkpoint, D12): present attribution determination,
   successor SHA/identity, qualification status, workflow and artifact
   source, canonical integration (fast-forward `main` to the successor SHA),
   tag strategy (`verify-published.yml` creates `v0.1.0-preview.7` +
   pre-release post-verification), and remaining limitations. No merge, tag,
   or publish without explicit owner approval.
4. **Integrate**: fast-forward `main` to the successor SHA (only after
   authorization). Verify `origin/main` == successor SHA.
5. **Qualify on main**: the main push CI run (11/11) re-establishes the
   package from the qualified staging on the release SHA.
6. **Publish**: dispatch `publish.yml` on `main`. It independently
   re-validates the CI run, downloads the run's package, verifies it (with
   staging chain of custody), and pushes via OIDC. Guard: confirm
   `0.1.0-preview.7` is still unpublished on nuget.org before dispatch; the
   workflow's single-nupkg check prevents accidental duplicate publication.
7. **Post-publication reconciliation (D14)**: `verify-published.yml` runs
   automatically; additionally download the published package independently
   from nuget.org, verify SHA-256, compare all entries against the sealed
   successor and the original sealed candidate (expected delta: NuGet
   repository signing only), and verify license/attribution content in the
   published payload. A workflow success alone does not close the release.
8. **Receipt**: record workflow URL, run IDs, published version, both local
   and published hashes, and tag/release identity (doc 06).

## 5. Duplicate/unqualified-publication safeguards

- `concurrency: nuget-publish` serializes publications.
- Publish dispatches only from `main`; the CI-run gate binds the artifact to
  the exact release SHA and 11 green jobs.
- Version-uniqueness is additionally guarded by nuget.org itself (a duplicate
  push of an existing version fails), and the pre-dispatch check in step 6.
- The package verifier fails on identity, provenance-commit, hash, or
  chain-of-custody mismatch before any push occurs.
