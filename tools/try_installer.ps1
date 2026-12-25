# Installs the new release silently, runs the installed game, puts the small update over it, runs it again and removes it.
# Only for GitHub's machines: on a computer with the game on it, this would replace that copy.
$ErrorActionPreference = 'Stop'
if (-not $env:GITHUB_ACTIONS) { throw 'This would replace and then remove the game that is installed on this computer. It only runs on GitHub.' }
$root = Split-Path $PSScriptRoot -Parent; $dir = Join-Path $env:RUNNER_TEMP 'Verdanthold'; $log = Join-Path $env:RUNNER_TEMP 'installed.log'
function Install-File($pattern) {
    $f = Get-Item "$root\build\release\$pattern"
    $p = Start-Process $f -PassThru -Wait -ArgumentList '/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART', "/DIR=`"$dir`""
    if ($p.ExitCode) { throw "$($f.Name) ended with $($p.ExitCode)" }
}
function Test-Installed($what) {
    if (Test-Path $log) { Remove-Item $log }
    $p = Start-Process "$dir\Verdanthold.exe" -PassThru -ArgumentList '--headless', '--log-file', "`"$log`"", '--', '"--probe=new:7,flat;tests:build,save"', "`"--out=$env:RUNNER_TEMP`"", '--quality=0', '--viewdist=3'
    if (-not $p.WaitForExit(240000)) { $p.Kill($true); throw "$what did not finish" }
    $sum = Select-String $log -Pattern '^PROBE (\d+) ok, 0 failed'
    if (-not $sum) { Get-Content $log -Tail 30; throw "$what does not work" }
    "$what works: $($sum.Line)"
}
Install-File 'Verdanthold-Setup-*.exe'; Test-Installed 'The installed game'
Install-File 'Verdanthold-Update-*.exe'; Test-Installed 'The updated game'
$p = Start-Process "$dir\unins000.exe" -PassThru -Wait -ArgumentList '/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART'
if ($p.ExitCode) { throw "Removing it ended with $($p.ExitCode)" }
for ($i = 0; $i -lt 40 -and (Test-Path "$dir\Verdanthold.exe"); $i++) { Start-Sleep -Milliseconds 500 }
if (Test-Path "$dir\Verdanthold.exe") { throw 'The game is still there after removing it' }
'Removing it works.'
