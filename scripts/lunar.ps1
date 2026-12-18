# Sets the lunar coin count in the Risk of Rain 2 profile.
# Usage: lunar.ps1 max | <whole number>
# Values above the game's cap (Int32.MaxValue) are clamped to it, because the
# game reads <coins> as a signed 32-bit int and a larger value breaks the profile.
param([Parameter(Mandatory)][string]$Amount)

$ErrorActionPreference = 'Stop'
$Max = [bigint]2147483647

if ($Amount -ieq 'max') {
    $Value = $Max
} else {
    $Parsed = [bigint]0
    if (-not [bigint]::TryParse($Amount, [ref]$Parsed) -or $Parsed -lt 0) {
        throw "Amount must be 'max' or a whole number from 0 to $Max, got '$Amount'."
    }
    $Value = $Parsed
    if ($Value -gt $Max) {
        Write-Warning "$Amount is over the maximum, using $Max instead."
        $Value = $Max
    }
}

# Editing while the game runs is pointless: it rewrites the profile on exit.
if (Get-Process -Name 'Risk of Rain 2' -ErrorAction SilentlyContinue) {
    throw 'Risk of Rain 2 is running. Close it first, or it will overwrite the change.'
}

$Steam = (Get-ItemProperty 'HKCU:\Software\Valve\Steam').SteamPath
$Profiles = Get-ChildItem -Path (Join-Path $Steam 'userdata\*\632360\remote\UserProfiles\*.xml') |
    Sort-Object LastWriteTime -Descending
if (-not $Profiles) { throw "No profile found under $Steam\userdata." }
$File = $Profiles[0].FullName

$Text = [IO.File]::ReadAllText($File)
$Pattern = '<coins>\d+</coins>'
$Hits = [regex]::Matches($Text, $Pattern)
if ($Hits.Count -ne 1) { throw "Expected one <coins> entry in $File, found $($Hits.Count)." }

Copy-Item -LiteralPath $File -Destination "$File.bak" -Force
[IO.File]::WriteAllText($File, [regex]::Replace($Text, $Pattern, "<coins>$Value</coins>"))
Write-Host "Lunar coins: $($Hits[0].Value -replace '\D') -> $Value ($File)"
