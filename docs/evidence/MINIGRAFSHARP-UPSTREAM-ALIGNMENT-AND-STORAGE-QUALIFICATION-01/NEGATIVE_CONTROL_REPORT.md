# Negative control report - MinigrafSharp 0.1.0-preview.6 commission

Commission: `MINIGRAFSHARP-UPSTREAM-ALIGNMENT-AND-STORAGE-QUALIFICATION-01`
Purpose: deliberate defects are introduced at each security/contract boundary and the verification capability must detect them (non-zero exit / structured refusal / failed verification check). Evidence logs are stored under `logs/quality/` and `logs/consumer/`.

## 1. Negative controls executed for this commission

| ID | Boundary | Deliberate defect injected | Expected detection | Observed result | Evidence |
|---|---|---|---|---|---|
| NC-01 | Native identity gate (owned shim ABI/provenance) | Replaced staged win-x64 shim (`0.1.0`/rev2/core 2.0.12) with the experimental v3.0.0-alpha shim (`core 3.0.0-alpha`, commit `4f822001...`) in a copy of the harness output | Managed loader refuses before any native call; non-zero exit with identity mismatch diagnostic | **DETECTED** - TransactionQualificationTests exit 1; diagnostic shows loaded token `{"shim_abi":"0.1.0","shim_source_revision":2,"core_version":"3.0.0-alpha","core_commit":"4f822001e4b0bd5cfbdf97d617663e57ae045007"}` vs pinned `2.0.12` / `8ef9d46c...` | `logs/quality/NC-01-identity-mismatch.log` |
| NC-02 | Package integrity / native provenance binding | Flipped a byte in `runtimes/win-x64/native/minigraf.dll` inside a copy of the candidate nupkg | `eng/Verify-Package.ps1` fails the pinned native SHA-256 check and exits non-zero | **DETECTED** - 1 check failed (`FAIL: win-x64 native SHA-256 matches pinned metadata`), exit 1 | `logs/quality/NC-02-tampered-package.log` |
| NC-03 | Staging qualification manifest / chain of custody | Tampered a staged shim hash in the win-x64 `minigrafsharp-shim.json` manifest | `eng/Verify-Package.ps1` fails staged-vs-manifest and package-vs-staged checks, exits non-zero | **DETECTED** - 2 checks failed, exit 1 | `logs/quality/NC-03-tampered-staging-manifest.log` |
| NC-04 | Consumer fail-closed manifest loader (generation + SHA-256) | Tampered the persisted graph file after computing the independent manifest (fixture C11) | Fixture loader rejects with `hash_or_size_mismatch`; intact file accepted | **DETECTED** - run logs show `PASS C11 E10 fail-closed manifest accepts intact and rejects tampered (hash_or_size_mismatch)` on net8.0 and net10.0 | `logs/consumer/run-net8.0.log`, `logs/consumer/run-net10.0.log` |
| NC-05 | Native loader hardening (missing / corrupt / wrong-architecture native) | CI `consume` jobs run `eng/Test-PackageConsumer.ps1` loader-hardening probes: missing native asset, corrupt native asset, wrong-RID (wrong architecture) native asset | Managed loader fails closed with `MinigrafNativeLoadException`-class diagnostics; job fails if any probe does not fail closed | **DETECTED** as part of green run `50152606332` - all 6 consume jobs (win/linux/osx x net8.0/net10.0) succeeded; hardening assertions are part of `Test-PackageConsumer` | `logs/ci/ci-run-50152606332.json` (job conclusions); script `eng/Test-PackageConsumer.ps1` |
| NC-06 | Upstream fail-open behaviour (observation control, not a wrapper control) | Zero-length graph file opened through managed `MinigrafDatabase.Open` | Expected by engine semantics: opens empty (limitation L01) - recorded as a confirmed defect witness, not a wrapper detection | **CONFIRMED LIMITATION** - `ZERO_LENGTH opened rows=0`; documented in docs 05/06/14 and compensated by the R9 manifest loader (NC-04) | `logs/consumer/storage-edge-probe.log` |
| NC-07 | Structured query limit enforcement | Bounded recursive query exceeding `MaxDerivedFacts`/`MaxResults` (fixture C12) | Structured `MinigrafExecutionException` with native code `INT-020` | **DETECTED** - `PASS C12 ... code=INT-020` both TFMs | `logs/consumer/run-net8.0.log`, `logs/consumer/run-net10.0.log` |
| NC-08 | Structured parse error contract | Invalid Datalog input through prepared query (fixture C13) | Structured `MinigrafExecutionException` carrying `PRS-005` / `Parser` | **DETECTED** - `error=PRS-005/Parser` both TFMs | `logs/consumer/run-net8.0.log`, `logs/consumer/run-net10.0.log` |

## 2. Correlation with mutation testing

- Mutants on the identity/loader paths correspond to the boundaries protected by NC-01/NC-02/NC-03/NC-05: the pinned-token comparison and SHA-256 provenance checks are directly proven by negative controls even where the minimal mutation fixture leaves pre-existing resolver branches surviving (see `MUTATION_SURVIVOR_REGISTER.md`).
- The changed-line diagnostic string mutation (`MinigrafDatabase.cs` L70) is killed by the mutation fixture; NC-01/NC-03 prove the surrounding version-binding and staging-manifest contract end to end.
- NC-06 documents a boundary where the **engine itself is fail-open** (zero-length file, L01) and therefore cannot be relied upon; the compensating control NC-04 (fail-closed independent manifest) detects the same class of file tampering/truncation at the consumer boundary.

## 3. Limitations

- NC-05 is a CI-integrated existing control; this commission did not capture a separate local NC-05 log because the loader-hardening probes require the full clean-consumer job. Its evidence is the green `consume` jobs in run `50152606332` and the script itself.
- No negative control was possible for physical power loss, fsync failure or media corruption (no fault-injection layer exists in this scope); those remain NOT-TESTED non-claims.
- NC-01 uses the Track B experimental v3 shim only as an invalid-identity sample; it does not assert anything about v3 behavior beyond token mismatch.
