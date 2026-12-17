# Track A - Stable baseline upgrade record (v2.0.7 -> v2.0.12)

Commission: `MINIGRAFSHARP-UPSTREAM-ALIGNMENT-AND-STORAGE-QUALIFICATION-01`
Branch: `commission/minigrafsharp-upstream-alignment-and-storage-qualification-01`
Baseline parent: `55d9126d4571c1c48c201facfe976030399dd2b0`

## 1. Commits

| Commit | Subject | Content |
|---|---|---|
| `aa9db19` | Track A: align pinned Minigraf/minigraf-c baseline to v2.0.12 and requalify win-x64 | pin refresh, shim crate pin/identity, managed version constants/strings, package version `0.1.0-preview.6`, tests updated for v2.0.12, win-x64 local qualification |
| `5dad5d0` | Track A: bind v2.0.12 CI hashes, extend storage probes, update docs for 0.1.0-preview.6 candidate | Linux/macOS qualification hashes, Q14/Q15 and explicit-tx #477 probes, docs, CHANGELOG |
| evidence/final commit(s) | Evidence package, provenance pin correction, test-quality artifacts, independent review, terminal report | docs/evidence, docs/release-review-0.1.0-preview.6.md, docs/verification.md addendum, native/upstream.json win-x64 shim hash bound to packaged artifact (see section 6) |

No v3 code, format, API or refactoring is present on this branch. Track B files live only on `track-b/minigraf-v3-feasibility` (reports 16-19 are also stored in the commission evidence directory for completeness).

## 2. Upstream pin changes

| Artifact | Baseline (v2.0.7) | Track A (v2.0.12) |
|---|---|---|
| Minigraf core | `v2.0.7`, commit `2d2e5d75f28e91d61be9f293de895e2271e62a29` | `v2.0.12`, commit `8ef9d46c6b3d0023cea7a9a4613f20032d484866` |
| minigraf-c | `v2.0.7`, commit `4b598c043777be51163d3a1f309e7398d060da5d` | `v2.0.12`, commit `cabe69ad73b523cc1cba29ed1186d773d4c6768b` |
| crates.io `minigraf` tarball | v2.0.7 | 1,516,885 bytes SHA-256 `C65A2FFAA48374088F02C4D2824EF50B9D5F8705D35A28611674B385B17B290B` |
| C header `minigraf.h` | 1,297 bytes `8603C074...` | **unchanged**, 1,297 bytes `8603C0745EDE143BC9C231E2812E7BCDC2E9B37186CF3E99E8E8F9AE442ADE7D` |
| Release assets (5 RIDs) | v2.0.7 hashes | refreshed hashes for windows-x86_64, linux-x86_64, linux-aarch64, macos-universal2 (doc 13) |
| Shim crate pin | `minigraf = "=2.0.7"` | `minigraf = "=2.0.12"`, `Cargo.lock` refreshed |
| Shim identity | ABI `0.1.0`, source revision `1`, core `2.0.7` | ABI `0.1.0` (unchanged), source revision `2`, core `2.0.12` / `8ef9d46c...` |
| Shim header | 22 exports, 6,745 bytes `38B7FEE0...` | **unchanged** (`cbindgen 0.29.4`, byte-identical) |
| Managed package version | `0.1.0-preview.5` | `0.1.0-preview.6` |

## 3. Source changes (no managed API or behavior logic change)

`git diff 55d9126..5dad5d0 -- src` touches 10 files, 16 insertions / 16 deletions, all version/provenance metadata or comments except the package version:

- `MinigrafSharp.csproj`: `<Version>0.1.0-preview.5</Version>` -> `0.1.0-preview.6`.
- `Native/NativeLoader.cs`: pinned core version `2.0.12`, core commit `8ef9d46c...`, minigraf-c version `2.0.12`, minigraf-c commit `cabe69ad...`.
- `Native/ShimNativeLoader.cs`: pinned shim source revision `2`, core version `2.0.12`, core commit `8ef9d46c...`; shim ABI stays `0.1.0`.
- `MinigrafDatabase.cs`: open-failure diagnostic strings name `minigraf-c v2.0.12` instead of v2.0.7.
- XML doc comments in `Interop/NativeMethods.cs`, `MinigrafExceptions.cs`, `MinigrafNativeErrorCategory.cs`, `MinigrafOpenOptions.cs`, `MinigrafSyncMode.cs`, `Results/MinigrafResultDecoder.cs` updated to v2.0.12.

No public type, member, signature, exception type, result shape or shim export changed. Managed public surface remains the frozen 24 types.

## 4. Shim changes

- `native/shim/Cargo.toml` / `Cargo.lock`: `minigraf = "=2.0.12"`.
- `native/shim/identity.json`: source revision 2, core version/commit updated (composed into the identity token by `build.rs` from `identity.json` + `native/upstream.json`).
- `native/shim/src/lib.rs`: version reference in diagnostics/comments updated; no export signature or behavior change.
- `native/shim/tests/characterization.rs`: 16 characterization probes retained and updated for the 2.0.12 identity/version gates.
- Generated shim header unchanged; shim ABI remains `0.1.0`.

## 5. Test and documentation changes

- `tests/MinigrafSharp.PreparedQualificationTests`: updated expectation for the upstream #734 behavior change (`INT-001` when preparing/executing prepared queries inside an active write transaction).
- `tests/MinigrafSharp.QualificationTests`: version gates updated to 2.0.12; Q14 (newer graph + older stale WAL) and Q15 (cross-process single-writer refusal + lock release after holder kill) added in `5dad5d0`.
- `tests/MinigrafSharp.TransactionQualificationTests`: explicit-write-transaction retract/re-assert probe pinning #477; new transaction refusal expectation as applicable.
- `tests/MinigrafSharp.RuntimeIdentityQualificationTests`: expected identity values 2.0.12 / source revision 2.
- `tests/MinigrafSharp.IntegratedQualificationTests`: version/identity expectations.
- Docs updated: `README.md`, `CHANGELOG.md`, `docs/compatibility.md`, `docs/v2-qualification.md`, `docs/native-boundary.md`, `docs/error-reference.md`, `docs/hardening.md`, `docs/packaging.md`; release review and verification addendum added in the evidence commit.
- Test weakening check: no check removed; checks only added or re-pinned to the new upstream values. Extended harness counts increased (QualificationTests 53 -> 60 checks; TransactionQualificationTests 19 -> 20 checks).

## 6. Native artifact qualification and provenance pin correction

- Final qualification CI run: **https://github.com/jenolaszlo-sketch/minigraf-sharp/actions/runs/50152606332** on `5dad5d0d43b1268857f29e9109cfdc09ab09f92a`, 11/11 jobs `success` (format, dist win-x64/linux-x64/osx-arm64, pack, consume x6). Metadata: `logs/ci/ci-run-50152606332.json`.
- Candidate package built by that run's `pack` job from its own `dist` artifacts: `MinigrafSharp.0.1.0-preview.6.nupkg`, 6,924,443 bytes, SHA-256 `C611ABD905F4386DFCF49149E351712D6F151F739DFA02746AE4E18C4CAA58F1` (nuspec `repository commit="5dad5d0..."`).
- `eng/Verify-Package.ps1` against the run's staging artifacts passed all checks (`logs/ci/verify-package-final.log`); `eng/Verify-NativeStaging.ps1` passed all three RIDs (`logs/ci/verify-staging-final.log`).
- **Reproducibility observation:** the win-x64 shim binary is not byte-reproducible across CI runs. The `aa9db19` run (`50149647879`) produced `minigrafsharp_shim.dll` SHA-256 `3FC3A2DE77273F8CEB2A0FC32A744C4F321031A4960DA78FAF58EC987F2947C6`; the final `5dad5d0` run produced 2,361,856-byte `minigrafsharp_shim.dll` SHA-256 `FE3E52C951DBA35A1868523FC2A208B389382F9999EDF7FC6932A787982DEFC1`. Exactly 24 bytes differ: 2 changed bytes at PE `TimeDateStamp` (file offset 0x108), three 2-byte debug-directory timestamp fields (offsets 0x1EA3B4, 0x1EA3D0, 0x1EA3EC), and a 16-byte debug identifier (offsets 0x1EA538-0x1EA547). Source, pin, manifest fields and toolchain (`rustc/cargo 1.100.1`, cbindgen 0.29.4) are identical. Linux-x64 and osx-arm64 shim hashes and all official engine hashes are identical between both runs.
- Because the earlier `native/upstream.json` pinned the superseded `3FC3A2DE...` win-x64 shim while the candidate package contains `FE3E52C9...`, the evidence commit updates the win-x64 shim pin to `FE3E52C951DBA35A1868523FC2A208B389382F9999EDF7FC6932A787982DEFC1` so the recorded provenance matches the exact packaged payload. The candidate package itself is unchanged. If the owner later repacks or rebuilds on a different run, the new win-x64 shim hash must be re-bound and verified before publication.

## 7. Phase C gate result

Stable v2.0.12 pinned; C ABI unchanged; shim ABI unchanged; managed API unchanged; all three RIDs rebuilt through the qualified pipeline and CI-qualified; exact payloads verified; no v3 refactoring mixed in.
