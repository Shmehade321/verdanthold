# Verdanthold

![Verdanthold title screen over a village in autumn](docs/images/title.jpg)

A creative building game for Windows, Mac and Android, with an iPhone version in the making. Break and place blocks in an endless world, build houses out of real materials, and furnish them with scanned furniture. There is no health, hunger or damage.

| Guide | What it covers |
|---|---|
| [Product](docs/PRODUCT.md) | What the game is, who it is for, every feature and its limits |
| [Design](docs/DESIGN.md) | How the code works, with diagrams |
| [Security](docs/SECURITY.md) | What the game touches on your computer, and how to report a problem |
| [Review scores](docs/IMPROVEMENT.md) | Scores from each review round, and measured speeds |

## Screenshots

All pictures were taken in the game.

### Play

| | |
|---|---|
| ![First view of a village with the hotbar and a held brick](docs/images/play.jpg) First view of a new world | ![Two villagers with a dog and a cat](docs/images/people-and-pets.jpg) Villagers and pets |
| ![View through a hang glider over a valley at sunset](docs/images/glider.jpg) Hang glider | ![Firework above a village at night](docs/images/fireworks.jpg) Fireworks |
| ![A horse and a cow on grass](docs/images/horse-and-cow.jpg) Farm animals | |

### The world

| | |
|---|---|
| ![Valley with maple and cherry woods at sunset](docs/images/sunset-valley.jpg) Sunset over the valley | ![Snowy mountain tops above green hills](docs/images/mountains.jpg) Mountains |
| ![Flat topped trees in tall dry grass](docs/images/savanna.jpg) Savanna | ![Pink cherry trees over grass](docs/images/cherry.jpg) Cherry grove |
| ![Village of clay houses by a lake](docs/images/badlands.jpg) Badlands | ![Palm trees on a beach at sunset](docs/images/beach-sunset.jpg) Beach |
| ![Coral and sunlit sand under water](docs/images/reef.jpg) Coral reef | ![Tall kelp under water](docs/images/kelp.jpg) Kelp forest |
| ![Dripstone over a lava pool in a dark cave](docs/images/cave.jpg) Cave with lava | ![Tree tops and a distant mountain](docs/images/forest-canopy.jpg) Forest from above |

### Time and weather

| | |
|---|---|
| ![Village houses with lit windows at dusk](docs/images/village-dusk.jpg) Dusk | ![Village at night under stars](docs/images/village-night.jpg) Night |
| ![Village in the rain with wet paving](docs/images/village-rain.jpg) Rain | ![Snow falling on a white plain](docs/images/snowfall.jpg) Snow |

### Furnished rooms

| | |
|---|---|
| ![Living room with sofa, stove, bookcase and clock](docs/images/living-room.jpg) Living room | ![Kitchen with cooker, sink and dining table](docs/images/kitchen.jpg) Kitchen |
| ![Bedroom with bed, chest, desk and lantern](docs/images/bedroom.jpg) Bedroom | ![Study with a desk, computer and bookcase](docs/images/study.jpg) Study |
| ![Hall with stairs, a lantern and a clock](docs/images/hall.jpg) Hall with stairs | |

### Building and customizing

| | |
|---|---|
| ![Inventory page of building blocks with a list of shapes](docs/images/inventory-building.jpg) Blocks, each with its shapes on the right | ![Inventory page of chairs and sofas](docs/images/inventory-furniture.jpg) Furniture |
| ![Inventory page of doors, wires and pistons](docs/images/inventory-machines.jpg) Machines | ![Inventory page of tools and animals](docs/images/inventory-creatures.jpg) Tools and creatures |
| ![Builder tools panel](docs/images/builder-tools.jpg) Builder tools and blueprints | ![See-through copy of a house following the crosshair](docs/images/blueprint-preview.jpg) Preview of a copied house before it is placed |
| ![Map with named regions](docs/images/map.jpg) Map | ![Command box with suggestions](docs/images/commands.jpg) Commands |

### Menus and settings

| | |
|---|---|
| ![New world page with name, seed, land and villages](docs/images/new-world.jpg) New world | ![Pause menu](docs/images/pause.jpg) Pause menu |
| ![Graphics settings](docs/images/settings-graphics.jpg) Graphics | ![Game settings](docs/images/settings-game.jpg) Game |
| ![Key bindings](docs/images/settings-keys.jpg) Keys | |

## Play

### Windows

1. Download **Verdanthold-Setup** from the [latest release](https://github.com/Shmehade321/verdanthold/releases/latest).
2. Run it. It installs for your Windows account only and does not ask for administrator rights.
3. Start Verdanthold from the Start menu.

It needs 64-bit Windows 10 or 11 and about 900 MB of disk space. The installer is not signed with a paid certificate, so Windows may say **Windows protected your PC**. Check that you downloaded it from this page, then choose **More info** and **Run anyway**.

When a new version is out, the start screen shows an **Update** button. Nothing is downloaded until you press it. You can turn the check off under **Settings, Game**. Remove the game under **Windows Settings, Apps**. Your worlds are kept in both cases.

### Mac

1. Download **Verdanthold-Mac** from the [Mac release](https://github.com/Shmehade321/verdanthold/releases/tag/mac-1.0.3) and open the zip file.
2. Move Verdanthold to your Applications folder and open it.

It needs about 900 MB of disk space. It was tried on a Mac with Apple's own chip. The app is not notarized by Apple, so macOS stops the first start. Check that you downloaded it from this page, then choose **Open Anyway** under **System Settings, Privacy & Security**. The Mac version does not look for updates by itself, so check the releases page now and then.

### Android

1. On your phone, download **Verdanthold-Android** from the [Android release](https://github.com/Shmehade321/verdanthold/releases/tag/android-1.0.3).
2. Open the file. Android asks you to allow installing apps from your browser or file app first.

It needs Android 10 or newer, a 64-bit ARM phone with Vulkan, and about 800 MB of free space. So far it was tried only in Android's emulator, not on a real phone. In some countries Android asks for extra steps and a day's wait before it installs an app whose developer is not registered with Google, and this one is not. The Android version does not look for updates by itself. Install a newer version over the old one, because removing the app deletes its worlds.

### First start

The first start picks a graphics level for your machine. Change it under **Esc, Settings**. Worlds, blueprints and settings are kept in `%APPDATA%\Verdanthold`, or on a Mac in `~/Library/Application Support/Verdanthold`. Screenshots go to the `Verdanthold` folder inside your pictures folder.

| Key | Does |
|---|---|
| W A S D, Space, Shift, Ctrl | walk, jump, sneak, sprint. On a Mac, Option sprints |
| Space twice | fly. Space rises, Shift sinks |
| Left, right, middle mouse | break, place or use, pick |
| 1 to 9, wheel | choose from the hotbar |
| E | inventory |
| R | turn furniture |
| Z, Y | undo, redo |
| C | zoom |
| B | builder tools: fill, walls, domes, towers, stack, mirror, copy, blueprints |
| M, P | map, photo mode |
| T | commands, such as `/time sunset`, `/weather rain`, `/tp village`. `/help` lists them all |
| F1, F2, F3, F5, F11 | hide interface, screenshot, details, change view, fullscreen |

The controls listed under **Settings, Keys** can all be changed.

On a touch screen:

| Touch | Does |
|---|---|
| Left thumb | walk, push far to run |
| Drag | look around |
| Tap, hold | place or use, break |
| Buttons | jump and fly, menu, map, builder tools, undo, turn, pick, items |

## What is in it

- Seventeen biomes with mountains, rivers, caves, oceans and furnished villages
- Hundreds of blocks from photographed materials, most with slabs, stairs, walls, columns, beams and panels
- Over 150 pieces of furniture, many of which can be used: seats, beds, lamps, cupboards that hold items, clocks, televisions, signs, frames for your own screenshots
- Signal machines: wire, repeaters, comparators, observers, plain and sticky pistons, hoppers, dispensers, note blocks, sensors and powered rails
- Flowing water and lava, falling sand, plants and saplings that grow, weather, day and night
- Animals, birds, pets and villagers, boats, minecarts, a hang glider and fireworks
- Commands for time, weather, travel, placing and copying blocks, flying through walls, and world rules

Not included: multiplayer, survival, crafting and other dimensions.

## Report a problem

Choose **Report a problem** on the start screen, or open [the bug form](https://github.com/Shmehade321/verdanthold/issues/new?template=bug.yml). You need a free GitHub account.

Reports are public. Leave out your real name, email address and anything else you want to keep private, and check screenshots for them too. Please send security problems [privately](https://github.com/Shmehade321/verdanthold/security/advisories/new) instead.

## Build it yourself

You need Windows and [PowerShell 7](https://learn.microsoft.com/powershell/scripting/install/installing-powershell-on-windows). Everything else is downloaded into the project folder, about 2.5 GB, and checked against fixed checksums. Nothing is installed.

```powershell
pwsh tools\setup.ps1
```

```powershell
pwsh tools\build.ps1
```

The game is then in `build\game`. `pwsh tools\test.ps1` runs the automatic checks, the same ones that every pull request has to pass.

### On a Mac, for Mac, iPhone and Android

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```bash
tools/mac.sh setup
```

```bash
tools/mac.sh mac
```

The game is then `build/mac/Verdanthold.app`. `tools/mac.sh test` runs the automatic checks. `tools/mac.sh ios` makes an Xcode project for iPhone and iPad, and `tools/mac.sh android` makes an APK. Both need more tools, which the top of [mac.sh](tools/mac.sh) lists.

Without a key of your own, the APK is signed with a test key that exists only in your copy of the project. A phone takes an update only if the same key signed it, so your own APK cannot replace the published one.

The materials and models are not in this repository. `setup.ps1` downloads them finished. How they are made from their sources is described in [Design](docs/DESIGN.md#assets), and how a version reaches players in [Releases](docs/RELEASING.md).

## Licence

Copyright (C) 2026 Shmehade321.

Verdanthold is free software. You can use, share and change it under the [GNU General Public License, version 3](LICENSE) or, at your option, any later version. If you distribute it or a changed version, you must keep the copyright notices, use the same licence, and make your source code available. It comes without any warranty.

The engine, fonts, materials and models are the work of others and keep their own licences, listed in [THIRD_PARTY.txt](THIRD_PARTY.txt) and [LIBRARIES.txt](LIBRARIES.txt).

Verdanthold is not affiliated with, or endorsed by, Mojang or Microsoft, and contains none of their assets.
