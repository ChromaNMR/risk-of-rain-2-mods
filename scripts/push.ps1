# Pushes main to GitHub after checking nothing private goes with it. Usage: push.ps1 [-DryRun] [-Yes]
# The repo is public, and a pushed file stays in its history even after it is deleted, so the checks run first and it asks once.
# -DryRun shows what would go up and stops before the push. -Yes pushes without asking, for update.ps1.
param(
    [switch]$DryRun,
    [switch]$Yes,
    [string]$TokenFile = (Join-Path $HOME '.thunderstore-token')
)
$ErrorActionPreference = 'Stop'
$Root = Split-Path $PSScriptRoot

# Ends with a plain message. A throw would bury it in script positions.
function Stop-Push([string]$Why) { Write-Host $Why -ForegroundColor Red; exit 1 }

# Files that are ignored on purpose: Claude's files, the plan, the archive, test profiles, builds and the token.
$Private = @(
    '(^|/)CLAUDE(\.local)?\.md$'
    '(^|/)\.claude/'
    '^PLAN\.md$'
    '^Archive/'
    '^\.testprofile'
    '(^|/)build/'
    'thunderstore-token'
)

Push-Location -LiteralPath $Root
try {
    # master holds the private history, so only main may go up, and only by name.
    if ((git branch --show-current) -ne 'main') { Stop-Push 'Switch to the main branch first. Only main is pushed.' }

    git fetch --quiet origin
    if ($LASTEXITCODE) { Stop-Push "Couldn't reach GitHub." }
    $Behind = [int](git rev-list --count 'HEAD..origin/main')
    if ($Behind) { Stop-Push "GitHub has $Behind commit(s) this copy doesn't. Run git pull first." }

    $Commits = @(git log --oneline 'origin/main..HEAD')
    if (-not $Commits.Count) { Write-Host 'Nothing to push. GitHub already has every commit.'; exit 0 }

    # Every tracked file, not only the new ones: after the push GitHub has all of them.
    $Leaks = @(git ls-files | Where-Object { $File = $_; $Private | Where-Object { $File -match $_ } })
    if ($Leaks.Count) { Stop-Push ("These are meant to stay on this PC but are committed:`n  " + ($Leaks -join "`n  ") + "`nTake them out of the commits before pushing.") }

    # Looked for as text in what is about to go up, and never printed.
    if (Test-Path -LiteralPath $TokenFile) {
        $Secure = Get-Content -LiteralPath $TokenFile | ConvertTo-SecureString
        $Token = [Net.NetworkCredential]::new('', $Secure).Password
        $Diff = (git diff 'origin/main..HEAD') -join "`n"
        if ($Token -and $Diff.Contains($Token)) { Stop-Push 'The Thunderstore token is in these commits. Take it out before pushing.' }
        $Token = $null
    }

    $Loose = @(git status --porcelain).Count
    if ($Loose) { Write-Host "$Loose changed file(s) aren't committed, so they stay here." -ForegroundColor Yellow }

    Write-Host "$($Commits.Count) commit(s) to push:"
    $Commits | ForEach-Object { Write-Host "  $_" }

    if ($DryRun) { Write-Host 'Dry run: nothing was pushed.'; exit 0 }
    if (-not $Yes -and (Read-Host 'Push these to GitHub? (y/N)') -ne 'y') { Stop-Push 'Nothing was pushed.' }

    git push origin main:main
    if ($LASTEXITCODE) { Stop-Push 'The push failed. Nothing was forced.' }
    Write-Host 'Pushed to GitHub. Players only get an update from Thunderstore, when you run just publish.' -ForegroundColor Green
}
finally { Pop-Location }
