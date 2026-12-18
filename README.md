# MinigrafSharp

An idiomatic, safe .NET binding for [Minigraf](https://github.com/project-minigraf/minigraf),
an embedded single-file bi-temporal graph database with Datalog queries.

> MinigrafSharp is an independent .NET binding for Minigraf and is not
> currently an official Project Minigraf package.

> Status: preview release candidate `0.1.0-preview.6` (unpublished; owner
> review pending), qualified by CI for
> `win-x64`, `linux-x64` and `osx-arm64` (`net8.0`/`net10.0`, NativeAOT on
> net10.0). The public API is `MinigrafDatabase.OpenMemory()` /
> `Open(string)` plus `ExecuteRaw(string)` returning raw native JSON,
> `Execute(string)` returning typed `MinigrafResult` values, and
> `Checkpoint()` for explicit WAL flushes, against the pinned native engine.
> The qualified native surface (ADR 0002/0003) adds the provisional
> prepared-query surface (`MinigrafPreparedDatabase`, `MinigrafPreparedQuery`,
> `MinigrafBindValue`), explicit write transactions
> (`MinigrafPreparedDatabase.BeginWrite` / `MinigrafWriteTransaction`),
> typed open options (`MinigrafOpenOptions`, `MinigrafSyncMode`), structured
> native errors (`MinigrafNativeErrorCategory` plus
> `NativeCategory`/`NativeCode`), typed Ref/Keyword result values, and
> verified runtime identity (`MinigrafRuntimeIdentity`). Published previews
> are available on NuGet.org under the `MinigrafSharp` package id. See
> [docs/product-spec.md](docs/product-spec.md) and [ROADMAP.md](ROADMAP.md).

> MinigrafSharp currently targets Minigraf 2.0.12 (pinned core refreshed
> 2026-12-17 from 2.0.7; no C ABI change and no managed public API change).
> The upstream v2 storage engine still has known edge cases around
> same-transaction multi-values, explicit-transaction retract/re-assert,
> valid-time windows, checkpoint atomicity and graph/WAL generation
> mismatch. See [docs/v2-qualification.md](docs/v2-qualification.md).
> Prepared queries executed on the thread holding an active write
> transaction are now refused by core 2.0.12 with structured `INT-001`.

## Install

When published, install with no native setup, Rust, or environment
variables:

```sh
dotnet add package MinigrafSharp
```

Until then, build the preview package locally (see
[docs/packaging.md](docs/packaging.md)):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File eng/Get-Native.ps1 -Rid win-x64
dotnet pack src/MinigrafSharp/MinigrafSharp.csproj `
  -c Release -p:MinigrafSharpEnablePack=true -o artifacts/packages
```

## Try it

Prerequisites: .NET 8 or .NET 10 SDK.

```powershell
# From a repository checkout: fetch the pinned native asset, then run.
powershell -NoProfile -ExecutionPolicy Bypass -File eng/Get-Native.ps1
dotnet build MinigrafSharp.slnx -c Release
dotnet run --project samples/MinigrafSharp.QuickStart -c Release -f net10.0
```

```csharp
using MinigrafSharp;

using var db = MinigrafDatabase.OpenMemory();

db.Execute(
    """(transact [[:alice :name "Alice"]])""");

var result = (MinigrafQueryResult)db.Execute(
    """(query [:find ?name :where [?e :name ?name]])""");

Console.WriteLine(result.Rows[0]["?name"].GetString());

// Raw escape hatch: exact native JSON, no decoding.
string raw = db.ExecuteRaw(
    """(query [:find ?name :where [?e :name ?name]])""");

// File-backed use with an explicit checkpoint.
using (var fileDb = MinigrafDatabase.Open("example.minigraf"))
{
    fileDb.Execute(
        """(transact [[:alice :name "Alice"]])""");

    fileDb.Checkpoint();
}
```

Native refs and keywords arrive as strings at this boundary, and
non-finite floats arrive as null; see
[docs/native-boundary.md](docs/native-boundary.md).

Pinned baseline: Minigraf core `v2.0.12`, minigraf-c `v2.0.12`
(see [native/upstream.json](native/upstream.json)).
Qualified and packaged platforms: `win-x64`, `linux-x64`, `osx-arm64`
(engine lifecycle, raw/typed execution, prepared queries, explicit
transactions, typed options, structured errors, typed Ref/Keyword values,
runtime identity, file persistence, storage/recovery/temporal
qualification, NativeAOT, trimming). No backup or crash-safety guarantees
are claimed beyond the qualified observations in
[docs/v2-qualification.md](docs/v2-qualification.md).

## Learn more

- [Product spec](docs/product-spec.md): goals, non-goals, milestones.
- [Packaging](docs/packaging.md): package layout, RID support, provenance, verifiers.
- [Architecture](docs/architecture.md): managed/native boundary and ownership.
- [Native boundary](docs/native-boundary.md): exact C ABI, provenance, loading.
- [Compatibility](docs/compatibility.md): RID status, wrapper/core matrix.
- [v2 qualification](docs/v2-qualification.md): reliability boundary and known upstream limitations, with the v2.0.7 and v2.0.12 requalification reruns appended.
- [Hardening](docs/hardening.md): stress, loader/tamper matrices, privacy, release decision.
- [Verification](docs/verification.md): executed M0–M2.5 evidence.
- [Decision 0001](docs/decisions/0001-wrap-official-minigraf-c.md): why we wrap minigraf-c.
- [ROADMAP.md](ROADMAP.md) and [CHANGELOG.md](CHANGELOG.md).

## License and attribution

MinigrafSharp is [Apache-2.0](LICENSE); see [NOTICE](NOTICE) for upstream attribution.
Minigraf/minigraf-c are MIT OR Apache-2.0.
