# Releases

How a new version reaches players. GitHub checks and builds it. One command on the owner's computer signs and publishes it.

```mermaid
flowchart LR
    V[Raise the version<br/>and write CHANGELOG.md] --> PR[Pull request]
    PR -->|Checks must pass| M[Merge into development,<br/>then main]
    subgraph GH[GitHub]
        M --> B[Compile, check,<br/>build, try the installer]
        B --> D[Draft release<br/>and proof of origin]
    end
    subgraph PC[Owner's computer]
        D --> P[tools/publish.ps1<br/>verify, sign, publish]
        K[(Signing key)] --> P
    end
    P --> G[GitHub release]
    G -->|first download| P1[New player]
    G -->|button on the start screen| P2[Installed game]
```

## Steps

1. Raise `config/version` in `project.godot`. Always use three numbers, such as `1.0.1`.
2. Add a part for that version to `CHANGELOG.md`. Its lines are shown to players inside the game.
3. Merge into `development`, then `main`. GitHub runs the checks on both pull requests.
4. Wait until the [Release run](https://github.com/Shmehade321/verdanthold/actions/workflows/release.yml) is green. It leaves a draft that players cannot see. To look at it first, download Setup from the draft.
5. Run `pwsh tools\publish.ps1`. It shows the version and its notes, and asks before it publishes.

Merging into `main` without raising the version builds nothing.

## What happens on GitHub

| Workflow | Runs when | What it does | What it may do |
|---|---|---|---|
| [Checks](../.github/workflows/checks.yml) | a pull request is opened or changed | Compiles the game and runs every automatic check | Read this repository |
| [Release](../.github/workflows/release.yml), Build | `main` changes and its version is new | Repeats the checks, builds Setup, Update and `update.json`, installs the game, runs it, updates it and removes it | Read this repository |
| Release, Draft | after Build | Records which commit and workflow the files come from, and puts them in a draft | Write releases. It runs none of the project's own code |

## What publish.ps1 checks

It stops before signing unless all of this is true:

- there is exactly one draft, and its commit is on `main`
- GitHub's proof of origin says that these exact files were built by the Release workflow from that commit
- `update.json` describes the two installers, by size and SHA-256
- the version is newer than the published one

After signing it compares the draft with the checked files once more, publishes it, and downloads the notice the way an installed game does. `-CheckOnly` does everything up to the signature.

It needs PowerShell 7 and the GitHub command line tool `gh`, signed in.

## Small and full updates

`Art.pck` holds the materials, models and icons, most of the game's size. The notice carries its SHA-256. A game with the same art downloads the small Update file, and any other game downloads the full Setup file.

### When the art changes

GitHub does not make the art. It downloads the finished file from a release of its own, named after the start of its checksum in `tools/art.sha256`. That release is marked as a pre-release, so the updater ignores it. After changing materials, models or icons:

1. Run `pwsh tools\build.ps1`. It prints the new checksum.
2. Put the checksum in `tools\art.sha256`.
3. Upload the file, with the first eight characters of the checksum in place of `XXXXXXXX`:

```powershell
gh release create art-XXXXXXXX build\game\Art.pck --prerelease --title "Art XXXXXXXX" --notes "Used to build the game. Players do not need this file."
```

## The signing key

Installed games accept only updates signed with the project's private key. It is in `.tools\signing\update.key`, which Git ignores, and it is locked to the Windows account that made it. It is never stored on GitHub, not even as a secret.

**Keep a backup.** Without the key, no installed game can be updated from inside the game again, and every player would have to download Setup by hand. This saves a copy protected by a password you choose:

```powershell
pwsh tools\release_key.ps1 -Backup D:\verdanthold-update-key.p8
```

Never publish the key or its backup. On a new PC, `pwsh tools\release_key.ps1 -Restore` followed by the path of the backup puts it back.

## The Mac version

It is built on a Mac from the commit on `main` and published by hand, after the Windows version of the same number is a draft.

1. `tools/mac.sh test`, then `tools/mac.sh mac`.
2. Look through the app for private details: `grep -rlai "$(id -un)" build/mac/Verdanthold.app` must print nothing. It is signed without an identity, so it carries no name.
3. Pack it with `ditto -c -k --keepParent build/mac/Verdanthold.app build/Verdanthold-Mac-1.0.3.zip`.
4. Publish it as a **pre-release** with the tag `mac-` and the version. The Windows updater reads the latest release, so a Mac release must never be marked as latest, and its tag must not start with `v`.

## The Android version

It is built on the same Mac from the commit on `main`. A phone takes an update only if the same key signed it, so every version needs the same key.

The key is `.tools/signing/android.p12`, which Git ignores. Its password is in that Mac's keychain, under the name `Verdanthold Android signing key`. **Keep a backup of both, in two different places.** Without them no installed game can be updated, and players would have to remove the app, which deletes their worlds. Never publish either one.

1. Raise `version/code` for Android in `export_presets.cfg` by one. Android refuses a lower number than the installed one. This goes into the pull request that raises `config/version`.
2. Build it with the key. `JAVA_HOME` and `ANDROID_HOME` have to be set as well, see the top of [mac.sh](../tools/mac.sh):

```bash
GODOT_ANDROID_KEYSTORE_RELEASE_PATH="$PWD/.tools/signing/android.p12" GODOT_ANDROID_KEYSTORE_RELEASE_USER=verdanthold \
GODOT_ANDROID_KEYSTORE_RELEASE_PASSWORD="$(security find-generic-password -s 'Verdanthold Android signing key' -w)" tools/mac.sh android
```

3. Check it with `"$ANDROID_HOME/build-tools/36.1.0/apksigner" verify --print-certs build/android/Verdanthold.apk`. The SHA-256 of the certificate must be `d4980ff18414c85a7e7c4da14f59480c1c8e2d8ec643c46f1508a8138cd6175f`, and its name only `CN=Shmehade321`.
4. Install it over the last version, on a phone or in the emulator, and open an old world. The desktop checks do not find faults that only Android has.
5. Name the file `Verdanthold-Android-` and the version, and publish it as a **pre-release** with the tag `android-` and the version, for the same reason as the Mac version.
