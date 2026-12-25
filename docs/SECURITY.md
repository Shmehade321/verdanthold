# Security

## Reporting a problem

Please report security problems privately, not in a public issue: open the [Security tab](https://github.com/Shmehade321/verdanthold/security) and choose **Report a vulnerability**. Say what you did, what happened, and which commit you used.

Fixes are made on the newest version. Older commits are not patched.

## What the game does and does not do

- **No network code.** Nothing in `src/` opens a connection. There are no accounts, telemetry, ads or updates.
- **No other programs.** The game does not start other programs or open links.
- **No admin rights.** It has no installer and does not ask for administrator rights.
- **No personal data is collected.** Saves hold worlds, blueprints and options. They stay on the computer.
- **Careful deleting.** Worlds and blueprints deleted in the game go to the Recycle Bin.

## Trust boundaries

```mermaid
flowchart LR
    subgraph PC[Player's computer]
        subgraph F[Game folder]
            EXE[Verdanthold.exe<br/>Godot runtime]
            DATA[data_ folder<br/>game code and .NET]
            PCK[Verdanthold.pck<br/>art and scenes]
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
    NET((Internet)) -. no connection .- EXE
```

| File | How it is read | If it is damaged or hostile |
|---|---|---|
| `world.json` | Parsed as JSON into fixed fields | The world is missing from the list until the file is repaired. The previous version is next to it as `world.json.bak` and can be renamed |
| `c\X.Z.vc` | Read field by field. Unknown block names become air | The file is renamed to `.broken` and that piece of land is made again from the seed. Changes in it are not shown |
| `*.vbp` blueprints | Read field by field. The size is checked against the builder limit and unknown furniture is skipped | A message says it could not be opened |
| `settings.json` | Parsed as JSON into fixed fields | The file is ignored and the default options are used |
| Pictures in photo frames | Read by Godot's image loader, only from `Pictures\Verdanthold` and only `.png` | A picture that cannot be read is not shown |
| `Verdanthold.exe`, `.pck`, `data_` folder | They are the program | **Treat them as a program.** Anyone who can replace them can change what the game does |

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
- The program is not signed. Windows or an antivirus may ask before the first start. Build it from this source if you want to be certain of what you run.

## Repository protection

- `main` and `development` cannot be force pushed or deleted, and change only through pull requests. This applies to the owner too.
- GitHub secret scanning, push protection, Dependabot alerts and private vulnerability reports are on.
