[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$Version,

    [Parameter(Mandatory = $false)]
    [string]$Summary = "Automated release update.",

    [Parameter(Mandatory = $false)]
    [string]$ReleaseDate = (Get-Date).ToUniversalTime().ToString('yyyy-MM-dd'),

    [Parameter(Mandatory = $false)]
    [string]$RepoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path,

    [Parameter(Mandatory = $false)]
    [string]$Owner = 'SyedBilal1',

    [Parameter(Mandatory = $false)]
    [string]$Repository = 'BuildingBlocks'
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$Version = $Version.Trim()
if ($Version.StartsWith('v') -or $Version.StartsWith('V')) {
    $Version = $Version.Substring(1)
}

$semverPattern = '^(0|[1-9]\d*)\.(0|[1-9]\d*)\.(0|[1-9]\d*)(?:-[0-9A-Za-z-]+(?:\.[0-9A-Za-z-]+)*)?(?:\+[0-9A-Za-z-]+(?:\.[0-9A-Za-z-]+)*)?$'
if ($Version -notmatch $semverPattern) {
    throw "Invalid SemVer version '$Version'. Expected X.Y.Z (with optional pre-release/build metadata)."
}

if ($ReleaseDate -notmatch '^\d{4}-\d{2}-\d{2}$') {
    throw "Invalid ReleaseDate '$ReleaseDate'. Expected YYYY-MM-DD."
}

$cleanSummary = ($Summary -replace '[\r\n]+', ' ' -replace '\s*\[skip ci\]\s*', ' ').Trim()
if ([string]::IsNullOrWhiteSpace($cleanSummary)) {
    $cleanSummary = "Release SharedFoundation v$Version."
}

$badgeVersion = $Version.Replace('-', '--')

function Read-TextPreservingFormat {
    param([Parameter(Mandatory = $true)][string]$FilePath)

    $bytes = [System.IO.File]::ReadAllBytes($FilePath)
    $hasBom = ($bytes.Length -ge 3 -and $bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF)
    $utf8 = New-Object System.Text.UTF8Encoding($false, $true)
    $offset = 0
    if ($hasBom) { $offset = 3 }
    $text = $utf8.GetString($bytes, $offset, $bytes.Length - $offset)
    $eol = "`n"
    if ($text.Contains("`r`n")) {
        $eol = "`r`n"
    }

    return [PSCustomObject]@{
        Text   = $text
        HasBom = $hasBom
        Eol    = $eol
    }
}

function Write-TextPreservingFormat {
    param(
        [Parameter(Mandatory = $true)][string]$FilePath,
        [Parameter(Mandatory = $true)][string]$Content,
        [Parameter(Mandatory = $true)][bool]$HasBom,
        [Parameter(Mandatory = $true)][string]$Eol
    )

    $normalized = ($Content -replace "`r`n", "`n" -replace "`r", "`n")
    if ($Eol -eq "`r`n") {
        $normalized = $normalized -replace "`n", "`r`n"
    }

    $encoding = New-Object System.Text.UTF8Encoding($HasBom)
    [System.IO.File]::WriteAllText($FilePath, $normalized, $encoding)
}

# 1. Update Directory.Build.props
$propsPath = Join-Path $RepoRoot 'Directory.Build.props'
if (-not (Test-Path -LiteralPath $propsPath)) {
    throw "Directory.Build.props not found at '$propsPath'."
}

$propsInfo = Read-TextPreservingFormat -FilePath $propsPath
if ($propsInfo.Text -notmatch '<Version>[^<]+</Version>') {
    throw "Could not locate <Version>...</Version> in '$propsPath'."
}

$updatedProps = [regex]::Replace(
    $propsInfo.Text,
    '(<Version>)[^<]+(</Version>)',
    "`${1}$Version`${2}",
    1
)
Write-TextPreservingFormat -FilePath $propsPath -Content $updatedProps -HasBom $propsInfo.HasBom -Eol $propsInfo.Eol
Write-Host "Updated Directory.Build.props -> $Version"

# 2. Update .sln SolutionVersion comment header
$slnCandidates = @(Get-ChildItem -LiteralPath $RepoRoot -Filter '*.sln' -File | Sort-Object Name)
if ($slnCandidates.Count -eq 0) {
    throw "No .sln file found in '$RepoRoot'."
}
$slnPath = $slnCandidates[0].FullName
$slnInfo = Read-TextPreservingFormat -FilePath $slnPath

if ($slnInfo.Text -match '(?m)^# SolutionVersion:.*$') {
    $updatedSln = [regex]::Replace(
        $slnInfo.Text,
        '(?m)^# SolutionVersion:.*$',
        "# SolutionVersion: $Version",
        1
    )
}
elseif ($slnInfo.Text -match '(?m)^(# Visual Studio Version [^\r\n]+)') {
    $updatedSln = [regex]::Replace(
        $slnInfo.Text,
        '(?m)^(# Visual Studio Version [^\r\n]+)',
        "`$1`n# SolutionVersion: $Version",
        1
    )
}
elseif ($slnInfo.Text -match '(?m)^(Microsoft Visual Studio Solution File, Format Version [^\r\n]+)') {
    $updatedSln = [regex]::Replace(
        $slnInfo.Text,
        '(?m)^(Microsoft Visual Studio Solution File, Format Version [^\r\n]+)',
        "`$1`n# SolutionVersion: $Version",
        1
    )
}
else {
    throw "Unrecognized .sln header format in '$slnPath'."
}

Write-TextPreservingFormat -FilePath $slnPath -Content $updatedSln -HasBom $slnInfo.HasBom -Eol $slnInfo.Eol
Write-Host "Updated $(Split-Path -Leaf $slnPath) -> # SolutionVersion: $Version"

# 3. Create structured templates for docs/UserGuide.md and docs/ProjectOverview.md if missing
$docsDir = Join-Path $RepoRoot 'docs'
if (-not (Test-Path -LiteralPath $docsDir)) {
    New-Item -ItemType Directory -Path $docsDir -Force | Out-Null
}

$userGuidePath = Join-Path $docsDir 'UserGuide.md'
if (-not (Test-Path -LiteralPath $userGuidePath)) {
    $userGuideTemplate = @"
# SharedFoundation - User Guide

![Target framework](https://img.shields.io/badge/.NET-11.0-512BD4) ![Package version](https://img.shields.io/badge/SharedFoundation-$badgeVersion-226B45)

- **Package ID:** ``SharedFoundation``
- **Current Version:** $Version
- **Target Framework:** ``net11.0`` (C# 15)
- **GitHub Packages Feed:** ``https://nuget.pkg.github.com/$Owner/index.json``

## Quick Start Installation

1. Copy [../templates/consumer.nuget.config](../templates/consumer.nuget.config) to your consuming solution root as ``nuget.config``.
2. Configure ``GITHUB_USERNAME`` and ``GITHUB_PACKAGES_TOKEN`` (classic PAT with ``read:packages``) as described in [CONSUMING_PACKAGE.md](CONSUMING_PACKAGE.md).
3. Install ``SharedFoundation``:

``````bash
dotnet add package SharedFoundation --version $Version
``````

Or add a ``PackageReference`` to your ``.csproj``:

``````xml
<PackageReference Include="SharedFoundation" Version="$Version" />
``````

## Service Registration

``````csharp
using Shared.Foundation.Extensions;

builder.Services.AddSharedFoundationWithPersistence<AppDbContext>(
    builder.Configuration,
    "DefaultConnection",
    typeof(ApplicationAssemblyMarker).Assembly);

builder.Services.AddSharedFoundationExceptionHandling(builder.Configuration);

var app = builder.Build();
app.UseSharedFoundationExceptionHandling();
``````

## Version History

### v$Version - $ReleaseDate

- $cleanSummary
"@
    Write-TextPreservingFormat -FilePath $userGuidePath -Content $userGuideTemplate -HasBom $false -Eol "`n"
    Write-Host "Created missing docs/UserGuide.md template at v$Version"
}

$projectOverviewPath = Join-Path $docsDir 'ProjectOverview.md'
if (-not (Test-Path -LiteralPath $projectOverviewPath)) {
    $projectOverviewTemplate = @"
# SharedFoundation - Project Overview

![Target framework](https://img.shields.io/badge/.NET-11.0-512BD4) ![Package version](https://img.shields.io/badge/SharedFoundation-$badgeVersion-226B45)

- **Package ID:** ``SharedFoundation``
- **Current Version:** $Version
- **Repository:** ``https://github.com/$Owner/$Repository``
- **NuGet Feed:** ``https://nuget.pkg.github.com/$Owner/index.json``

## Overview

``SharedFoundation`` provides Clean Architecture building blocks for ``.NET 11`` microservices, including ``IUnitOfWork``, ``IGenericRepository<T>``, ``IRawSqlExecutor``, MediatR CQRS behaviors, AutoMapper, Redis caching, MassTransit messaging, Okta/JWT authentication, SignalR presence tracking, Aspose.Cells Excel processing, and NetTopologySuite spatial support.

## Consuming the Package

See [CONSUMING_PACKAGE.md](CONSUMING_PACKAGE.md) and [../templates/consumer.nuget.config](../templates/consumer.nuget.config) for feed setup and authentication:

``````xml
<PackageReference Include="SharedFoundation" Version="$Version" />
``````

``````bash
dotnet add package SharedFoundation --version $Version
``````

## Version History

### v$Version - $ReleaseDate

- $cleanSummary
"@
    Write-TextPreservingFormat -FilePath $projectOverviewPath -Content $projectOverviewTemplate -HasBom $false -Eol "`n"
    Write-Host "Created missing docs/ProjectOverview.md template at v$Version"
}

# 4. Sync version references and Version History entries across documentation files
$docPaths = @(
    (Join-Path $RepoRoot 'README.md'),
    $userGuidePath,
    $projectOverviewPath
)

foreach ($docPath in $docPaths) {
    if (-not (Test-Path -LiteralPath $docPath)) {
        continue
    }

    $docInfo = Read-TextPreservingFormat -FilePath $docPath
    $content = $docInfo.Text

    # Update Shields.io package version badges
    $content = [regex]::Replace(
        $content,
        'https://img\.shields\.io/badge/Shared(?:\.)?Foundation-[^)\s]+-([0-9A-Fa-f]{6}|[a-z]+)',
        "https://img.shields.io/badge/SharedFoundation-$badgeVersion-`$1"
    )

    # Update Current Version / Version bullet lines and Markdown table cells
    $content = [regex]::Replace(
        $content,
        '(?m)^(-\s+\*\*Current Version:\*\*\s*)(?:`?)[^`\r\n]+(?:`?)(\s*)$',
        "`${1}$Version`${2}"
    )
    $content = [regex]::Replace(
        $content,
        '(?m)^(\|\s*\*\*Current Version\*\*\s*\|\s*`?)([^|`\s\r\n]+)(`?\s*\|)',
        "`${1}$Version`${3}"
    )

    # Update <PackageReference Include="SharedFoundation" Version="..." />
    $content = [regex]::Replace(
        $content,
        '(<PackageReference\s+Include="SharedFoundation"\s+Version=")[^"]+(")',
        "`${1}$Version`${2}"
    )

    # Update dotnet add [project] package SharedFoundation --version ...
    $content = [regex]::Replace(
        $content,
        '(dotnet\s+add\s+(?:[^\r\n`"]*?\s)?package\s+SharedFoundation\s+--version\s+)[^\s`"]+',
        "`${1}$Version"
    )

    # Insert ### v<Version> - <ReleaseDate> under ## Version History (or ## Changelog / ## Versioning) if absent
    $escapedVer = [regex]::Escape($Version)
    if ($content -notmatch "(?m)^#{2,3}\s+v$escapedVer(?:\s|$)") {
        $entryBlock = "### v$Version - $ReleaseDate`n`n- $cleanSummary"
        if ($content -match '(?m)^## (?:Version History|Changelog|Versioning)\s*$') {
            $content = [regex]::Replace(
                $content,
                '(?m)^(## (?:Version History|Changelog|Versioning))[ \t]*\r?$',
                "`$1`n`n$entryBlock",
                1
            )
        }
        else {
            $content = $content.TrimEnd() + "`n`n## Version History`n`n$entryBlock`n"
        }
    }

    Write-TextPreservingFormat -FilePath $docPath -Content $content -HasBom $docInfo.HasBom -Eol $docInfo.Eol
    Write-Host "Updated documentation file: $(Resolve-Path -LiteralPath $docPath -Relative)"
}
