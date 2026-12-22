# 09 - Owner Authorization Checkpoint and Final Owner Report

Commission: `MINIGRAFSHARP-LICENSE-ATTRIBUTION-AND-CORRECTIVE-RELEASE-CLOSURE-01`
Date: 2026-12-21/22
Deliverables: D12, D18

## 1. Owner authorization checkpoint (D12)

Presented to the owner **before** any merge, tag, publication, or historical
package modification:

### 1.1 Final attribution determination

**Z2 — additional attribution required** (doc 03): the distributed linux-x64
engine binary statically incorporates Zig 0.17.1 runtime code (LLVM libunwind
— established; compiler-rt builtins — toolchain-linked) requiring
Apache-2.0 WITH LLVM-exception and MIT notices that the sealed candidate
lacks.

### 1.2 Governing source revision

Successor revision `1ab5dba431cfd95938dbb2ff7634c725035ff2b7` on branch
`commission/minigrafsharp-license-notice-and-packaging-correction-01`
(commits `0e9fd65` attribution + `1ab5dba` release-workflow correction, both
on top of the governing candidate `0333228…`).

### 1.3 Package version and SHA-256

- Version: `0.1.0-preview.7` (retained from the sealed candidate, documented)
- Sealed (preserved, unpublished) candidate: SHA-256
  `5CA3D5EB…` (doc 01 §3) — **cannot** be published by the existing workflow
  (doc 04 §2) and lacks required attribution.
- Corrective successor: SHA-256 recorded in doc 04 §3 after sealing.

### 1.4 Qualification status

Successor CI run (11/11 full-matrix, staging reuse, package verifier,
6 consumers + NativeAOT) — see doc 04 §3. Predecessor qualifications carried
forward per doc 04 §2.

### 1.5 Proposed workflow and artifact source

- Artifact source: the successor CI run's `nupkg` artifact (never rebuilt by
  `publish.yml`); publish dispatch from `main` at the successor SHA.
- Workflow: existing `publish.yml` (OIDC, 11-job gate, package verifier) +
  `verify-published.yml` (public-feed consumers, tag, pre-release). One
  minimal `ci.yml` correction (staging reuse on main) already applied in
  `1ab5dba`; no security controls weakened.

### 1.6 Proposed canonical integration and tag strategy

1. Fast-forward `main` to `1ab5dba…` (no merge commit; linear history).
2. Green CI push run on `main` at that SHA.
3. Dispatch `publish.yml` on `main`; then `verify-published.yml` creates tag
   `v0.1.0-preview.7` at `1ab5dba…` and the GitHub pre-release (idempotent).

### 1.7 Remaining limitations

- Per-symbol enumeration of the incorporated Zig compiler-rt subset is not
  possible from the stripped binary; attribution covers the toolchain build
  (documented convention, mirroring the Rust vendor-inventory approach).
- Managed assemblies are rebuilt per CI run (identical sources); byte-level
  identity across runs is not claimed — identity/signature/IL equivalence is.
- The macOS job of the first successor CI run was cancelled by runner
  infrastructure (no logs); re-run completed the qualification (doc 04 §3).
- preview.5/preview.6 on nuget.org remain as published (with their stale
  attribution) until/unless the owner authorizes deprecation (doc 07 §2).

### 1.8 Exact actions requiring owner approval

1. **Merge** — fast-forward `main` to `1ab5dba431cfd95938dbb2ff7634c725035ff2b7`
   and push.
2. **Publish** — dispatch `publish.yml` on `main` after the main CI run is
   green, publishing `MinigrafSharp 0.1.0-preview.7` (successor SHA-256) to
   nuget.org via the trusted-publishing workflow.
3. **Tag** — allow `verify-published.yml` to create `v0.1.0-preview.7` and the
   GitHub pre-release after post-publication consumers pass (automatic; noted
   for completeness).
4. **Not requested / deferred**: NuGet deprecation of preview.6, GitHub
   release-notes edit for preview.6, upstream notification — recommended in
   doc 07 §2, executed only on separate owner instruction.

**Owner decision:** **AUTHORIZED — merge + publish + tag** (explicit selection
"Authorize merge + publish", owner checkpoint answered 2026-12-22; session
record: this commission's D12 question and response). Execution: fast-forward
`main` to `1ab5dba…`, dispatch `publish.yml` on `main`, permit
`verify-published.yml` to create `v0.1.0-preview.7` and the GitHub
pre-release. Deferred items (doc 07 §2) remain unexecuted.

## 2. Final owner report (D18)

Date: 2026-12-22. Commission:
`MINIGRAFSHARP-LICENSE-ATTRIBUTION-AND-CORRECTIVE-RELEASE-CLOSURE-01`.

1. **Does Zig-provided runtime or CRT code participate in the distributed
   Linux binaries?** Yes — established. The distributed linux-x64
   `libminigraf.so` (official minigraf-c v2.0.12 binary, linked upstream with
   Zig 0.17.1 via cargo-zigbuild 0.24.1) statically incorporates Zig-provided
   runtime code: the LLVM libunwind implementation (conclusive inference:
   full `.eh_frame` machinery, zero `_Unwind_*` imports/relocations, no
   `libgcc_s` dependency, zig clang/LLD 22.1.8 `.comment`) and on-demand
   compiler-rt builtins (toolchain-linked; per-symbol set not enumerable from
   the stripped binary). The owned shim and the macOS/Windows engine binaries
   contain no Zig code. No glibc or CRT *code* is incorporated (dynamic
   system libraries via Zig stubs; glibc 2.17 symbol floor).
2. **Are additional attribution obligations applicable?** Yes (determination
   **Z2**): Apache-2.0 WITH LLVM-exception (LLVM libunwind) and MIT (Zig
   project / compiler-rt) notices were required and are now included in the
   published package. The Rust, crate, and upstream engine/shim attributions
   were already correct.
3. **Is the original sealed preview.7 candidate preserved?** Yes — untouched,
   SHA-256 `5CA3D5EB…F6E0` at source revision `0333228…`, never published,
   retained as historical evidence in the commission workspace with its
   verification record (doc 01 §3).
4. **If not, what changed and why?** N/A for the sealed candidate. A
   separately identified **corrective successor** was produced (same version
   `0.1.0-preview.7`, explicitly documented) because the sealed candidate
   lacked the required Zig attribution and could not be published by the
   existing main-only workflow. The successor changed only: Zig attribution
   content (THIRD-PARTY-NOTICES.txt, NOTICE), the release-workflow staging
   reuse for main + release-notes baseline fix, the nuspec repository commit,
   and the rebuilt managed assemblies. All six native binaries, all 23
   LICENSES files, LICENSE, README and the managed XML docs are byte-identical
   to the sealed candidate (doc 04 §4).
5. **What is the exact governing artifact identity?** The published package:
   `MinigrafSharp 0.1.0-preview.7`, source revision
   `1ab5dba431cfd95938dbb2ff7634c725035ff2b7` (tag `v0.1.0-preview.7`),
   pre-signing SHA-256 `99E3572FF1CEED20701EDFF5C28E80ED26B79279F56F8F85DD5CDDDD3AB807B1`,
   published (repository-signed) SHA-256
   `9F5153818E4F97A7730B69329120933041C2E7E2F5C4A189C659C5DA125912F2`.
6. **Which predecessor qualifications remain admissible?** Storage
   qualification (L01–L07 bounded), mutation and negative-control dispositions,
   and the managed identity/API/IL-equivalence evidence carry forward
   unchanged (no managed or native source changes since). The successor's own
   full-matrix CI, package verification, consumer matrix (6×, public feed) and
   NativeAOT qualifications were re-executed fresh (runs 50914208585,
   51019649989, 51041153163).
7. **Can the exact qualified package enter the publication workflow?** It
   did. The exact-artifact path required the documented minimal `ci.yml`
   correction (release run on `main` reuses the fail-closed qualified
   staging); `publish.yml` downloaded the package from the validated main CI
   run and never rebuilt it.
8. **Was publication explicitly authorized?** Yes — owner checkpoint answered
   "Authorize merge + publish" (2026-12-22), recorded in doc 09 §1.8.
9. **Does the published package match the qualified payload?** Yes —
   entry-level reconciliation: 41/42 entries identical to the sealed
   successor; the single difference is `.signature.p7s` (NuGet repository
   signing), accounted separately as expected. Attribution content verified
   in the published payload (doc 06 §3).
10. **What action is recommended for preview.5 and preview.6?** Do not
    unlist. preview.5 needs nothing beyond the corrective release notes.
    preview.6: recommend NuGet deprecation ("Legacy", pointing to
    preview.7) and an optional cosmetic GitHub release-notes edit; upstream
    notification to Project Minigraf about the unshipped Zig runtime notices
    is a courtesy recommendation. All deferred pending separate owner
    instruction; nothing was modified (doc 07 §2).
11. **Is the GremlinSharp dependency handoff ready?** Yes — refreshed in doc
    07 §3 with the admitted version, provenance, equivalence evidence and
    required downstream qualification list. GremlinSharp itself was not
    modified and its compatibility is not certified here.
12. **Can MiniGrafSharp be safely parked?** Yes. Attribution is resolved and
    published, artifact integrity is reconciled, and no development cycles
    remain in scope. Reactivation triggers remain those of the predecessor
    maintenance register (upstream bumps, storage-limitation fixes, consumer
    demand).

### Terminal disposition

**A — Corrective release closure established.**

- Repository: `jenolaszlo-sketch/minigraf-sharp`, canonical checkout
  `C:\Users\Laszlos\source\repos\minigraf-sharp`.
- Branch state: `main` = `1ab5dba…` (fast-forwarded, published release
  commit, tagged `v0.1.0-preview.7`); commission branch
  `commission/minigrafsharp-license-notice-and-packaging-correction-01` =
  `f4c1e70…` (evidence commits ahead of the release commit; the evidence
  commit is documentation-only and was deliberately excluded from the release
  tag). No worktrees created; no destructive Git operations; historical
  packages and listings untouched.
- Governing revision: `1ab5dba431cfd95938dbb2ff7634c725035ff2b7`.
- Package identity: see §2 item 5 above; identities table in doc 06 §4.
- Evidence locations:
  `docs/evidence/MINIGRAFSHARP-LICENSE-ATTRIBUTION-AND-CORRECTIVE-RELEASE-CLOSURE-01/`
  (docs 01–09, this directory) and workspace
  `D:\temp\MINIGRAFSHARP-LICENSE-ATTRIBUTION-CLOSURE-01\` (packages, upstream
  workflow/log captures, Zig 0.17.1 wheel + license extractions, ELF
  analysis scripts, reconciliation CSVs; manifest in doc 08).
- Remaining limitations: per-symbol enumeration of the incorporated Zig
  compiler-rt subset is not possible from the stripped binary (attribution
  covers the toolchain build, mirroring the Rust vendor-inventory convention);
  managed assemblies are rebuilt per CI run (IL-equivalence, not byte-identity
  across runs); PowerShell 7 is unavailable on this host so the workstation
  toolkit lifecycle tooling could not run (manual-convention registration
  documented in doc 08); deferred owner options in doc 07 §2 are open.
- Required owner action: none to close this commission. Optional, separate
  decisions: preview.6 deprecation, preview.6 GitHub release-notes edit,
  upstream notification.

**Recommendation: park MiniGrafSharp.** The objective was closure, not
another development cycle; attribution, publication and artifact integrity
are established, and the commission is sealed.
