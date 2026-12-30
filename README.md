# DCSI: Doujin Shop Custom Items

> [!NOTE]
> This repository is a fork of [Rantark/doujin-shop-custom-items](https://github.com/Rantark/doujin-shop-custom-items). All credit for the mod goes to the creator, Rantark.
> I really like Doujin Shop Simulator, as it tickles the part of me that likes to sort stuff. Rantarks mod is an excellent addition to the game, so I created this fork to see if I could help in developing this mod.
> This fork is for me to test if stuff work and stuff. When I can confirm it, I will open up a new branch and onclude one change per PR. This will also be my repo to test out various different agents.

This is a mod for the game Doujin Shop Simulator, and let's you add your own products, decorations, floors, wallpapers, capsule toys, and **YOIBANA** card from inside the game with **Item Maker**, or with the optional desktop app.

Every folder inside `Items` becomes something you can order, shelve, and sell under **Order stock → Custom**.

## Highlights

- **In-game & desktop editor:** build and edit items live with **Item Maker** on the shop PC (or `Custom Item Maker.exe`).
- **Design tools:** ready-made cover templates, stickers, cropping, custom fonts, and a built-in manga page editor with speech bubbles, spreads, sound effects, and black & white tones.
- **Generate AI art (ComfyUI):** generate covers, pages, transparent assets, poses, painted text, and consistent characters/scenes locally.
- **Characters and series:** keep the characters, outfits, scenes, and style of a story together, start its next volume or merch in one click, and share a series as one file.
- **Shop features:** dedicated **Custom** store tab, sales analytics, release rushes, scheduled sales, and custom shop music.
- **Shareable packs:** export and import items as `.zip` archives or folders.
- **Full item support:** manga, doujinshi, magazines, goods (incl. clear files & mouse pads), acrylic keychains, DVDs, games, tapestries, dakimakura, figures, 3D models, decorations, floors/wallpapers, capsule toys (`gacha`), and card sets (`card_set`).

## Install (Windows)

1. Install [BepInEx 5](https://github.com/BepInEx/BepInEx/releases) (`win_x64`, version 5.4) into your game folder next to `DoujinShopSimulator.exe`, then launch the game once.
2. Download one package from the [latest release](https://github.com/Rantark/doujin-shop-custom-items/releases/latest) and unzip it into the same game folder:
   - `CustomItems-….zip` — mod **plus** the Windows app `Custom Item Maker.exe` (placed next to `DoujinShopSimulator.exe`).
   - `CustomItems-ModOnly-….zip` — mod only (everything can be made in-game).
   - `Desktop-Item-Maker-….zip` — Windows app only, to add it later (requires the mod).
3. Start the game.

> [!TIP]
> If your antivirus flags the download containing `Custom Item Maker.exe` (it is unsigned), use `CustomItems-ModOnly-….zip` instead.

## Install (Linux)

1. Open the game folder (in Steam: right-click the game → **Manage → Browse local files**).
2. Download [BepInEx 5](https://github.com/BepInEx/BepInEx/releases) (`win_x64`, NOT the '_linux_64' file) and extract it into that folder, next to `DoujinShopSimulator.exe`.
3. In Steam, right-click the game → **Properties → General → Launch Options** and set:
   ```text
   WINEDLLOVERRIDES="winhttp=n,b" %command%
   ```
4. Launch the game once so BepInEx generates its folders, then close it.
5. Download `CustomItems-ModOnly-….zip` from the [latest release](https://github.com/Rantark/doujin-shop-custom-items/releases/latest) and extract it into the same game folder. *(The in-game **Item Maker** works inside the game, so you don't need `Custom Item Maker.exe`.)*
6. Start the game.

## Quick Start: Making an item ingame

1. Open **Item Maker** on the shop PC.
2. Choose an item type, add an image (or 3D model) and a title, and press **Save**.
3. Open **Order stock → Custom** to order your new item immediately — no restart required.

For **keychains**, just provide a transparent PNG and the 3D charm is cut out automatically. For **capsule toys** and **card sets**, add your pictures in one batch and the machine card, frames, pack, and box are generated for you.

For more information see;
- **Editing, covers & manga pages:** see the [Item Maker Guide](docs/item-maker.md).
- **Adding items by hand or checking format sizes:** see [Add an item by hand](docs/item-reference.md#add-an-item-by-hand) and the [Item Format Reference](docs/item-reference.md).
- **Importing packs from others:** see [Exporting & importing items](docs/shop-and-sharing.md#exporting--importing-items).
- **Generating pictures with AI:** see the [ComfyUI Guide](docs/comfyui.md).

## Documentation

| Guide | What's inside |
|---|---|
| [Item Maker Guide](docs/item-maker.md) | In-game & desktop editors, text/layout tools, fonts, manga pages, spreads, B&W tones, and book reader |
| [ComfyUI Guide](docs/comfyui.md) | Local AI picture generation, poses, painted text, characters & scenes, series and sharing them, custom models, and troubleshooting |
| [Shop Features & Sharing](docs/shop-and-sharing.md) | Custom tab, sales tracking, release rushes & sales, shop music, export/import, folders & IDs, deletion notes |
| [Item Format Reference](docs/item-reference.md) | Adding items by hand, folder layout, `item.json` fields, formats, keychains, gacha, card sets, decorations, floors/walls, and 3D models |

## Updates

On startup, the mod checks GitHub for a newer release and notifies you once (with an **Update now** button in both editors). Nothing downloads automatically — your items, fonts, and settings are kept intact, and `Custom Item Maker.exe` is only updated if you already have it.

Uncheck **Tell me about new versions** in either editor to disable update checks completely.

## Building from Source

Requires the **.NET SDK** and a copy of the game with BepInEx installed. Place the repository inside `BepInEx/plugins/CustomItems` (it builds against the game's assemblies, which are not included here), then run:

- `source/build.bat` for the mod
- `source/ItemMaker/build.bat` for `Custom Item Maker`

## Credits & Disclaimer

- Bundled fonts in `Fonts/` are licensed under the SIL Open Font License — see [Fonts/LICENSES.txt](Fonts/LICENSES.txt).
- If an item does not load, search `BepInEx/LogOutput.log` for `Custom Items`. To run the game without mods, rename `winhttp.dll` in the game folder.
- If the mod is suddenly gone and `BepInEx/LogOutput.log` is no longer updated, set `ignore_disable_switch = true` in `doorstop_config.ini` in the game folder. After a crash or a forced close the game restarts itself in a safer graphics mode, and without this setting BepInEx does not load in the restarted game.
- The mod adds one file outside its own folder, `BepInEx/patchers/CustomItems.Restart.dll`, which keeps mods loaded when the game restarts itself. Delete it too if you remove the mod.
- Finished pictures of products and card packs are kept in `BepInEx/cache/CustomItems` (roughly 4 MB per product), so that they are not made anew at every start. The small pictures of pages, cards, and prizes in the Item Maker are kept there too (about 10 KB each). You can delete this folder at any time.

This is an unofficial fan-made mod, not affiliated with the developers of *Doujin Shop Simulator*.
