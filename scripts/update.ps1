# Pushes main, then uploads every mod whose version here is higher than the live one, the pack last. Usage: update.ps1 --all [-DryRun]
# It answers yes to every question push.ps1 and publish.ps1 ask. Their checks still run, and the first one that fails ends it.
# An uploaded version can never be changed or replaced, so --all has to be typed: a bare `just update` uploads nothing.
param(
    [switch]$DryRun,
    [string]$Server = 'https://thunderstore.io'
)
$ErrorActionPreference = 'Stop'
$Root = Split-Path $PSScriptRoot

# Ends with a plain message. A throw would bury it in script positions.
function Stop-Update([string]$Why) { Write-Host $Why -ForegroundColor Red; exit 1 }

# PowerShell leaves a word with two dashes in $args instead of matching it to a parameter.
if ("$args" -ne '--all') { Stop-Update 'Use just update --all. It pushes main and uploads every new version without asking. Add -DryRun to only see what would go up.' }

# Asked here, before the push, because publish.ps1 would only refuse after it.
$Loose = @(git -C $Root status --porcelain)
if ($Loose.Count) {
    Write-Host "$($Loose.Count) changed file(s) aren't committed:" -ForegroundColor Yellow
    $Loose | ForEach-Object { Write-Host "  $_" }
    if (-not $DryRun) { Stop-Update 'Commit them first. Nothing was pushed or uploaded.' }
}

# Found by asking Thunderstore about every folder with a manifest, so there is no list of mods here to keep up to date.
$New = @(foreach ($File in Get-ChildItem -Path (Join-Path $Root '*\manifest.json')) {
    $Manifest = Get-Content -Raw -LiteralPath $File.FullName | ConvertFrom-Json
    $Reply = Invoke-WebRequest "$Server/api/experimental/package/ChromaNMR/$($Manifest.name)/?fresh=$([guid]::NewGuid())" -SkipHttpErrorCheck -TimeoutSec 30
    if ($Reply.StatusCode -eq 404) { Write-Host "$($Manifest.name) isn't on Thunderstore, so it is skipped."; continue }
    if ($Reply.StatusCode -ne 200) { Stop-Update "Thunderstore answered $($Reply.StatusCode) for $($Manifest.name). Nothing was pushed or uploaded." }
    $Live = ($Reply.Content | ConvertFrom-Json).latest.version_number
    if ([version]$Manifest.version_number -le [version]$Live) { continue }
    [pscustomobject]@{ Name = $Manifest.name; Live = $Live; Version = $Manifest.version_number; Pack = -not (Test-Path -LiteralPath (Join-Path $File.DirectoryName 'src')) }
})
# Thunderstore rejects a pack that lists a version it doesn't have yet.
$New = @($New | Sort-Object Pack, Name)

# All of them before the first upload, so a problem with the last one can't leave half of them live.
if ($New.Count) {
    & pwsh -NoProfile -File (Join-Path $PSScriptRoot 'check.ps1') ($New.Name -join ',')
    if ($LASTEXITCODE) { Stop-Update 'Fix that first. Nothing was pushed or uploaded.' }
}

if ($DryRun) { & pwsh -NoProfile -File (Join-Path $PSScriptRoot 'push.ps1') -DryRun }
else { & pwsh -NoProfile -File (Join-Path $PSScriptRoot 'push.ps1') -Yes }
if ($LASTEXITCODE) { Stop-Update 'Nothing was uploaded.' }

if (-not $New.Count) { Write-Host 'Every mod on Thunderstore is already the version here, so there is nothing to upload.' -ForegroundColor Green; exit 0 }

if ($DryRun) {
    Write-Host "`nWould upload, in this order:" -ForegroundColor Cyan
    $New | ForEach-Object { Write-Host "  $($_.Name) $($_.Live) -> $($_.Version)" }
    Write-Host 'Dry run: nothing was pushed or uploaded.' -ForegroundColor Green
    exit 0
}

$Done = @()
foreach ($Mod in $New) {
    & pwsh -NoProfile -File (Join-Path $PSScriptRoot 'publish.ps1') $Mod.Name -Yes -Server $Server
    if ($LASTEXITCODE) {
        $Up = if ($Done) { "Already live: $($Done -join ', ')." } else { 'Nothing was uploaded.' }
        Stop-Update "Stopped at $($Mod.Name). $Up Fix it and run this again. It skips what is already live."
    }
    $Done += "$($Mod.Name) $($Mod.Version)"
}
Write-Host "`nPublished $($Done -join ', ')." -ForegroundColor Green

# A new mod version only reaches the pack's players through a new pack.
if (-not ($New | Where-Object Pack)) {
    $Listed = (Get-Content -Raw -LiteralPath (Join-Path $Root 'ChromaPack\manifest.json') | ConvertFrom-Json).dependencies
    $Left = @($New | Where-Object { $Name = $_.Name; $Listed -match "^ChromaNMR-$Name-" })
    if ($Left) { Write-Host "ChromaPack still lists the old $($Left.Name -join ', '). Raise it, commit, and run this again." -ForegroundColor Yellow }
}
