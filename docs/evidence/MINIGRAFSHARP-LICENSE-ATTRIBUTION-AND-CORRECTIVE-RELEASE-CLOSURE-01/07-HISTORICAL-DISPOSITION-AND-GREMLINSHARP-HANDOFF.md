# 07 - Historical Package Disposition and GremlinSharp Integration Handoff

Commission: `MINIGRAFSHARP-LICENSE-ATTRIBUTION-AND-CORRECTIVE-RELEASE-CLOSURE-01`
Date: 2026-12-21
Deliverables: D15, D16

## 1. Historical attribution defect (D15)

Verified against the published packages (doc 01 §4):

| Version | NOTICE pinned baseline (actual upstream used) | THIRD-PARTY-NOTICES | Zig attribution |
|---|---|---|---|
| 0.1.0-preview.5 | v2.0.5 (actual: v2.0.5) | absent | absent (not required: preview.5's engine pre-dates the v2.0.12 zigbuild link — its notice error was the missing/incorrect *versions*, not Zig) |
| 0.1.0-preview.6 | **v2.0.5 (actual: v2.0.12) — stale** | absent | absent — and **required**: preview.6 shipped the v2.0.12 linux-x64 engine binary, which incorporates Zig 0.17.1 runtime code (doc 02) |
| 0.1.0-preview.7 (candidate/successor) | v2.0.12 ✓ | present ✓ | corrected by this commission |

The material defect in preview.6 is twofold: (a) the NOTICE declares a
v2.0.5 baseline while shipping v2.0.12 binaries (misleading provenance), and
(b) the Apache-2.0-WITH-LLVM-exception and MIT notices for the Zig-provided
runtime code statically incorporated in its linux-x64 engine binary are
missing. Preview.5's defect is limited to (a)-type staleness relative to its
own (v2.0.5) payload.

## 2. Owner recommendation (D15)

1. **Corrective release notes: sufficient for preview.5.** Its attribution
   was factually consistent with its own payload (v2.0.5 baseline, v2.0.5
   binaries); no license notice is missing. No action beyond the preview.7
   release notes mentioning the correction history.
2. **Preview.6: recommend *not* unlisting.** NuGet unlisting removes the
   version from search/list while leaving it installable via exact version —
   it breaks existing consumers' restore flows that pin the version, without
   removing the package. The defect is an incomplete notice, not a
   functionality or security defect; license-compliance risk is mitigated by
   the corrective release (preview.7) whose release notes and CHANGELOG
   explicitly identify preview.6's attribution gap. Recommended alternative
   to unlisting: **NuGet deprecation with reason "Legacy"** on preview.6
   pointing to preview.7 (non-destructive, reversible, keeps consumers
   informed), plus the corrected GitHub release notes (the existing
   preview.6 GitHub release notes contain the stale "v2.0.7" sentence from
   `verify-published.yml`; a release-notes edit is cosmetic and
   owner-optional).
3. **Upstream notification: optional, courtesy-level.** Project Minigraf's
   release pipeline (v2.0.12) statically incorporates Zig runtime code
   without shipping those notices in its release archives; informing
   upstream is good practice and costs nothing. Not a blocker for this
   release.
4. **Downstream notification: handled by this release.** The corrective
   release notes should state plainly that preview.5/preview.6 carried
   incomplete/stale attribution and that preview.7 supersedes them.
5. **Existing consumers:** no functional or storage-format impact; the
   native payloads of preview.6 and preview.7 are byte-identical (doc 01
   §5). Consumers may continue on preview.6 without functional risk; they
   should move to preview.7 for correct attribution.
6. **Do not** retroactively claim preview.5/preview.6 are "corrected" by
   publishing preview.7 — they remain as published; preview.7 is the
   corrective vehicle. No unlisting/deprecation is executed without explicit
   owner authorization.

## 3. GremlinSharp integration handoff (D16)

Scope note: the GremlinSharp provider suite remains outside this commission;
nothing in GremlinSharp was modified and no GremlinSharp compatibility
certification is made — only the MiniGrafSharp-side handoff facts are
refreshed.

| Field | Value |
|---|---|
| Admitted package | `MinigrafSharp` `0.1.0-preview.7` (successor build; exact SHA-256 in doc 04/06) |
| Upstream provenance | Minigraf core v2.0.12 (`8ef9d46c`), minigraf-c v2.0.12 (`cabe69ad`); official linux-x64 engine binary linked by Zig 0.17.1/cargo-zigbuild 0.24.1 (glibc 2.17 floor); shims built by rustc 1.100.1 |
| Native equivalence | All six native binaries byte-identical to published preview.6 (doc 01 §5); shim chain of custody staged-manifest → package entry verified |
| Managed equivalence | Managed XML docs byte-identical to preview.6; assemblies rebuilt with unchanged sources — identity, public API surface and IL equivalence established by the predecessor commission and re-qualified by the successor's own CI (6 consume jobs + 3 NativeAOT) |
| Attribution | Now complete for the distributed payload: Rust crates + Rust project/std + upstream engine/shim (MIT route) + Zig runtime (LLVM libunwind Apache-2.0 WITH LLVM-exception; Zig compiler-rt MIT) |
| Published identity | If publication has occurred: see doc 06; otherwise pending — update this row from doc 06 before consuming |
| Recommended dependency update | GremlinSharp should depend on `MinigrafSharp >= 0.1.0-preview.7` (exact pin recommended for the preview line), retaining its existing provider-side storage compensations for the documented upstream limitations L01–L07 |
| Required downstream qualification (unchanged obligations) | (1) provider regression suite on the admitted version across the RIDs GremlinSharp ships; (2) integration qualification on real Minigraf storage including the v2.0.12 `INT-001` prepared-in-write-tx behavior and explicit-tx retract/re-assert (#477) probe; (3) attribution redistribution check in GremlinSharp's own packaging (it redistributes or links MinigrafSharp's native payload — the same notice obligations apply transitively); (4) NativeAOT qualification if GremlinSharp ships AOT targets |

## 4. Parking readiness (informal, formalized in doc 09)

With attribution resolved, the artifact qualified, and publication either
completed or explicitly withheld by the owner, MiniGrafSharp can be parked
(no further development cycles required). Reactivation triggers remain those
recorded in the predecessor's maintenance register (upstream version bumps,
storage limitation fixes, consumer demand).
