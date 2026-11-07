<#
.SYNOPSIS
    Validates the localization catalogs and every key reference that reaches them.

.DESCRIPTION
    The unit tests (LocalizationTests) already cover catalog parity and empty values at runtime.
    This script covers the part that no test can see: keys that are referenced from markup or code
    but never added to the catalogs. CI runs it as the dedicated localization gate.

    Fails when
      * a catalog defines a key twice,
      * a catalog defines an empty value,
      * the catalogs disagree on the key set,
      * a key referenced from XAML ({loc:Localize Key}) or C# (.Get("Key") / .Loc["Key"]) does not exist.

.PARAMETER RepositoryRoot
    Repository root. Defaults to the parent folder of this script.

.PARAMETER LanguageDirectory
    Catalog folder relative to the repository root.

.PARAMETER SourceDirectory
    Folder that is scanned for key references, relative to the repository root.

.EXAMPLE
    pwsh -File tools/Test-Localization.ps1
#>
[CmdletBinding()]
param(
    [string] $RepositoryRoot,
    [string] $LanguageDirectory = 'src/Core/Localization/Lang',
    [string] $SourceDirectory = 'src'
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

# $PSScriptRoot is not populated in parameter defaults, so the fallback is resolved here.
if ([string]::IsNullOrEmpty($RepositoryRoot)) {
    $RepositoryRoot = Split-Path -Parent $PSScriptRoot
    if ([string]::IsNullOrEmpty($RepositoryRoot)) {
        $RepositoryRoot = (Get-Location).Path
    }
}

# Keys are dotted identifiers ("Chat.InputPlaceholder"); requiring a dot keeps unrelated
# .Get("literal") calls out of the report.
$keyPattern = '^[A-Za-z0-9_]+(\.[A-Za-z0-9_]+)+$'

$errors = [System.Collections.Generic.List[string]]::new()

$languagePath = Join-Path -Path $RepositoryRoot -ChildPath $LanguageDirectory
if (-not (Test-Path -LiteralPath $languagePath)) {
    Write-Output "FAILED: catalog folder not found: $languagePath"
    exit 1
}

# ---------------------------------------------------------------------------------------------
# 1. Read every catalog, detecting duplicate keys from the raw text (ConvertFrom-Json silently
#    keeps the last occurrence, so duplicates must be found before parsing).
# ---------------------------------------------------------------------------------------------
$catalogs = [ordered]@{}

foreach ($file in @(Get-ChildItem -LiteralPath $languagePath -Filter '*.json' -File | Sort-Object Name)) {
    $culture = [System.IO.Path]::GetFileNameWithoutExtension($file.Name)
    $raw = Get-Content -LiteralPath $file.FullName -Raw -Encoding UTF8

    $occurrences = [System.Collections.Generic.Dictionary[string, int]]::new([System.StringComparer]::Ordinal)
    foreach ($match in [regex]::Matches($raw, '"((?:[^"\\]|\\.)+)"\s*:')) {
        $name = $match.Groups[1].Value
        if ($occurrences.ContainsKey($name)) {
            $occurrences[$name] = $occurrences[$name] + 1
        }
        else {
            $occurrences[$name] = 1
        }
    }

    $values = [System.Collections.Generic.Dictionary[string, string]]::new([System.StringComparer]::Ordinal)
    foreach ($property in ($raw | ConvertFrom-Json).PSObject.Properties) {
        $values[$property.Name] = [string] $property.Value
    }

    foreach ($pair in $occurrences.GetEnumerator()) {
        if ($pair.Value -gt 1) {
            $errors.Add("Catalog '$culture' defines the key '$($pair.Key)' $($pair.Value) times.")
        }
    }

    foreach ($pair in $values.GetEnumerator()) {
        if ([string]::IsNullOrWhiteSpace($pair.Value)) {
            $errors.Add("Catalog '$culture' has an empty value for '$($pair.Key)'.")
        }
    }

    $catalogs[$culture] = $values
    Write-Output "Catalog '$culture': $($values.Count) keys."
}

if ($catalogs.Count -eq 0) {
    Write-Output "FAILED: no catalogs found in $languagePath"
    exit 1
}

# ---------------------------------------------------------------------------------------------
# 2. Key-set parity: every catalog must define exactly the keys the reference catalog defines.
# ---------------------------------------------------------------------------------------------
$referenceCulture = if ($catalogs.Contains('en')) { 'en' } else { @($catalogs.Keys)[0] }
$referenceKeys = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::Ordinal)
foreach ($key in $catalogs[$referenceCulture].Keys) {
    [void] $referenceKeys.Add($key)
}

foreach ($culture in $catalogs.Keys) {
    if ($culture -eq $referenceCulture) {
        continue
    }

    foreach ($key in $referenceKeys) {
        if (-not $catalogs[$culture].ContainsKey($key)) {
            $errors.Add("Catalog '$culture' is missing '$key' (present in '$referenceCulture').")
        }
    }

    foreach ($key in $catalogs[$culture].Keys) {
        if (-not $referenceKeys.Contains($key)) {
            $errors.Add("Catalog '$culture' defines '$key', which '$referenceCulture' does not have.")
        }
    }
}

# ---------------------------------------------------------------------------------------------
# 3. Key references: everything markup or code asks for must exist in every catalog.
# ---------------------------------------------------------------------------------------------
$references = [System.Collections.Generic.Dictionary[string, System.Collections.Generic.SortedSet[string]]]::new([System.StringComparer]::Ordinal)

function Add-Reference([string] $key, [string] $file) {
    if (-not $references.ContainsKey($key)) {
        $references[$key] = [System.Collections.Generic.SortedSet[string]]::new([System.StringComparer]::Ordinal)
    }
    [void] $references[$key].Add($file)
}

$sourcePath = Join-Path -Path $RepositoryRoot -ChildPath $SourceDirectory
if (-not (Test-Path -LiteralPath $sourcePath)) {
    Write-Output "FAILED: source folder not found: $sourcePath"
    exit 1
}

foreach ($file in @(Get-ChildItem -LiteralPath $sourcePath -Recurse -Filter '*.axaml' -File)) {
    $text = Get-Content -LiteralPath $file.FullName -Raw -Encoding UTF8
    foreach ($match in [regex]::Matches($text, '\{loc:Localize\s+([A-Za-z0-9_.]+)')) {
        Add-Reference -key $match.Groups[1].Value -file $file.FullName
    }
}

# .Get("Key"...), .GetLocalized("Key"...) and the _localization["Key"] indexer.
# Indexer access is restricted to the localization service field: dotted keys are also used for
# unrelated dictionaries (e.g. the "vb.net" language alias in SyntaxHighlighter).
$codePatterns = @(
    '\.Get\(\s*"([A-Za-z0-9_.]+)"',
    '\.GetLocalized\(\s*"([A-Za-z0-9_.]+)"',
    '_localization\[\s*"([A-Za-z0-9_.]+)"\s*\]'
)

foreach ($file in @(Get-ChildItem -LiteralPath $sourcePath -Recurse -Filter '*.cs' -File)) {
    $text = Get-Content -LiteralPath $file.FullName -Raw -Encoding UTF8
    foreach ($pattern in $codePatterns) {
        foreach ($match in [regex]::Matches($text, $pattern)) {
            $key = $match.Groups[1].Value
            if ($key -match $keyPattern) {
                Add-Reference -key $key -file $file.FullName
            }
        }
    }
}

foreach ($pair in $references.GetEnumerator()) {
    foreach ($culture in $catalogs.Keys) {
        if (-not $catalogs[$culture].ContainsKey($pair.Key)) {
            $sources = ($pair.Value | ForEach-Object { $_.Substring($RepositoryRoot.Length).TrimStart('\', '/') }) -join ', '
            $errors.Add("Key '$($pair.Key)' is used in $sources but missing from catalog '$culture'.")
        }
    }
}

foreach ($key in $referenceKeys) {
    if (-not $references.ContainsKey($key)) {
        Write-Output "INFO: '$key' is defined but never referenced."
    }
}

Write-Output "Checked $($references.Count) referenced keys against $($catalogs.Count) catalogs."

if ($errors.Count -gt 0) {
    Write-Output ''
    Write-Output "FAILED: $($errors.Count) localization problem(s):"
    foreach ($problem in $errors) {
        Write-Output "  - $problem"
    }
    exit 1
}

Write-Output 'Localization check passed.'
