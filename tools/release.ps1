# Makes the files of a release in build\release: the full installer, the small update and the update notice.
# GitHub runs this for every new version. Run it here to try an installer. Needs PowerShell 7:
#   pwsh tools\release.ps1 [-SkipBuild]
# It signs and publishes nothing. tools\publish.ps1 does that.
param([switch]$SkipBuild)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$iscc = Join-Path $root '.tools\inno\ISCC.exe'
if (-not (Test-Path $iscc)) { throw "Inno Setup 7 was not found at $iscc. Run tools\setup.ps1 first." }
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
[IO.File]::WriteAllBytes("$out\update.json", $bytes)
[IO.File]::WriteAllText("$out\notes.md", (($notes | ForEach-Object { "- $_" }) -join "`n") + "`n`nNew here? Download **Verdanthold-Setup-$version.exe**. The other files are for the updater inside the game.`n")
Get-ChildItem $out -File | ForEach-Object { '{0,-36} {1,8:N1} MB' -f $_.Name, ($_.Length / 1MB) }
