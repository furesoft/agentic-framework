<#
.SYNOPSIS
    Publishes the desktop application and creates the Velopack setup installer plus update packages.

.DESCRIPTION
    Publishes src/App for the requested runtime and feeds the output to `vpk pack`. The version is
    taken from GitVersion (src/App/obj/gitversion.json) unless -PackVersion is passed explicitly.
    Pack id and channel must match AvaloniaAgentWorkspace.Core.Updates.UpdateFeedSettings, otherwise
    the packaged build looks for updates on a feed that does not exist.

    Requires the Velopack CLI: dotnet tool install --global vpk

.PARAMETER Configuration
    Build configuration used for publish and packaging. Default: Release.

.PARAMETER Runtime
    Runtime identifier to publish for. Default: win-x64.

.PARAMETER Channel
    Velopack release channel. Default: win.

.PARAMETER PackVersion
    Overrides the version read from GitVersion.

.PARAMETER PublishDirectory
    Publish output, relative to the repository root. Default: artifacts/publish.

.PARAMETER OutputDirectory
    Velopack package output, relative to the repository root. Default: artifacts/releases.

.PARAMETER FrameworkDependent
    Publishes without bundling the .NET runtime (smaller packages, runtime has to be installed).

.PARAMETER SkipPublish
    Reuses an existing publish directory instead of publishing again.

.EXAMPLE
    ./tools/Pack-Release.ps1

.EXAMPLE
    ./tools/Pack-Release.ps1 -PackVersion 1.0.0 -OutputDirectory artifacts/releases
#>
[CmdletBinding()]
param(
    [string] $Configuration = 'Release',
    [string] $Runtime = 'win-x64',
    [string] $Channel = 'win',
    [string] $PackVersion,
    [string] $PublishDirectory = 'artifacts/publish',
    [string] $OutputDirectory = 'artifacts/releases',
    [switch] $FrameworkDependent,
    [switch] $SkipPublish
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

# $PSScriptRoot is not populated in parameter defaults, so the fallback is resolved here.
$repositoryRoot = Split-Path -Parent $PSScriptRoot
if ([string]::IsNullOrEmpty($repositoryRoot)) {
    $repositoryRoot = (Get-Location).Path
}

$packId = 'AvaloniaAgentWorkspace'
$mainExe = 'AvaloniaAgentWorkspace.App.exe'
$projectPath = Join-Path $repositoryRoot 'src/App/AvaloniaAgentWorkspace.App.csproj'
$iconPath = Join-Path $repositoryRoot 'src/App/Assets/app.ico'
$publishPath = Join-Path $repositoryRoot $PublishDirectory
$outputPath = Join-Path $repositoryRoot $OutputDirectory

function Get-GitVersionProperty {
    <#
    .SYNOPSIS
        Reads a single variable from the GitVersion output produced during the build.
    #>
    param(
        [Parameter(Mandatory = $true)]
        [string] $Name
    )

    $gitVersionFile = Join-Path $repositoryRoot 'src/App/obj/gitversion.json'
    if (-not (Test-Path -LiteralPath $gitVersionFile)) {
        throw "GitVersion output not found at '$gitVersionFile'. Run 'dotnet build' before packaging."
    }

    $variables = Get-Content -LiteralPath $gitVersionFile -Raw | ConvertFrom-Json
    $value = $variables.$Name
    if ([string]::IsNullOrWhiteSpace($value)) {
        throw "GitVersion variable '$Name' is missing in '$gitVersionFile'."
    }

    return [string] $value
}

if ([string]::IsNullOrWhiteSpace($PackVersion)) {
    # FullSemVer keeps the prerelease counter, so consecutive commits produce increasing versions.
    $PackVersion = Get-GitVersionProperty -Name 'FullSemVer'
}

$vpk = Get-Command vpk -ErrorAction SilentlyContinue
if (-not $vpk) {
    throw "The Velopack CLI was not found. Install it with: dotnet tool install --global vpk"
}

if (-not $SkipPublish) {
    Write-Host "Publishing $projectPath ($Configuration, $Runtime) to $publishPath ..."
    if (Test-Path -LiteralPath $publishPath) {
        Remove-Item -LiteralPath $publishPath -Recurse -Force
    }

    $selfContained = if ($FrameworkDependent) { 'false' } else { 'true' }

    dotnet publish $projectPath `
        --configuration $Configuration `
        --runtime $Runtime `
        --self-contained $selfContained `
        --output $publishPath

    if ($LASTEXITCODE -ne 0) {
        throw "dotnet publish failed with exit code $LASTEXITCODE."
    }
}

if (-not (Test-Path -LiteralPath (Join-Path $publishPath $mainExe))) {
    throw "Published entry point '$mainExe' not found in '$publishPath'."
}

Write-Host "Packing $packId $PackVersion (channel '$Channel') to $outputPath ..."

& $vpk.Source pack `
    --packId $packId `
    --packVersion $PackVersion `
    --packDir $publishPath `
    --mainExe $mainExe `
    --runtime $Runtime `
    --packTitle 'Agentic Framework' `
    --packAuthors 'furesoft' `
    --icon $iconPath `
    --channel $Channel `
    --outputDir $outputPath

if ($LASTEXITCODE -ne 0) {
    throw "vpk pack failed with exit code $LASTEXITCODE."
}

Write-Host "Packages created:"
Get-ChildItem -LiteralPath $outputPath |
    Where-Object { $_.Extension -in '.exe', '.nupkg', '.json', '.msi' } |
    ForEach-Object { Write-Host "  $($_.Name)" }
