# Uploads a new version of a mod that is already on Thunderstore. Usage: publish.ps1 RainCheck [-DryRun] [-Yes]
# An uploaded version can never be changed or replaced, so everything that can be checked is checked first, and it asks once.
# -DryRun stops before the upload and needs no token. -Yes uploads without asking, for update.ps1.
param(
    [Parameter(Mandatory)][string]$Mod,
    [switch]$DryRun,
    [switch]$Yes,
    [string]$Server = 'https://thunderstore.io',
    [string]$TokenFile = (Join-Path $HOME '.thunderstore-token')   # outside the repo, so it can't be committed
)
$ErrorActionPreference = 'Stop'
$Team = 'ChromaNMR'
$Community = 'riskofrain2'
$Root = Split-Path $PSScriptRoot
$Dir = Join-Path $Root $Mod

# Ends with a plain message. A throw would bury it in script positions.
function Stop-Publish([string]$Why) { Write-Host $Why -ForegroundColor Red; exit 1 }

# Returns nothing for a 404, so "not there" and "could not ask" stay apart.
# Thunderstore repeats an answer for five minutes, a 404 too, so a mod published a moment ago would still be missing when the
# pack asks for it. An address nobody has asked for gets a fresh answer.
function Get-Live([string]$Path) {
    $Reply = Invoke-WebRequest "$Server/api/${Path}?fresh=$([guid]::NewGuid())" -SkipHttpErrorCheck -TimeoutSec 30
    if ($Reply.StatusCode -eq 404) { return }
    if ($Reply.StatusCode -ne 200) { throw "Thunderstore answered $($Reply.StatusCode) for $Path." }
    $Reply.Content | ConvertFrom-Json
}

if (-not (Test-Path -LiteralPath (Join-Path $Dir 'manifest.json'))) { Stop-Publish "No mod called $Mod." }
$Manifest = Get-Content -Raw -LiteralPath (Join-Path $Dir 'manifest.json') | ConvertFrom-Json
$Version = $Manifest.version_number
$Mod = $Manifest.name   # typed in any case; Thunderstore's addresses need the real one

& pwsh -NoProfile -File (Join-Path $PSScriptRoot 'check.ps1') $Mod
if ($LASTEXITCODE) { Stop-Publish 'Fix that first.' }

# Thunderstore would take the same number only once, and shows the highest as the latest.
$Package = Get-Live "experimental/package/$Team/$Mod/"
if (-not $Package) { Stop-Publish "$Mod isn't on Thunderstore. Upload the first version on the website, where its categories are chosen." }
$Live = $Package.latest.version_number
if ([version]$Version -le [version]$Live) { Stop-Publish "$Mod $Live is already live and this is $Version. Raise the version in manifest.json, src/Plugin.cs and CHANGELOG.md." }

# Sent back unchanged, so an update can't drop a category. Without AI Generated the mod may be removed.
$Listing = Get-Live "cyberstorm/listing/$Community/$Team/$Mod/"
$Categories = @($Listing.categories | ForEach-Object slug)
if ('ai-generated' -notin $Categories) { Stop-Publish "$Mod's live page has no AI Generated category. Add it on the website first." }

# A folder without src is the modpack, which names exact versions of the other mods.
if (-not (Test-Path -LiteralPath (Join-Path $Dir 'src'))) {
    foreach ($Entry in $Manifest.dependencies) {
        if (-not (Get-Live "experimental/package/$($Entry -replace '-', '/')/")) { Stop-Publish "$Entry isn't live. Publish it before the pack." }
    }
}

# What players get has to match GitHub.
$Problem = $null
Push-Location -LiteralPath $Root
try {
    if ((git branch --show-current) -ne 'main') { $Problem = 'Switch to the main branch first.' }
    elseif (git status --porcelain) { $Problem = 'Commit and push your changes first.' }
    else {
        git fetch --quiet origin
        if ($LASTEXITCODE) { $Problem = "Couldn't reach GitHub." }
        elseif ((git rev-parse HEAD) -ne (git rev-parse origin/main)) { $Problem = 'Run git push first. GitHub and this folder differ.' }
    }
} finally { Pop-Location }
if ($Problem) {
    if (-not $DryRun) { Stop-Publish $Problem }
    Write-Host "Would stop here: $Problem" -ForegroundColor Yellow
}

& pwsh -NoProfile -File (Join-Path $PSScriptRoot 'build.ps1') $Mod
if ($LASTEXITCODE) { Stop-Publish "$Mod did not build." }
$Zip = Join-Path $Dir "build\Chroma-$Mod.zip"
$Bytes = [IO.File]::ReadAllBytes($Zip)

$Log = (Get-Content -Raw -LiteralPath (Join-Path $Dir 'CHANGELOG.md')) -replace "`r"
$Entry = [regex]::Match($Log, "(?ms)^## $([regex]::Escape($Version))\s*\n(.*?)(?=^## |\z)").Groups[1].Value.Trim()
Write-Host "`n$Mod $Live -> $Version" -ForegroundColor Cyan
Write-Host $Entry
Write-Host "Categories: $($Categories -join ', ')`n"
if ($DryRun) { Write-Host 'Dry run: nothing was uploaded.' -ForegroundColor Green; exit 0 }

# Encrypted by Windows for this account, so a copy of the file is no use to anyone else.
if (-not (Test-Path -LiteralPath $TokenFile)) {
    Write-Host "No Thunderstore token saved yet. Make one at $Server/teams/ > $Team > Service Accounts."
    $Typed = Read-Host 'Paste the token' -AsSecureString
    if (-not $Typed.Length) { Stop-Publish 'No token given, so nothing was uploaded.' }
    $Typed | ConvertFrom-SecureString | Set-Content -LiteralPath $TokenFile
}
$Token = Get-Content -LiteralPath $TokenFile | ConvertTo-SecureString

if (-not $Yes -and (Read-Host "Publish $Mod ${Version}? It can't be changed afterwards (y/N)") -ne 'y') { Stop-Publish 'Nothing was uploaded.' }

function Send-Api([string]$Path, $Body) {
    $Reply = Invoke-WebRequest "$Server/api/experimental/$Path" -Method Post -Authentication Bearer -Token $Token -AllowUnencryptedAuthentication:($Server -like 'http://127.0.0.1:*') `
        -ContentType 'application/json' -Body ($Body | ConvertTo-Json -Depth 6) -SkipHttpErrorCheck -TimeoutSec 120
    if ($Reply.StatusCode -in 401, 403) { Stop-Publish "Thunderstore refused the token, so $Mod was not published. Delete $TokenFile and run this again to enter a new one." }
    if ($Reply.StatusCode -notin 200, 201) { Stop-Publish "Thunderstore refused $Path ($($Reply.StatusCode)), so $Mod was not published:`n$($Reply.Content)" }
    $Reply.Content | ConvertFrom-Json
}

$Upload = Send-Api 'usermedia/initiate-upload/' @{ filename = Split-Path $Zip -Leaf; file_size_bytes = $Bytes.Length }
$Parts = @(foreach ($Part in $Upload.upload_urls) {
    $Chunk = [byte[]]::new($Part.length)
    [Array]::Copy($Bytes, [long]$Part.offset, $Chunk, 0, $Part.length)
    # The address is already signed, so the token stays out of this request.
    $Reply = Invoke-WebRequest $Part.url -Method Put -Body $Chunk -ContentType 'application/octet-stream' -SkipHttpErrorCheck -TimeoutSec 120 `
        -Headers @{ 'Content-MD5' = [Convert]::ToBase64String([Security.Cryptography.MD5]::HashData($Chunk)) }
    if ($Reply.StatusCode -ne 200) { Stop-Publish "The upload failed ($($Reply.StatusCode)), so $Mod was not published:`n$($Reply.Content)" }
    @{ ETag = "$($Reply.Headers.ETag)"; PartNumber = $Part.part_number }
})
$Id = $Upload.user_media.uuid
[void](Send-Api "usermedia/$Id/finish-upload/" @{ parts = $Parts })
try {
    [void](Send-Api 'submission/submit/' @{
        author_name = $Team; communities = @($Community); community_categories = @{ $Community = $Categories }; has_nsfw_content = $false; upload_uuid = $Id
    })
} catch { Stop-Publish "Lost touch with Thunderstore while it was publishing, so $Mod $Version may or may not be live. Look at the page before trying again.`n$_" }
Write-Host "Published $Mod $Version" -ForegroundColor Green
Write-Host "$Server/c/$Community/p/$Team/$Mod/"

# A README edited on the website could outlive the update and hide the new one, so the live one is read back.
$Page = $null
try { $Page = Get-Live "experimental/package/$Team/$Mod/$Version/readme/" } catch {}
$Readme = Get-Content -Raw -LiteralPath (Join-Path $Dir 'README.md')
if (-not $Page) { Write-Host "Couldn't read the live README back. Look at the page." -ForegroundColor Yellow }
elseif (($Page.markdown -replace "`r").Trim() -ne ($Readme -replace "`r").Trim()) { Write-Host "The live README isn't the one in this folder. Paste $Mod/README.md in on the page." -ForegroundColor Yellow }

$Listed = (Get-Content -Raw -LiteralPath (Join-Path $Root 'ChromaPack\manifest.json') | ConvertFrom-Json).dependencies
if ($Listed -match "^$Team-$Mod-" -and "$Team-$Mod-$Version" -notin $Listed) { Write-Host "Next: put $Mod $Version in ChromaPack, then publish ChromaPack." }
