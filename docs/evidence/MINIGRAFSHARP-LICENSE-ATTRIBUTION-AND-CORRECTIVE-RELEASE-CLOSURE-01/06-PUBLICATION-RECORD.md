# 06 - Publication Execution Record and Independent Reconciliation

Commission: `MINIGRAFSHARP-LICENSE-ATTRIBUTION-AND-CORRECTIVE-RELEASE-CLOSURE-01`
Date: 2026-12-22
Deliverables: D13, D14

## 1. Authorization (D12 outcome)

Explicit owner authorization: **"Authorize merge + publish"** (owner
checkpoint answered 2026-12-22, see doc 09 §1.8). Scope: fast-forward `main`
to `1ab5dba…`, dispatch `publish.yml`, permit automatic `v0.1.0-preview.7`
tag + GitHub pre-release. Deferred items (preview.6 deprecation, historical
release-notes edits, upstream notification) were **not** requested and were
**not** executed.

## 2. Execution receipt (D13)

| Step | Record |
|---|---|
| Canonical integration | `main` fast-forwarded `7dfdd01` → `1ab5dba431cfd95938dbb2ff7634c725035ff2b7` (push `1ab5dba:refs/heads/main`, no force; verified ancestor relation first) |
| Release CI run (main) | [51019649989](https://github.com/jenolaszlo-sketch/minigraf-sharp/actions/runs/51019649989) — success on attempt 4 (attempts 1–3 cancelled by a GitHub-hosted macOS arm64 runner capacity event, "job not acquired by Runner of type hosted even after multiple attempts"; all other jobs green in every attempt, including the fail-closed staging-reuse gate) |
| Version-unpublished guard | nuget.org flat container returned 404 for `0.1.0-preview.7` before dispatch; index listed only preview.3–preview.6 |
| Publication workflow | [51041026251](https://github.com/jenolaszlo-sketch/minigraf-sharp/actions/runs/51041026251) (`publish.yml`, dispatch on `main`, environment `nuget-production`, OIDC exchange) — **success**; downloaded the `nupkg` + `staging-<rid>` artifacts from run 51019649989 (nothing rebuilt), ran `eng/Verify-Package.ps1` (PASS), pushed via short-lived NuGet key |
| Post-publication verification | [51041153163](https://github.com/jenolaszlo-sketch/minigraf-sharp/actions/runs/51041153163) (`verify-published.yml`, auto-triggered) — **success**: revalidation, nuget.org indexing wait, 6 fresh public-feed consumers (3 OS × net8/net10) all passed, then idempotent tag + release creation |
| Tag | annotated tag `v0.1.0-preview.7` (object `9b7364b1706607bc6d79c00038323423d1c7c1cb`) → commit `1ab5dba431cfd95938dbb2ff7634c725035ff2b7` |
| GitHub release | `v0.1.0-preview.7`, `isPrerelease: true`, target `1ab5dba…` |
| nuget.org availability | `https://api.nuget.org/v3-flatcontainer/minigrafsharp/0.1.0-preview.7/…` serves the package (index now lists preview.3–preview.7) |

## 3. Independent reconciliation (D14)

Independently downloaded from nuget.org (not via the workflow) into the
commission workspace (`published-preview7/minigrafsharp.0.1.0-preview.7.nupkg`)
and compared entry-by-entry (`recon-successor-vs-published.csv`,
`recon-sealedcandidate-vs-published.csv`):

| Comparison | Result |
|---|---|
| Published (nuget.org) whole-file SHA-256 | `9F5153818E4F97A7730B69329120933041C2E7E2F5C4A189C659C5DA125912F2` |
| Sealed successor whole-file SHA-256 | `99E3572FF1CEED20701EDFF5C28E80ED26B79279F56F8F85DD5CDDDD3AB807B1` |
| Published vs sealed successor, entry level | **42 entries, 41 identical, 1 differing: `.signature.p7s`** — the sole difference is NuGet repository signing, exactly as expected and accounted separately per the commission |
| Published vs original sealed candidate (`5CA3D5EB…`), entry level | 36 identical / 6 differing — precisely the successor's documented delta (notices + nuspec + rebuilt managed assemblies) plus `.signature.p7s` |
| All six native runtime entries | identical to published preview.6 and to the sealed candidate (byte-for-byte) |
| `NOTICE` in published payload | pinned baseline v2.0.12 ✓; no stale v2.0.5 ✓; Zig runtime reference present ✓ |
| `THIRD-PARTY-NOTICES.txt` in published payload | v2.0.12 ✓; Zig runtime components (MIT) section present ✓; LLVM libunwind (Apache-2.0 WITH LLVM-exception) section present ✓; pinned toolchain-wheel SHA-256 `EA6CC5D8…` present ✓ |
| Repository signature | `.signature.p7s` present (NuGet repository signing) ✓ |

**Conclusion:** the published payload matches the qualified successor exactly
(aside from repository signing); the published license/attribution content is
complete. Publication integrity is established by the workflow receipt
*plus* this independent reconciliation — the workflow success alone was not
treated as sufficient.

## 4. Package identities (final)

| Artifact | SHA-256 | State |
|---|---|---|
| Sealed original candidate `0.1.0-preview.7` @ `0333228…` | `5CA3D5EB70FC5E6C07937967D57DD8BCD3FFF1D326D814865755812FA3E9F6E0` | preserved, never published, historical evidence |
| Sealed corrective successor @ `1ab5dba…` | `99E3572FF1CEED20701EDFF5C28E80ED26B79279F56F8F85DD5CDDDD3AB807B1` | qualified; the artifact published |
| Published on nuget.org (repository-signed form of the successor) | `9F5153818E4F97A7730B69329120933041C2E7E2F5C4A189C659C5DA125912F2` | live, reconciled |
