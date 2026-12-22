# 04 - Corrective Successor Candidate, Reconciliation and Qualification Register

Commission: `MINIGRAFSHARP-LICENSE-ATTRIBUTION-AND-CORRECTIVE-RELEASE-CLOSURE-01`
Date: 2026-12-21
Deliverables: D07, D08, D09

## 1. Successor candidate identity (D07)

Because the determination is **Z2** (doc 03), the sealed `0.1.0-preview.7`
candidate cannot carry publication: it lacks the required Zig attribution.
Per commission §5, a separately identified corrective successor is produced;
**version `0.1.0-preview.7` is retained** for the successor (explicitly
permitted and hereby documented), and **both artifact identities and their
evidence histories are preserved** — nothing is overwritten.

| Property | Sealed candidate (preserved) | Corrective successor |
|---|---|---|
| Version | 0.1.0-preview.7 | 0.1.0-preview.7 (retained, documented) |
| Source revision | `033322825471eeae6f28d8a83b495e7d2e4ec49b` | `1ab5dba431cfd95938dbb2ff7634c725035ff2b7` |
| Commits beyond predecessor | `6afce62`, `0333228` | `0e9fd65` (Zig attribution), `1ab5dba` (release-workflow correction) |
| Package SHA-256 | `5CA3D5EB70FC5E6C07937967D57DD8BCD3FFF1D326D814865755812FA3E9F6E0` | see §3 (sealed after CI) |
| Qualifying CI run | 50642126353 | see §3 |
| Status | preserved, never published, never deleted | candidate for publication |

Successor content changes (exactly two commits, nothing else):

1. `0e9fd65` — `THIRD-PARTY-NOTICES.txt`: provenance paragraph + two license
   sections (Zig runtime components MIT; LLVM libunwind Apache-2.0 WITH
   LLVM-exception, exact texts from the pinned ziglang 0.17.1 wheel);
   `NOTICE`: Zig runtime pointer; `CHANGELOG.md`: attribution bullet.
2. `1ab5dba` — `.github/workflows/ci.yml`: release run on `main` reuses the
   qualified preview.6 staging (fail-closed gates retained);
   `.github/workflows/verify-published.yml`: generated release notes baseline
   corrected v2.0.7 → v2.0.12.

Native binaries: **not touched** — the successor's CI run re-admits the same
qualified preview.6 staging (run 50237450598) through the same verified gates
the sealed candidate used. Managed sources: **not touched** (no `.cs` changes;
assemblies are rebuilt by CI with unchanged inputs).

## 2. Qualification register (D09)

Inherited qualification remains admissible where its inputs are unchanged;
supplementary qualification covers what changed.

| Qualification item | Basis | Status |
|---|---|---|
| Native binaries (6) byte-identical to published preview.6 | staged-reuse gates re-executed in the successor CI run (diff gate `7a73070…HEAD`, staged hash vs `native/upstream.json`, staged manifest → package entry) | **re-established for the successor** (its own run) + inherited from sealed candidate (doc 01 §5) |
| Managed identity / API surface / IL equivalence | managed sources unchanged between candidate and successor; predecessor established equivalence vs preview.6; successor CI rebuild with same inputs | inherited + successor CI green |
| Package verifier (82 checks incl. provenance commit, chain of custody, notice presence) | successor CI `pack` job + post-CI local seal verification | **re-executed for the successor** |
| Consumer matrix (3 OS × net8/net10) + 3× NativeAOT net10 | successor CI `consume` jobs | **re-executed for the successor** |
| Storage qualification (L01–L07 bounded), mutation, negative controls | predecessor commissions; no managed/native source changes since | **inherited unchanged** |
| Attribution content correctness | this commission (doc 02/03) + published-package entry reconciliation | **new for the successor** |

## 3. Successor seal (filled after CI)

| Item | Value |
|---|---|
| CI run (commission branch) | [50914208585](https://github.com/jenolaszlo-sketch/minigraf-sharp/actions/runs/50914208585) (head `1ab5dba…`, run attempt 4; 11/11 jobs successful) |
| CI result | **success** (format 1/1, dist 3/3 with staging-reuse gates, pack, consume 6/6 incl. NativeAOT net10.0 on all three RIDs) |
| Package artifact | `MinigrafSharp.0.1.0-preview.7.nupkg` (7,114,795 bytes) |
| Package artifact SHA-256 | `99E3572FF1CEED20701EDFF5C28E80ED26B79279F56F8F85DD5CDDDD3AB807B1` |
| Verify-Package result | **PASSED** (with the run's own staging artifacts: chain of custody intact; nuspec repository commit = `1ab5dba…`) |

**Infrastructure incident (recorded):** the run's `dist (macos-latest,
osx-arm64)` job was cancelled in three consecutive attempts without starting
("The job was not acquired by Runner of type hosted even after multiple
attempts"; GitHub notice: "Due to capacity constraints, jobs targeting macOS
arm64 runners may experience longer queue times"). The job definition is
unchanged from run 50642126353, which succeeded with the same matrix on
2026-12-20. The `format`, `dist (windows-latest, win-x64)` and
`dist (ubuntu-latest, linux-x64)` jobs — including the fail-closed staging
reuse gate — succeeded in every attempt. A bounded retry loop (max 5
attempts, `gh run rerun --failed`) completed the matrix on run attempt 4
(2026-12-22T01:5xZ); this was a GitHub-hosted runner capacity event, not a
workflow or source defect, and did not alter artifact identity (the package
is produced by the `pack` job from the same staging and managed inputs).

## 4. Entry-level reconciliation: sealed candidate → successor (D08)

Full per-entry table: `recon-sealed7-vs-successor.csv` (workspace). Result:
**41 entries, 36 identical, 5 differing** — the delta is exactly the intended
corrective payload:

| Entry | Change | Why |
|---|---|---|
| `THIRD-PARTY-NOTICES.txt` | modified | Zig runtime attribution added (the Z2 correction itself) |
| `NOTICE` | modified | Zig runtime pointer paragraph |
| `MinigrafSharp.nuspec` | modified | repository commit `0333228…` → `1ab5dba…`, same version/id |
| `lib/net8.0/MinigrafSharp.dll` | rebuilt | unchanged sources; CI recompilation (identity/signature/IL equivalence) |
| `lib/net10.0/MinigrafSharp.dll` | rebuilt | unchanged sources; CI recompilation |

Everything else is byte-identical: **all six native binaries**, all 23
`LICENSES/**` files, `LICENSE`, `README.md`, both managed XML doc files, and
the container metadata entries.

Against the published preview.6 (`recon-published6-vs-successor.csv`): all
**6/6 native runtime entries identical**; the successor's relation to
preview.6 is the candidate's relation plus the Zig attribution — no native or
API drift.

## 5. Sealed-successor disposition

The successor (`1ab5dba…`, SHA-256 `99E3572F…`) is the publication candidate.
The sealed original (`0333228…`, SHA-256 `5CA3D5EB…`) remains preserved as
historical evidence and is superseded solely by the documented attribution
gap; neither overwrote the other. Publication requires the owner checkpoint
(doc 08 §1).
