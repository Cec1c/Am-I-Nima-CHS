[CmdletBinding()]
param(
    [string]$GameDir = 'D:\SteamLibrary\steamapps\common\Am I Nima',
    [string]$BaseZip,
    [string]$ManagedDir,
    [switch]$SkipCompile
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$repoRoot = Split-Path -Parent $PSScriptRoot
$GameDir = [IO.Path]::GetFullPath($GameDir)
if (!$ManagedDir) { $ManagedDir = Join-Path $GameDir 'Am I Nima_Data\Managed' }
$ManagedDir = [IO.Path]::GetFullPath($ManagedDir)
if (!(Test-Path -LiteralPath (Join-Path $ManagedDir 'Assembly-CSharp.dll'))) {
    throw "Game assembly not found in ManagedDir: $ManagedDir"
}

$bepRoot = Join-Path $GameDir 'BepInEx'
$coreDll = Join-Path $bepRoot 'core\BepInEx.dll'
$pluginDll = Join-Path $bepRoot 'plugins\NimaChineseSearch.dll'
$handwritingName = 'YangRenDongZhuShiTi-2.ttf'
$handwritingSource = Join-Path $repoRoot ('fonts\' + $handwritingName)
$handwritingTarget = Join-Path $bepRoot ('plugins\' + $handwritingName)
if (!(Test-Path -LiteralPath $handwritingSource)) { throw "Handwriting font not found: $handwritingSource" }
$textureSource = Join-Path $repoRoot 'zh\Texture'
foreach ($name in @('DiaryPages.png', 'DiaryPages_Night.png', 'Basement_Corkboard.png')) {
    if (!(Test-Path -LiteralPath (Join-Path $textureSource $name))) { throw "Chinese texture not found: $name" }
}
$sourceTextureFiles = @(Get-ChildItem -LiteralPath $textureSource -Filter '*.png' -File | Sort-Object Name)

# SkipCompile is for an already-built v2.5 plugin, never an older DLL.
if ($SkipCompile) {
    if (!(Test-Path -LiteralPath $pluginDll)) { throw 'SkipCompile requires an installed v2.5 NimaChineseSearch.dll.' }
    if ([Reflection.AssemblyName]::GetAssemblyName($pluginDll).Version -ne [version]'2.5.0.0') {
        throw 'SkipCompile requires NimaChineseSearch assembly version 2.5.0.0.'
    }
}

if (!(Test-Path -LiteralPath $coreDll)) {
    if (!$BaseZip -or !(Test-Path -LiteralPath $BaseZip)) {
        throw 'BepInEx runtime is missing. Supply -BaseZip with Am_I_Nima_CHS_Patch_v1.0.zip.'
    }
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $archive = [IO.Compression.ZipFile]::OpenRead([IO.Path]::GetFullPath($BaseZip))
    try {
        foreach ($entry in $archive.Entries) {
            $name = $entry.FullName.Replace('\', '/')
            if (!$entry.Name) { continue }
            # Copy only the runtime/font. Dictionaries, plugin and translator config come from this repo.
            $runtimeFile = $name.StartsWith('BepInEx/core/') -or $name.StartsWith('BepInEx/plugins/') -or
                ($name.StartsWith('BepInEx/config/') -and $name.EndsWith('.cfg')) -or
                $name -in @('winhttp.dll', 'doorstop_config.ini', '.doorstop_version', 'arialuni_sdf_u2022')
            if (!$runtimeFile -or $name.EndsWith('/NimaChineseSearch.dll')) { continue }
            $destination = [IO.Path]::GetFullPath((Join-Path $GameDir $name))
            if (!$destination.StartsWith($GameDir.TrimEnd('\') + '\', [StringComparison]::OrdinalIgnoreCase)) {
                throw "Archive entry escapes GameDir: $name"
            }
            [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($destination)) | Out-Null
            [IO.Compression.ZipFileExtensions]::ExtractToFile($entry, $destination, $true)
        }
    }
    finally { $archive.Dispose() }
    Write-Host 'Base runtime and font extracted.'
}

$requiredRuntime = @(
    $coreDll,
    (Join-Path $bepRoot 'core\0Harmony.dll'),
    (Join-Path $bepRoot 'plugins\XUnity.AutoTranslator\XUnity.AutoTranslator.Plugin.Core.dll'),
    (Join-Path $GameDir 'arialuni_sdf_u2022'),
    (Join-Path $GameDir 'winhttp.dll'),
    (Join-Path $GameDir 'doorstop_config.ini')
)
foreach ($file in $requiredRuntime) {
    if (!(Test-Path -LiteralPath $file)) { throw "Runtime is incomplete: $file" }
}

[IO.Directory]::CreateDirectory((Split-Path -Parent $pluginDll)) | Out-Null
if (!$SkipCompile) {
    $dotnet = (Get-Command dotnet -ErrorAction Stop).Source
    $sdkLines = & $dotnet --list-sdks
    if ($LASTEXITCODE -ne 0) { throw 'dotnet --list-sdks failed.' }
    $compilers = @(foreach ($line in $sdkLines) {
        if ($line -match '^([0-9]+\.[0-9]+\.[0-9]+) \[(.+)\]$') {
            $compiler = Join-Path $Matches[2] ($Matches[1] + '\Roslyn\bincore\csc.dll')
            if (Test-Path -LiteralPath $compiler) {
                [PSCustomObject]@{ Version = [version]$Matches[1]; Path = $compiler }
            }
        }
    })
    if ($compilers.Count -eq 0) { throw 'No stable .NET SDK Roslyn csc.dll found. Install a .NET SDK.' }
    $csc = ($compilers | Sort-Object Version -Descending | Select-Object -First 1).Path
    $referenceNames = @(
        'mscorlib.dll', 'netstandard.dll', 'System.dll',
        'Assembly-CSharp.dll', 'UnityEngine.dll', 'UnityEngine.CoreModule.dll',
        'UnityEngine.InputLegacyModule.dll', 'UnityEngine.ImageConversionModule.dll',
        'UnityEngine.TextRenderingModule.dll', 'UnityEngine.TextCoreFontEngineModule.dll',
        'UnityEngine.UIModule.dll', 'UnityEngine.UI.dll', 'Unity.TextMeshPro.dll', 'Unity.Localization.dll'
    )
    $references = @($coreDll, (Join-Path $bepRoot 'core\0Harmony.dll'))
    foreach ($name in $referenceNames) {
        $reference = Join-Path $ManagedDir $name
        if (!(Test-Path -LiteralPath $reference)) { throw "Compiler reference not found: $reference" }
        $references += $reference
    }
    # Compile beside the final DLL, replace it only after a clean compiler exit.
    $buildDir = Join-Path (Split-Path -Parent $pluginDll) '.nima-build'
    [IO.Directory]::CreateDirectory($buildDir) | Out-Null
    $candidate = Join-Path $buildDir 'NimaChineseSearch.dll'
    $arguments = @('exec', $csc, '/nologo', '/target:library', '/nostdlib+', '/deterministic+', '/optimize+', '/warn:4', '/warnaserror+', "/out:$candidate")
    foreach ($reference in $references) { $arguments += "/reference:$reference" }
    $arguments += Join-Path $repoRoot 'NimaChineseSearch.cs'
    Write-Host "Compiler: $csc"
    & $dotnet @arguments
    if ($LASTEXITCODE -ne 0) { throw "Plugin compilation failed: exit $LASTEXITCODE" }
    Move-Item -LiteralPath $candidate -Destination $pluginDll -Force
    Remove-Item -LiteralPath $buildDir
    Write-Host 'Compile PASS: 0 errors, 0 warnings (warnings treated as errors).'
}

$textTarget = Join-Path $bepRoot 'Translation\zh\Text'
$textureTarget = Join-Path $bepRoot 'Translation\zh\Texture'
$configTarget = Join-Path $bepRoot 'config'
foreach ($directory in @($textTarget, $textureTarget, $configTarget)) { [IO.Directory]::CreateDirectory($directory) | Out-Null }
$sourceTextFiles = @(Get-ChildItem -LiteralPath (Join-Path $repoRoot 'zh\Text') -Filter '*.txt' -File | Sort-Object Name)
foreach ($file in $sourceTextFiles) { Copy-Item -LiteralPath $file.FullName -Destination (Join-Path $textTarget $file.Name) -Force }
foreach ($file in $sourceTextureFiles) { Copy-Item -LiteralPath $file.FullName -Destination (Join-Path $textureTarget $file.Name) -Force }
Copy-Item -LiteralPath (Join-Path $repoRoot 'config\AutoTranslatorConfig.ini') -Destination (Join-Path $configTarget 'AutoTranslatorConfig.ini') -Force
Copy-Item -LiteralPath $handwritingSource -Destination $handwritingTarget -Force

# Independent readback: every installed data file must match the source bytes.
$copies = @(
    @{ Source = $handwritingSource; Target = $handwritingTarget },
    @{ Source = (Join-Path $repoRoot 'config\AutoTranslatorConfig.ini'); Target = (Join-Path $configTarget 'AutoTranslatorConfig.ini') }
)
foreach ($file in $sourceTextFiles) { $copies += @{ Source = $file.FullName; Target = (Join-Path $textTarget $file.Name) } }
foreach ($file in $sourceTextureFiles) { $copies += @{ Source = $file.FullName; Target = (Join-Path $textureTarget $file.Name) } }
foreach ($copy in $copies) {
    if ((Get-FileHash -LiteralPath $copy.Source).Hash -ne (Get-FileHash -LiteralPath $copy.Target).Hash) {
        throw "Installed file differs from source: $($copy.Target)"
    }
}
$installedConfig = Get-Content -LiteralPath (Join-Path $configTarget 'AutoTranslatorConfig.ini') -Raw
foreach ($setting in @('MaxCharactersPerTranslation=2500', 'EnableTextureTranslation=False', 'EnableTextureScanOnSceneLoad=False', 'IgnoreTextStartingWith=\u180e;\u200b;', 'FallbackFontTextMeshPro=arialuni_sdf_u2022')) {
    if (!$installedConfig.Contains($setting)) { throw "Installed config missing: $setting" }
}
if ([Reflection.AssemblyName]::GetAssemblyName($pluginDll).Version -ne [version]'2.5.0.0') { throw 'Installed plugin version mismatch.' }
Write-Host "Install PASS: $GameDir"
Write-Host "Plugin: 2.5.0.0; dictionaries: $($sourceTextFiles.Count); custom textures: $($sourceTextureFiles.Count); handwriting font: $handwritingName; SHA256 readback: PASS."
Write-Host 'Start the game in English. F8 switches bilingual cards / original artwork; Alt+T toggles XUnity text.'
