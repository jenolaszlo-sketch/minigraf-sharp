# Policy Store isolated consumer qualification

Commission: `MINIGRAFSHARP-UPSTREAM-ALIGNMENT-AND-STORAGE-QUALIFICATION-01`
Fixture: `fixtures/policy-store-consumer/` (copy of `D:\temp\MINIGRAFSHARP-UPSTREAM-ALIGN-01\policy-store-consumer`), logs in `logs/consumer/`.

## 1. Fixture construction (isolated, package-only)

- `PolicyStore.Consumer.csproj`: `net8.0;net10.0`, `PackageReference Include="MinigrafSharp" Version="0.1.0-preview.6"` only. **No `ProjectReference`, no assembly reference, no source link to MinigrafSharp.**
- `NuGet.config`: `<clear />` package sources; only `./feed` (local folder containing the exact candidate nupkg); private `globalPackagesFolder` `.nuget-packages` inside the fixture workspace.
- Feed package: `MinigrafSharp.0.1.0-preview.6.nupkg` copied from CI run `50152606332` download; SHA-256 `C611ABD905F4386DFCF49149E351712D6F151F739DFA02746AE4E18C4CAA58F1` (6,924,443 bytes). After `dotnet restore`, the restored archive in the isolated cache has the same SHA-256 (`restore.log`).
- Build: `dotnet build -c Release --no-restore` succeeded with 0 warnings, 0 errors on both TFMs (`build.log`).
- Execution: `bin\Release\net8.0\PolicyStore.Consumer.exe` and `net10.0` run from their isolated output directories. Child processes for cross-process lock/crash scenarios are spawned from the same executable (`--child-hold-lock`, `--child-crash-write`, `--child-try-open`).
- Source of the fixture includes its own manifest loader (manifest text with `format=v7`, `graph_sha256`, `graph_bytes`) to test the E10 fail-closed contract; it is not a copy of Policy Store code and does not modify Policy Store.

## 2. Results

Both TFMs: **23 PASS / 0 FAIL** (`run-net8.0.log`, `run-net10.0.log`). Baseline identity on both: `identity package=0.1.0-preview.6 shim_abi=0.1.0 shim_source_revision=2 core=2.0.12 commit=8ef9d46c6b3d0023cea7a9a4613f20032d484866`.

| Scenario | Requirement | net8.0 | net10.0 | Observed detail |
|---|---|---|---|---|
| C1 runtime identity | R15 | PASS | PASS | package 0.1.0-preview.6, ABI 0.1.0, rev 2, core 2.0.12, commit 8ef9d46c |
| C2 WAL sidecar with Unlimited threshold | R2, R8 | PASS | PASS | sidecar exists; reopen facts=2; explicit official Checkpoint; reopen facts=2 |
| C3 split-tx multi-values | R3, F-01 | PASS | PASS | split-tx rows=2 |
| C3 same-tx multi-value limitation | R3, F-01 | PASS | PASS | live=1, reopened=2 (limitation reproduced; split write required) |
| C4 valid-time overlap and non-replacement | R4, F-02 | PASS | PASS | overlap=2, beforeNew=1, afterOld=1 (both windows visible) |
| C5 `:as-of` ordinal + `:any-valid-time` | R5, R6, F-09 | PASS | PASS | current=1; as-of-1 returns old state; tx1=1797541604267 ms (wall clock, not ordinal) |
| C6 same-process second open refused | R11 | PASS | PASS | MinigrafOpenException |
| C6 cross-process contender refused | R11 | PASS | PASS | child exit=2, MinigrafOpenException |
| C6 lock released after holder killed, data survives | R11 | PASS | PASS | reopen rows=1 |
| C7 process kill after commit recovers fact | R7 | PASS | PASS | fact recovered |
| C8 torn WAL base survives / pending not required | R8 | PASS | PASS | base=1, pending=0 |
| C9 truncated graph observed | R9 | PASS | PASS | refused MinigrafOpenException (fail-closed) |
| C10 old graph + newer WAL (#535) observed | R12, F-03 | PASS (observation) | PASS (observation) | **opened rows=3**; storage-edge shows values F,A,B vs committed A,B,C,F (C lost) |
| C10 newer graph + older WAL observed | R12, F-03 | PASS (observation) | PASS (observation) | opened rows=3 (A,B,C) without refusal |
| C11 fail-closed manifest loader | R9, E10 | PASS | PASS | intact accepted; tampered rejected with `hash_or_size_mismatch` |
| C12 bounded query | R13, E11 | PASS | PASS | `MinigrafExecutionException` code `INT-020` |
| C13 prepared + explicit tx + raw + structured error | R16 | PASS | PASS | prepared row found; raw contains Prepared; parser error `PRS-005/Parser` |
| C14 derived policy-store-shaped store | R1, R2, R3, R4 | PASS | PASS | split attributes with explicit valid-time windows works in one open; idRows=1 after reopen |

Additional storage-edge probe (`logs/consumer/storage-edge-probe.log`, net10.0 package consumer):
- base graph 40,960 bytes header `4D47524607000000` (format v7);
- zero-length file opened rows=0 (fail-open limitation);
- all-zero 4,096 bytes and truncations 100/4,096/14,336/40,959 bytes refused `MinigrafOpenException`;
- mixed generation old graph + newer WAL opened rows=3 values `F,A,B` (committed intermediate C lost); newer graph + older WAL opened rows=3 values `A,B,C` (stale E ignored);
- torn WAL 109->54 bytes opened rows=1 value `BASE`.

## 3. Requirement disposition

| Requirement group | Disposition on v2.0.12 |
|---|---|
| R1, R2, R5-R8, R11, R13-R16 | Satisfied / demonstrated by fixture or owner harnesses, within the bounded process-kill envelope |
| R3, R4 | Engine behavior **not satisfied** (F-01/F-02); Policy Store compensations (split writes, explicit window closure/precedence) are still mandatory and must remain active; fixture confirms both the defect and the safe split-write path |
| R9, R10 | **Mandatory compensation**: engine is fail-open on zero-length files and silent on mixed generations; only independent generation+SHA-256 manifest + never-copy-live/backup runbook can bound the risk; fixture C11 demonstrates the loader pattern |
| R12 | **Not satisfied by engine** (F-03 critical remains on v2.0.12); compensated only by R9/R10 runbook and manifest, with residual risk for coordinated rollback (manifest+DB rolled back together is undetectable by SHA-256 alone) |

## 4. Policy Store admission verdict

**WITHHELD - not admitted as a qualified Minigraf v2.0.12 backend on this commission's evidence.**

Rationale: mandatory storage-correctness properties P07/P08/P09/P10/P11 of the MinigrafSharp contract are not satisfied by the pinned upstream v2.0.12 engine. Generic happy-path and process-kill tests pass, and the documented Policy Store compensations are implementable, but:
- the Policy Store findings F-01 through F-05 remain open upstream and reproduced on v2.0.12;
- #535 silent acceptance of a mismatched graph/WAL pair is critical for restore and is not prevented by the engine;
- zero-length fail-open requires the independent manifest loader, and coordinated rollback of DB+manifest remains an acknowledged residual risk;
- v3.0.0-alpha is prerelease and not qualified (doc 18).

A conditional admission is possible only by explicit owner decision that: (a) accepts the documented residual risks with the ADR-0004 compensated envelope, (b) keeps F-01..F-05 open in Policy Store's findings register with no closure claim, and (c) re-runs this consumer qualification on the exact package/version approved. Until then Policy Store admission remains withheld. No Policy Store file was changed to record this verdict; it is a commission recommendation to the owner.
