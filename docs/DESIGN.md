# Design

Verdanthold is written in C# on Godot 4.8 (.NET) with the Forward+ renderer. Block drawing, light, land and saving are the game's own code. Godot supplies the window, input, sound output, user interface controls and the graphics driver.

## Parts

```mermaid
flowchart TD
    Main[Main.cs<br/>title screen, start and leave worlds] --> Game[Game<br/>rules, tools, commands, sound]
    Main --> UI[UI<br/>hotbar, inventory, map, settings]
    Game --> UI
    Game --> Player[Player<br/>movement, camera, keys]
    Game --> World[World<br/>columns, land, light, water, machines, saves]
    Game --> Ents[Entities<br/>furniture, animals, people, vehicles]
    World --> Render[Render<br/>meshes, materials, sky]
    Ents --> Render
    Dev[Dev<br/>checks, benchmark, asset builders] -.-> Main
```

| Folder | Holds |
|---|---|
| `src/World` | Blocks, land generation, trees and villages, light, meshes, water, machines, saving |
| `src/Render` | Putting meshes on screen, materials, sky and weather light |
| `src/Game` | One running world: using things, builder tools, blueprints, items, sound, settings |
| `src/Entities` | Furniture, animals, villagers, vehicles, particles |
| `src/Player`, `src/UI` | Movement and keys, all screens |
| `src/Dev` | Automatic checks, benchmark, and the builders that turn downloaded assets into game files |
| `shaders` | Solid blocks, leaves, glass, water, sky, rain, creatures and more |

## The world

The world is split into columns of 32 x 32 blocks and 256 high. A column has eight sections of 32 x 32 x 32. A section only holds an array when it has more than one kind of block, so open air and solid rock cost almost nothing.

A block is one 16-bit number: 12 bits for the kind and 4 for its state, such as the direction of a stair.

Land is a pure function of the seed and the position. Columns can therefore be made in any order, on any thread, and untouched land never needs saving.

### Life of a column

```mermaid
stateDiagram-v2
    [*] --> Generating: the player comes near
    Generating --> Generated: read from disk, or made from the seed
    Generated --> Lighting: all eight neighbours are generated
    Lighting --> Lit
    Lit --> Shown: all eight neighbours are lit, meshes built
    Shown --> Shown: an edit rebuilds only the sections it touches
    Shown --> [*]: the player leaves, saved if it was changed
```

### Threads

Block changes happen on the main thread only. Slow work runs on low-priority background threads that always take the most urgent job, which is the one nearest to the player and in view.

```mermaid
sequenceDiagram
    participant M as Main thread
    participant Q as Job queue
    participant B as Background threads
    participant G as Graphics driver
    M->>Q: wanted columns, nearest first
    Q->>B: make or load, light, build meshes
    B-->>M: finished meshes
    M->>G: upload for about 2 ms, then wait for the next frame
```

The number of background threads is half the processor's threads less one, between 1 and 8.

## Drawing

- **Few objects.** Each section is drawn as at most five meshes: solid, leaves, glass, water and small plants.
- **Texture arrays.** All block materials sit in shared arrays, so different blocks can be in one mesh.
- **Distance.** Sections further away are built with less detail. Past the loaded columns, a light mesh of the land continues to the horizon.
- **Hidden caves.** From the camera's section, a search walks through open faces. Sections it cannot reach are switched off, unless they see the sky, because those also cast shadows.
- **Light.** Sky light and coloured lamp light spread through the blocks around each column and are stored for each block. The sun adds real shadows on top.

```mermaid
flowchart LR
    C[Section and its neighbours] --> F[Drop faces that touch solid blocks]
    F --> S[Add shapes, light and corner shading]
    S --> K[Split into solid, leaves, glass, water, plants]
    K --> U[Upload within the time limit]
    U --> V{Can the camera reach it,<br/>or does it see the sky?}
    V -->|yes| D[Draw]
    V -->|no| H[Keep hidden]
```

### Graphics levels

The first start picks a level from the graphics card, processor and memory.

| | Low | Medium | High | Ultra |
|---|---|---|---|---|
| View distance | 160 m | 224 m | 320 m | 448 m |
| Render scale | 77% | 100% | 100% | 100% |
| Shadows | Low | Mid | High | Max |
| Corner shading | off | off | on | on |
| Light shafts, water reflections | off | off | off | on |
| Textures | half | half | full | full |

## Things that change

Water, lava, falling sand, plants and signal machines run 20 times a second. Blocks that react to a change wait in a queue ordered by time, so still water and idle machines cost nothing. Plant growth picks a few random blocks near the player instead.

```mermaid
flowchart LR
    E[A block changes] --> N[Wake it and its neighbours]
    N --> Q[Queue, each with a due time]
    Q --> T[Tick: take what is due]
    T --> R{Does it change?}
    R -->|yes| E
    R -->|no| X[Goes back to sleep]
```

## Builder tools and undo

Every edit, by hand or by tool, is recorded as one step with the old and new blocks and furniture. The last 60 steps are kept. One operation is limited to 120,000 blocks. A copy can be turned, mirrored and previewed before it is placed, and saved as a blueprint file.

## Saving

A world is saved every minute and when it is left. Only changed columns are written. Block names are stored in each file, so old worlds still open when the block list grows.

| File in `%APPDATA%\Verdanthold` | Holds |
|---|---|
| `worlds\NAME\world.json`, `.bak` | Seed, position, time, hotbar, animals and vehicles you placed |
| `worlds\NAME\c\X.Z.vc` | One changed column, Brotli compressed: blocks, furniture, sign text and chest contents |
| `blueprints\NAME.vbp` | A saved copy |
| `settings.json` | Options and keys |

How damaged files are treated is described in [SECURITY.md](SECURITY.md).

## Memory

Texture layers are loaded one at a time. After a world has loaded, memory that only loading needed is handed back to Windows. Measured use in memory was 90 to 950 MB. The game reserves more than that from Windows: about 2.7 GB on the RTX 3050 laptop at Medium. A PC that is almost out of memory may not be able to start it.

## Assets

```mermaid
flowchart LR
    W[Poly Haven, ambientCG] -->|fetch_assets.py| R[.tools/raw]
    R -->|pack_textures.py, make_sea_plants.py| K[Prepared layers]
    K -->|Dev/Packer| P[assets/packs]
    R -->|Dev/ModelBuilder| M[assets/models]
    P --> I[Dev/IconMaker]
    M --> I
    I --> J[assets/icons]
    S[make_audio.py] --> A[assets/audio]
    P & M & J & A -->|build.ps1| G[build/game]
    G -->|release.ps1| L[build/release]
```

Packs, models and icons are made from the downloads and are not in the repository. `tools\setup.ps1` downloads them finished, as one file, so building the game does not need these steps. `fetch_assets.py` checks the Poly Haven files against their published checksums. The ambientCG files are downloaded over HTTPS without a checksum. The script does not fetch the fish model, which comes from the Khronos glTF sample assets. Sounds and music are made by the script and are included.

## Checks

`src/Dev/ProbeTests.cs` plays the game and checks it in 16 groups: moving, building, shapes, furniture, signals, fluids, nature, builder tools, saving, riding, screens, commands, leaving a world, updates, the way placed things face, and touch. `pwsh tools\test.ps1` runs all of them without a window in a minute or two, and GitHub does the same for every pull request. A single run starts the game with `--probe` and a list of steps:

```powershell
Godot_v4.8-stable_mono_win64_console.exe --path . --windowed -- "--probe=new:7,flat;tests:build"
```

The result is printed as `ok` or `FAIL` for each check, with a total at the end. The same tool takes pictures and measures speed.
