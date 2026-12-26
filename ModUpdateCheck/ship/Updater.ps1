# Started hidden by ModUpdateCheck when you press Update Now or Update On Exit. Waits for the game to close, then has
# r2modman install each update through its ror2mm:// install link, one at a time. After Update Now it relaunches the
# game through Steam, which applies Steam's launch options (the doorstop arguments that load BepInEx).
# r2modman must be open on the profile: a link that starts r2modman cold stops at its profile picker and is dropped.
# The job file is written by the mod: game process id, mods.yml path, log path, "relaunch" or "stay closed",
# then one update per line as FullName|Author|Name|Version.
param([Parameter(Mandatory)][string]$JobFile)
$ErrorActionPreference = 'Stop'

$job = @(Get-Content -LiteralPath $JobFile)
$modsYml = $job[1]
$log = $job[2]
$relaunch = $job[3] -eq 'relaunch'
$updates = @($job | Select-Object -Skip 4 | Where-Object { $_ })

# Never fails. A log that can't be written, such as one open in another program, must not stop the updates or the relaunch.
function Log([string]$message) {
    try { Add-Content -LiteralPath $log -Value ('{0:yyyy-MM-dd HH:mm:ss} {1}' -f (Get-Date), $message) } catch { }
}

# Reads one mod's version from mods.yml, the same way the mod does: one "- " entry per mod, fields indented two spaces.
function InstalledVersion([string]$fullName) {
    $text = (Get-Content -LiteralPath $modsYml -Raw) -replace "`r", ''
    foreach ($entry in ($text -split '(?m)^- ')) {
        if ($entry -notmatch "(?m)^  name: $([regex]::Escape($fullName))\s*$") { continue }
        if ($entry -match 'versionNumber:\s*\n\s+major: (\d+)\s*\n\s+minor: (\d+)\s*\n\s+patch: (\d+)') {
            return '{0}.{1}.{2}' -f $Matches[1], $Matches[2], $Matches[3]
        }
    }
    return $null
}

try {
    $gamePid = [int]$job[0]
    Log "Waiting for the game (process $gamePid) to close. $($updates.Count) update(s) queued."
    $game = Get-Process -Id $gamePid -ErrorAction SilentlyContinue
    if ($game) { $game.WaitForExit() }
    # Windows can take a moment to release the mod files after the game exits.
    Start-Sleep -Seconds 2
    Log 'Game closed.'

    $installed = 0
    foreach ($u in $updates) {
        $fullName, $author, $name, $version = $u -split '\|'
        if (-not (Get-Process -Name r2modman -ErrorAction SilentlyContinue)) {
            Log "r2modman isn't open, so $fullName and any after it were not updated. Update them in r2modman."
            break
        }
        # Done means mods.yml shows the new version and was written after the link went out. The write check
        # matters when the version already matched (a reinstall), so the next link can't arrive mid-install.
        $sentAt = Get-Date
        Log "Installing $fullName $version."
        Start-Process "ror2mm://v1/install/thunderstore.io/$author/$name/$version/"
        $deadline = $sentAt.AddMinutes(2)
        $now = $null
        do {
            Start-Sleep -Seconds 1
            try {
                $written = (Get-Item -LiteralPath $modsYml).LastWriteTime
                $now = InstalledVersion $fullName
            } catch { $written = $sentAt } # r2modman may be mid-write
        } until (($now -eq $version -and $written -gt $sentAt) -or (Get-Date) -gt $deadline)

        if ($now -eq $version -and $written -gt $sentAt) {
            Log "Installed $fullName $version."
            $installed++
            Start-Sleep -Seconds 2
        } else {
            Log "Gave up on $fullName after 2 minutes: mods.yml shows $now. Check r2modman."
        }
    }
    Log "Finished: $installed of $($updates.Count) installed."
} catch {
    Log "Failed: $_"
} finally {
    if ($relaunch) {
        Log 'Relaunching the game through Steam.'
        Start-Process 'steam://rungameid/632360'
    }
}
