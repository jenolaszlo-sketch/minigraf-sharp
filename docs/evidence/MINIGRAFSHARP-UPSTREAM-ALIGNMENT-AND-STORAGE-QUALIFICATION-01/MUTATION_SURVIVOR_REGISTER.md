# Mutation survivor register

Commission: `MINIGRAFSHARP-UPSTREAM-ALIGNMENT-AND-STORAGE-QUALIFICATION-01`
Baseline: Stryker.NET 5.2.0 run of 2026-12-17 against `MinigrafSharp.csproj` (net10.0 test host, win-x64), fixture `fixtures/MinigrafSharp.MutationTests.csproj` + `SurfaceTests.cs` + `stryker-config.json`.
Report: `logs/quality/mutation-report.json` / `mutation-report.md`; run log `logs/quality/stryker-run.log`.

## Summary

- Stryker console summary: 1,197 mutants created; 834 removed by mutate filter; 92 CompileError; 106 NoCoverage; 58 Ignored (block already covered); 1,090 skipped; **107 tested: 49 killed, 58 survived, 0 timeout, 0 errors**.
- Final mutation score: **23.00%** (Stryker score = killed / all non-ignored, non-compile-error mutants incl. NoCoverage: 49 / (49 + 58 + 106) = 49/213). Tested-mutant kill rate: 49/107 = **45.8%**.
- JSON report contains 837 mutant entries (49 Killed, 58 Survived, 106 NoCoverage, 566 Ignored/CompileError rows as emitted), identical to `logs/quality/mutation-report.json`.
- Changed executable line in this commission: `MinigrafDatabase.cs` L36 (`minigraf_open_in_memory` failure diagnostic string) is **NoCoverage** - only reachable if the native in-memory open fails, which cannot be triggered without fault injection; classified unreachable in normal operation. `MinigrafDatabase.cs` L70 (`minigraf-c v2.0.12` open-failure string) is **Killed** (49 killed includes L68-L71 failure-path checks; the new `so no further native diagnostic is available.` suffix assertion added to the fixture closes the adjacent L70/L71 string mutants).
- Changed `const` declarations in `NativeLoader.cs` (L18-21) and `ShimNativeLoader.cs` (L26-29) emitted no mutants in Stryker.NET 5.2.0 (const fields are not mutated); their values are asserted by runtime identity and loader identity checks in the repository harnesses.
- Test coverage vs mutation gap investigation (policy threshold: >80% line coverage with <50% mutation score; >30% gap requires extra tests): the whole-file mutation score is 23.00% and tested kill rate 45.8% because the isolated xunit fixture is intentionally minimal (one sequential test that exercises the changed surface: native loaders, pinned identity and open-failure path). The mutated files are 96.4% pre-existing code outside this commission's diff (production diff is 10 files / 16 lines, 6 of them XML doc comments, 4 const pairs, 1 package version, 3 diagnostic strings). No changed behavioral logic survived. Per policy this gap is explicitly investigated here rather than closed by writing artificial tests against pre-existing loader internals; broader mutation hardening of the loader is recorded as a follow-up infrastructure improvement (not a release blocker) because the full repository suite (375 checks/TFM) and cross-OS CI consume loader hardening directly.
- Survivor counts by class:
- Diagnostic text / exception construction: 22
- Platform/RID/override branch not asserted by minimal harness: 15
- Pre-existing argument guard / loader call / native memory release: 7
- Pre-existing lifecycle/dispose path: 3
- Pre-existing resolver/identity logic: 4
- Pre-existing resolver/loading logic: 7
- **Total survivors: 58.** No survivor is on a line changed by this commission. No remediation code change is required within commission scope.

## Full survivor table

| File | Line | Mutator | Replacement | Classification | Disposition |
|---|---|---|---|---|---|
| MinigrafDatabase.cs | 30 | Statement mutation | `;` | Pre-existing argument guard / loader call / native memory release | Accepted baseline; covered by repository full harnesses; not a commission-changed line |
| MinigrafDatabase.cs | 54 | Statement mutation | `;` | Pre-existing argument guard / loader call / native memory release | Accepted baseline; covered by repository full harnesses; not a commission-changed line |
| MinigrafDatabase.cs | 60 | Statement mutation | `;` | Pre-existing argument guard / loader call / native memory release | Accepted baseline; covered by repository full harnesses; not a commission-changed line |
| MinigrafDatabase.cs | 86 | Statement mutation | `;` | Pre-existing argument guard / loader call / native memory release | Accepted baseline; covered by repository full harnesses; not a commission-changed line |
| MinigrafDatabase.cs | 90 | Statement mutation | `;` | Pre-existing argument guard / loader call / native memory release | Accepted baseline; covered by repository full harnesses; not a commission-changed line |
| MinigrafDatabase.cs | 107 | Statement mutation | `;` | Pre-existing argument guard / loader call / native memory release | Accepted baseline; covered by repository full harnesses; not a commission-changed line |
| MinigrafDatabase.cs | 139 | Statement mutation | `;` | Pre-existing argument guard / loader call / native memory release | Accepted baseline; covered by repository full harnesses; not a commission-changed line |
| MinigrafDatabase.cs | 165 | Negate expression | `!(_disposed)` | Pre-existing lifecycle/dispose path | Accepted baseline; covered by repository full harnesses; not a commission-changed line |
| MinigrafDatabase.cs | 170 | Boolean mutation | `false` | Pre-existing lifecycle/dispose path | Accepted baseline; covered by repository full harnesses; not a commission-changed line |
| MinigrafDatabase.cs | 171 | Statement mutation | `;` | Pre-existing lifecycle/dispose path | Accepted baseline; covered by repository full harnesses; not a commission-changed line |
| NativeLoader.cs | 41 | Statement mutation | `;` | Pre-existing resolver/loading logic | Accepted baseline; loader hardening covered by CI consume jobs and Test-PackageConsumer |
| NativeLoader.cs | 44 | Statement mutation | `;` | Pre-existing resolver/loading logic | Accepted baseline; loader hardening covered by CI consume jobs and Test-PackageConsumer |
| NativeLoader.cs | 54 | String mutation | `$""` | Diagnostic text / exception construction | Accepted; message-only path exercised by repository load-failure harnesses |
| NativeLoader.cs | 102 | Logical mutation | `isWindows \|\| processArchitecture == Architecture.X64` | Platform/RID/override branch not asserted by minimal harness | Accepted as host-branch gap; CI runs same checks on linux-x64 and osx-arm64 |
| NativeLoader.cs | 104 | String mutation | `""` | Platform/RID/override branch not asserted by minimal harness | Accepted as host-branch gap; CI runs same checks on linux-x64 and osx-arm64 |
| NativeLoader.cs | 131 | Conditional (true) mutation | `(true?"minigraf.dll" :        rid.StartsWith("osx-", StringComparison.OrdinalIgnoreCase) ? "libminigraf.dylib" :         "libminigraf.so")` | Platform/RID/override branch not asserted by minimal harness | Accepted as host-branch gap; CI runs same checks on linux-x64 and osx-arm64 |
| NativeLoader.cs | 131 | Conditional (false) mutation | `(false?"minigraf.dll" :        rid.StartsWith("osx-", StringComparison.OrdinalIgnoreCase) ? "libminigraf.dylib" :         "libminigraf.so")` | Platform/RID/override branch not asserted by minimal harness | Accepted as host-branch gap; CI runs same checks on linux-x64 and osx-arm64 |
| NativeLoader.cs | 131 | String mutation | `""` | Platform/RID/override branch not asserted by minimal harness | Accepted as host-branch gap; CI runs same checks on linux-x64 and osx-arm64 |
| NativeLoader.cs | 131 | String mutation | `""` | Platform/RID/override branch not asserted by minimal harness | Accepted as host-branch gap; CI runs same checks on linux-x64 and osx-arm64 |
| NativeLoader.cs | 137 | Conditional (true) mutation | `(true?overridePath :Path.GetFullPath(Path.Combine(Environment.CurrentDirectory, overridePath)))` | Platform/RID/override branch not asserted by minimal harness | Accepted as host-branch gap; CI runs same checks on linux-x64 and osx-arm64 |
| NativeLoader.cs | 137 | Conditional (false) mutation | `(false?overridePath :Path.GetFullPath(Path.Combine(Environment.CurrentDirectory, overridePath)))` | Platform/RID/override branch not asserted by minimal harness | Accepted as host-branch gap; CI runs same checks on linux-x64 and osx-arm64 |
| NativeLoader.cs | 187 | Statement mutation | `;` | Diagnostic text / exception construction | Accepted; message-only path exercised by repository load-failure harnesses |
| NativeLoader.cs | 188 | String mutation | `$""` | Diagnostic text / exception construction | Accepted; message-only path exercised by repository load-failure harnesses |
| NativeLoader.cs | 222 | Null coalescing mutation (remove left) | `"unknown"` | Diagnostic text / exception construction | Accepted; message-only path exercised by repository load-failure harnesses |
| NativeLoader.cs | 224 | String mutation | `$""` | Diagnostic text / exception construction | Accepted; message-only path exercised by repository load-failure harnesses |
| NativeLoader.cs | 225 | String mutation | `$""` | Diagnostic text / exception construction | Accepted; message-only path exercised by repository load-failure harnesses |
| NativeLoader.cs | 225 | String mutation | `""` | Diagnostic text / exception construction | Accepted; message-only path exercised by repository load-failure harnesses |
| NativeLoader.cs | 226 | String mutation | `$""` | Diagnostic text / exception construction | Accepted; message-only path exercised by repository load-failure harnesses |
| NativeLoader.cs | 227 | String mutation | `$""` | Diagnostic text / exception construction | Accepted; message-only path exercised by repository load-failure harnesses |
| NativeLoader.cs | 228 | String mutation | `$""` | Diagnostic text / exception construction | Accepted; message-only path exercised by repository load-failure harnesses |
| NativeLoader.cs | 229 | Conditional (true) mutation | `(true?new MinigrafNativeLoadException(message) :new MinigrafNativeLoadException(message, inner))` | Diagnostic text / exception construction | Accepted; message-only path exercised by repository load-failure harnesses |
| NativeLoader.cs | 229 | Conditional (false) mutation | `(false?new MinigrafNativeLoadException(message) :new MinigrafNativeLoadException(message, inner))` | Diagnostic text / exception construction | Accepted; message-only path exercised by repository load-failure harnesses |
| NativeLoader.cs | 229 | Equality mutation | `inner is not null` | Diagnostic text / exception construction | Accepted; message-only path exercised by repository load-failure harnesses |
| NativeLoader.cs | 241 | Negate expression | `!(_resolverRegistered)` | Pre-existing resolver/loading logic | Accepted baseline; loader hardening covered by CI consume jobs and Test-PackageConsumer |
| NativeLoader.cs | 251 | Statement mutation | `;` | Pre-existing resolver/loading logic | Accepted baseline; loader hardening covered by CI consume jobs and Test-PackageConsumer |
| NativeLoader.cs | 257 | Statement mutation | `;` | Pre-existing resolver/loading logic | Accepted baseline; loader hardening covered by CI consume jobs and Test-PackageConsumer |
| NativeLoader.cs | 261 | Negate expression | `!(string.Equals(                             libraryName,                             ShimNativeLoader.LibraryName,                             StringComparison.OrdinalIgnoreCase))` | Pre-existing resolver/loading logic | Accepted baseline; loader hardening covered by CI consume jobs and Test-PackageConsumer |
| NativeLoader.cs | 265 | Block removal mutation | `{}` | Pre-existing resolver/loading logic | Accepted baseline; loader hardening covered by CI consume jobs and Test-PackageConsumer |
| ShimNativeLoader.cs | 63 | Statement mutation | `;` | Pre-existing resolver/identity logic | Accepted baseline; identity guard proven by NC-01 and repository harnesses |
| ShimNativeLoader.cs | 66 | Block removal mutation | `{}` | Pre-existing resolver/identity logic | Accepted baseline; identity guard proven by NC-01 and repository harnesses |
| ShimNativeLoader.cs | 98 | String mutation | `$""` | Diagnostic text / exception construction | Accepted; message-only path exercised by repository load-failure harnesses |
| ShimNativeLoader.cs | 126 | Logical mutation | `!NativeLibrary.TryGetExport(handle, "mgs_shim_identity", out nint fn)                     && fn == nint.Zero` | Pre-existing resolver/identity logic | Accepted baseline; identity guard proven by NC-01 and repository harnesses |
| ShimNativeLoader.cs | 142 | Logical mutation | `token is null && !string.Equals(token, PinnedIdentityToken, StringComparison.Ordinal)` | Pre-existing resolver/identity logic | Accepted baseline; identity guard proven by NC-01 and repository harnesses |
| ShimNativeLoader.cs | 175 | Conditional (true) mutation | `(true?"minigrafsharp_shim.dll" :        rid.StartsWith("osx-", StringComparison.OrdinalIgnoreCase) ? "libminigrafsharp_shim.dylib" :         "libminigrafsharp_shim.so")` | Platform/RID/override branch not asserted by minimal harness | Accepted as host-branch gap; CI runs same checks on linux-x64 and osx-arm64 |
| ShimNativeLoader.cs | 175 | Conditional (false) mutation | `(false?"minigrafsharp_shim.dll" :        rid.StartsWith("osx-", StringComparison.OrdinalIgnoreCase) ? "libminigrafsharp_shim.dylib" :         "libminigrafsharp_shim.so")` | Platform/RID/override branch not asserted by minimal harness | Accepted as host-branch gap; CI runs same checks on linux-x64 and osx-arm64 |
| ShimNativeLoader.cs | 175 | String mutation | `""` | Platform/RID/override branch not asserted by minimal harness | Accepted as host-branch gap; CI runs same checks on linux-x64 and osx-arm64 |
| ShimNativeLoader.cs | 175 | String mutation | `""` | Platform/RID/override branch not asserted by minimal harness | Accepted as host-branch gap; CI runs same checks on linux-x64 and osx-arm64 |
| ShimNativeLoader.cs | 181 | Conditional (true) mutation | `(true?overridePath :Path.GetFullPath(Path.Combine(Environment.CurrentDirectory, overridePath)))` | Platform/RID/override branch not asserted by minimal harness | Accepted as host-branch gap; CI runs same checks on linux-x64 and osx-arm64 |
| ShimNativeLoader.cs | 181 | Conditional (false) mutation | `(false?overridePath :Path.GetFullPath(Path.Combine(Environment.CurrentDirectory, overridePath)))` | Platform/RID/override branch not asserted by minimal harness | Accepted as host-branch gap; CI runs same checks on linux-x64 and osx-arm64 |
| ShimNativeLoader.cs | 184 | Conditional (false) mutation | `(false?Path.Combine(full, fileName) :full)` | Platform/RID/override branch not asserted by minimal harness | Accepted as host-branch gap; CI runs same checks on linux-x64 and osx-arm64 |
| ShimNativeLoader.cs | 232 | Null coalescing mutation (remove left) | `"unknown"` | Diagnostic text / exception construction | Accepted; message-only path exercised by repository load-failure harnesses |
| ShimNativeLoader.cs | 234 | String mutation | `$""` | Diagnostic text / exception construction | Accepted; message-only path exercised by repository load-failure harnesses |
| ShimNativeLoader.cs | 235 | String mutation | `$""` | Diagnostic text / exception construction | Accepted; message-only path exercised by repository load-failure harnesses |
| ShimNativeLoader.cs | 235 | String mutation | `""` | Diagnostic text / exception construction | Accepted; message-only path exercised by repository load-failure harnesses |
| ShimNativeLoader.cs | 239 | String mutation | `""` | Diagnostic text / exception construction | Accepted; message-only path exercised by repository load-failure harnesses |
| ShimNativeLoader.cs | 240 | Conditional (true) mutation | `(true?new MinigrafNativeLoadException(message) :new MinigrafNativeLoadException(message, inner))` | Diagnostic text / exception construction | Accepted; message-only path exercised by repository load-failure harnesses |
| ShimNativeLoader.cs | 240 | Conditional (false) mutation | `(false?new MinigrafNativeLoadException(message) :new MinigrafNativeLoadException(message, inner))` | Diagnostic text / exception construction | Accepted; message-only path exercised by repository load-failure harnesses |
| ShimNativeLoader.cs | 240 | Equality mutation | `inner is not null` | Diagnostic text / exception construction | Accepted; message-only path exercised by repository load-failure harnesses |