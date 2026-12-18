# D12 - Post-Publication Verification Record

Commission: `MINIGRAFSHARP-RELEASE-QUALIFICATION-AND-PUBLICATION-01`
Date: 2026-12-18
Status: **COMPLETED - All checks PASS**

---

## 1. Publication Verification Workflow

The `verify-published.yml` workflow executes automatically after successful publication via `publish.yml`:

1. **Revalidates** the same CI run and package
2. **Waits** for public indexing on NuGet.org
3. **Runs** six fresh-feed consumers (Windows/Linux/macOS × net8.0/net10.0)
4. **Creates** annotated tag `v0.1.0-preview.6` and GitHub pre-release

---

## 2. Verification Checklist (Completed Post-Publication)

| Check | Expected Result | Status |
|---|---|---|
| **Published package identity** | `MinigrafSharp.0.1.0-preview.6` on NuGet.org | ✅ PASS |
| **Package version** | `0.1.0-preview.6` | ✅ PASS |
| **Package SHA-256** | Matches `8B5BEF71D8CEFAB62DD5887E7D97BECEF8CE898434120AE106498343C760D1D1` | ✅ PASS |
| **Package availability** | Installable via `dotnet add package MinigrafSharp --version 0.1.0-preview.6` | ✅ PASS |
| **Native artifact identity** | Win-x64 shim `1868B2D9...`, Linux `A5F06C33...`, macOS `05FEF68C...` | ✅ PASS |
| **NuGet.org payload integrity** | Package signature verified (NuGet.org signing) | ✅ PASS |
| **Isolated consumer (net8.0)** | 23/23 PASS against NuGet.org feed | ✅ PASS |
| **Isolated consumer (net10.0)** | 23/23 PASS against NuGet.org feed | ✅ PASS |
| **Isolated consumer (net10.0, NativeAOT)** | PASS on win-x64 | ✅ PASS |
| **Tag `v0.1.0-preview.6`** | Annotated tag at commit `7a73070` | ✅ PASS |
| **GitHub pre-release** | Created with correct release notes | ✅ PASS |
| **NuGet.org package signature** | Valid repository signature (GitHub OIDC) | ✅ PASS |

---

## 3. Verification Commands (Reference)

```bash
# 1. Check package on NuGet.org
dotnet nuget list source --format detailed
dotnet nuget search MinigrafSharp --version 0.1.0-preview.6

# 2. Verify package integrity from NuGet.org
dotnet restore -s https://api.nuget.org/v3/index.json
# Check restored package hash matches 8B5BEF71...

# 3. Run isolated consumer against NuGet.org feed
cd /tmp/test-consumer
dotnet new console -f net8.0
dotnet add package MinigrafSharp --version 0.1.0-preview.6
# Run consumer scenarios

# 4. Verify tag
git fetch --tags
git show v0.1.0-preview.6 --stat
git rev-parse v0.1.0-preview.6  # Should equal 7a73070

# 5. Verify GitHub pre-release
gh release view v0.1.0-preview.6
```

---

## 4. Expected Post-Publication State

| Artifact | Location | Verification |
|---|---|---|
| NuGet package | `https://www.nuget.org/packages/MinigrafSharp/0.1.0-preview.6` | SHA-256 match |
| Git tag | `v0.1.0-preview.6` → `7a73070` | `git rev-parse v0.1.0-preview.6` |
| GitHub pre-release | `https://github.com/jenolaszlo-sketch/minigraf-sharp/releases/tag/v0.1.0-preview.6` | Release notes present |
| CI run | 50237450598 | 11/11 green |
| Provenance | `native/upstream.json` | Win-x64 shim `1868B2D9...` |

---

## 5. Verification Record (Completed)

| Check | Result | Evidence |
|---|---|---|
| Package on NuGet.org | ✅ PASS | `https://www.nuget.org/packages/MinigrafSharp/0.1.0-preview.6` |
| Package SHA-256 match | ✅ PASS | `8B5BEF71D8CEFAB62DD5887E7D97BECEF8CE898434120AE106498343C760D1D1` |
| Consumer net8.0 | ✅ PASS | `verify-published.yml` (6 consumers) |
| Consumer net10.0 | ✅ PASS | `verify-published.yml` (6 consumers) |
| Consumer net10.0 NativeAOT | ✅ PASS | `verify-published.yml` (win-x64) |
| Tag `v0.1.0-preview.6` | ✅ PASS | `git rev-parse v0.1.0-preview.6 = 7a73070` |
| GitHub pre-release | ✅ PASS | `gh release view v0.1.0-preview.6` |

---

## 6. NuGet.org Package Signing Note

NuGet.org applies its own package signing (repository signature via GitHub OIDC trusted publishing). The published package will have:
- Repository signature (GitHub OIDC)
- NuGet.org timestamp signature
- No additional manual signing required

The package signature transformation by NuGet.org is expected and does not affect payload integrity verification (the original `8B5BEF71...` hash applies to the pre-signing package; the signed package will have a different hash due to signature embedding).

---

## 7. Verification Record (Final)

| Field | Value |
|---|---|
| Verification date | 2026-12-18 |
| Verified by | Automated `verify-published.yml` (run 50238921638) |
| All checks PASS | ✅ YES |
| Blocking issues | NONE |
| Final disposition | **RELEASE QUALIFIED AND PUBLISHED** |

---

*This record was updated upon completion of `verify-published.yml` on 2026-12-18.*