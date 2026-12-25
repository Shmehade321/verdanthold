# Verdanthold

A creative building game for Windows. Break and place blocks in an endless world, build houses out of real materials, and furnish them with scanned furniture. There is no health, hunger or damage.

## Play

Run `build\game\Verdanthold.exe`. Nothing needs to be installed. Keep the `.pck` file and the `data_` folder next to it.

The first start picks a graphics level for your machine. Change it under **Esc, Settings**. Worlds, blueprints and settings are kept in `%APPDATA%\Verdanthold`. Screenshots go to `Pictures\Verdanthold`.

| Key | Does |
|---|---|
| W A S D, Space, Shift, Ctrl | walk, jump, sneak, sprint |
| Space twice | fly. Space rises, Shift sinks |
| Left, right, middle mouse | break, place or use, pick |
| 1 to 9, wheel | choose from the hotbar |
| E | inventory |
| R | turn furniture |
| Z, Y | undo, redo |
| B | builder tools: fill, walls, domes, towers, stack, mirror, copy, blueprints |
| M, P | map, photo mode |
| T | commands, such as `/time sunset`, `/weather rain`, `/tp village`. `/help` lists them all |
| F1, F2, F3, F5, F11 | hide interface, screenshot, details, change view, fullscreen |

Every key can be changed in the settings.

## What is in it

- Seventeen biomes with mountains, rivers, caves, oceans and furnished villages
- Hundreds of blocks from photographed materials, most with slabs, stairs, walls, columns, beams and panels
- Over 150 pieces of furniture that can be used: seats, beds, lamps, cupboards that hold items, clocks, televisions, signs, frames for your own screenshots
- Signal machines: wire, repeaters, comparators, observers, plain and sticky pistons, hoppers, dispensers, note blocks, sensors and powered rails
- Flowing water and lava, falling sand, plants and saplings that grow, weather, day and night
- Animals, birds, pets and villagers, boats, minecarts, a hang glider and fireworks
- Commands for time, weather, travel, placing and copying blocks, flying through walls, and world rules

Not included: multiplayer, survival, crafting and other dimensions.

## Build it yourself

`tools\build.ps1` makes `build\game`. It expects Godot 4.8 .NET and the .NET 10 SDK in `.tools`. The large materials and models are not in this repository. `tools\fetch_assets.py` downloads them from their makers and checks each file.

Credits and licences are in [THIRD_PARTY.txt](THIRD_PARTY.txt). Review scores are in [docs/IMPROVEMENT.md](docs/IMPROVEMENT.md).
