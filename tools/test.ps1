# Runs every automatic check without a window, four parts at a time. Ends with an error if anything fails or does not run.
#   pwsh tools\test.ps1
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot\env.ps1"
Build-Code
# 'leave' closes the world, so only groups that need none may come after it
$parts = 'move,nature,signals,fluids', 'shapes,furniture,edit,save', 'build,ride,screens,commands,leave,update', 'facing,touch'
$known = [regex]::Matches([IO.File]::ReadAllText("$root\src\Dev\ProbeTests.cs"), 'await T\("(\w+)"') | ForEach-Object { $_.Groups[1].Value }
$asked = $parts | ForEach-Object { $_.Split(',') }
$differ = Compare-Object $known $asked
if ($differ) { throw "The groups here and in ProbeTests.cs differ: $($differ.InputObject)" }
$out = Join-Path $root 'build\checks'; New-Item -ItemType Directory -Force $out | Out-Null
$runs = foreach ($p in $parts) {
    $log = Join-Path $out "$($p.Split(',')[0]).log"
    $go = Start-Process $godot -PassThru -NoNewWindow -RedirectStandardOutput $log -RedirectStandardError "$log.err" -ArgumentList '--path', "`"$root`"", '--headless', '--', "`"--probe=new:7,flat;tests:$p`"", "`"--out=$out`"", '--quality=0', '--viewdist=3'
    $null = $go.Handle; @{ Go = $go; Log = $log; Part = $p }
}
$end = (Get-Date).AddMinutes(12); $good = 0; $bad = 0
foreach ($r in $runs) {
    $slow = -not $r.Go.WaitForExit([int][Math]::Max(1, ($end - (Get-Date)).TotalMilliseconds))
    if ($slow) { $r.Go.Kill($true); $r.Go.WaitForExit() }
    $text = [IO.File]::ReadAllText($r.Log); $lines = $text -split '\r?\n'
    $sum = [regex]::Match($text, '(?m)^PROBE (\d+) ok, (\d+) failed')
    $ran = $lines | Where-Object { $_ -match '^-- (\w+)' } | ForEach-Object { $_.Substring(3).Trim() }
    $missing = $r.Part.Split(',') | Where-Object { $_ -notin $ran }
    if ($sum.Success) { $good += [int]$sum.Groups[1].Value }
    if ($slow -or $missing -or -not $sum.Success -or $sum.Groups[2].Value -ne '0') {
        $bad++; "FAILED: $($r.Part)$(if ($slow) { ', took too long' })$(if ($missing) { ", never ran: $missing" })"
        $lines | Where-Object { $_ -match '^FAIL|threw' }
        if (-not $sum.Success) { $lines | Select-Object -Last 15; Get-Content "$($r.Log).err" -Tail 15 }
    }
}
"$good checks passed in $($asked.Count) groups"
if ($bad) { throw "$bad of $($parts.Count) parts failed" }
