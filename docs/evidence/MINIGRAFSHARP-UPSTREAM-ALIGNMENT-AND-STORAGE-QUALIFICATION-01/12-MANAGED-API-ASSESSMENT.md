# Managed API assessment - MinigrafSharp 0.1.0-preview.6

Commission: `MINIGRAFSHARP-UPSTREAM-ALIGNMENT-AND-STORAGE-QUALIFICATION-01`
Assessment basis: `git diff 55d9126..5dad5d0 -- src`, public-surface closure tests (both TFMs), all 11 harnesses, isolated package consumer.

## 1. Public surface inventory (unchanged, 24 types)

| Group | Types (public) | Key members |
|---|---|---|
| Database lifecycle | `MinigrafDatabase` | `OpenMemory()`, `Open(string)`, `Execute(string)`, `ExecuteRaw(string)`, `Checkpoint()`, `Dispose()` |
| Rich owned surface | `MinigrafPreparedDatabase` | `OpenMemory(options?)`, `Open(path, options?)`, `Prepare(string)`, `Execute(string)`, `ExecuteRaw(string)`, `BeginWrite()`, `Dispose()` |
| Prepared statements | `MinigrafPreparedQuery` | `Execute(IReadOnlyDictionary<string, MinigrafBindValue>?)`, `Dispose()` |
| Explicit write transactions | `MinigrafWriteTransaction` | `Execute(string)`, `ExecuteRaw(string)`, `Commit()`, `Rollback()`, `Dispose()` |
| Open options | `MinigrafOpenOptions` | `WalCheckpointThreshold`, `MaxDerivedFacts`, `MaxResults`, `Synchronous`, `Default`, `Unlimited`; enum `MinigrafSyncMode` |
| Bind values | `MinigrafBindValue` | typed bind constructors/factories for scalar/Ref/Keyword values |
| Results | `MinigrafResult`, `MinigrafQueryResult`, `MinigrafTransactionResult`, `MinigrafRetractionResult`, `MinigrafOkResult`, `MinigrafRow`, `MinigrafValue`, `MinigrafValueKind`, `MinigrafRange` | typed results, raw JSON escape hatch, typed value decode (`Ref`/`Keyword` kind values retained) |
| Errors | `MinigrafException`, `MinigrafOpenException`, `MinigrafNativeLoadException`, `MinigrafExecutionException`, `MinigrafCheckpointException`, `MinigrafResultException`, `MinigrafNativeErrorCategory` | structured `NativeCode` + `NativeCategory` + diagnostic; open exception remains honest about missing native error handle |
| Runtime identity | `MinigrafRuntimeIdentity` | `PackageVersion`, `ShimAbiVersion`, `ShimSourceRevision`, `CoreVersion`, `CoreCommit`, `Current` |

The public-surface closure test in `tests/MinigrafSharp.Tests` asserts exactly 24 public types on net8.0 and net10.0 (88 checks each TFM) and that no Interop/Native/SafeHandle/nint types leak.

## 2. Source diff assessment

`git diff 55d9126..5dad5d0 -- src`: 10 files, +16/-16 lines, no logic additions or removals:

- `MinigrafSharp.csproj`: package version -> `0.1.0-preview.6`.
- `NativeLoader.cs`: pinned version/commit constants -> 2.0.12 / `8ef9d46c...` / minigraf-c `cabe69ad...`.
- `ShimNativeLoader.cs`: pinned source revision 2, core version 2.0.12, core commit `8ef9d46c...`; ABI stays 0.1.0.
- `MinigrafDatabase.cs`: two open-failure diagnostic strings now name `minigraf-c v2.0.12`.
- XML docs updated in six files; no runtime effect.

No public signature, type, attribute or serialization contract changed. Raw JSON escape hatch (`ExecuteRaw`) remains byte-faithful; typed decoding (`MinigrafResultDecoder`) remains strict and closed over the four native result shapes. Prepared statements, explicit write transactions, typed open options, structured errors, runtime identity and lifecycle/ownership rules are unchanged.

## 3. Behavioral compatibility notes

1. **Upstream #734 (`INT-001`)**: `Prepare` and prepared-query execution on the thread holding an active write transaction now fail with `MinigrafExecutionException` carrying `NativeCategory = Internal`, `NativeCode = "INT-001"`. Previously v2.0.7 allowed the prepared execution and returned committed facts. The open transaction remains usable; after rollback prepared execution sees committed facts only; transactional Datalog reads (`tx.Execute`) still see committed and staged facts. Tests `PreparedQualificationTests` and `TransactionQualificationTests` assert the refusal and recovery. Consumers that prepared/executed inside the write-transaction thread must move prepared execution outside the transaction scope.
2. **Runtime identity values**: `PackageVersion = "0.1.0-preview.6"`, `ShimAbiVersion = "0.1.0"`, `ShimSourceRevision = 2`, `CoreVersion = "2.0.12"`, `CoreCommit = "8ef9d46c6b3d0023cea7a9a4613f20032d484866"`. Loaded shim token is compared byte-exact against the pinned token; a mismatched shim is rejected before any managed call (NC-01).
3. **Open failure diagnostics**: message text changes from v2.0.7 to v2.0.12; exception taxonomy and absence of native error detail are unchanged.
4. **Owned-shim scope**: `MinigrafPreparedDatabase` remains the owned shim surface; `MinigrafDatabase` remains the official minigraf-c surface; neither surface's ownership/lifecycle (per-database gate, cascade-close of prepared queries and transactions, single dispose) changed.

## 4. Validation coverage for the API

- `MinigrafSharp.Tests`: 88 checks/TFM including public-surface closure.
- `MinigrafSharp.PreparedQualificationTests`: 27 checks/TFM.
- `MinigrafSharp.TransactionQualificationTests` (extended): 20 checks/TFM including #477 probe and INT-001 refusal paths.
- `MinigrafSharp.OpenOptionsQualificationTests` 12, `StructuredErrorQualificationTests` 20, `TypedValueQualificationTests` 16, `RuntimeIdentityQualificationTests` 15, `ShimTests` 27, `IntegratedQualificationTests` 14, `IntegrationTests` 76, `QualificationTests` (extended) 60, all green on net8.0 and net10.0; total 375/TFM.
- Isolated package consumer (PackageReference only): C1/C13 prepared + explicit tx + raw + structured error pass 23/23 on both TFMs.

## 5. Verdict

**No managed public API change and no managed breaking change beyond the documented upstream `INT-001` behavior shift.** The API surface is compatible with `0.1.0-preview.5`; runtime identity values and diagnostics reflect the v2.0.12 pin. Version stays in the `0.1.0-preview` line (`0.1.0-preview.6`), not a major bump, because no public contract changed.
