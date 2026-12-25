# Builds the standalone game into build\game. Needs the engine and SDK that sit in .tools.
# Usage: powershell -ExecutionPolicy Bypass -File tools\build.ps1
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$tools = Join-Path $root '.tools'
$godot = Join-Path $tools 'godot\Godot_v4.8-stable_mono_win64\Godot_v4.8-stable_mono_win64_console.exe'
if (-not (Test-Path $godot)) { throw "Godot 4.8 .NET was not found at $godot" }
$env:DOTNET_ROOT = Join-Path $tools 'dotnet'
$env:PATH = "$env:DOTNET_ROOT;$env:PATH"
$env:NUGET_PACKAGES = Join-Path $tools 'nuget'
$env:DOTNET_CLI_HOME = Join-Path $tools 'dotnet_home'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
# the art step below runs the project, so its code has to be compiled first
& (Join-Path $env:DOTNET_ROOT 'dotnet.exe') build (Join-Path $root 'Verdanthold.csproj') -v q
if ($LASTEXITCODE) { throw 'The code did not compile.' }
$out = Join-Path $root 'build\game'
New-Item -ItemType Directory -Force $out | Out-Null
# The art is a file of its own: it is most of the game and seldom changes, so updates can leave it out.
$art = Join-Path $out 'Art.pck'
if (Test-Path $art) { Remove-Item $art }
& $godot --path $root --headless -- "--art=$art" *> (Join-Path $tools 'art.log')
if (-not (Test-Path $art)) { Get-Content (Join-Path $tools 'art.log') -Tail 20; throw 'The art file was not made.' }
$log = Join-Path $tools 'export.log'
$before = Get-Date
& $godot --path $root --headless --export-release Windows (Join-Path $out 'Verdanthold.exe') *> $log
$pck = Get-Item (Join-Path $out 'Verdanthold.pck') -ErrorAction SilentlyContinue
if (-not $pck -or $pck.LastWriteTime -lt $before) { Get-Content $log -Tail 20; throw 'The export did not finish. The log above says why.' }
Copy-Item (Join-Path $root 'LICENSE'), (Join-Path $root 'THIRD_PARTY.txt') $out
'{0}  {1:N0} MB' -f $out, ((Get-ChildItem $out -Recurse -File | Measure-Object Length -Sum).Sum / 1MB)
