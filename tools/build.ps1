# Builds the standalone game into build\game. tools\setup.ps1 gets what it needs.
# Usage: pwsh tools\build.ps1
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot\env.ps1"
# the art step below runs the project, so its code has to be compiled first
Build-Code
$out = Join-Path $root 'build\game'
New-Item -ItemType Directory -Force $out | Out-Null
# The art is a file of its own: it is most of the game and seldom changes, so updates can leave it out.
$art = Join-Path $out 'Art.pck'
if (Test-Path $art) { Remove-Item $art }
if (Test-Path "$root\assets\packs\block_a.bin") { & $godot --path $root --headless -- "--art=$art" *> (Join-Path $tools 'art.log') }
else { Copy-Item (Join-Path $tools 'dl\Art.pck') $art } # setup.ps1 downloaded it
if (-not (Test-Path $art)) { Get-Content (Join-Path $tools 'art.log') -Tail 20; throw 'The art file was not made.' }
$sum = (Get-FileHash $art -Algorithm SHA256).Hash.ToLowerInvariant()
if ($sum -ne (Get-Content "$PSScriptRoot\art.sha256").Trim()) { "NEW ART: $sum. Before the next release, follow 'When the art changes' in docs\RELEASING.md." }
$log = Join-Path $tools 'export.log'
$before = Get-Date
& $godot --path $root --headless --export-release Windows (Join-Path $out 'Verdanthold.exe') *> $log
$pck = Get-Item (Join-Path $out 'Verdanthold.pck') -ErrorAction SilentlyContinue
if (-not $pck -or $pck.LastWriteTime -lt $before) { Get-Content $log -Tail 20; throw 'The export did not finish. The log above says why.' }
Copy-Item (Join-Path $root 'LICENSE'), (Join-Path $root 'THIRD_PARTY.txt'), (Join-Path $root 'LIBRARIES.txt') $out
'{0}  {1:N0} MB' -f $out, ((Get-ChildItem $out -Recurse -File | Measure-Object Length -Sum).Sum / 1MB)
