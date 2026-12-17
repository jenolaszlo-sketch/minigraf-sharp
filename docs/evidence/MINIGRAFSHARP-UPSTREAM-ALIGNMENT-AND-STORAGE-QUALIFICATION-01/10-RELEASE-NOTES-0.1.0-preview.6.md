# Release notes - MinigrafSharp 0.1.0-preview.6 (unpublished candidate)

Status: **unpublished candidate, owner review pending.** The commission branch does not publish, merge, tag or dispatch any workflow. Publication remains an owner decision through the existing trusted-publishing pipeline.

## Summary

Pin-refresh and requalification release: the pinned upstream engine moves from Minigraf `v2.0.7` to `v2.0.12` (latest stable v2.x at the commission date, 2026-11-18). File format stays v7. The C ABI header is hash-identical to v2.0.5/v2.0.7. The owned shim ABI stays `0.1.0` (same 22 exports, same generated header); its declared `source_revision` moves 1 -> 2 because its identity token now reports core `2.0.12` / `8ef9d46c...`. The managed public API is unchanged (24 types).

## Changed

- Pinned Minigraf core and minigraf-c `v2.0.7` -> `v2.0.12` (core commit `8ef9d46c6b3d0023cea7a9a4613f20032d484866`, minigraf-c commit `cabe69ad73b523cc1cba29ed1186d773d4c6768b`).
- Upstream `minigraf.h`: 1,297 bytes SHA-256 `8603C0745EDE143BC9C231E2812E7BCDC2E9B37186CF3E99E8E8F9AE442ADE7D` (unchanged).
- Owned shim crate pin `minigraf = "=2.0.12"`, `Cargo.lock` refreshed; identity token now `{"shim_abi":"0.1.0","shim_source_revision":2,"core_version":"2.0.12","core_commit":"8ef9d46c6b3d0023cea7a9a4613f20032d484866"}`.
- Upstream v2.0.8-v2.0.12 data-integrity fixes adopted through the pin: #615/#617/#620/#625/#628/#633/#637 query integrity, #649 >4-element facts `PRS-108`, #661 pseudo-attributes in rules, #686 large tx WAL replay, #706 IEEE float constants, #679 prepared limit options, #744 keyword-ref equality, #750 zero float hashing, #734 structured `Internal`/`INT-001` for `checkpoint`/`prepare`/prepared execution inside an active write transaction, #894 browser-only IndexedDB handling.
- Observed managed behavior change: `MinigrafPreparedDatabase.Prepare` and prepared-query execution on the thread holding an active write transaction now throw structured `MinigrafExecutionException` with `Internal`/`INT-001` (upstream #734/v2.0.11). The transaction remains usable; prepared execution after rollback sees committed facts only; transactional Datalog reads unchanged.
- Runtime identity reports package version `0.1.0-preview.6`, shim ABI `0.1.0`, shim source revision `2`, core `2.0.12`.
- Tests: Q14 (newer graph + older WAL), Q15 (cross-process single-writer refusal/lock release), explicit write-transaction retract/re-assert probe (#477) added; existing checks re-pinned to 2.0.12 without removal.
- Documentation updated: `README.md`, `CHANGELOG.md`, `docs/compatibility.md`, `docs/v2-qualification.md`, `docs/native-boundary.md`, `docs/error-reference.md`, `docs/hardening.md`, `docs/packaging.md`, `docs/verification.md` (addendum), `docs/release-review-0.1.0-preview.6.md`.

## Package integrity

- Candidate: `MinigrafSharp.0.1.0-preview.6.nupkg`, 6,924,443 bytes, SHA-256 `C611ABD905F4386DFCF49149E351712D6F151F739DFA02746AE4E18C4CAA58F1`, built by CI run `50152606332` on commit `5dad5d0` from its own staging artifacts.
- Natives: win-x64 `minigraf.dll` `876C8BA4...A8B1AD` + `minigrafsharp_shim.dll` `FE3E52C9...F2DEFC1`; linux-x64 `libminigraf.so` `8F6AF9D6...F1AF0` + `libminigrafsharp_shim.so` `A5F06C33...CA801BC`; osx-arm64 `libminigraf.dylib` `8A8E653F...902736` + `libminigrafsharp_shim.dylib` `05FEF68C...16BDE4D`. Full hashes in doc 13.
- `eng/Verify-Package.ps1` and `eng/Verify-NativeStaging.ps1` pass; CI is green on all 11 jobs; isolated package consumer passes 23/23 on net8.0 and net10.0.

## Unchanged limits (still open on v2.0.12)

- `#371/#287` same-transaction multi-values: live view loses one value until checkpoint/reopen; split transactions required.
- `#477` retract + re-assert in one explicit write transaction commits retracted; Datalog retract+retransact works.
- `#435/#374` later valid-time window does not replace an earlier overlapping window.
- `#374` checkpoint/save is not crash-atomic upstream; bounded process-kill probes only, not power loss.
- `#535` old `.graph` + newer `.wal` accepted with silent intermediate-generation loss; newer graph + stale older WAL also accepted without refusal.
- Zero-length graph file opens as an empty database (fail-open); truncated non-empty and all-zero files fail closed.
- Torn WAL opens with checkpointed base and drops uncheckpointed tail.
- Rules are session-local; no live copy; single writer; `Synchronous.Normal` makes no crash-durability claim.
- `linux-arm64` and `osx-x64` remain unbuilt and unqualified.
- Physical power-loss durability is not claimed or tested.

## Upgrade notes

- No managed API change; source and binary compatible with `0.1.0-preview.5` for the documented surface.
- Existing v7 database files remain readable/writable (format unchanged). No migration step is needed.
- A prepared query executed while the same thread holds an active write transaction now fails with `Internal`/`INT-001`; this is upstream behavior and was previously allowed returning committed facts only.
- Consumers relying on engine behavior for window replacement, same-tx multi-values or mixed graph/WAL backups must keep the documented compensations.
