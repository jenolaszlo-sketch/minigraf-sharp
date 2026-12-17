# Independent review and disposition - Phase I

Commission: `MINIGRAFSHARP-UPSTREAM-ALIGNMENT-AND-STORAGE-QUALIFICATION-01`
Reviewer: fresh context review of all evidence under `docs/evidence/MINIGRAFSHARP-UPSTREAM-ALIGNMENT-AND-STORAGE-QUALIFICATION-01/`, repository docs, CI artifacts, and Track B branch `track-b/minigraf-v3-feasibility`. Review date: 2026-12-17.

## Verdict: PASS WITH FINDINGS

The commission delivers a complete, honest qualification package for MinigrafSharp 0.1.0-preview.6 (Minigraf 2.0.12 / format v7). All mandatory test-quality artifacts are present. Storage limitations are disclosed rather than hidden. Policy Store admission is correctly withheld. Track B experimental work is isolated. Two findings require disposition (one MINOR, one OBSERVATION); no BLOCKER or MAJOR findings.

## Findings

### R-01: Provenance pin correction commit creates a documented mismatch between the evidence commit and the CI run that produced the candidate package [MINOR]

**Evidence:** `native/upstream.json` at `5dad5d0` pins win-x64 shim `3FC3A2DE...`; the candidate nupkg (from CI run 50152606332 on `5dad5d0`) contains `FE3E52C9...`. The evidence commit(s) update `native/upstream.json` to the packaged hash.

**Issue:** The final evidence commit (which contains the updated pin) has a different Git HEAD than the CI run that built the qualified package. `publish.yml` validates a green CI run for its own commit; if the owner merges the evidence commit to `main` and runs publish, the new CI run will produce a different win-x64 shim hash (non-reproducible) and nupkg hash. The evidence package correctly documents this (docs 04, 10, 13, 15, verification addendum), but the gap between "qualified run HEAD" and "evidence commit HEAD" must be acknowledged in any publication flow.

**Disposition:** Accept with documentation. No code change required. The release review (doc 10) explicitly states: "A later rebuild changes this hash and the package hash; publication must re-verify and re-bind, never reuse this hash for a different artifact." The owner must finalize a release metadata commit, let CI build/verify its own package, bind the new win-x64 shim hash in provenance, and publish that exact run's artifact. This is a process note, not a defect.

### R-02: "Zero-length file opens as empty database" status in docs 05/06/14 uses "fail-open" correctly but one phrasing in doc 05 table row P07 says "PARTIAL" for truncations/all-zero + "NOT-SATISFIED" for zero-length; the table status column would benefit from explicit per-row status values rather than a combined cell [OBSERVATION]

**Evidence:** Doc 05 table row P07: "PARTIAL: truncations/all-zero FAIL-CLOSED; zero-length NOT-SATISFIED (upstream limitation)". Doc 06 correctly separates zero-length as "NOT-SATISFIED (upstream limitation, fail-open)" and truncations/all-zero as "FAIL-CLOSED". Doc 14 tables L01 and truncations separately.

**Issue:** The combined status in doc 05 P07 is technically accurate but could be misread as "P07 is partially satisfied overall" rather than "P07 has two distinct sub-behaviors with different statuses". No factual error.

**Disposition:** Accept as written. The other docs separate them clearly. No remediation needed; this is a cosmetic observation for future contract clarity.

## Challenge area verification

### 1. Unsupported durability claims
- **Verified**: All durability claims are explicitly bounded to process-kill evidence. Docs 05 (status vocabulary), 06 (process kill vs power loss section), 14 (explicit non-claims), 10 (release review), and verification addendum all state: "Process kill only; no power-loss test was performed; no power-loss durability claim." P04/P05/P06 statuses are SATISFIED-BOUNDED or SATISFIED-BOUNDED (data-loss boundary). No claim is upgraded from process kill to power loss.

### 2. Findings marked resolved without evidence
- **Verified**: No upstream issue is claimed fixed. Docs 03/06/14 list all six upstream issues (#287/#371, #374, #435/#374, #477, #535) as "open upstream defect/limitation" with reproduced evidence. Track B doc 16 explicitly says "Upstream fix claims were treated only as hypotheses until observed in the actual v3 binary" and tables show v2 still defective, v3 probed fixed. Mutation fixture gap is investigated in MUTATION_REPORT.md and accepted with disposition in MUTATION_SURVIVOR_REGISTER.md. Provenance pin correction is documented as a reproducibility observation, not a "fix".

### 3. Assumption-only tests
- **Verified**: All checks assert semantic outcomes. NC-06 (zero-length fail-open) is recorded as "CONFIRMED LIMITATION" not PASS. Consumer C10 logs "PASS C10 #535 old graph + newer WAL recorded (v2.0.12 must be assessed for silent accept)" - the PASS means the observation was recorded, and the defect is documented. No test asserts `true` or `NotNull` without validation. The 375 checks/TFM include explicit negative assertions (refusal codes, exception types, row counts, identity tokens).

### 4. Process kill vs power loss distinction
- **Verified**: Maintained consistently across docs 05, 06, 14, 10, 15, 18, verification addendum. The vocabulary table in doc 05 defines "SATISFIED-BOUNDED" = "verified only inside stated envelope (for example process kill, bounded loop, host-local fault injection); do not generalize beyond it". Doc 06 section 4: "Demonstrated: abrupt process termination... NOT demonstrated / NOT claimed: physical power loss..." Doc 14: "No power-loss durability claim. All crash evidence is process kill."

### 5. Native temporal history vs CDC claims (doc 19)
- **Verified**: Doc 19 explicitly distinguishes four concepts and rates Minigraf v3 primitives: historical state query = Yes; change enumeration = Partial (fact_log enumerates committed facts including retractions, but no subscription/offset/ack); durable committed history = Partial (torn WAL silently cut); authoritative recovered-history evidence = No. Recommendation: "Do not implement a separate CDC layer... Treat v3 as providing historical state queries and change enumeration, not authoritative CDC/durable recovered-history feed." No conflation.

### 6. Policy Store readiness from generic tests
- **Verified**: Doc 09 verdict is WITHHELD. It lists requirement groups: R1/R2/R5-R8/R11/R13-R16 satisfied; R3/R4 (engine not satisfied, compensations mandatory); R9/R10 (mandatory compensation); R12 (not satisfied by engine, critical, compensated only by R9/R10 with residual risk). The isolated consumer fixture exercises E4-E11/R1-R16 against the packed candidate, not generic tests. Doc 08 maps every requirement to evidence. Admission is correctly withheld with conditional path documented.

### 7. Provenance/hash consistency
- **Verified**: Cross-checked docs 04/10/11/13/15 against `logs/ci/artifact-hashes.txt` and actual artifacts in `D:\temp\MINIGRAFSHARP-UPSTREAM-ALIGN-01\ci-final\staging-root\`. All hashes match. Win-x64 shim pin updated in `native/upstream.json` to match the packaged artifact (`FE3E52C9...`). The earlier run `50149647879` hash (`3FC3A2DE...`) is gone from `upstream.json`. Evidence commit(s) bind the packaged hash. No inconsistency found.

### 8. Mutation/testing governance
- **Verified**: MUTATION_REPORT.md accurately reflects Stryker output (1,197 created, 834 mutate filter, 92 CompileError, 106 NoCoverage, 58 Ignored, 107 tested, 49 killed, 58 survived, 23.00% score). Changed executable lines: `MinigrafDatabase.cs` L70 killed; L36 NoCoverage (unreachable without fault injection). No changed behavioral logic survived. Survivor register classifies all 58 survivors as pre-existing code outside the commission diff. Test inventory ledger matches 375 PASS/TFM on win-x64 (extended logs) and CI 11/11 green. No test weakening (version gates re-pinned, probes added). Negative controls NC-01..NC-08 executed and detected.

### 9. Scope/discipline
- **Verified**: No v3 code on Track A branch. `experiments/v3` exists only on `track-b/minigraf-v3-feasibility`. ROADMAP.md remains uncommitted (working tree only, never staged). No Policy Store file modified (read-only inspection). Deliverables 01-19 present on commission branch; 16-19 copied from Track B for completeness; Track B experiments remain branch-only. `native/upstream.json` updated to packaged win-x64 shim hash. `docs/compatibility.md`, `docs/v2-qualification.md` updated with final CI run ID and precise zero-length/truncation behavior. `docs/verification.md` appended with qualification record. `docs/release-review-0.1.0-preview.6.md` created.

### 10. Factual errors / contradictions
- **Verified**: No factual errors found in cross-referenced evidence. Internal consistency maintained across all 22 deliverables + 4 test-quality artifacts. The Track B docs correctly disclaim experimental/unreleasable status. The candidate version `0.1.0-preview.6` is correctly unpublished with owner review pending. No claim of Policy Store admission.

## Summary of dispositions

| Finding | Severity | Disposition | Action |
|---|---|---|---|
| R-01 Provenance pin vs qualified run HEAD mismatch | MINOR | Accepted with documentation | No code change; release flow documented |
| R-02 Doc 05 P07 combined status cell | OBSERVATION | Accepted as written | Cosmetic only |

**No BLOCKER or MAJOR findings.** The qualification package meets the commission's evidence and governance standards. Proceed to terminal report and owner review boundary.
