<#
.SYNOPSIS
  Verifies a built MinigrafSharp .nupkg against the pinned native metadata.

.DESCRIPTION
  Opens the package as an archive and fails on any mismatch: missing TFM,
  missing or unexpected RID native asset, native hash mismatch against
  native/upstream.json, missing license/notice/readme, wrong package
  identity, or forbidden payload (staging archives, test binaries, VCS
  data, secrets). No extraction to disk; entries are hashed in place.

.PARAMETER PackagePath
  Path to the .nupkg. Defaults to the newest package under artifacts/packages.

.PARAMETER ExpectedRids
  RIDs expected to be packaged. Defaults to the qualified set
  (win-x64, linux-x64, osx-arm64). Update together with the library csproj,
  eng/Verify-NativeStaging.ps1 and docs.

.PARAMETER StagingRoot
  Staging root the package was assembled from. Each packaged shim entry is
  hashed against the staged manifest produced by the qualification build
  (locally-built shims are not byte-reproducible across environments; the
  chain of custody is staged binary -> staged manifest -> package entry).
  Defaults to native/staging.

.EXAMPLE
  powershell -NoProfile -ExecutionPolicy Bypass -File eng/Verify-Package.ps1
#>
[CmdletBinding()]
param(
    [string]$PackagePath = "",
    [string[]]$ExpectedRids = @("win-x64", "linux-x64", "osx-arm64"),
    [string]$StagingRoot = "",
    [string]$ExpectedCommit = ""
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot
$upstreamPath = Join-Path $repoRoot "native/upstream.json"
$upstream = Get-Content -LiteralPath $upstreamPath -Raw | ConvertFrom-Json
if ([string]::IsNullOrWhiteSpace($StagingRoot)) { $StagingRoot = Join-Path $repoRoot "native/staging" }

if (-not $ExpectedCommit) {
    $ExpectedCommit = git -C $repoRoot rev-parse --verify HEAD
    if ($LASTEXITCODE -ne 0) { throw "Cannot resolve expected package source revision." }
}
if ($ExpectedCommit -cnotmatch '^[0-9a-f]{40}$') { throw "ExpectedCommit must be a full Git commit SHA." }

[xml]$project = Get-Content -LiteralPath (Join-Path $repoRoot "src/MinigrafSharp/MinigrafSharp.csproj") -Raw
$packageVersion = $project.SelectSingleNode("/Project/PropertyGroup/Version").InnerText
$repositoryUrl = $project.SelectSingleNode("/Project/PropertyGroup/RepositoryUrl").InnerText

if ([string]::IsNullOrWhiteSpace($PackagePath)) {
    $pkgDir = Join-Path $repoRoot "artifacts/packages"
    $newest = Get-ChildItem -Path $pkgDir -Filter *.nupkg -ErrorAction SilentlyContinue |
        Sort-Object LastWriteTime -Descending | Select-Object -First 1
    if ($null -eq $newest) {
        throw "No .nupkg found under $pkgDir. Build one first (see docs/packaging.md)."
    }
    $PackagePath = $newest.FullName
}

if (-not (Test-Path -LiteralPath $PackagePath)) {
    throw "Package not found: $PackagePath"
}

$failures = New-Object System.Collections.Generic.List[string]
function Check([bool]$Condition, [string]$Name) {
    if ($Condition) {
        Write-Host "PASS: $Name"
    }
    else {
        Write-Host "FAIL: $Name"
        $failures.Add($Name)
    }
}

# Shim artifact names follow the loader convention; the `shim.assets` record
# is optional provenance, so the name must not depend on its presence.
function Get-ShimBinaryName([string]$rid) {
    if ($rid.StartsWith("win-", [StringComparison]::OrdinalIgnoreCase)) { return "minigrafsharp_shim.dll" }
    if ($rid.StartsWith("osx-", [StringComparison]::OrdinalIgnoreCase)) { return "libminigrafsharp_shim.dylib" }
    return "libminigrafsharp_shim.so"
}

function Get-EntrySha256($entry) {
    $sha = [System.Security.Cryptography.SHA256]::Create()
    try {
        $stream = $entry.Open()
        try {
            $hash = $sha.ComputeHash($stream)
            return ([System.BitConverter]::ToString($hash) -replace "-", "")
        }
        finally { $stream.Dispose() }
    }
    finally { $sha.Dispose() }
}

Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip = [System.IO.Compression.ZipFile]::OpenRead((Resolve-Path $PackagePath).Path)
try {
    $names = @($zip.Entries | ForEach-Object { $_.FullName })
    Write-Host "Package: $PackagePath"
    Write-Host "Entries: $($names.Count)"

    $tfms = @($project.SelectSingleNode("/Project/PropertyGroup/TargetFrameworks").InnerText -split ';' |
        Sort-Object)
    $managed = @($names | Where-Object { $_ -like 'lib/*.dll' } | Sort-Object)
    $expectedManaged = @($tfms | ForEach-Object { "lib/$_/MinigrafSharp.dll" })
    Check (($managed -join ',') -ceq ($expectedManaged -join ',')) "exact managed assembly set"

    # Packaging must preserve the reviewed files byte-for-byte.
    $legalFiles = @(
        "LICENSE", "NOTICE", "README.md", "THIRD-PARTY-NOTICES.txt",
        "LICENSES/minigraf/LICENSE-APACHE", "LICENSES/minigraf/LICENSE-MIT",
        "LICENSES/minigraf-c/LICENSE-APACHE", "LICENSES/minigraf-c/LICENSE-MIT",
        "LICENSES/rust-0ef1bc386/COPYRIGHT", "LICENSES/rust-0ef1bc386/LICENSE-APACHE",
        "LICENSES/rust-0ef1bc386/LICENSE-MIT", "LICENSES/rust-20ddd0171/COPYRIGHT",
        "LICENSES/rust-20ddd0171/LICENSE-APACHE", "LICENSES/rust-20ddd0171/LICENSE-MIT",
        "LICENSES/rust-standard-library/COPYRIGHT-library.html"
    )
    $rustLicenseNames = @(
        "Apache-2.0", "BSD-2-Clause", "CC-BY-SA-4.0", "GCC-exception-3.1", "GPL-2.0-only",
        "GPL-3.0-or-later", "ISC", "LLVM-exception", "MIT", "NCSA", "OFL-1.1", "Unicode-3.0"
    )
    $legalFiles += $rustLicenseNames | ForEach-Object { "LICENSES/rust-standard-library/licenses/$_.txt" }
    foreach ($path in $legalFiles) {
        $entry = $zip.GetEntry($path)
        Check ($null -ne $entry) "$path present"
        if ($entry) {
            $source = Join-Path $repoRoot $path
            Check ((Get-EntrySha256 $entry) -ceq (Get-FileHash -LiteralPath $source).Hash) "$path matches source"
        }
    }

    $core = $upstream.minigraf.tag
    $binding = $upstream."minigraf-c".tag
    $notice = $zip.GetEntry("NOTICE")
    if ($notice) {
        $reader = [IO.StreamReader]::new($notice.Open())
        try { $noticeText = $reader.ReadToEnd() } finally { $reader.Dispose() }
        $declaration = @($noticeText -split '\r?\n' | Where-Object { $_ -clike 'Pinned baseline:*' })
        Check ($declaration.Count -eq 1 -and $declaration[0] -ceq
            "Pinned baseline: Minigraf $core, minigraf-c $binding (see native/upstream.json).") "NOTICE native versions match native/upstream.json"
    }

    $code = [char]96
    $docDeclarations = @{
        "README.md" = @("Pinned baseline: Minigraf core $code$core$code, minigraf-c $code$binding$code")
        "docs/native-boundary.md" = @(
            "Pinned baseline: Minigraf core $code$core$code",
            "($code$($upstream.minigraf.commit)$code), minigraf-c $code$binding$code",
            "($code$($upstream."minigraf-c".commit)$code). Full provenance"
        )
        "docs/compatibility.md" = @(
            "| Minigraf core | $code$core$code ",
            "| minigraf-c | $code$binding$code "
        )
    }
    foreach ($path in ($docDeclarations.Keys | Sort-Object)) {
        $lines = Get-Content -LiteralPath (Join-Path $repoRoot $path)
        foreach ($prefix in $docDeclarations[$path]) {
            $matchingLines = @($lines | Where-Object { $_.StartsWith($prefix, [StringComparison]::Ordinal) })
            Check ($matchingLines.Count -eq 1) "$path declares the pinned version ($prefix)"
        }
    }

    # Package identity from the nuspec inside the archive.
    $nuspecEntry = $zip.GetEntry("MinigrafSharp.nuspec")
    Check ($null -ne $nuspecEntry) "nuspec present"
    if ($null -ne $nuspecEntry) {
        $reader = New-Object System.IO.StreamReader($nuspecEntry.Open())
        try { [xml]$nuspec = $reader.ReadToEnd() } finally { $reader.Dispose() }
        $meta = $nuspec.package.metadata
        Check ($meta.id -eq "MinigrafSharp") "package id is MinigrafSharp"
        Check ($meta.version -ceq $packageVersion) "package version matches project ($packageVersion)"
        Check ($meta.license.type -eq "expression" -and $meta.license.'#text' -eq "Apache-2.0") "license is Apache-2.0 expression"
        $repository = $meta.SelectSingleNode("*[local-name()='repository']")
        Check ($null -ne $repository -and $repository.GetAttribute("type") -ceq "git" -and
            $repository.GetAttribute("url") -ceq $repositoryUrl -and
            $repository.GetAttribute("commit") -ceq $ExpectedCommit) "package repository provenance matches the expected commit"
        $depNodes = $meta.SelectNodes(".//*[local-name()='dependency']")
        Check ($depNodes.Count -eq 0) "no external managed runtime dependencies"
    }

    # Native RID assets: present, hash-matches upstream.json, correct set.
    $packagedRids = @($names | ForEach-Object {
            if ($_ -match '^runtimes/([^/]+)/native/') { $Matches[1] }
        } | Sort-Object -Unique)
    $expectedSet = @($ExpectedRids | Sort-Object -Unique)
    Check (($packagedRids -join ",") -eq ($expectedSet -join ",")) `
        "packaged RIDs are exactly [$($expectedSet -join ', ')] (found [$($packagedRids -join ', ')])"

    $expectedNative = foreach ($rid in $ExpectedRids) {
        "runtimes/$rid/native/$($upstream.assets."$rid".binary)"
        "runtimes/$rid/native/$(Get-ShimBinaryName $rid)"
    }
    $nativeEntries = @($names | Where-Object { $_ -like 'runtimes/*/native/*' } | Sort-Object)
    Check (($nativeEntries -join ',') -ceq (($expectedNative | Sort-Object) -join ',')) "exact native runtime inventory"

    foreach ($rid in $ExpectedRids) {
        $asset = $upstream.assets."$rid"
        if ($null -eq $asset) { Check $false "upstream metadata for $rid"; continue }
        $entryName = "runtimes/$rid/native/$($asset.binary)"
        Check ($names -contains $entryName) "$rid native entry present ($($asset.binary))"
        if ($names -contains $entryName) {
            $entry = $zip.Entries | Where-Object { $_.FullName -eq $entryName } | Select-Object -First 1
            $actual = Get-EntrySha256 $entry
            $expected = $asset.binary_sha256.ToUpperInvariant()
            Check ($actual -eq $expected) "$rid native SHA-256 matches pinned metadata"
        }
        $shimBinaryName = Get-ShimBinaryName $rid
        $shimEntryName = "runtimes/$rid/native/$shimBinaryName"
        Check ($names -contains $shimEntryName) "$rid shim entry present ($shimBinaryName)"
        $shimManifestPath = Join-Path (Join-Path $StagingRoot $rid) "minigrafsharp-shim.json"
        if (-not (Test-Path -LiteralPath $shimManifestPath)) {
            Check $false "$rid staged shim manifest present for chain-of-custody ($shimManifestPath)"
            continue
        }
        $shimManifest = Get-Content -LiteralPath $shimManifestPath -Raw | ConvertFrom-Json
        $shimExpected = "$($shimManifest.binary_sha256)".ToUpperInvariant()
        $shimStagedPath = Join-Path (Join-Path $StagingRoot $rid) $shimBinaryName
        if (-not (Test-Path -LiteralPath $shimStagedPath)) {
            Check $false "$rid staged shim binary present for chain-of-custody"
            continue
        }
        $shimStagedHash = (Get-FileHash -LiteralPath $shimStagedPath -Algorithm SHA256).Hash.ToUpperInvariant()
        Check ($shimStagedHash -eq $shimExpected) "$rid staged shim matches its qualification manifest"
        if ($names -contains $shimEntryName) {
            $shimEntry = $zip.Entries | Where-Object { $_.FullName -eq $shimEntryName } | Select-Object -First 1
            $shimActual = Get-EntrySha256 $shimEntry
            Check ($shimActual -eq $shimExpected) "$rid packaged shim matches the staged qualification artifact"
        }
    }

    # Forbidden payload.
    $forbidden = @($names | Where-Object {
            $_ -match '\.(nupkg|snupkg|zip|tar\.gz|tar\.xz)$' -or
            $_ -match '^\.git' -or
            $_ -match '(^|/)(MinigrafSharp\.Tests|MinigrafSharp\.IntegrationTests|MinigrafSharp\.QualificationTests|MinigrafSharp\.QuickStart)(/|$)' -or
            $_ -match 'minigrafsharp-native\.json$' -or
            $_ -match 'staging/' -or
            # Binary payloads are allowed only as managed lib/<tfm>/ assemblies
            # or RID native assets under runtimes/<rid>/native/.
            ($_ -match '\.(dll|so|dylib)$' -and $_ -notmatch '^runtimes/[^/]+/native/' -and $_ -notmatch '^lib/[^/]+/')
        })
    Check ($forbidden.Count -eq 0) "no forbidden payload (found: $($forbidden -join ', '))"

    # Duplicate entry names make hash checks ambiguous; reject them.
    $duplicates = @($zip.Entries | Group-Object FullName | Where-Object { $_.Count -gt 1 })
    Check ($duplicates.Count -eq 0) "no duplicate archive entries (found: $(($duplicates | ForEach-Object Name) -join ', '))"
}
finally {
    $zip.Dispose()
}

if ($failures.Count -gt 0) {
    Write-Host ""
    Write-Host "$($failures.Count) PACKAGE VERIFICATION CHECK(S) FAILED"
    exit 1
}

Write-Host ""
Write-Host "PACKAGE VERIFICATION PASSED"
exit 0
