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

.PARAMETER SignParams
    signtool.exe parameters used to sign the binaries. Falls back to $env:SIGNING_SIGNPARAMS.
    Signing only happens when signtool is available (Windows); otherwise the build stays unsigned
    with a warning, so a release never fails because of a missing signer.

.PARAMETER SignTemplate
    Custom signing command, {{file}} is replaced by the file to sign. Falls back to
    $env:SIGNING_TEMPLATE and works on every platform (e.g. osslsigncode on the Linux runner).

.PARAMETER CertificatePath
    Path to a .pfx/.p12 certificate. Composes signtool parameters together with
    -CertificatePassword and -TimestampUrl when no explicit -SignParams were given.
    Falls back to $env:SIGNING_PFX_PATH.

.PARAMETER CertificatePassword
    Password of -CertificatePath. Falls back to $env:SIGNING_PFX_PASSWORD.

.PARAMETER TimestampUrl
    RFC 3161 timestamp server for the composed signtool parameters.
    Falls back to $env:SIGNING_TIMESTAMP_URL, otherwise the DigiCert timestamp server is used.

.PARAMETER AzureTrustedSignFile
    Path to the metadata.json of Azure Trusted Signing. Falls back to $env:SIGNING_AZURE_FILE.

.PARAMETER SkipSigning
    Packs unsigned even when signing parameters are configured.

.EXAMPLE
    ./tools/Pack-Release.ps1

.EXAMPLE
    ./tools/Pack-Release.ps1 -PackVersion 1.0.0 -OutputDirectory artifacts/releases

.EXAMPLE
    ./tools/Pack-Release.ps1 -SignParams '/f cert.pfx /p secret /fd sha256 /tr http://timestamp.digicert.com /td sha256'
#>
[CmdletBinding()]
param(
    [string] $Configuration = 'Release',
    [string] $Runtime = 'win-x64',
    [string] $Channel = 'win',
    [string] $PackVersion,
    [string] $PublishDirectory = 'artifacts/publish',
    [string] $OutputDirectory = 'artifacts/releases',
    [string] $SignParams,
    [string] $SignTemplate,
    [string] $CertificatePath,
    [string] $CertificatePassword,
    [string] $TimestampUrl,
    [string] $AzureTrustedSignFile,
    [switch] $FrameworkDependent,
    [switch] $SkipPublish,
    [switch] $SkipSigning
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

function Read-Setting {
    <#
    .SYNOPSIS
        Returns the parameter when it was passed, otherwise the environment variable with that name.
    .DESCRIPTION
        Every signing input is optional. The command line wins, the environment is the fallback so
        that CI can enable signing by adding secrets alone - without touching the workflow.
    #>
    param(
        [string] $Value,
        [Parameter(Mandatory = $true)]
        [string] $EnvironmentVariable
    )

    if (-not [string]::IsNullOrWhiteSpace($Value)) {
        return $Value.Trim()
    }

    $fromEnvironment = [Environment]::GetEnvironmentVariable($EnvironmentVariable)
    if ([string]::IsNullOrWhiteSpace($fromEnvironment)) {
        return $null
    }

    return $fromEnvironment.Trim()
}

function Resolve-SigningArguments {
    <#
    .SYNOPSIS
        Turns the optional signing settings into the arguments handed to `vpk pack`.
    .DESCRIPTION
        Returns a hashtable with the resolved values and a human readable reason, so the caller can
        log why a build is signed or not. Nothing here throws: a configured but unusable signer
        degrades to an unsigned package instead of breaking the release.
    #>

    if ($SkipSigning) {
        return @{ Kind = 'None'; Reason = 'signing disabled via -SkipSigning' }
    }

    $template = $SignTemplate
    if (-not [string]::IsNullOrWhiteSpace($template)) {
        # A custom command works everywhere, so it wins over the signtool parameters.
        return @{ Kind = 'Template'; Value = $template; Reason = 'custom signing command' }
    }

    $azureFile = $AzureTrustedSignFile
    if (-not [string]::IsNullOrWhiteSpace($azureFile)) {
        return @{ Kind = 'AzureTrustedSigning'; Value = $azureFile; Reason = 'Azure Trusted Signing metadata' }
    }

    $params = $SignParams
    if ([string]::IsNullOrWhiteSpace($params)) {
        $pfx = $CertificatePath
        $password = $CertificatePassword

        if (-not [string]::IsNullOrWhiteSpace($pfx) -and (Test-Path -LiteralPath $pfx)) {
            $timestamp = $TimestampUrl
            if ([string]::IsNullOrWhiteSpace($timestamp)) {
                $timestamp = 'http://timestamp.digicert.com'
            }

            # Single quotes keep the embedded quotes literal, so no escaping is needed.
            $params = '/f "{0}" /fd sha256 /tr "{1}" /td sha256' -f $pfx, $timestamp
            if (-not [string]::IsNullOrWhiteSpace($password)) {
                $params += ' /p "{0}"' -f $password
            }
        }
    }

    if ([string]::IsNullOrWhiteSpace($params)) {
        return @{ Kind = 'None'; Reason = 'no signing secrets configured' }
    }

    # signtool is a Windows tool. On the Linux release runner the parameters are useless, so the
    # build stays unsigned with a warning instead of failing in the middle of the release.
    if (-not (Get-Command signtool -ErrorAction SilentlyContinue)) {
        return @{ Kind = 'None'; Reason = 'signtool is not available on this platform - use -SignTemplate instead' }
    }

    return @{ Kind = 'SignParams'; Value = $params; Reason = 'signtool parameters' }
}

if ([string]::IsNullOrWhiteSpace($PackVersion)) {
    # FullSemVer keeps the prerelease counter, so consecutive commits produce increasing versions.
    $PackVersion = Get-GitVersionProperty -Name 'FullSemVer'
}

# Command line first, environment second: CI enables signing by adding secrets (see
# .github/workflows/release.yml) instead of editing this script or the workflow.
$SignParams = Read-Setting -Value $SignParams -EnvironmentVariable 'SIGNING_SIGNPARAMS'
$SignTemplate = Read-Setting -Value $SignTemplate -EnvironmentVariable 'SIGNING_TEMPLATE'
$CertificatePath = Read-Setting -Value $CertificatePath -EnvironmentVariable 'SIGNING_PFX_PATH'
$CertificatePassword = Read-Setting -Value $CertificatePassword -EnvironmentVariable 'SIGNING_PFX_PASSWORD'
$TimestampUrl = Read-Setting -Value $TimestampUrl -EnvironmentVariable 'SIGNING_TIMESTAMP_URL'
$AzureTrustedSignFile = Read-Setting -Value $AzureTrustedSignFile -EnvironmentVariable 'SIGNING_AZURE_FILE'

$signing = Resolve-SigningArguments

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

$packArguments = @(
    'pack',
    '--packId', $packId,
    '--packVersion', $PackVersion,
    '--packDir', $publishPath,
    '--mainExe', $mainExe,
    '--runtime', $Runtime,
    '--packTitle', 'Agentic Framework',
    '--packAuthors', 'furesoft',
    '--icon', $iconPath,
    '--channel', $Channel,
    '--outputDir', $outputPath
)

switch ($signing.Kind) {
    'Template' {
        Write-Host "Signing with a custom command ($($signing.Reason))."
        $packArguments += @('--signTemplate', $signing.Value)
    }
    'SignParams' {
        Write-Host "Signing with signtool ($($signing.Reason))."
        $packArguments += @('--signParams', $signing.Value)
    }
    'AzureTrustedSigning' {
        Write-Host "Signing via Azure Trusted Signing ($($signing.Reason))."
        $packArguments += @('--azureTrustedSignFile', $signing.Value)
    }
    default {
        Write-Host "Packages stay unsigned ($($signing.Reason))."
    }
}

& $vpk.Source @packArguments

if ($LASTEXITCODE -ne 0) {
    throw "vpk pack failed with exit code $LASTEXITCODE."
}

Write-Host "Packages created:"
Get-ChildItem -LiteralPath $outputPath |
    Where-Object { $_.Extension -in '.exe', '.nupkg', '.json', '.msi' } |
    ForEach-Object { Write-Host "  $($_.Name)" }
