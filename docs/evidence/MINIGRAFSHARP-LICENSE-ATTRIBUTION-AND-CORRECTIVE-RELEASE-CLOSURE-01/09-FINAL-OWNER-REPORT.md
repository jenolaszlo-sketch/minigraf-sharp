# 08 - Owner Authorization Checkpoint and Final Owner Report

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

**Owner decision:** TBD-AUTHORIZATION

## 2. Final owner report (D18)

TBD-FINAL-REPORT (completed at closure)
