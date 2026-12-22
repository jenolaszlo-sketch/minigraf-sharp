# 01 - Governing Baseline, Predecessor Verification and Package Identity

Commission: `MINIGRAFSHARP-LICENSE-ATTRIBUTION-AND-CORRECTIVE-RELEASE-CLOSURE-01`
Date: 2026-12-21
Deliverables: D01, D08 (baseline part)

## 1. Repository state verification (D01)

| Item | Required | Verified |
|---|---|---|
| Working directory | `C:\Users\Laszlos\source\repos\minigraf-sharp` (canonical checkout) | yes |
| HEAD | `033322825471eeae6f28d8a83b495e7d2e4ec49b` (`Package exact Rust standard-library notices and fix license paths`) | matches governing candidate source revision exactly |
| Branch | `commission/minigrafsharp-license-notice-and-packaging-correction-01`, level with `origin` | yes |
| `main` | `7dfdd01` (origin and local agree); the commission branch is 2 corrective commits ahead (`6afce62`, `0333228`); fast-forward relation, no divergence | yes |
| Tags | `v0.1.0-preview.3` .. `v0.1.0-preview.6`; **no preview.7 tag** (version unpublished) | yes |
| Worktrees | Only the canonical checkout; none created during this commission (prohibited by commission and standard) | yes |
| Version at HEAD | `src/MinigrafSharp/MinigrafSharp.csproj` `Version` = `0.1.0-preview.7` | yes |
| Working tree | Tracked files clean; untracked files are the predecessor commission's evidence directory and local helper scripts, preserved untouched | yes |

## 2. Predecessor commission evidence

The direct predecessor commission
`MINIGRAFSHARP-LICENSE-NOTICE-AND-PACKAGING-CORRECTIVE-01` (disposition B) left
its durable evidence as:

1. Corrective commits `6afce62` (attribution correction to v2.0.12, LICENSES
   trees, THIRD-PARTY-NOTICES.txt, packaging) and `0333228` (exact Rust
   standard-library notices) on the commission branch.
2. Hosted qualification run
   [50642126353](https://github.com/jenolaszlo-sketch/minigraf-sharp/actions/runs/50642126353)
   — push event, branch `commission/minigrafsharp-license-notice-and-packaging-correction-01`,
   head SHA `0333228`, 11/11 full-matrix jobs successful (format, 3× dist,
   pack, 6× consume including NativeAOT net10.0).
3. CHANGELOG entry for the preview.7 candidate.

**Limitation recorded:** the predecessor commission did not commit a dedicated
evidence directory; its findings are reconstructed here from the repository and
hosted run. This is a documentation gap, not an evidence-integrity failure: every
predecessor claim re-verified below was independently reproduced in this
commission.

## 3. Candidate package identity (D01/D08)

The sealed candidate was retrieved from the qualifying run's `nupkg` artifact
(`gh run download 50642126353`) into
`D:\temp\MINIGRAFSHARP-LICENSE-ATTRIBUTION-CLOSURE-01\candidate\` and verified:

| Property | Value |
|---|---|
| File | `MinigrafSharp.0.1.0-preview.7.nupkg` |
| Size | 7,109,143 bytes |
| SHA-256 | `5CA3D5EB70FC5E6C07937967D57DD8BCD3FFF1D326D814865755812FA3E9F6E0` |
| Commissioned SHA-256 | identical — **MATCH** |
| `eng/Verify-Package.ps1` | **PASSED** (82 checks, with the run's own staging artifacts for chain of custody) |
| nuspec repository commit | `033322825471eeae6f28d8a83b495e7d2e4ec49b` |

## 4. Published historical package verification

Independent download from nuget.org (flat container):

| Artifact | SHA-256 |
|---|---|
| Published `0.1.0-preview.6` (nuget.org, repository-signed) | `D833DAF19C7D02840BC67941442BC80B53DCF859E1896B435A50590ABFD59F8A` |
| Release-workspace copy (`D:\temp\MINIGRAFSHARP-RELEASE-01\nupkg`) | `D878E84748894390424252FDC35807863A6C1D7BFF008479476F0395A116BDA3` |
| Repo `artifacts/packages` copy | `90ACC80F14C40283F6C1AEF435B97755B4EB575B23298D67AA6675FB65F0FEC2` |

Entry-level comparison (published vs release-workspace copy) is consistent with
the predecessor claim: the published package differs from the CI-built original
only by NuGet repository signing (`.signature.p7s` + container metadata); all
payload entries match. The repo `artifacts/packages` copy is a stale,
non-identical CI build from a different run and must not be used as the
preview.6 baseline; the **published** package is the baseline.

Stale-attribution spot check (published packages, NOTICE entry):

| Package | NOTICE pinned-baseline line |
|---|---|
| preview.5 | `Pinned baseline: Minigraf v2.0.5, minigraf-c v2.0.5` — stale |
| preview.6 (published) | `Pinned baseline: Minigraf v2.0.5, minigraf-c v2.0.5` — stale; no `THIRD-PARTY-NOTICES.txt` entry at all |
| preview.7 candidate | `Pinned baseline: Minigraf v2.0.12, minigraf-c v2.0.12` — corrected |

## 5. Entry-level reconciliation: published preview.6 → sealed preview.7 candidate

Full per-entry SHA-256 table: `recon-published6-vs-preview7.csv` (workspace).
Summary — 42 entries compared, 10 identical, 32 differing, classified:

| Class | Entries | Assessment |
|---|---|---|
| Native engine binaries (win-x64 `minigraf.dll` `876C8BA4…`, linux-x64 `libminigraf.so` `8F6AF9D6…`, osx-arm64 `libminigraf.dylib` `8A8E653F…`) | 3 | **byte-identical** |
| Native shim binaries (win-x64 `minigrafsharp_shim.dll` `14063B5B…`, linux-x64 `libminigrafsharp_shim.so` `A5F06C33…`, osx-arm64 `libminigrafsharp_shim.dylib` `05FEF68C…`) | 3 | **byte-identical** |
| Managed `lib/net8.0/MinigrafSharp.xml`, `lib/net10.0/MinigrafSharp.xml` | 2 | byte-identical |
| Managed `lib/*/MinigrafSharp.dll` | 2 | rebuilt by CI (different bytes; predecessor established identity/signature/IL equivalence; see 04) |
| Attribution: `THIRD-PARTY-NOTICES.txt` (new), 23 `LICENSES/**` files (new), `NOTICE` (corrected), `README.md` (updated) | 26 | the intended corrective payload |
| `MinigrafSharp.nuspec` | 1 | version `0.1.0-preview.7`, repository commit `0333228…` |
| Package metadata (`[Content_Types].xml`, `_rels/.rels`, `package/services/.../nuget.psmdcp`) | 3 | container metadata |
| `.signature.p7s` | 1 | present only in published preview.6 (NuGet repository signing); candidate is unsigned pre-publication |

**Conclusion:** the sealed candidate is a pure attribution-corrective over the
published preview.6 with byte-identical native payload and managed XML docs,
and rebuilt managed assemblies. Predecessor qualification (§3 of the
commission) is carried forward per section 6 of doc 04.
