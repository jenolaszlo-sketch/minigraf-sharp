# Package integrity and publication readiness - 0.1.0-preview.6 candidate

Commission: `MINIGRAFSHARP-UPSTREAM-ALIGNMENT-AND-STORAGE-QUALIFICATION-01`
Candidate: `MinigrafSharp.0.1.0-preview.6.nupkg` (unpublished)
Artifact origin: CI run `50152606332`, `pack` job, commit `5dad5d0d43b1268857f29e9109cfdc09ab09f92a`.

## 1. Package identity

| Property | Value |
|---|---|
| Package id | `MinigrafSharp` |
| Version | `0.1.0-preview.6` |
| Bytes | 6,924,443 |
| SHA-256 | `C611ABD905F4386DFCF49149E351712D6F151F739DFA02746AE4E18C4CAA58F1` |
| License | Apache-2.0 expression; LICENSE + NOTICE present |
| Repository commit in nuspec | `5dad5d0d43b1268857f29e9109cfdc09ab09f92a` |
| Managed dependencies | none |
| TFMs | net8.0, net10.0 |
| Packaged RIDs | linux-x64, osx-arm64, win-x64 (exactly) |
| Entries | 17 |

Entry inventory: `_rels/.rels` (476), `MinigrafSharp.nuspec` (1044), `LICENSE` (11357), `NOTICE` (710), `README.md` (5237), `lib/net10.0/MinigrafSharp.dll` (68608), `lib/net10.0/MinigrafSharp.xml` (62041), `lib/net8.0/MinigrafSharp.dll` (68096), `lib/net8.0/MinigrafSharp.xml` (62041), `runtimes/linux-x64/native/libminigraf.so` (2237264), `runtimes/linux-x64/native/libminigrafsharp_shim.so` (3024104), `runtimes/osx-arm64/native/libminigraf.dylib` (5028752), `runtimes/osx-arm64/native/libminigrafsharp_shim.dylib` (2561872), `runtimes/win-x64/native/minigraf.dll` (2228736), `runtimes/win-x64/native/minigrafsharp_shim.dll` (2361856), `[Content_Types].xml` (842), package metadata psmdcp (740).

Native hashes: see doc 13 (identical to pinned metadata and to staged qualification artifacts; win-x64 shim pin bound to packaged artifact in the evidence commit).

## 2. Integrity verification executed

| Check | Result | Evidence |
|---|---|---|
| `eng/Verify-NativeStaging.ps1 -StagingRoot <downloaded staging-root>` | PASSED all 3 RIDs (inventory, hashes, manifests, format/arch) | `logs/ci/verify-staging-final.log` |
| `eng/Verify-Package.ps1 -PackagePath <nupkg> -StagingRoot <staging-root>` | PASSED 29 checks (managed TFMs, legal, nuspec, exact RID set, engine pins, shim manifest + staged/package equality, no forbidden payload, no duplicates) | `logs/ci/verify-package-final.log` |
| CI `pack` job includes `Verify-Package.ps1` and `Test-PackageVerifier.ps1` | success in run 50152606332 | CI metadata |
| CI six clean consumers include package restore from the exact CI nupkg and loader hardening; net10.0 consumers also NativeAOT | all 6 success | CI metadata |
| Isolated Policy Store-shaped consumer against local feed | restore/build clean; 23/23 PASS net8.0 and net10.0; restored nupkg hash equals feed hash | `logs/consumer/*` |
| NC-01 identity mismatch refused | exit 1 with pinned-identity mismatch diagnostic | `logs/quality/NC-01-identity-mismatch.log` |
| NC-02 tampered package native entry | Verify-Package failed 1 check, exit 1 | `logs/quality/NC-02-tampered-package.log` |
| NC-03 tampered staging manifest | Verify-Package failed 2 checks, exit 1 | `logs/quality/NC-03-tampered-staging-manifest.log` |

## 3. Release gates

| Gate | Status | Notes |
|---|---|---|
| Managed public API preserved | PASS | 24 types, closure test both TFMs |
| Shim ABI preserved / header identical | PASS | 22 exports, 6,745 bytes `38B7FEE0...` |
| C ABI identical | PASS | header `8603C074...` |
| Pinned v2.0.12 stable; no v3 contamination | PASS | Track B isolated branch |
| Three RIDs built through qualified CI pipeline | PASS | run 50152606332 dist/pack |
| Full regression matrix | PASS | 375 checks x 2 TFMs local win-x64; 11/11 CI jobs green |
| Package integrity + chain of custody | PASS | scripts above; negative controls detect tampering |
| Provenance recorded | PASS | `native/upstream.json`, doc 13; win-x64 shim pin corrected to packaged hash |
| Version selection | PASS | `0.1.0-preview.6`; published history preview.3/.4/.5 only |
| Documentation updated | PASS | README, CHANGELOG, compatibility, v2-qualification, native-boundary, error-reference, hardening, packaging, verification addendum, release review |
| Test-quality artifacts | PASS with noted limits | `MUTATION_REPORT.md`, `NEGATIVE_CONTROL_REPORT.md`, `MUTATION_SURVIVOR_REGISTER.md`, `TEST_INVENTORY_LEDGER.md` |
| Independent fresh-context review | see doc 20 | findings dispositioned in `20-INDEPENDENT-REVIEW-AND-DISPOSITION.md` |
| Policy Store admission | WITHHELD | doc 09; mandatory storage properties unsupported on v2.0.12 |
| Publication (nuget.org / tag / release / merge) | NOT PERFORMED | owner decision only |

## 4. Publication readiness verdict

**Release-engineering readiness: READY FOR OWNER REVIEW. Publication: NOT AUTHORIZED / NOT PERFORMED.**

- The candidate artifact is complete, verified, cross-RID CI-qualified, and honest about upstream limits. No release-engineering blocker was found in the package itself.
- Two owner-level considerations must be resolved before publication:
  1. **Storage limitations decision.** v2.0.12 still has critical/high open defects (L01-L06: #535 mixed-generation silent loss, zero-length fail-open, #371/#287 same-tx multi-values, #477 explicit-tx retract/reassert, #435/#374 window replacement, bounded-only #374 checkpoint atomicity). Publishing preview.6 is reasonable as a transparent pin-refresh preview with documented limitations, but it must not be represented as fixing these defects; Policy Store admission is withheld (doc 09).
  2. **Artifact/commit binding and win-x64 non-reproducibility.** The verified package was built at `5dad5d0` (run 50152606332), while the provenance pin correction and evidence live in later commit(s). `publish.yml` validates a green 11-job CI push run for its own commit and downloads that run's nupkg; it never rebuilds. A new CI run on a later release commit will rebuild the win-x64 shim and produce a *different* win-x64 shim hash and nupkg hash (PE timestamp/debug id; Linux/macOS/engine bytes stay identical). If the owner authorizes publication, follow the established release flow: finalize a release metadata commit on main after owner review, let CI build and verify its package, bind the new win-x64 shim hash in provenance/evidence, and publish that exact run's artifact. Do not publish the `5dad5d0` package under a different commit's run, and do not claim the `C611ABD9...` hash for a rebuilt artifact.
- Recommendation: owner review of this evidence package and explicit decision on (a) publish `0.1.0-preview.6` as a documented-limitations pin refresh, (b) hold until upstream fixes v2 open defects or v3 becomes stable, and (c) Policy Store admission (withheld / conditional with compensations). No merge to `main`, tag, release or publication was performed by this commission.
