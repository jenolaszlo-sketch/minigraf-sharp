# 02 - Upstream Build Provenance and Zig Runtime Incorporation Evidence

Commission: `MINIGRAFSHARP-LICENSE-ATTRIBUTION-AND-CORRECTIVE-RELEASE-CLOSURE-01`
Date: 2026-12-21
Deliverables: D02, D03, D04

## 1. Upstream build provenance (A01, D02)

Source: `project-minigraf/minigraf-c` at exactly tag `v2.0.12`
(commit `cabe69ad73b523cc1cba29ed1186d773d4c6768b`), workflows fetched via the
GitHub API and archived in the commission workspace
(`upstream-minigraf-c/{ci,package,release}.yml`).

`package.yml` (the workflow that builds the release archives):

| Platform | Build command | Zig involved |
|---|---|---|
| linux-x86_64 | `cargo zigbuild --release --lib --target x86_64-unknown-linux-gnu.2.17` | **yes** — `pip install ziglang cargo-zigbuild`; zig-target `x86_64-unknown-linux-gnu.2.17` |
| linux-aarch64 | `cargo zigbuild --release --lib --target aarch64-unknown-linux-gnu.2.17` | **yes** — zig-target `aarch64-unknown-linux-gnu.2.17` |
| macos-universal2 | `cargo build --release --lib` per slice + `lipo` | no |
| windows-x86_64 | `cargo build --release --lib --target x86_64-pc-windows-msvc` | no |

Stated purpose in the workflow: pin the glibc 2.17 floor (verified per build by
an `objdump` check: `Highest required glibc: 2.17` in the release log).

Exact toolchain resolution (release run
[44262602814](https://github.com/project-minigraf/minigraf-c/actions/runs/44262602814),
2026-11-18T07:54:59Z, which produced the v2.0.12 release assets; log archived
as `upstream-release-run-44262602814.log` excerpt references in the workspace):

- `Successfully installed cargo-zigbuild-0.24.1 ziglang-0.17.1` (both Linux jobs)
- Zig version therefore **0.17.1**, not pinned in the workflow — resolved by
  pip at run time; pinned here by the run log plus the binary `.comment`
  corroboration (clang/LLD 22.1.8, the clang/LLVM bundled by Zig 0.17.1).

Toolchain wheel pinned by hash (the exact `ziglang` 0.17.1 manylinux_2_12_x86_64
wheel from the build, downloaded to the workspace):
SHA-256 `EA6CC5D87B033CF0AEDFBC8F9549A908CAE6C50AC31F1698188FA48A74524B54`.

Distinguish build tool vs incorporated code:

- **cargo-zigbuild 0.24.1** — a Cargo wrapper that invokes `zig cc` as the
  linker driver. Build tool only; no cargo-zigbuild code enters the binary.
- **Zig 0.17.1** — as a compiler driver, a build tool; but `zig cc` also
  supplies runtime link inputs (CRT, compiler-rt, libunwind, libc stubs) into
  the linked artifact. Whether those inputs are *incorporated* is established
  in §2 below.

## 2. Binary-level evidence (A02, D03/D04)

Analyzed with `readelf`/`objdump`/`strings` (binutils in WSL). Distribution
RID set is {win-x64, linux-x64, osx-arm64}; the linux-arm64 engine binary is
pinned in `native/upstream.json` but not distributed.

### 2.1 linux-x64 `libminigraf.so` (official engine, distributed)

| Property | Value |
|---|---|
| SHA-256 / size | `8F6AF9D6B9C84E4F1CCAB6A3023DC2874B114DFB07E7CD07126FA1D6F03F1AF0` / 2,237,264 bytes |
| `.comment` | `clang version 22.1.8`, `Linker: LLD 22.1.8`, `rustc version 1.100.0 (0ef1bc386 2026-11-09)` |
| `NEEDED` | `libc.so.6`, `ld-linux-x86-64.so.2`, `libpthread.so.0`, `libdl.so.2` |
| glibc version floor | `GLIBC_2.17` (`.gnu.version_r`; max referenced version) |
| Undefined dynamic symbols | 56, all glibc (no `_Unwind_*`, no compiler-rt builtins, no `__cxa_*` beyond `__cxa_thread_atexit_impl` weak) |
| Exported API | 8 `minigraf_*` symbols |
| PLT/GOT relocations referencing `_Unwind` | **0** |
| Unwinding tables | `.eh_frame` 164,780 B, `.eh_frame_hdr` 22,340 B, `.gcc_except_table` 79,184 B present |
| Full symbol table | stripped (63 dynsym ≡ 63 symtab entries) |

**Inference chain (conclusive):**

1. The object is a Rust cdylib; Rust on `x86_64-unknown-linux-gnu` requires the
   `_Unwind_*` runtime (its `unwind`/std machinery references it unconditionally
   on this target). The owned shim — built the ordinary way — demonstrates the
   normal form: `_Unwind_*` as undefined imports resolved from `libgcc_s.so.1`.
2. The engine binary contains `.eh_frame`-based unwinding machinery yet has
   **zero** `_Unwind_*` imports/relocations and **no** `libgcc_s` dependency.
3. Therefore the `_Unwind_*` definitions are inside the binary with hidden
   visibility, supplied at link time by the only toolchain in the chain that
   can provide them: **Zig's bundled LLVM libunwind** (statically linked by
   `zig cc`). The stripped symbol table masks names but not this logical
   necessity.
4. `zig cc` likewise links its on-demand compiler-rt builtins; which exact
   builtins survived linking cannot be enumerated from the stripped binary.
   Per-symbol enumeration would require a controlled reproduction build;
   the attribution treatment covers the toolchain build as a whole (same
   approach the repository already takes for the Rust standard library
   vendor inventory).

### 2.2 linux-x64 `libminigrafsharp_shim.so` (owned shim, distributed)

| Property | Value |
|---|---|
| SHA-256 / size | `A5F06C33595A88B4154B4AAB04E6405AC67F7D49D5AE40349E476D3E6CA801BC` / 3,024,104 bytes |
| `.comment` | `rustc version 1.100.1 (20ddd0171 2026-11-25)`, `GCC: (Ubuntu 15.2.0-16ubuntu1) 15.2.0`, `Linker: LLD 23.1.5 (/checkout/src/llvm-project/…)` — the **Rust-bundled** rust-lld |
| `NEEDED` | `libc.so.6`, `ld-linux-x86-64.so.2`, `libgcc_s.so.1` |
| Unwind | `_Unwind_*` imported (und, versioned `GCC_3.0`–`4.2.0`), resolved from system `libgcc_s` |
| Notable defined symbol | `__udivti3` — a compiler builtin supplied by **Rust's `compiler_builtins`** (part of the Rust project toolchain; already covered by the existing `LICENSES/rust-20ddd0171` attribution) |

**Conclusion:** built with plain rustc on the CI runner (no Zig anywhere in
`.comment` or provenance). The `GCC 15.2.0` comment traces to the host CRT
startup objects; `libgcc_s`/glibc are dynamically linked system libraries.

### 2.3 Other distributed binaries

| Binary | Evidence | Zig code |
|---|---|---|
| osx-arm64 `libminigraf.dylib` (universal2) | upstream workflow builds with plain `cargo` + `lipo`; strings scan: only rustc source-path strings (Rust std's own `backtrace`/libunwind *module* references), no zig/clang markers | no |
| win-x64 `minigraf.dll` | upstream workflow builds with plain `cargo`/MSVC; strings scan clean | no |
| win-x64/osx-arm64 shims | same owned-shim toolchain as §2.2 (rustc, host linker) | no |
| linux-arm64 `libminigraf.so` (pinned, **not distributed**) | `.comment`: `clang 22.1.8` + `clang version 23.1.0git` + `LLD 22.1.8` + `rustc 1.100.0`; no `libgcc_s`; 0 `_Unwind` imports | yes — same obligations; advisory only since it is not in the package |

### 2.4 Binary-level evidence register (D04)

| # | Binary | Component question | Result | Evidence |
|---|---|---|---|---|
| E1 | engine linux-x64 | Zig libunwind incorporated | **Established** | §2.1 inference chain (no libgcc_s, 0 `_Unwind` imports, `.eh_frame` present, zig LLD `.comment`, upstream zigbuild workflow) |
| E2 | engine linux-x64 | Zig compiler-rt builtins incorporated | **Linked by toolchain; per-symbol set unresolved (stripped)** | zig cc driver behavior; attribution covers toolchain build |
| E3 | engine linux-x64 | glibc code incorporated | **Excluded** | dynamic `NEEDED libc.so.6` via Zig glibc stub libraries; stub libraries carry no linked code; `GLIBC_2.17` floor from symbol versioning |
| E4 | engine linux-x64 | Rust std / compiler_builtins incorporated | Established (already attributed) | `.comment` rustc 1.100.0; rustc source-path strings; `LICENSES/rust-0ef1bc386`, `LICENSES/rust-standard-library` |
| E5 | shim linux-x64 | Zig incorporated | **Excluded** | §2.2 |
| E6 | shim linux-x64 | Rust compiler_builtins (`__udivti3`) | Established (already attributed via Rust project licenses) | §2.2 |
| E7 | engine osx / win; shims osx/win | Zig incorporated | **Excluded** | §2.3 |
| E8 | engine linux-arm64 (not distributed) | Zig libunwind + compiler-rt | Established (advisory) | §2.3 |
