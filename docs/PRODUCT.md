# Product

## In one line

A calm, good-looking block building game where you can build a house from real materials, furnish it, and live in it.

![A furnished living room](images/living-room.jpg)

## Who it is for

- People who like the creative side of block games and do not want health, hunger or enemies.
- People who like arranging interiors as much as building walls.
- People on ordinary laptops. A computer with integrated graphics starts on the Low level.

## Goals and non-goals

| Goals | Not goals |
|---|---|
| Any block or piece of furniture at once, with no grind | Survival, crafting, combat |
| Large builds without tedium: shapes, copies, blueprints, undo | Multiplayer and accounts |
| Materials, light and weather that look real | Other dimensions |
| Smooth play on integrated graphics, Macs and phones | Consoles |

## How a player moves through the game

```mermaid
flowchart TD
    T[Title screen] -->|New world| N[Name, seed, land, villages]
    T -->|Worlds or Continue| W[Playing]
    T --> ST[Settings]
    T --> CR[Credits]
    T --> RP[Report a problem] -->|browser| GF[GitHub form]
    N --> W
    W <-->|E| I[Inventory]
    W <-->|B| B[Builder tools and blueprints]
    W <-->|M| M[Map]
    W <-->|P| P[Photo mode]
    W <-->|T| C[Commands]
    W <-->|Esc| E[Pause menu]
    E <--> ST
    E -->|Save and leave| T
```

## The building loop

```mermaid
flowchart LR
    A[Find a place] --> B[Choose a block and a shape]
    B --> C[Place by hand or with builder tools]
    C --> D[Furnish and light]
    D --> E[Look around, photograph]
    E --> F[Change it: undo, redo, copy, move]
    F --> B
    C --> G[Save as a blueprint]
    G --> H[Use in any world]
```

## Features

### World

| Feature | Detail |
|---|---|
| Land | Endless on natural worlds, made from a seed. A flat building ground is the other choice |
| Height | 256 blocks, with the sea at 64 |
| Biomes | Ocean, beach, plains, meadow, oak forest, birch grove, maple forest, pine taiga, snowy taiga, snowfields, desert, savanna, jungle, swamp, cherry grove, badlands, mountains |
| Villages | Furnished houses in regional styles, with people. They can be switched off for a new world |
| Time | A day lasts 20 minutes by default and 5 to 90 by choice. It can be stopped |
| Weather | Clear, rain, storm, and snow where it is cold |
| Moving parts | Flowing water and lava, falling sand, growing plants |

### Building

| Feature | Detail |
|---|---|
| Blocks | Most building materials also come as other shapes, such as slabs, stairs, walls, columns, beams and panels |
| Builder tools | Fill, hollow box, walls, replace, line, ball, hollow ball, pyramid, cylinder, round tower, clear |
| Copies | Copy, cut, paste, mirror, stack and move, with the furniture inside |
| Limit | 120,000 blocks in one operation |
| Blueprints | Saved by name and usable in every world, with a see-through preview |
| Undo | The last 60 steps, and redo |

### Furniture and machines

| Kind | What it does |
|---|---|
| Seats and beds | Sit down, or sleep until morning. Sleeping also sets the place you return to |
| Storage | Cupboards and chests hold items |
| Lamps and fires | Light the room and can be switched |
| Clocks, radios, televisions | Tell the time, play music, switch on and off |
| Signs and frames | Hold your own text, or your own screenshots |
| Signal machines | Wire, levers, buttons, plates, repeaters, comparators, observers, pistons, hoppers, dispensers, note blocks, sensors, powered rails |

### Living things and travel

Cows, sheep, pigs, chickens, horses, deer, foxes, rabbits, dogs, cats, birds, fish and villagers. Travel on foot, by flying, boat, minecart or hang glider, or jump to a place from the map.

### What can be customized

| Page | Options |
|---|---|
| Graphics | Quality level, view distance from 96 to 640 m, shadows, plants, textures, smooth edges, corner shading, light shafts, water reflections, render scale, frame limit, VSync, window or fullscreen |
| Game | Mouse speed, field of view, interface size, length of a day, camera movement, inverted look, key hints |
| Sound | Overall, music, nature |
| Keys | 24 controls, on keyboard or mouse |
| World | Name, seed, natural or flat land, villages, and rules for plant growth and animals |

| | |
|---|---|
| ![Graphics settings](images/settings-graphics.jpg) | ![Key bindings](images/settings-keys.jpg) |

## Commands

| Command | Does |
|---|---|
| `/time` | day, noon, sunset, night, a number, stop or go |
| `/weather` | clear, rain or storm |
| `/tp` | goes to x y z, village or spawn |
| `/give`, `/spawn` | gives any item, places an animal or villager |
| `/fill`, `/setblock`, `/clone` | fills the selection, sets one block, copies the selection |
| `/fly`, `/ghost` | flying, flying through walls |
| `/rule` | growth or animals, on or off |
| `/home`, `/save`, `/seed`, `/biome`, `/clear`, `/help` | sets the return point, saves, shows the seed, names the land, removes animals, lists commands |

## Getting it and staying up to date

On Windows, players download one installer. It needs no administrator rights and adds the game to the Start menu. When a new version is out, the start screen shows an **Update** button with what changed. The player decides when to install it. Worlds and settings are kept through updates and after removing the game.

The Mac version is a zip file with the app in it, and the Android version is an APK file. Neither looks for updates by itself. Installing a newer version over the old one keeps the worlds. On Android, removing the app deletes them.

## Quality

Speeds at 1600 x 900 on the final build, in average frames per second:

| Machine | Standing | Turning | Walking | Flying |
|---|---|---|---|---|
| RTX 3050 Laptop, High | 80 | 63 | 65 | 65 |
| Intel Iris Xe, Low | 87 | 74 | 92 | 94 |

On a Mac with an M4 Max, at 3456 x 1990 with each level's own render scale:

| Level | Standing | Turning | Walking |
|---|---|---|---|
| Ultra | 94 | 83 | 96 |
| High | 119 | 119 | 120 |
| Medium | 120 | 120 | 120 |

That screen shows at most 120 frames per second. The Intel run had one pause of a quarter second while flying. The method and the review scores are in [IMPROVEMENT.md](IMPROVEMENT.md). The last review gave 73 out of 100.

## Known limits

- People and animals look simple next to the materials.
- Village houses share a few floor plans.
- Snowy firs look rough up close.
- Windows, Mac and Android have a ready download. The iPhone version has to be built from the source.
- The Mac version is not notarized by Apple. The Mac and Android versions do not look for updates by themselves.
- The iPhone and Android versions have not been tried on a real phone.
- The program is not signed, so Windows or an antivirus may ask before the first start.
