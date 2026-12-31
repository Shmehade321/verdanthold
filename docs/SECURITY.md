# Security

## Reporting a problem

Please report security problems privately, not in a public issue: open the [Security tab](https://github.com/Shmehade321/verdanthold/security) and choose **Report a vulnerability**. Say what you did, what happened, and which version you used. It is shown under **Settings, Game**.

Fixes are made on the newest version. Older versions are not patched.

## What the game does and does not do

- **One connection.** When the start screen opens, the game asks this project's GitHub releases whether a newer version is out. Like any website, GitHub sees the player's internet address. The game sends only its name, no version and nothing about the player. The check can be turned off under **Settings, Game**. There are no accounts, telemetry or ads. Only the Windows version makes this connection.
- **One other program.** The game starts an update's installer after the player presses **Download and install** and the file has passed the checks below. In a copy that was not installed, the button opens the releases page in the browser instead.
- **The report button opens the browser.** **Report a problem** opens a GitHub form with the game version and the kind of system, such as Windows, filled in. Nothing is sent until the player sends the form. Reports are public, and the page says so.
- **No admin rights.** The installer works for one Windows account and does not ask for administrator rights.
- **No personal data is collected.** Saves hold worlds, blueprints and options. They stay on the computer.
- **Careful deleting.** Worlds and blueprints deleted in the game go to the Recycle Bin. Phones have none, so there they are deleted after a second tap.

## Trust boundaries

```mermaid
flowchart LR
    subgraph PC[Player's computer]
        subgraph F[Game folder]
            EXE[Verdanthold.exe<br/>Godot runtime]
            DATA[data_ folder<br/>game code and .NET]
            PCK[Verdanthold.pck, Art.pck<br/>scenes and art]
        end
        subgraph U["%APPDATA%\Verdanthold"]
            W[worlds]
            B[blueprints]
            S[settings.json]
        end
        P[Pictures\Verdanthold<br/>screenshots]
        DATA -->|loaded and trusted| EXE
        PCK -->|loaded and trusted| EXE
        W <-->|read as plain data| EXE
        B <-->|read as plain data| EXE
        S <-->|read as plain data| EXE
        EXE -->|saves screenshots| P
        P -->|pictures for photo frames| EXE
    end
    NET((GitHub releases)) -->|signed update notice,<br/>checked installer| EXE
```

| File | How it is read | If it is damaged or hostile |
|---|---|---|
| `world.json` | Parsed as JSON into fixed fields | The world is missing from the list until the file is repaired. The previous version is next to it as `world.json.bak` and can be renamed |
| `c\X.Z.vc` | Read field by field. Unknown block names become air | The file is renamed to `.broken` and that piece of land is made again from the seed. Changes in it are not shown |
| `*.vbp` blueprints | Read field by field. The size is checked against the builder limit and unknown furniture is skipped | A message says it could not be opened |
| `settings.json` | Parsed as JSON into fixed fields | The file is ignored and the default options are used |
| Pictures in photo frames | Read by Godot's image loader, only from `Pictures\Verdanthold`, or the game's own folder on iPhones and older Android phones, and only `.png` | A picture that cannot be read is not shown |
| `Verdanthold.exe`, `.pck` files, `data_` folder | They are the program | **Treat them as a program.** Anyone who can replace them can change what the game does |

None of the save files can hold code. They are not encrypted or signed, so a player can edit their own worlds. The readers were written for the game's own files and have not been tested against deliberately harmful ones, so open worlds and blueprints only from people you trust.

### How a world is saved

New data is written to a temporary file first, so a crash part way through leaves the old file in place.

```mermaid
sequenceDiagram
    participant G as Game
    participant T as world.json.tmp
    participant S as world.json
    participant B as world.json.bak
    G->>T: write the new version
    G->>B: copy the current file to the backup
    G->>S: rename the temporary file over it
```

Columns, blueprints and settings are also written to a temporary file and then renamed. They have no backup copy.

## Updates

An update is trusted because of its signature, not because of where it was downloaded.

```mermaid
sequenceDiagram
    participant P as Player
    participant G as Game
    participant H as GitHub releases
    participant I as Installer
    G->>H: is there an update notice?
    H-->>G: update.json and its signature
    G->>G: check the signature with the built-in public key
    G->>P: show the version and what changed
    P->>G: Download and install
    G->>H: fetch the installer
    G->>G: check size and SHA-256 against the notice
    G->>I: start it and close
    I->>P: replace the program files and open the new version
```

- The notice is signed with ECDSA P-256. The private key is not in this repository or on GitHub, so someone who took over the GitHub account could not make installed games accept a false update.
- A notice for the same or an older version is ignored.
- A file that does not match is deleted and never started. It is checked again right before it starts.
- An antivirus may hold a new installer while it looks at it. The game waits for up to ten minutes and does nothing to get around it. If the antivirus calls the file harmful, the update stops.
- The signature protects updates only. The first download is protected by HTTPS and by GitHub, so get it from the releases page of this repository.

## Developer options

The program accepts options after `--` on its command line, such as `--probe`, which play test steps and write pictures to a chosen folder. They run with the player's own rights and only when someone starts the program with them.

## Where the parts come from

```mermaid
flowchart LR
    G[Godot 4.8 .NET and .NET 10] --> B[tools/build.ps1]
    PH[Poly Haven] -->|HTTPS, MD5 checked| R[Raw assets]
    AC[ambientCG] -->|HTTPS, no checksum| R
    R --> C[Converted by the project's own code] --> B
    SRC[Source in this repository] --> B
    B --> OUT[build/game]
```

- The engine runtime is shipped unchanged.
- Every asset is listed with its licence in [THIRD_PARTY.txt](../THIRD_PARTY.txt).
- The installer is made with [Inno Setup](https://jrsoftware.org/isinfo.php).
- The program and the installer have no Windows code signing certificate. Windows or an antivirus may ask before the first start. Build it from this source if you want to be certain of what you run.

## Repository protection

- `main` and `development` cannot be force pushed or deleted, and change only through pull requests whose checks have passed. This applies to the owner too.
- Published version tags cannot be moved or deleted, and the files of a published release cannot be exchanged.
- Workflows for pull requests can only read this repository, which is public anyway. There are no secrets on GitHub that they could reach. Pull requests from people outside the project run only after the owner has allowed it.
- Actions from other projects are pinned to an exact commit, and tools to a checksum.
- Release files are built by GitHub from `main` and carry a proof of origin. Anyone can check a download with `gh attestation verify FILE -R Shmehade321/verdanthold`. Version 1.0.1 and older were built on the owner's computer and have no such proof.
- Signing and publishing happen on the owner's computer, where the key is. See [Releases](RELEASING.md).
- GitHub secret scanning, push protection, Dependabot alerts and private vulnerability reports are on.
