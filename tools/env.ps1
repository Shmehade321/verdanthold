# Shared by the other scripts: where the engine and the SDK are, and compiling the code. Nothing outside .tools is used.
$root = Split-Path $PSScriptRoot -Parent
$tools = Join-Path $root '.tools'
$godot = Join-Path $tools 'godot\Godot_v4.8-stable_mono_win64\Godot_v4.8-stable_mono_win64_console.exe'
if (-not (Test-Path $godot)) { throw "Godot 4.8 .NET was not found at $godot. Run tools\setup.ps1 first." }
$env:DOTNET_ROOT = Join-Path $tools 'dotnet'
$env:PATH = "$env:DOTNET_ROOT;$env:PATH"
$env:NUGET_PACKAGES = Join-Path $tools 'nuget'
$env:DOTNET_CLI_HOME = Join-Path $tools 'dotnet_home'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
function Build-Code {
    & (Join-Path $env:DOTNET_ROOT 'dotnet.exe') build (Join-Path $root 'Verdanthold.csproj') -v q
    if ($LASTEXITCODE) { throw 'The code did not compile.' }
    # a fresh copy of the project has to prepare its pictures and fonts once
    if (Test-Path "$root\.godot\imported") { return }
    $log = Join-Path $tools 'import.log'
    & $godot --path $root --headless --import *> $log
    if (-not (Test-Path "$root\.godot\imported")) { Get-Content $log -Tail 20; throw 'The assets could not be prepared.' }
}
