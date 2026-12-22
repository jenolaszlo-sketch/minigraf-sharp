# 03 - Third-Party Attribution Register and Determination

Commission: `MINIGRAFSHARP-LICENSE-ATTRIBUTION-AND-CORRECTIVE-RELEASE-CLOSURE-01`
Date: 2026-12-21
Deliverables: D05, D06

## 1. Component-level attribution register (D05)

Incorporation values: **Established** (proven in the distributed binary),
**Excluded** (proven absent from the distributed set), **Unresolved** (linked
but not symbol-enumerable), or **n/a**.

| Component | Provenance (source, revision, toolchain) | Incorporation | License (verified) | Obligation | Evidence | Candidate coverage (before this commission) |
|---|---|---|---|---|---|---|
| Minigraf core | project-minigraf/minigraf v2.0.12, commit `8ef9d46c`; Rust 1.100.0 | via official engine binary | MIT OR Apache-2.0 (MIT route) | include both license texts | `native/upstream.json`; `LICENSES/minigraf/*` | existing ✓ |
| minigraf-c (C ABI shim) | project-minigraf/minigraf-c v2.0.12, commit `cabe69ad`; Rust 1.100.0 + crates | official engine binary | MIT OR Apache-2.0 (MIT route) | include both license texts | `LICENSES/minigraf-c/*` | existing ✓ (added in predecessor) |
| Rust project code + std vendor inventory | rustc 1.100.0 (`0ef1bc386`) engine; rustc 1.100.1 (`20ddd0171`) shim | established (both binaries) | MIT OR Apache-2.0 (MIT route); separate portions retain own terms | include COPYRIGHT/LICENSE texts + vendor inventory | `LICENSES/rust-0ef1bc386`, `LICENSES/rust-20ddd0171`, `LICENSES/rust-standard-library` | existing ✓ |
| Rust crates (anyhow…zmij, per Cargo.lock) | crates.io pinned in engine lockfile `cabe69ad…` and `native/shim/Cargo.lock` | per-binary (linkage may omit some) | MIT OR Apache-2.0; Unlicense OR MIT (byteorder, memchr); BSD-3-Clause (sha1_smol) | include notice texts | `THIRD-PARTY-NOTICES.txt` | existing ✓ |
| Rust compiler_builtins (e.g. shim `__udivti3`) | part of Rust project toolchain | established | MIT OR Apache-2.0 (Rust project) | covered by Rust project attribution | doc 02 §2.2 (E6) | existing ✓ (within Rust attribution) |
| **Zig runtime: LLVM libunwind** | Zig 0.17.1 (pip `ziglang` wheel, SHA-256 `EA6CC5D8…`), cargo-zigbuild 0.24.1; upstream release run 44262602814 | **Established** in distributed linux-x64 engine binary | **Apache-2.0 WITH LLVM-exception** (LLVM Project, exact `lib/libunwind/LICENSE.TXT`) | include license text | doc 02 §2.1 (E1); wheel extraction `zig-0.17.1-licenses/` | **missing → added by this commission** |
| **Zig runtime: compiler-rt builtins** | Zig 0.17.1, same wheel, `lib/compiler_rt/` | linked by toolchain; per-symbol set unresolved (stripped binary) | **MIT** (Zig project); in-source derivation notes to LLVM compiler-rt (Apache-2.0 WITH LLVM-exception) and musl (MIT) where applicable | include Zig license text + scope/derivation note (vendor-build scope, mirroring the Rust vendor-inventory approach) | doc 02 §2.1 (E2) | **missing → added by this commission** |
| glibc (system, dynamic) | target system `libc.so.6`, `GLIBC_2.17` floor via Zig stubs | excluded (no code incorporated) | LGPL-2.1-or-later (system library, dynamically linked) | none for dynamic system libraries | doc 02 §2.1 (E3) | n/a (documented scope note added) |
| libgcc_s (system, dynamic) | target system, shim only | excluded (dynamic) | GPL-3.0-or-later WITH GCC Runtime Library Exception | none for dynamic system libraries | doc 02 §2.2 (E5) | n/a |
| macOS/Windows engine + shims | plain cargo / rustc host toolchains | Zig excluded | — | none | doc 02 §2.3 (E7) | n/a |

## 2. Determination (D06)

**Z2 — Additional attribution is required.**

Basis:

1. The distributed linux-x64 engine binary incorporates Zig-provided runtime
   code — at minimum the LLVM libunwind implementation, proven by the
   conclusive inference chain in doc 02 §2.1 — under
   Apache-2.0 WITH LLVM-exception, which carries a redistribution notice
   obligation that the sealed candidate does not discharge.
2. The same link incorporates Zig compiler-rt builtins (toolchain-linked,
   symbol set not enumerable from the stripped binary) under the Zig project
   MIT license with documented upstream derivations — same gap.
3. The sealed candidate's attribution (Rust crates + Rust std + upstream
   engine/shim licenses) is otherwise correct and complete; the macOS/Windows
   binaries and the owned shims need no Zig attribution.
4. No legal certainty beyond the available evidence is claimed: per-symbol
   enumeration of the incorporated Zig compiler-rt subset is a documented
   limitation; the attribution therefore covers the toolchain build (the same
   convention the repository already applies to the Rust standard library).

This is **not** Z1 (existing attribution insufficient) and **not** Z3 (the
material facts are established; the residual per-symbol enumeration gap is a
scope convention, not material uncertainty about whether Zig code is present).

Per commission §5, the Z2 path applies: a separately identified corrective
successor candidate is produced (doc 04), preserving all native binaries byte
for byte and retaining version `0.1.0-preview.7` (explicitly documented; both
artifact identities and evidence histories are preserved).
