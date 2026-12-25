# Makes or backs up the key that signs update notices. Run with PowerShell 7.
#   pwsh tools\release_key.ps1            makes the key once and prints its public half for src\Game\Updater.cs
#   pwsh tools\release_key.ps1 -Backup F  writes a password-protected copy to F, to keep somewhere safe
#   pwsh tools\release_key.ps1 -Restore F reads such a copy back, for example on a new PC
# The key itself never goes into the repository. It is locked to this Windows account.
param([string]$Backup, [string]$Restore)
$ErrorActionPreference = 'Stop'
$file = Join-Path (Split-Path $PSScriptRoot -Parent) '.tools\signing\update.key'
$scope = [Security.Cryptography.DataProtectionScope]::CurrentUser
$key = [Security.Cryptography.ECDsa]::Create([Security.Cryptography.ECCurve+NamedCurves]::nistP256)
function Read-Secret($text) { [Net.NetworkCredential]::new('', (Read-Host $text -AsSecureString)).Password }
function Save-Key { New-Item -ItemType Directory -Force (Split-Path $file) | Out-Null; [IO.File]::WriteAllBytes($file, [Security.Cryptography.ProtectedData]::Protect($key.ExportPkcs8PrivateKey(), $null, $scope)) }
$n = 0
if ($Restore) {
    if (Test-Path $file) { throw "There is already a key at $file" }
    $key.ImportEncryptedPkcs8PrivateKey((Read-Secret 'Password'), [IO.File]::ReadAllBytes($Restore), [ref]$n); Save-Key
}
elseif (Test-Path $file) { $key.ImportPkcs8PrivateKey([Security.Cryptography.ProtectedData]::Unprotect([IO.File]::ReadAllBytes($file), $null, $scope), [ref]$n) }
else { if ($Backup) { throw 'There is no key to back up yet.' }; Save-Key }
if ($Backup) {
    $p = Read-Secret 'New password, at least 12 characters'; if ($p.Length -lt 12) { throw 'Too short.' }; if ($p -cne (Read-Secret 'Again')) { throw 'The passwords differ.' }
    $how = [Security.Cryptography.PbeParameters]::new('Aes256Cbc', [Security.Cryptography.HashAlgorithmName]::SHA256, 600000)
    [IO.File]::WriteAllBytes($Backup, $key.ExportEncryptedPkcs8PrivateKey($p, $how)); "Saved $Backup. Keep the file and the password apart."
}
[Convert]::ToBase64String($key.ExportSubjectPublicKeyInfo())
