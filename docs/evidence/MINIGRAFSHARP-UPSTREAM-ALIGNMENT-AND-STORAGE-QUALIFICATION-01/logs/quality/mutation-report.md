# Mutation Testing Summary

| File                                  | Score  | Killed | Survived | Timeout | No Coverage | Ignored | Compile Errors | Runtime Errors | Total Detected | Total Undetected | Total Mutants |
| ------------------------------------- | ------ | ------ | -------- | ------- | ----------- | ------- | -------------- | -------------- | -------------- | ---------------- | ------------- |
| AssemblyInfo.cs                       | N\/A   | 0      | 0        | 0       | 0           | 0       | 0              | 0              | 0              | 0                | 0             |
| Interop\\NativeErrorJson.cs           | N\/A   | 0      | 0        | 0       | 0           | 77      | 12             | 0              | 0              | 0                | 89            |
| Interop\\NativeMethods.cs             | N\/A   | 0      | 0        | 0       | 0           | 0       | 0              | 0              | 0              | 0                | 0             |
| Interop\\NativeUtf8.cs                | N\/A   | 0      | 0        | 0       | 0           | 9       | 0              | 0              | 0              | 0                | 9             |
| Interop\\ShimNativeMethods.cs         | N\/A   | 0      | 0        | 0       | 0           | 0       | 0              | 0              | 0              | 0                | 0             |
| MinigrafBindValue.cs                  | N\/A   | 0      | 0        | 0       | 0           | 126     | 2              | 0              | 0              | 0                | 128           |
| MinigrafDatabase.cs                   | 29.27% | 12     | 10       | 0       | 19          | 21      | 0              | 0              | 12             | 29               | 62            |
| MinigrafExceptions.cs                 | N\/A   | 0      | 0        | 0       | 0           | 1       | 0              | 0              | 0              | 0                | 1             |
| MinigrafNativeErrorCategory.cs        | N\/A   | 0      | 0        | 0       | 0           | 0       | 0              | 0              | 0              | 0                | 0             |
| MinigrafOpenOptions.cs                | N\/A   | 0      | 0        | 0       | 0           | 22      | 13             | 0              | 0              | 0                | 35            |
| MinigrafPreparedDatabase.cs           | N\/A   | 0      | 0        | 0       | 0           | 170     | 10             | 0              | 0              | 0                | 180           |
| MinigrafPreparedQuery.cs              | N\/A   | 0      | 0        | 0       | 0           | 45      | 0              | 0              | 0              | 0                | 45            |
| MinigrafRuntimeIdentity.cs            | N\/A   | 0      | 0        | 0       | 0           | 71      | 14             | 0              | 0              | 0                | 85            |
| MinigrafSyncMode.cs                   | N\/A   | 0      | 0        | 0       | 0           | 0       | 0              | 0              | 0              | 0                | 0             |
| MinigrafWriteTransaction.cs           | N\/A   | 0      | 0        | 0       | 0           | 73      | 0              | 0              | 0              | 0                | 73            |
| Native\\NativeLoader.cs               | 17.39% | 16     | 28       | 0       | 48          | 27      | 3              | 0              | 16             | 76               | 122           |
| Native\\SafeMgsDatabaseHandle.cs      | N\/A   | 0      | 0        | 0       | 0           | 7       | 0              | 0              | 0              | 0                | 7             |
| Native\\SafeMinigrafDatabaseHandle.cs | N\/A   | 0      | 0        | 0       | 0           | 7       | 0              | 0              | 0              | 0                | 7             |
| Native\\ShimNativeLoader.cs           | 26.25% | 21     | 20       | 0       | 39          | 10      | 16             | 0              | 21             | 59               | 106           |
| Results\\MinigrafResult.cs            | N\/A   | 0      | 0        | 0       | 0           | 0       | 0              | 0              | 0              | 0                | 0             |
| Results\\MinigrafResultDecoder.cs     | N\/A   | 0      | 0        | 0       | 0           | 152     | 16             | 0              | 0              | 0                | 168           |
| Results\\MinigrafRow.cs               | N\/A   | 0      | 0        | 0       | 0           | 29      | 4              | 0              | 0              | 0                | 33            |
| Results\\MinigrafValue.cs             | N\/A   | 0      | 0        | 0       | 0           | 45      | 2              | 0              | 0              | 0                | 47            |

## The final mutation score is 23.00%

### *Coverage Thresholds: high:80 low:60 break:0*
