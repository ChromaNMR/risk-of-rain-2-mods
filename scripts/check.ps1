# Catches what would spoil a release, before Thunderstore makes it permanent. Usage: check.ps1 RainCheck,HostReady, or none for every public mod and the modpack.
param([string[]]$Mods = @('ActiveHexes', 'FreeMouse', 'HostReady', 'MimicMarker', 'PartyDamage', 'PlayStationIcons', 'QuickLobby', 'QuietWarBonds', 'RainCheck', 'SeekerHud', 'ChromaPack'))
$ErrorActionPreference = 'Stop'
$Mods = @($Mods | ForEach-Object { $_ -split ',' } | Where-Object { $_ })   # `just` passes the list as one string
$Root = Split-Path $PSScriptRoot
Add-Type -AssemblyName System.Drawing
$Failed = $false

foreach ($Mod in $Mods) {
    $Dir = Join-Path $Root $Mod
    if (-not (Test-Path -LiteralPath (Join-Path $Dir 'manifest.json'))) { throw "No mod called $Mod." }
    $Manifest = Get-Content -Raw -LiteralPath (Join-Path $Dir 'manifest.json') | ConvertFrom-Json
    $Pack = -not (Test-Path -LiteralPath (Join-Path $Dir 'src'))   # a modpack has no code, only a list of mods
    $Source = if ($Pack) { '' } else { (Get-ChildItem -LiteralPath (Join-Path $Dir 'src') -Filter *.cs | ForEach-Object { Get-Content -Raw -LiteralPath $_.FullName }) -join "`n" }
    $Readme = Get-Content -Raw -LiteralPath (Join-Path $Dir 'README.md')
    $Code = [regex]::Match($Source, 'const string Version = "([^"]+)"').Groups[1].Value
    $Log = [regex]::Match((Get-Content -Raw -LiteralPath (Join-Path $Dir 'CHANGELOG.md')), '(?m)^## (\S+)').Groups[1].Value
    $Version = $Manifest.version_number
    $Icon = [System.Drawing.Image]::FromFile((Join-Path $Dir 'icon.png'))
    $Size = "$($Icon.Width)x$($Icon.Height)"
    $Icon.Dispose()

    $Problems = @(
        if ($Version -notmatch '^\d+\.\d+\.\d+$') { "version $Version is not x.y.z" }
        if (-not $Pack -and $Code -ne $Version) { "code says $Code, manifest says $Version" }
        if ($Log -ne $Version) { "newest changelog entry is $Log, manifest says $Version" }
        if ($Manifest.name -ne $Mod) { "manifest name is $($Manifest.name)" }
        if ($Manifest.description.Length -gt 250) { "description is $($Manifest.description.Length) characters, over 250" }
        if (-not $Manifest.website_url) { 'website_url is empty' }
        if ($Pack) {
            # The versions are typed by hand, so they are compared with the mods' own. Thunderstore rejects one it doesn't have.
            foreach ($Entry in $Manifest.dependencies) {
                $Team, $Name, $Listed = $Entry -split '-'
                $Theirs = Join-Path $Root "$Name\manifest.json"
                if ($Team -ne 'ChromaNMR' -or -not (Test-Path -LiteralPath $Theirs)) { "lists $Entry, which isn't one of these mods"; continue }
                $Now = (Get-Content -Raw -LiteralPath $Theirs | ConvertFrom-Json).version_number
                if ($Listed -ne $Now) { "lists $Name $Listed, but its manifest says $Now" }
            }
        } elseif (@($Manifest.dependencies).Count -ne 1 -or $Manifest.dependencies[0] -notmatch '^bbepis-BepInExPack-') { "needs more than BepInExPack: $($Manifest.dependencies -join ', ')" }
        if ($Size -ne '256x256') { "icon is $Size, not 256x256" }
        if ($Source -match 'Config\.Bind\("(Testing|Debug)"') { 'a testing setting is still in' }
        # Risk of Rain 2 mods made with AI tools can be removed if they don't say so.
        if ($Readme -notmatch 'Claude') { 'README does not say the code was written with AI' }
    )
    if ($Problems) {
        $Failed = $true
        Write-Host "$Mod $Version" -ForegroundColor Red
        $Problems | ForEach-Object { Write-Host "  $_" }
    } else { Write-Host "$Mod $Version ready" -ForegroundColor Green }
}
if ($Failed) { exit 1 }
