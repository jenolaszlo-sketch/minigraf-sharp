# Native provenance manifest - MinigrafSharp 0.1.0-preview.6 candidate

Commission: `MINIGRAFSHARP-UPSTREAM-ALIGNMENT-AND-STORAGE-QUALIFICATION-01`
Authoritative repository file: `native/upstream.json` (evidence commit updates the win-x64 shim hash bind; see section 5).
Hash algorithm: SHA-256 (hex). All values verified locally from downloaded CI run `50152606332` artifacts and upstream release assets.

## 1. Upstream identity

| Item | Value |
|---|---|
| Minigraf repository | `https://github.com/project-minigraf/minigraf` |
| Minigraf tag / version | `v2.0.12` / `2.0.12` |
| Minigraf core commit | `8ef9d46c6b3d0023cea7a9a4613f20032d484866` |
| minigraf-c repository | `https://github.com/project-minigraf/minigraf-c` |
| minigraf-c tag / version | `v2.0.12` / `2.0.12` |
| minigraf-c commit | `cabe69ad73b523cc1cba29ed1186d773d4c6768b` |
| C header `minigraf.h` | 1,297 bytes, SHA-256 `8603C0745EDE143BC9C231E2812E7BCDC2E9B37186CF3E99E8E8F9AE442ADE7D` (hash-identical to v2.0.5/v2.0.7) |
| crates.io `minigraf 2.0.12` tarball | 1,516,885 bytes, SHA-256 `C65A2FFAA48374088F02C4D2824EF50B9D5F8705D35A28611674B385B17B290B` |
| File format | v7 (`4D 47 52 46 07 00 00 00`) |

## 2. Official release assets and extracted engine binaries

| RID | Asset | Asset SHA-256 | Binary | Binary bytes | Binary SHA-256 | Qualified |
|---|---|---|---|---|---|---|
| win-x64 | `minigraf-c-v2.0.12-windows-x86_64.zip` | `E745B0DAB9EEA06FE22F211AD815912B985A4434C77011FD4143B2F17233541E` | `minigraf.dll` | 2,228,736 | `876C8BA4E5DC5CAD528007F761A74C58D55FD5D80F7E29E3AB6EA19262A8B1AD` | yes |
| linux-x64 | `minigraf-c-v2.0.12-linux-x86_64.tar.gz` | `A30E405E761608190F6D29B976EE60DDFD5C54AB7A269439340E388D79C1CB0D` | `libminigraf.so` | 2,237,264 | `8F6AF9D6B9C84E4F1CCAB6A3023DC2874B114DFB07E7CD07126FA1D6F03F1AF0` | yes |
| linux-arm64 | `minigraf-c-v2.0.12-linux-aarch64.tar.gz` | `F0BA7520F6FBFD25F34E721050CD0732502E7150CD194F5011C25DD9338003A0` | `libminigraf.so` | 1,921,888 | `E290B8D3692057EC6BC74A5C7BBE013D4FBCB4892BF5565D5EEFAB5C7C1B78EB` | no (not packaged) |
| osx-x64 | `minigraf-c-v2.0.12-macos-universal2.tar.gz` | `F86A87E89A97B622B9778633A003F17D183D606AF74BD79C4FC8F3683ACA0867` | `libminigraf.dylib` | 5,028,752 | `8A8E653F44F32061E4F63598E53F7A58E2E88A36880B021E8A17DD7DC9902736` | no (not packaged) |
| osx-arm64 | `minigraf-c-v2.0.12-macos-universal2.tar.gz` | `F86A87E89A97B622B9778633A003F17D183D606AF74BD79C4FC8F3683ACA0867` | `libminigraf.dylib` | 5,028,752 | `8A8E653F44F32061E4F63598E53F7A58E2E88A36880B021E8A17DD7DC9902736` | yes |

## 3. Owned shim provenance

| Item | Value |
|---|---|
| Source | `native/shim` (owned, this repository) |
| Crate | `minigrafsharp-shim`, `minigraf = "=2.0.12"` (`Cargo.lock` committed), not published to crates.io |
| Shim ABI | `0.1.0` (unchanged) |
| Source revision | `2` (from `native/shim/identity.json`; was 1) |
| Identity token | `{"shim_abi":"0.1.0","shim_source_revision":2,"core_version":"2.0.12","core_commit":"8ef9d46c6b3d0023cea7a9a4613f20032d484866"}` |
| Generated header | `native/include/minigrafsharp_shim.h`, 6,745 bytes, SHA-256 `38B7FEE0FD4A1454D63E12E0CEEBCD22B756316E342E719D88E95C20570FBA92` (unchanged; cbindgen 0.29.4, 22 exports) |
| Toolchain (all RIDs) | `rustc 1.100.1 (20ddd0171 2026-11-25)`, `cargo 1.100.1 (3acc79c0c 2026-11-05)`, `cbindgen 0.29.4` |

| RID | Shim binary | Bytes | SHA-256 | CI run |
|---|---|---|---|---|
| win-x64 | `minigrafsharp_shim.dll` | 2,361,856 | `FE3E52C951DBA35A1868523FC2A208B389382F9999EDF7FC6932A787982DEFC1` | 50152606332 |
| linux-x64 | `libminigrafsharp_shim.so` | 3,024,104 | `A5F06C33595A88B4154B4AAB04E6405AC67F7D49D5AE40349E476D3E6CA801BC` | 50152606332 |
| osx-arm64 | `libminigrafsharp_shim.dylib` | 2,561,872 | `05FEF68C23E3A064C565E45C5EA7E8D4E5A5A5466810516BFE4CFAD8166BDE4D` | 50152606332 |

## 4. Candidate package

| Item | Value |
|---|---|
| File | `MinigrafSharp.0.1.0-preview.6.nupkg` |
| Bytes | 6,924,443 |
| SHA-256 | `C611ABD905F4386DFCF49149E351712D6F151F739DFA02746AE4E18C4CAA58F1` |
| Built by | CI run `50152606332`, job `pack` (job id 154668572906), commit `5dad5d0d43b1268857f29e9109cfdc09ab09f92a` |
| nuspec repository | `url=https://github.com/jenolaszlo-sketch/minigraf-sharp.git`, `commit=5dad5d0d43b1268857f29e9109cfdc09ab09f92a` |
| Entries | 17 (2 TFM assemblies + XML docs, LICENSE, NOTICE, README, nuspec, 6 native files, package metadata) |
| Managed dependencies | none |
| Verification | `eng/Verify-Package.ps1` PASSED (all checks, `logs/ci/verify-package-final.log`); `eng/Verify-NativeStaging.ps1` passed all RIDs (`logs/ci/verify-staging-final.log`) |

## 5. Reproducibility observation and hash binding

- Engine binaries (all RIDs) are byte-identical to the official upstream release binaries and between CI runs.
- Linux-x64 and osx-arm64 shim binaries are byte-identical between run `50149647879` (commit `aa9db19`) and run `50152606332` (commit `5dad5d0`).
- **win-x64 shim is not byte-reproducible across builds.** Run `50149647879` produced `3FC3A2DE77273F8CEB2A0FC32A744C4F321031A4960DA78FAF58EC987F2947C6`; run `50152606332` produced `FE3E52C951DBA35A1868523FC2A208B389382F9999EDF7FC6932A787982DEFC1`; both 2,361,856 bytes. Exactly 24 bytes differ: 2 changed bytes at PE `TimeDateStamp` (offset 0x108), three 2-byte debug-directory timestamp fields (offsets 0x1EA3B4, 0x1EA3D0, 0x1EA3EC), and a 16-byte debug identifier (offsets 0x1EA538-0x1EA547). Same source, pin, identity values and toolchain. Interpreted as timestamp/debug identity embedded by the Windows linker; not a source or dependency difference.
- `native/upstream.json` at `5dad5d0` still pinned the superseded `3FC3A2DE...` hash while the package built by that commit contains `FE3E52C9...`. The evidence commit binds the win-x64 shim pin to `FE3E52C9...` (the exact artifact in the verified package). Package bytes are unchanged by this documentation/provenance commit.
- Consequence for publication: any future rebuild (for example a new CI run on a later release commit) will produce a different win-x64 shim and package hash; the publish workflow verifies that run's own artifact, so the owner must treat the exact committed hash as per-run evidence and re-verify after any rebuild. Linux/osx and engines remain deterministic across runs.

## 6. Chain of custody verification chain

1. Upstream release assets downloaded by `eng/Get-Native.ps1`, zip/tar SHA-256 matched against `native/upstream.json`, extracted engine binary SHA-256 matched.
2. `eng/Build-Shim.ps1` builds the owned shim with `cargo --locked` tests + release build on the native OS, stages it with `minigrafsharp-shim.json` (hash, bytes, identity, toolchain, crate pin).
3. `eng/Verify-NativeStaging.ps1` verifies staged inventory, hashes, manifests, format/arch.
4. `dist` uploads `staging-<rid>`; `pack` downloads those exact three artifacts, runs `Verify-NativeStaging` and `Verify-Package`, and packs with `-p:MinigrafSharpEnablePack=true`; no rebuild in `pack` or `consume`.
5. `Verify-Package.ps1` checks managed TFMs, license/legal/readme/nuspec, package id/version/license/repository, zero managed deps, exact RID set, each native entry against pinned metadata, each shim entry present + matches staging manifest + byte-identical to staged qualification artifact, no forbidden payload, no duplicate entries.
6. Negative controls NC-02 (tampered package native) and NC-03 (tampered staging manifest) both fail verification as expected; NC-01 identity mismatch is refused by the managed loader before native use.
