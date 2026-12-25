# Gets everything that is needed to build and check the game, into .tools. Nothing is installed on the computer.
# Every download is pinned to one version and one checksum. Run with PowerShell 7:
#   pwsh tools\setup.ps1 [-NoInstaller]
# -NoInstaller leaves out what only a release needs: the export templates and Inno Setup.
param([switch]$NoInstaller)
$ErrorActionPreference = 'Stop'; $ProgressPreference = 'SilentlyContinue'
$root = Split-Path $PSScriptRoot -Parent; $tools = Join-Path $root '.tools'; $dl = Join-Path $tools 'dl'
New-Item -ItemType Directory -Force $dl | Out-Null
function Get-Pinned($url, $sum, $name) {
    $to = Join-Path $dl $name; $how = if ($sum.Length -eq 128) { 'SHA512' } else { 'SHA256' }
    if (-not (Test-Path $to) -or (Get-FileHash $to -Algorithm $how).Hash -ne $sum) {
        "Downloading $name" | Out-Host; if (Test-Path $to) { Remove-Item $to }
        curl.exe --fail --location --silent --show-error --proto '=https' --proto-redir '=https' --retry 6 --retry-all-errors --output $to $url
        if ($LASTEXITCODE) { throw "$url could not be downloaded" }
        if ((Get-FileHash $to -Algorithm $how).Hash -ne $sum) { Remove-Item $to; throw "$name does not have the expected checksum" }
    }
    $to
}
$engine = 'https://github.com/godotengine/godot/releases/download/4.8-stable'
$godot = Join-Path $tools 'godot\Godot_v4.8-stable_mono_win64'
if (-not (Test-Path "$godot\_sc_") -and -not (Test-Path "$godot\._sc_")) {
    $zip = Get-Pinned "$engine/Godot_v4.8-stable_mono_win64.zip" '949d5e8cb5c6e59d6c62ba925e41eb944500a11f5bf3f1959bfc6adf7b416b61229814de9a9ab6f834f40db6324c7a7dd76c16bdd631a7829d1e128c234fca79' 'Godot_v4.8-stable_mono_win64.zip'
    Expand-Archive $zip (Join-Path $tools 'godot') -Force
    New-Item -ItemType File -Force "$godot\._sc_" | Out-Null # keeps the engine's own files in this folder
}
if (-not (Test-Path "$tools\dotnet\sdk\10.0.405")) {
    $zip = Get-Pinned 'https://builds.dotnet.microsoft.com/dotnet/Sdk/10.0.405/dotnet-sdk-10.0.405-win-x64.zip' '0f6f74b00a3a610520f722ae54ef00fdd5039df797eae23f42ed705a0d7d156759ca4aedbf888f5039d60d75e9a547e330e03e3f73a567a06c519fb09237c282' 'dotnet-sdk-10.0.405-win-x64.zip'
    Expand-Archive $zip (Join-Path $tools 'dotnet') -Force
}
# the finished art, unless this copy of the project has the parts to make it
if (-not (Test-Path "$root\assets\packs\block_a.bin")) {
    $sum = (Get-Content (Join-Path $PSScriptRoot 'art.sha256')).Trim()
    $art = Get-Pinned "https://github.com/Shmehade321/verdanthold/releases/download/art-$($sum.Substring(0, 8))/Art.pck" $sum 'Art.pck'
    Copy-Item $art $godot # where the game looks for it when it runs from the source folder
}
if (-not $NoInstaller) {
    $to = "$godot\editor_data\export_templates\4.8.stable.mono"
    if (-not (Test-Path "$to\windows_release_x86_64.exe")) {
        $tpz = Get-Pinned "$engine/Godot_v4.8-stable_mono_export_templates.tpz" '50110c0834c8a5bd183aba85842d6836798084f22f25874d8289f2a4605e2192b732aba35d9298deb46314765f36f8461526fa655f0660fc58495535b130992c' 'Godot_v4.8-stable_mono_export_templates.tpz'
        New-Item -ItemType Directory -Force $to | Out-Null
        $z = [IO.Compression.ZipFile]::OpenRead($tpz)
        try { foreach ($n in 'version.txt', 'windows_debug_x86_64.exe', 'windows_release_x86_64.exe') { [IO.Compression.ZipFileExtensions]::ExtractToFile($z.GetEntry("templates/$n"), "$to\$n", $true) } } finally { $z.Dispose() }
    }
    if (-not (Test-Path "$tools\inno\ISCC.exe")) {
        $exe = Get-Pinned 'https://github.com/jrsoftware/issrc/releases/download/is-7_1_1/innosetup-7.1.1-x64.exe' '8a5a6711c3766a6e5fb74f280ba0e3551e719ce94538d901fdbd1f8f9920b3f0' 'innosetup-7.1.1-x64.exe'
        Start-Process $exe -Wait -ArgumentList '/PORTABLE=1', '/CURRENTUSER', '/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART', "/DIR=`"$tools\inno`""
        if (-not (Test-Path "$tools\inno\ISCC.exe")) { throw 'Inno Setup could not be unpacked' }
    }
}
'Ready.'
