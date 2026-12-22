# Starts the game with BepInExPack and one mod at a time, to prove each mod runs without anything else installed.
# Usage: clean-test.ps1                      every public mod, one launch each
#        clean-test.ps1 RainCheck,HostReady  only these
#        -With Rune580-Risk_Of_Options       adds packages from r2modman's cache to every launch, such as a mod to test beside
#        -Together                           one launch with all the mods in it
#        -PlayIntro                          leaves out the skip-intro mod, which is otherwise in every launch to save time
# The profile it builds is .testprofile in the repo, so r2modman's own profiles are never touched. It stops at the main
# menu, so it proves a mod loads, not that it does its job in a run.
param(
    [string[]]$Mods = @('ActiveHexes', 'FreeMouse', 'HostReady', 'MimicMarker', 'PartyDamage', 'PlayStationIcons', 'QuickLobby', 'QuietWarBonds', 'RainCheck', 'SeekerHud'),
    [string[]]$With = @(),
    [switch]$Together,
    [switch]$PlayIntro,
    [string]$Game = 'D:\Games\Steam\steamapps\common\Risk of Rain 2',
    [string]$Cache = "$env:APPDATA\r2modmanPlus-local\RiskOfRain2\cache",
    [int]$TimeoutSeconds = 150,     # a launch takes about 30; this only ends one that hangs
    [int]$MenuSeconds = 6           # time on the menu, so a mod that acts there gets to fail
)
$ErrorActionPreference = 'Stop'
$Mods = @($Mods | ForEach-Object { $_ -split ',' } | Where-Object { $_ })   # `just` passes the list as one string
$With = @($With | ForEach-Object { $_ -split ',' } | Where-Object { $_ })
# Kept out of $With so log names only list what was asked for. Naming it there too would copy it twice.
$SkipIntro = 'Groove_Salad-SkipIntro_UltraDeluxeEdition'
if (-not $PlayIntro) { $With = @($With | Where-Object { $_ -ne $SkipIntro }) }
$Extra = @(if (-not $PlayIntro) { $SkipIntro }) + $With
$Root = Split-Path $PSScriptRoot
$Test = Join-Path $Root '.testprofile'
$Bep = Join-Path $Test 'BepInEx'
$Exe = Join-Path $Game 'Risk of Rain 2.exe'
$MenuLine = 'BaseMainMenuScreen: OnEnter()'

if (Get-Process -Name 'Risk of Rain 2' -ErrorAction SilentlyContinue) { throw 'Risk of Rain 2 is running. Close it first.' }
if (-not (Test-Path -LiteralPath (Join-Path $Game 'winhttp.dll'))) { throw "No winhttp.dll in $Game. Start the game modded from r2modman once, which puts it there." }
foreach ($Mod in $Mods) { if (-not (Test-Path -LiteralPath (Join-Path $Root "$Mod\manifest.json"))) { throw "No mod called $Mod." } }

# The game quits at once without Steam.
$SteamKey = 'HKCU:\Software\Valve\Steam'
if (-not (Get-Process -Name steam -ErrorAction SilentlyContinue)) {
    Write-Host 'Starting Steam...'
    Start-Process -FilePath (Get-ItemProperty $SteamKey).SteamExe -ArgumentList '-silent'
    $Until = (Get-Date).AddSeconds(90)
    while (-not (Get-ItemProperty "$SteamKey\ActiveProcess" -ErrorAction SilentlyContinue).ActiveUser) {
        if ((Get-Date) -gt $Until) { throw 'Steam did not sign in within 90 seconds. Sign in, then run this again.' }
        Start-Sleep -Seconds 2
    }
    Start-Sleep -Seconds 5
}

# The game loads the real player profile whatever mods it has, so a copy is kept first.
$Profiles = Get-ChildItem -Path (Join-Path (Get-ItemProperty $SteamKey).SteamPath 'userdata\*\632360\remote\UserProfiles') -Directory -ErrorAction SilentlyContinue
$Backup = Join-Path $Root (".testprofile-backups\" + (Get-Date -Format 'yyyyMMdd-HHmmss'))
foreach ($P in $Profiles) {
    New-Item -ItemType Directory -Force $Backup | Out-Null
    Copy-Item -LiteralPath $P.FullName -Destination $Backup -Recurse
}
Write-Host "Player profile copied to $Backup"

function Newest([string]$Name) {
    $All = @(Get-ChildItem -LiteralPath (Join-Path $Cache $Name) -Directory | Sort-Object { [version]$_.Name } -Descending)
    if (-not $All) { throw "$Name is not in r2modman's cache." }
    $All[0].FullName
}

# BepInExPack, the five packages it brings, the skip-intro mod and any asked for, laid out the way r2modman does it.
function Reset-Profile {
    if (Test-Path -LiteralPath $Test) { Remove-Item -LiteralPath $Test -Recurse -Force }
    New-Item -ItemType Directory -Force "$Bep\plugins", "$Bep\patchers" | Out-Null
    Copy-Item -LiteralPath (Join-Path (Newest 'bbepis-BepInExPack') 'BepInExPack\BepInEx\core') -Destination $Bep -Recurse
    foreach ($Name in @('RiskofThunder-RoR2BepInExPack', 'RiskofThunder-FixPluginTypesSerialization', 'RiskofThunder-BepInEx_GUI', 'pseudopulse-SeekersPatcher', 'score-MiscFixes') + $Extra) {
        $From = Newest $Name
        foreach ($Kind in 'patchers', 'plugins') {
            foreach ($Sub in "$From\BepInEx\$Kind", "$From\$Kind") {
                if (Test-Path -LiteralPath $Sub) { Copy-Item -LiteralPath $Sub -Destination "$Bep\$Kind\$Name" -Recurse }
            }
        }
        # A dll loose in the package goes to plugins.
        $Loose = @(Get-ChildItem -LiteralPath $From -Filter *.dll -File)
        if ($Loose) {
            New-Item -ItemType Directory -Force "$Bep\plugins\$Name" | Out-Null
            $Loose | Copy-Item -Destination "$Bep\plugins\$Name"
        }
    }
}

# Runs the game to the main menu and returns its log, or what went wrong.
function Start-Game {
    $Log = Join-Path $Bep 'LogOutput.log'
    # With the app id set, Steam doesn't relaunch the game with its own launch options, which point at r2modman's profile.
    $env:SteamAppId = $env:SteamGameId = '632360'
    $Proc = Start-Process -FilePath $Exe -WorkingDirectory $Game -PassThru -ArgumentList `
        "--doorstop-enabled true --doorstop-target-assembly `"$Bep\core\BepInEx.Preloader.dll`""
    $Until = (Get-Date).AddSeconds($TimeoutSeconds)
    $Problem = 'never reached the main menu'
    while ((Get-Date) -lt $Until) {
        Start-Sleep -Seconds 1
        if ($Proc.HasExited) { $Problem = "the game closed by itself (exit code $($Proc.ExitCode))"; break }
        if ((Test-Path -LiteralPath $Log) -and (Select-String -LiteralPath $Log -SimpleMatch $MenuLine -Quiet)) {
            $Problem = $null
            Start-Sleep -Seconds $MenuSeconds
            if ($Proc.HasExited) { $Problem = 'the game closed on the main menu' }
            break
        }
    }
    # Asked to close first, so it can finish writing the player profile.
    if (-not $Proc.HasExited) {
        [void]$Proc.CloseMainWindow()
        if (-not $Proc.WaitForExit(20000)) { $Proc.Kill(); $Proc.WaitForExit() }
    }
    Get-Process -Name 'bepinex_gui' -ErrorAction SilentlyContinue | Where-Object { $_.Path -like "$Test\*" } | Stop-Process -Force
    Start-Sleep -Seconds 2
    [pscustomobject]@{ Problem = $Problem; Lines = @(if (Test-Path -LiteralPath $Log) { Get-Content -LiteralPath $Log }) }
}

# Each error with the lines under it, because the bare game logs NullReferenceExceptions of its own and only the stack trace
# tells a mod's apart. Numbers are taken out, so the same error with another address or time still counts as the same.
function Get-Errors($Lines) {
    $Found = [System.Collections.Generic.List[string]]::new()
    $Current = $null
    foreach ($Line in $Lines) {
        if ($Line -match '^\[\w+\s*:') {      # the start of any log entry
            if ($Current) { $Found.Add($Current) }
            $Current = if ($Line -match '^\[(Error|Fatal)') { $Line -replace '\d+', '#' }
        } elseif ($Current -and $Line.Trim()) { $Current += "`n" + ($Line -replace '\d+', '#') }
    }
    if ($Current) { $Found.Add($Current) }
    $Found | Select-Object -Unique
}

# The game closes before it has written all of its log, so the last error can be a known one cut short. It must still show
# where it came from, which takes three lines.
function Test-Known([string]$Entry, $Known) {
    if ($Entry -in $Known) { return $true }
    ($Entry -split "`n").Count -ge 3 -and @($Known | Where-Object { $_.StartsWith($Entry) }).Count -gt 0
}

function Install-Mod([string]$Mod) {
    # From the zip, since that is what players get.
    $Unpacked = Join-Path $Test "unpacked\$Mod"
    Expand-Archive -LiteralPath (Join-Path $Root "$Mod\build\Chroma-$Mod.zip") -DestinationPath $Unpacked
    Copy-Item -LiteralPath "$Unpacked\plugins" -Destination "$Bep\plugins\Chroma-$Mod" -Recurse
    Copy-Item -LiteralPath "$Unpacked\icon.png", "$Unpacked\manifest.json" -Destination "$Bep\plugins\Chroma-$Mod"
    (Get-Content -Raw -LiteralPath "$Unpacked\manifest.json" | ConvertFrom-Json).version_number
}

foreach ($Mod in $Mods) {
    & pwsh -NoProfile -File (Join-Path $PSScriptRoot 'build.ps1') $Mod | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "$Mod did not build." }
}
$Keep = Join-Path $Root '.testprofile-logs'
New-Item -ItemType Directory -Force $Keep | Out-Null
$Tag = if ($With) { ' with ' + ($With -join ' ') } else { '' }
Write-Host "BepInExPack alone$Tag, to learn the errors that aren't ours..."
Reset-Profile
$Base = Start-Game
$Base.Lines | Set-Content -LiteralPath (Join-Path $Keep "BepInExPack$Tag.log")
if ($Base.Problem) { throw "Without the mods, $($Base.Problem). Nothing can be tested until that works." }
$Known = @(Get-Errors $Base.Lines)

# Each launch is a list of mods: one each, or all of them.
$Launches = [System.Collections.Generic.List[string[]]]::new()
if ($Together) { $Launches.Add($Mods) } else { foreach ($Mod in $Mods) { $Launches.Add(@($Mod)) } }
$Results = foreach ($Launch in $Launches) {
    $Title = $Launch -join '+'
    Write-Host "$Title$Tag..."
    Reset-Profile
    $Versions = @{}
    foreach ($Mod in $Launch) { $Versions[$Mod] = Install-Mod $Mod }
    $Run = Start-Game
    $Run.Lines | Set-Content -LiteralPath (Join-Path $Keep "$(if ($Together) { 'All' } else { $Title })$Tag.log")
    $New = @(Get-Errors $Run.Lines | Where-Object { -not (Test-Known $_ $Known) })
    $Problems = @(
        $Run.Problem
        $New
        foreach ($Mod in $Launch) {
            if (-not ($Run.Lines | Where-Object { $_.Contains("Loading [$Mod $($Versions[$Mod])]") })) { "BepInEx did not load $Mod $($Versions[$Mod])" }
            $Run.Lines | Where-Object { $_ -match "^\[Warning\s*:\s*$Mod\]" }
        }
    ) | Where-Object { $_ }
    [pscustomobject]@{ Mod = $Title; Version = $(if ($Launch.Count -eq 1) { $Versions[$Launch[0]] }); Result = $(if ($Problems) { 'PROBLEM' } else { 'OK' }); Details = $Problems -join "`n" }
}
$Results | Format-Table Mod, Version, Result -AutoSize | Out-Host
$Results | Where-Object Details | ForEach-Object { Write-Host "--- $($_.Mod)`n$($_.Details)" }
Write-Host "Logs: $Keep"
if ($Results | Where-Object Result -ne 'OK') { exit 1 }
