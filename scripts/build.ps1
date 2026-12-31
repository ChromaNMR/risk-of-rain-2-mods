# Builds a mod and packs the zip that goes to Thunderstore. Usage: build.ps1 RainCheck
# Compiles with the .NET Framework C# compiler (C# 5) that ships with Windows, so no SDK is needed, against the game's own
# assemblies and the BepInEx in r2modman's Default profile. The zip also imports into r2modman (Settings > Import local mod).
param(
    [Parameter(Mandatory)][string]$Mod,
    [string]$Game = 'D:\Games\Steam\steamapps\common\Risk of Rain 2',
    [string]$Profile = "$env:APPDATA\r2modmanPlus-local\RiskOfRain2\profiles\Default"
)
$ErrorActionPreference = 'Stop'

$dir = Join-Path (Split-Path $PSScriptRoot) $Mod
if (-not (Test-Path -LiteralPath (Join-Path $dir 'manifest.json'))) { throw "No mod called $Mod." }
$out = Join-Path $dir 'build'
New-Item -ItemType Directory -Force $out | Out-Null
# A folder without src is a modpack: a list of other mods, with nothing to compile.
$code = Test-Path -LiteralPath (Join-Path $dir 'src')

if ($code) {
    $csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    $managed = Join-Path $Game 'Risk of Rain 2_Data\Managed'
    $core = Join-Path $Profile 'BepInEx\core'
    $options = Join-Path $Profile 'BepInEx\plugins\Rune580-Risk_Of_Options\RiskOfOptions\RiskOfOptions.dll'

    # One list for every mod, because the compiler only records the assemblies a mod really uses.
    # The game's mscorlib and netstandard replace the Framework ones (/nostdlib) so types match what Unity loads.
    $refs = @(
        'mscorlib', 'netstandard', 'System', 'System.Core', 'System.Xml', 'System.Xml.Linq',
        'UnityEngine', 'UnityEngine.CoreModule', 'UnityEngine.UI', 'UnityEngine.UIModule', 'UnityEngine.InputLegacyModule',
        'UnityEngine.AudioModule', 'UnityEngine.JSONSerializeModule', 'UnityEngine.UnityWebRequestModule', 'UnityEngine.TextRenderingModule', 'UnityEngine.ImageConversionModule',
        'Unity.TextMeshPro', 'Unity.Addressables', 'Unity.ResourceManager', 'com.unity.multiplayer-hlapi.Runtime',
        'RoR2', 'Facepunch.Steamworks', 'Rewired_Core', 'HGCSharpUtils', 'HGUnityUtils', 'AsyncManagement', 'LegacyResourcesAPI' | ForEach-Object { "$managed\$_.dll" }
        "$core\BepInEx.dll", "$core\0Harmony.dll"
        # Only for the in-game settings page. The mods run without it.
        $options
    ) | ForEach-Object { "/reference:$_" }
    $sources = @(Get-ChildItem -LiteralPath (Join-Path $dir 'src') -Filter *.cs | ForEach-Object FullName)
    # The settings page, for the mods that call it.
    if (Select-String -LiteralPath $sources -SimpleMatch 'SettingsPage.Add(' -Quiet) { $sources += Join-Path (Split-Path $PSScriptRoot) 'shared\SettingsPage.cs' }

    # The sliding boxes in the HUD, the same way.
    if (Select-String -LiteralPath $sources -SimpleMatch 'new SlideBox(' -Quiet) { $sources += Join-Path (Split-Path $PSScriptRoot) 'shared\SlideBox.cs' }

    # Pictures the mod draws with go inside the dll, so they can't be lost or left behind.
    $art = Join-Path $dir 'art'
    $inside = @(if (Test-Path -LiteralPath $art) { Get-ChildItem -LiteralPath $art -File | ForEach-Object { "/resource:$($_.FullName),art.$($_.Name)" } })

    # 1701: the Steam library was built for an older netstandard than the game ships, which Unity loads without trouble.
    & $csc /nologo /nowarn:1701 /noconfig /nostdlib+ /target:library /optimize+ /warn:4 "/out:$out\$Mod.dll" @refs @inside @sources
    if ($LASTEXITCODE -ne 0) { throw "$Mod did not build." }
}

$pkg = Join-Path $out 'package'
if (Test-Path -LiteralPath $pkg) { Remove-Item -LiteralPath $pkg -Recurse -Force }
New-Item -ItemType Directory -Force $pkg | Out-Null
if ($code) {
    $plugins = Join-Path $pkg "plugins\$Mod"
    New-Item -ItemType Directory -Force $plugins | Out-Null
    Copy-Item -LiteralPath "$out\$Mod.dll" $plugins
}
# Anything in a mod's ship folder goes beside its dll.
$ship = Join-Path $dir 'ship'
if (Test-Path -LiteralPath $ship) { Get-ChildItem -LiteralPath $ship -File | Copy-Item -Destination $plugins }
foreach ($f in 'manifest.json', 'README.md', 'icon.png', 'CHANGELOG.md') { Copy-Item -LiteralPath (Join-Path $dir $f) $pkg }
# The licence asks to travel with every copy.
$licence = Join-Path (Split-Path $PSScriptRoot) 'LICENSE'
if (Test-Path -LiteralPath $licence) { Copy-Item -LiteralPath $licence $pkg }

$zip = Join-Path $out "Chroma-$Mod.zip"
if (Test-Path -LiteralPath $zip) { Remove-Item -LiteralPath $zip -Force }
# Written entry by entry with '/', because Compress-Archive in Windows PowerShell 5.1 writes '\', which Thunderstore and
# r2modman on Linux read as part of the file name.
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
$archive = [System.IO.Compression.ZipFile]::Open($zip, 'Create')
try {
    Get-ChildItem -LiteralPath $pkg -Recurse -File | ForEach-Object {
        $entry = $_.FullName.Substring($pkg.Length + 1).Replace('\', '/')
        [void][System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $_.FullName, $entry, 'Optimal')
    }
} finally { $archive.Dispose() }
Write-Host "Built $zip"
