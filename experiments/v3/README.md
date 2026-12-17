# Track B — Minigraf v3.0.0-alpha experiments (not Track A)

Experimental only. Track A and the commission branch remain pinned to `minigraf 2.0.12`.
Nothing here is built, packaged, or published by CI.

## Crates

- `fixture-v207` — writes format-v7 fixtures with `minigraf = "=2.0.7"`; `create`, `create-wal`,
  `open <path>` (for v8 refusal check).
- `fixture-v212` — same with `minigraf = "=2.0.12"`.
- `probe` — `minigraf = "=3.0.0-alpha"`: `migrate <src.graph> <workdir> <label>`, `fixes`,
  `stalewal`, `edge`, `factlog`, `lock`, `kill` (and hidden child probes). Destructive operations
  only occur under caller-supplied work directories.
- `shim` — copy of Track A shim with `minigraf = "=3.0.0-alpha"`, experimental identity
  `source_revision: 3`, and `Value::Set`/non-exhaustive match handling.

## Reproduction (win-x64, rustc 1.99.1)

```powershell
$env:PATH="$env:USERPROFILE\.cargo\bin;$env:PATH"
foreach ($c in 'fixture-v207','fixture-v212','probe','shim') {
  Push-Location "experiments/v3/$c"; cargo build --release; Pop-Location
}
$v212 = ".\experiments\v3\fixture-v212\target\release\fixture-v212.exe"
$v207 = ".\experiments\v3\fixture-v207\target\release\fixture-v207.exe"
$probe = ".\experiments\v3\probe\target\release\probe-v3.exe"
& $v212 create D:\temp\trackb\fixtures\v212-basic.graph
& $v212 create-wal D:\temp\trackb\fixtures\v212-wal.graph
& $v207 create D:\temp\trackb\fixtures\v207-basic.graph
& $v207 create-wal D:\temp\trackb\fixtures\v207-wal.graph
& $probe migrate D:\temp\trackb\fixtures\v212-basic.graph D:\temp\trackb\mig\v212-basic v212-basic
& $probe fixes D:\temp\trackb\fixes
& $probe stalewal D:\temp\trackb\stalewal
& $probe edge D:\temp\trackb\edge
& $probe factlog D:\temp\trackb\factlog
& $probe lock D:\temp\trackb\lock
& $probe kill D:\temp\trackb\kill
Push-Location experiments/v3/shim; cargo test --release; Pop-Location
```

## Evidence

Captured logs and conclusions are in
`docs/evidence/MINIGRAFSHARP-UPSTREAM-ALIGNMENT-AND-STORAGE-QUALIFICATION-01/` (documents 16–19 and
`logs/track-b/`). These experiments do not qualify v3 for publication, run cross-RID builds, or
provide power-loss evidence.
