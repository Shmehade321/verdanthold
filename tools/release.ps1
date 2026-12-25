# Makes a release in build\release: the full installer, the small update and the signed update notice.
# Run with PowerShell 7 after raising config/version in project.godot and adding that version to CHANGELOG.md:
#   pwsh tools\release.ps1 [-SkipBuild]
# It publishes nothing. The last line it prints is the command that does.
param([switch]$SkipBuild)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$iscc = Join-Path $root '.tools\inno\ISCC.exe'
if (-not (Test-Path $iscc)) { throw "Inno Setup 7 was not found at $iscc" }
$version = [regex]::Match([IO.File]::ReadAllText("$root\project.godot"), 'config/version="(\d+\.\d+\.\d+)"').Groups[1].Value
if (-not $version) { throw 'project.godot has no version like 1.2.3' }
$part = [regex]::Match([IO.File]::ReadAllText("$root\CHANGELOG.md"), "(?ms)^## $([regex]::Escape($version))\s*?\r?\n(.*?)(?=^## |\z)").Groups[1].Value
$notes = @($part -split '\r?\n' | Where-Object { $_ -match '^- ' } | ForEach-Object { $_.Substring(2).Trim() })
if (-not $notes) { throw "CHANGELOG.md says nothing about $version" }
if (-not $SkipBuild) { & "$PSScriptRoot\build.ps1" }
$out = Join-Path $root 'build\release'
New-Item -ItemType Directory -Force $out | Out-Null
Get-ChildItem $out -File | Where-Object Name -Match '^(Verdanthold-(Setup|Update)-.*\.exe|update\.json(\.sig)?|notes\.md)$' | Remove-Item
function Get-Sha($f) { (Get-FileHash $f -Algorithm SHA256).Hash.ToLowerInvariant() }
$art = Get-Sha "$root\build\game\Art.pck"
$jobs = foreach ($kind in 'FULL', 'SMALL') { Start-ThreadJob { & $using:iscc /Qp "/DVersion=$using:version" "/DArt=$using:art" "/D$using:kind" "$using:PSScriptRoot\installer\verdanthold.iss" 2>&1; if ($LASTEXITCODE) { throw "The $using:kind installer failed" } } }
$jobs | Receive-Job -Wait -AutoRemoveJob
function Get-Entry($name) { $f = Get-Item (Join-Path $out $name); [ordered]@{ File = $f.Name; Size = $f.Length; Sha256 = Get-Sha $f } }
$notice = [ordered]@{ Version = $version; Art = $art; Notes = $notes; Full = Get-Entry "Verdanthold-Setup-$version.exe"; Small = Get-Entry "Verdanthold-Update-$version.exe" }
$bytes = [Text.UTF8Encoding]::new($false).GetBytes(($notice | ConvertTo-Json))
$scope = [Security.Cryptography.DataProtectionScope]::CurrentUser
$sha = [Security.Cryptography.HashAlgorithmName]::SHA256; $n = 0
$key = [Security.Cryptography.ECDsa]::Create()
$key.ImportPkcs8PrivateKey([Security.Cryptography.ProtectedData]::Unprotect([IO.File]::ReadAllBytes("$root\.tools\signing\update.key"), $null, $scope), [ref]$n)
$sig = $key.SignData($bytes, $sha)
# the game must accept the signature with the key that is built into it
$pub = [Security.Cryptography.ECDsa]::Create()
$pub.ImportSubjectPublicKeyInfo([Convert]::FromBase64String([regex]::Match([IO.File]::ReadAllText("$root\src\Game\Updater.cs"), 'string Key = "([^"]+)"').Groups[1].Value), [ref]$n)
if (-not $pub.VerifyData($bytes, $sig, $sha)) { throw 'The signing key does not belong to the public key in Updater.cs' }
[IO.File]::WriteAllBytes("$out\update.json", $bytes); [IO.File]::WriteAllBytes("$out\update.json.sig", $sig)
[IO.File]::WriteAllText("$out\notes.md", (($notes | ForEach-Object { "- $_" }) -join "`n") + "`n`nNew here? Download **Verdanthold-Setup-$version.exe**. The other files are for the updater inside the game.`n")
Get-ChildItem $out -File | ForEach-Object { '{0,-36} {1,8:N1} MB' -f $_.Name, ($_.Length / 1MB) }
"To publish: gh release create v$version --target main --title `"Verdanthold $version`" --notes-file build\release\notes.md (Get-ChildItem build\release\* -Exclude notes.md)"
