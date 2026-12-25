# Releases

How a new version reaches players.

```mermaid
flowchart LR
    V[Raise the version<br/>and write CHANGELOG.md] --> M[Merge into main]
    M --> R[tools/release.ps1]
    R --> S[Setup<br/>whole game]
    R --> U[Update<br/>without Art.pck]
    R --> N[update.json<br/>and signature]
    S & U & N --> G[GitHub release]
    G -->|first download| P1[New player]
    G -->|button on the start screen| P2[Installed game]
```

## Steps

1. Raise `config/version` in `project.godot`. Always use three numbers, such as `1.0.1`.
2. Add a part for that version to `CHANGELOG.md`. Its lines are shown to players inside the game.
3. Run the automatic checks, and merge into `main`.
4. Run `pwsh tools\release.ps1`. It needs PowerShell 7 and Inno Setup 7 in `.tools\inno`. The files appear in `build\release`.
5. Install the new Setup file once and look at it.
6. Run the publishing command that the script prints. Installed games offer the update the next time they start.

Upload all four files. A release without `update.json` and `update.json.sig` stops installed games from finding updates until the next complete release. Do not mark a finished version as a pre-release, because GitHub then leaves it out of the latest release.

## Small and full updates

`Art.pck` holds the materials, models and icons, most of the game's size. The notice carries its SHA-256. A game with the same art downloads the small Update file, and any other game downloads the full Setup file.

## The signing key

Installed games accept only updates signed with the project's private key. It is in `.tools\signing\update.key`, which Git ignores, and it is locked to the Windows account that made it.

**Keep a backup.** Without the key, no installed game can be updated from inside the game again, and every player would have to download Setup by hand. This saves a copy protected by a password you choose:

```powershell
pwsh tools\release_key.ps1 -Backup D:\verdanthold-update-key.p8
```

Never publish the key or its backup. On a new PC, `pwsh tools\release_key.ps1 -Restore` followed by the path of the backup puts it back.
