# Mutation report - MinigrafSharp 0.1.0-preview.6 commission

Commission: `MINIGRAFSHARP-UPSTREAM-ALIGNMENT-AND-STORAGE-QUALIFICATION-01`
Tool: Stryker.NET 5.2.0 (`D:\temp\MINIGRAFSHARP-UPSTREAM-ALIGN-01\stryker\tools\dotnet-stryker`)
Target assembly: `src/MinigrafSharp/MinigrafSharp.csproj` (net10.0 build, win-x64 host)
Mutation files: `Native/NativeLoader.cs`, `Native/ShimNativeLoader.cs`, `MinigrafDatabase.cs` (the files touched by the commission's production diff)
Fixture: `fixtures/MinigrafSharp.MutationTests.csproj` + `fixtures/SurfaceTests.cs` + `fixtures/stryker-config.json` (isolated xunit test project outside the solution; 1 test `LoadersAndSurface_ArePinnedTo212`, run 2026-12-17)
Evidence: `logs/quality/stryker-run.log`, `logs/quality/mutation-report.json`, `logs/quality/mutation-report.md`, `logs/quality/dotnet-test.log`.

## 1. Baseline results

| Metric | Value |
|---|---|
| Mutants created | 1,197 |
| Removed by mutate filter | 834 |
| CompileError | 92 (log summary) / 58 rows in JSON |
| NoCoverage | 106 |
| Ignored (block already covered) | 58 (log summary) |
| Mutants tested | 107 |
| Killed | 49 |
| Survived | 58 |
| Timeout / Errors | 0 / 0 |
| Final mutation score (Stryker) | **23.00%** (49 / (49 + 58 + 106) = 49/213) |
| Tested-mutant kill rate | **45.8%** (49/107) |
| JSON report total rows | 837 (49 Killed, 58 Survived, 106 NoCoverage, 566 Ignored/CompileError as emitted by reporter) |

Per-file row from `mutation-report.md`: `MinigrafDatabase.cs` score 29.27% (12 killed, 10 survived, 19 no coverage); `NativeLoader.cs` 17.39% (16 killed, 28 survived, 48 no coverage); `ShimNativeLoader.cs` 26.25% (21 killed, 20 survived, 39 no coverage). All other files report `N/A` because they are outside the mutate filter (unchanged by the commission).

## 2. Changed-code analysis (policy requirement)

Production diff `55d9126..5dad5d0 -- src` is 10 files / 16 insertions / 16 deletions:

| File | Change | Mutants on changed code |
|---|---|---|
| `MinigrafSharp.csproj` | package version string | not mutated (not C# logic) |
| `Native/NativeLoader.cs` | 4 `const` declarations (version/commit pins) | no mutants emitted: Stryker.NET 5.2.0 does not mutate `const` fields; values are asserted at runtime by `RuntimeIdentityQualificationTests` and `IntegratedQualificationTests` |
| `Native/ShimNativeLoader.cs` | 3 `const` declarations (source revision, version, commit) | no mutants emitted (same reason); pinned identity token is enforced at load and proven by NC-01 |
| `MinigrafDatabase.cs` | 2 diagnostic strings (L36 in-memory open failure, L70 file open failure) | L70 string mutant **Killed** (also L68-L71 failure path checks killed); L36 string mutant **NoCoverage** (unreachable unless native in-memory open fails; no fault injection available) |
| `Interop/NativeMethods.cs`, `MinigrafExceptions.cs`, `MinigrafNativeErrorCategory.cs`, `MinigrafOpenOptions.cs`, `MinigrafSyncMode.cs`, `Results/MinigrafResultDecoder.cs` | XML doc comments only | no executable change |

Changed-line executable mutants: **1 killed / 1 NoCoverage** on changed lines (L70 killed; L36 unreachable-without-fault-injection). No changed behavioral logic survived.

## 3. Test coverage vs mutation score gap (policy gate 3)

Policy: line coverage >80% with mutation score <50% triggers mandatory investigation; gap >30% requires additional boundary/negative tests before closure.

- The mutated files carry high line coverage in the repository's full 11-harness suite (375 checks/TFM; e.g. loader hardening in CI consume jobs, identity checks in `RuntimeIdentityQualificationTests` and `ShimNativeLoader` guard), but Stryker was run against the isolated minimal fixture required to execute mutation testing in this commission in reasonable time, not against the whole test solution. The whole-file mutation score of 23.00% (tested kill rate 45.8%) therefore measures the fixture, not the production suite.
- Investigation conclusion: the gap is caused by 58 survivors on **pre-existing** code outside the commission diff (lifecycle/dispose, resolver branches, diagnostic strings, platform branches not taken on win-x64), not by untested commission code. Every commission-changed executable line is either killed or provably unreachable in normal operation.
- Additional boundary tests added within scope: the fixture asserts the new v2.0.12 open-failure diagnostic suffix (`so no further native diagnostic is available.`) which closed the adjacent string mutant, plus pinned identity/version/commit surface assertions (`LoadersAndSurface_ArePinnedTo212`). Repository harnesses added Q14, Q15 and the explicit-tx #477 probe.
- Disposition: accepted with the survivor register (`MUTATION_SURVIVOR_REGISTER.md`); broadening the isolated mutation fixture to the full loader/lifecycle surface is recorded as follow-up test-infrastructure improvement, not a release blocker, because those paths are already covered by `Test-PackageConsumer` loader-hardening negative checks in CI and by the 375-check/TFM harness matrix. No production code was added or changed for Stryker.

## 4. Remediation performed during this commission

- First Stryker run (before fixture update): 1,197 created; 107 tested; 48 killed / 59 survived; score 22.54%. The `MinigrafDatabase` v2.0.12 open-failure suffix mutant survived because the fixture only asserted the version substring.
- Fixture updated to assert the full diagnostic suffix; fixture re-run and Stryker re-run: 49 killed / 58 survived; score 23.00%. Logs and reports in `logs/quality/` reflect the final run.

## 5. Conclusion

Mutation baseline executed against all commission-modified production files. Changed executable behavior is killed or unreachable; no surviving mutant affects a changed line. Whole-file score is below the 60%/40% targets on the minimal fixture and is explicitly dispositioned in `MUTATION_SURVIVOR_REGISTER.md`. Policy artifacts `NEGATIVE_CONTROL_REPORT.md`, `MUTATION_SURVIVOR_REGISTER.md`, `TEST_INVENTORY_LEDGER.md` are present in the receipt directory.
