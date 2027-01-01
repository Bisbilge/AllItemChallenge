# All Items Challenge

A collection guide for Terraria that lists every item in boss order and shows where each one comes from and its crafting tree. By **bisbilge**.

## Download

| Download | For | Items |
| --- | --- | --- |
| **[AllItemsChallenge.exe](https://github.com/Bisbilge/AllItemsChallenge/releases/download/v0.2/AllItemsChallenge.exe)** | plain Terraria 1.4.5 and later, Windows (built against 1.4.6.2), test release | 6117 |
| **[AllItemChallenge.tmod](https://github.com/Bisbilge/AllItemsChallenge/releases/download/v0.2/AllItemChallenge.tmod)** | tModLoader, based on Terraria 1.4.4.9 | 5389 |

Both files are also on the [releases page](https://github.com/Bisbilge/AllItemsChallenge/releases). The green **Code** button only gives the source code.

## Screenshots

![Item list and the crafting tree of Night's Edge](images/1-crafting-tree.png)

| | |
| --- | --- |
| ![Ingredients shown next to the minimap](images/2-next-to-minimap.png) | ![Where the Slime Staff drops](images/3-where-to-find.png) |
| ![Statistics page](images/4-statistics.png) | ![Statistics shared as a picture](images/5-share-card.png) |

Taken in the tModLoader version, in a test world with example progress.

## Features

- **K**: open/close the window. Press it while hovering an item to jump to that item.
- **Left click**: details. **Right click**: toggle the found mark by hand.
- Items you own are marked automatically. A "New Item Found!" message with the achievement sound announces each find; it can be turned off.
- **Statistics**: play time, deaths, blocks broken, enemies and bosses killed, items picked up and crafted, distance, progress per boss. One click copies them as text for sharing, another makes a picture of them (copied and saved in Pictures\All Items Challenge). Play time, deaths and angler quests cover the character's whole life; the rest is counted from the moment the mod is added.
- **Next to the minimap**: "Show next to the minimap" on an item's page keeps it on screen: its ingredients with how many you have (inventory, open chest or bank, open Void Bag), or where it comes from. Once you get the item, the next missing one of the list takes its place. The X closes it; with the inventory open, clicking it opens the item in the list.
- **Other mods** (tModLoader): their items get a tab of their own, one mod at a time, with the sources, recipes and shops the mod registers in the game. The order of mod bosses comes from the [Boss Checklist](https://github.com/JavidPack/BossChecklist) mod by JavidPack, if you have it installed; without it, items that depend on a mod's boss are listed under "Other".
- Window language: English (default) or Turkish.

## tModLoader version

1. Download [AllItemChallenge.tmod](https://github.com/Bisbilge/AllItemsChallenge/releases/download/v0.2/AllItemChallenge.tmod) and put it into `Documents\My Games\Terraria\tModLoader\Mods`.
2. Enable it in the game under **Workshop > Manage Mods**.

## Vanilla version

1. Download [AllItemsChallenge.exe](https://github.com/Bisbilge/AllItemsChallenge/releases/download/v0.2/AllItemsChallenge.exe), or build it yourself (below).
2. Start it instead of Terraria. It finds the Steam installation by itself; if it does not, put it into the folder that contains `Terraria.exe`.

It starts your own Terraria with the guide added. **No game file is changed**; to play without the mod, start Terraria as usual. Progress is kept in `Documents\My Games\Terraria\AllItemsChallenge`, apart from the game's saves. Language and message settings are on the Statistics page; the key can be changed in `config.json` in that folder.

The program is not signed, so Windows may warn about it, and Smart App Control blocks it where that is turned on.

## Building

tModLoader version (builds and installs it):

    powershell -ExecutionPolicy Bypass -File build.ps1

Vanilla version (needs the .NET 8 SDK, result in `Vanilla\dist`):

    powershell -ExecutionPolicy Bypass -File build-vanilla.ps1

## Files

`AllItemChallenge` (without the s) is the name the mod started with. tModLoader and the Steam Workshop recognise the mod by it, so its folder and `.tmod` keep it.

| File | Purpose |
| --- | --- |
| `AllItemChallenge/Stages.cs` | Boss order; stage of enemies, NPCs and conditions |
| `AllItemChallenge/NaturalSources.cs` | Hand-maintained sources (ores, dungeon, plants...) |
| `AllItemChallenge/CodexDatabase.cs` | Reads recipes/drops/shops from the game and computes stages |
| `AllItemChallenge/ItemTracker.cs`, `PlayStats.cs` | Found items and statistics |
| `AllItemChallenge/GameApi.cs` | Differences between tModLoader and plain Terraria |
| `AllItemChallenge/UI/`, `Localization/` | The window and its texts |
| `Vanilla/` | Launcher, saving and game hooks of the vanilla version; everything else is shared |
| `tools/` | Downloads the wiki data and generates the data files, with the 1.4.4 / 1.4.5 differences |

`Dump.cs`, `UiTest.cs` and `VanillaTest.cs` are test helpers, compiled only with `DUMP` defined.

## License

The code is under the [MIT License](LICENSE).

The data taken from [terraria.wiki.gg](https://terraria.wiki.gg) (chest, fishing, container and enemy environment data) is **not**: it stays under [CC BY-NC-SA 4.0](https://creativecommons.org/licenses/by-nc-sa/4.0/). That covers `AllItemChallenge/Data/`, `Vanilla/Data/` and `tools/wiki-cache/`, and the copies of that data inside the downloads. It was shortened and rearranged for the mod.

Terraria belongs to Re-Logic. This project is not affiliated with Re-Logic and contains none of the game's files.
