# Signs and publishes the release that GitHub has built. This is the only step that touches the signing key,
# so it runs on the computer that holds the key and never on GitHub. Run with PowerShell 7:
#   pwsh tools\publish.ps1 [-CheckOnly] [-Yes]
# -CheckOnly stops before anything is signed. -Yes does not ask before publishing.
param([switch]$CheckOnly, [switch]$Yes)
$ErrorActionPreference = 'Stop'; $ProgressPreference = 'SilentlyContinue'
$repo = 'Shmehade321/verdanthold'
$root = Split-Path $PSScriptRoot -Parent
$gh = (Get-Command gh -ErrorAction SilentlyContinue)?.Source ?? (Join-Path $root '.tools\gh\gh.exe')
if (-not (Test-Path $gh)) { throw 'The GitHub command line tool gh was not found' }
function Invoke-Gh { $r = & $gh @args; if ($LASTEXITCODE) { throw "gh $($args[0]) $($args[1]) failed" }; $r }
function Get-Sha($f) { (Get-FileHash $f -Algorithm SHA256).Hash.ToLowerInvariant() }

# 1. Find the draft, and make sure it was built from a commit that is on main.
$drafts = @(Invoke-Gh api "repos/$repo/releases?per_page=50" | ConvertFrom-Json | Where-Object { $_.draft -and $_.tag_name -match '^v\d+\.\d+\.\d+$' })
if ($drafts.Count -ne 1) { throw "Expected one draft release and found $($drafts.Count). See https://github.com/$repo/actions" }
$draft = $drafts[0]; $tag = $draft.tag_name; $version = $tag.Substring(1); $commit = $draft.target_commitish
if ($commit -notmatch '^[0-9a-f]{40}$') { throw 'The draft does not name the commit it was built from' }
$place = (Invoke-Gh api "repos/$repo/compare/$commit...main" | ConvertFrom-Json).status
if ($place -notin 'identical', 'ahead') { throw "The draft was built from $commit, which is not on main" }

# 2. Download it, and make sure that GitHub built exactly these files from that commit with the release workflow.
$out = Join-Path $root "build\publish\$version"
if (Test-Path $out) { Remove-Item $out -Recurse }
New-Item -ItemType Directory -Force $out | Out-Null
"Downloading the draft of $version"
$names = "Verdanthold-Setup-$version.exe", "Verdanthold-Update-$version.exe", 'update.json'
foreach ($n in $names) {
    for ($i = 1; $true; $i++) { & $gh release download $tag -R $repo -D $out -p $n --clobber; if (-not $LASTEXITCODE) { break }; if ($i -eq 5) { throw "$n could not be downloaded" }; Start-Sleep 3 }
    Invoke-Gh attestation verify "$out\$n" -R $repo --signer-workflow "$repo/.github/workflows/release.yml" --source-ref refs/heads/main --source-digest $commit --deny-self-hosted-runners | Out-Null
    "  $n was built by GitHub from $($commit.Substring(0, 7)) on main"
}

# 3. Make sure the notice describes these files and is newer than what players have.
$bytes = [IO.File]::ReadAllBytes("$out\update.json"); $notice = [Text.Encoding]::UTF8.GetString($bytes) | ConvertFrom-Json
if ($notice.Version -ne $version) { throw "The notice is for $($notice.Version)" }
foreach ($e in @($notice.Full, $names[0]), @($notice.Small, $names[1])) {
    if ($e[0].File -ne $e[1] -or $e[0].Size -ne (Get-Item "$out\$($e[1])").Length -or $e[0].Sha256 -ne (Get-Sha "$out\$($e[1])")) { throw "The notice does not describe $($e[1])" }
}
$last = (Invoke-Gh api "repos/$repo/releases/latest" | ConvertFrom-Json).tag_name
if ([version]$version -le [version]$last.Substring(1)) { throw "$version is not newer than $last" }
"`nVerdanthold $version, after $last"; $notice.Notes | ForEach-Object { "  - $_" }; ''
if ($CheckOnly) { 'Everything is in order. Nothing was signed or published.'; return }
if (-not $Yes -and (Read-Host "Type $version to sign and publish it") -ne $version) { 'Nothing was signed or published.'; return }

# 4. Sign the notice, and make sure that installed games will accept it.
$sha = [Security.Cryptography.HashAlgorithmName]::SHA256; $n = 0
$key = [Security.Cryptography.ECDsa]::Create(); $pub = [Security.Cryptography.ECDsa]::Create()
$key.ImportPkcs8PrivateKey([Security.Cryptography.ProtectedData]::Unprotect([IO.File]::ReadAllBytes("$root\.tools\signing\update.key"), $null, 'CurrentUser'), [ref]$n)
$sig = $key.SignData($bytes, $sha); $key.Dispose()
$pub.ImportSubjectPublicKeyInfo([Convert]::FromBase64String([regex]::Match([IO.File]::ReadAllText("$root\src\Game\Updater.cs"), 'string Key = "([^"]+)"').Groups[1].Value), [ref]$n)
if (-not $pub.VerifyData($bytes, $sig, $sha)) { throw 'The signing key does not belong to the public key in Updater.cs' }
[IO.File]::WriteAllBytes("$out\update.json.sig", $sig)
Invoke-Gh release upload $tag "$out\update.json.sig" -R $repo --clobber | Out-Null

# 5. The draft must still hold the files that were checked. Then publish it.
$assets = (Invoke-Gh api "repos/$repo/releases/$($draft.id)" | ConvertFrom-Json).assets
if ($assets.Count -ne 4) { throw "The draft holds $($assets.Count) files instead of 4" }
foreach ($a in $assets) { if ($a.digest -ne "sha256:$(Get-Sha "$out\$($a.name)")") { throw "$($a.name) changed after it was checked. Nothing was published." } }
Invoke-Gh api -X PATCH "repos/$repo/releases/$($draft.id)" -F draft=false -f make_latest=true | Out-Null
"Published: https://github.com/$repo/releases/tag/$tag"

# 6. Look at it the way an installed game does.
Start-Sleep 5
foreach ($f in 'update.json', 'update.json.sig') {
    Invoke-WebRequest "https://github.com/$repo/releases/latest/download/$f" -OutFile "$out\public.$f"
    if ((Get-Sha "$out\public.$f") -ne (Get-Sha "$out\$f")) { throw "Players do not get the new $f yet. Look at the release page." }
}
'Installed games now find it.'
