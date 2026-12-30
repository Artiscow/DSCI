# Changelog

All notable changes to **Custom Items for Doujin Shop Simulator** are documented here.

The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

## [Unreleased]

### Fixed
- Fixed the mod disappearing after the game was closed by force or crashed, and large imports freezing the game:
  - The game then restarts itself in a safer graphics mode, where BepInEx did not load. A small BepInEx patcher, `CustomItems.Restart.dll`, now keeps mods loaded in the restarted game. The mod puts it in `BepInEx/patchers` itself.
  - Imported items are copied and added one per frame, with a counter, instead of all in a single frame.
  - Documented the patcher and the `ignore_disable_switch` setting in [README.md](README.md), and the import counter in [docs/shop-and-sharing.md](docs/shop-and-sharing.md).
  - Added rules to [AGENTS.md](AGENTS.md) about staying inside the project folder and when to check off backlog items.

### Documentation
- Streamlined [README.md](README.md) with a fork/credit notice for Rantark, a quick start guide, links for adding items, and a documentation index.
- Split detailed documentation into focused guides under `docs/`:
  - [docs/item-maker.md](docs/item-maker.md)
  - [docs/comfyui.md](docs/comfyui.md)
  - [docs/shop-and-sharing.md](docs/shop-and-sharing.md)
  - [docs/item-reference.md](docs/item-reference.md)
- Added a separate **Install (Linux / Steam)** section to [README.md](README.md) with the Proton `WINEDLLOVERRIDES` launch option and `CustomItems-ModOnly` recommendation.
- Added [backlog.md](backlog.md) tracking import/format features, startup/import performance (including the 108-item / 76,362 ms benchmark), Linux/Proton improvements, and release packaging (`docs/` in `Updates.cs`).
- Added [changelog.md](changelog.md) covering releases `1.1.0` through `1.10.1` and `[Unreleased]` changes.
- Added [AGENTS.md](AGENTS.md) with repository orientation, verification checks, and commit/push workflow rules.

## [1.10.1] - 2026-12-29
- Split releases into three downloads, with and without the standalone desktop program (`CustomItems-….zip`, `CustomItems-ModOnly-….zip`, and `Desktop-Item-Maker-….zip`).

## [1.10.0] - 2026-12-29
- Added manga pages and spreads, black & white modes, poses, characters and scenes, painted text, the **Sales** page, release rushes and scheduled sales, custom shop music, and folders.
- Fixed clear files and mouse pads.

## [1.9.0] - 2026-12-27
- Added custom floors and wallpapers.

## [1.8.4] - 2026-12-27
- Fixed the in-game editor getting stuck behind the file dialog window.
- Fixed previews on some graphics cards.

## [1.8.3] - 2026-12-27
- Moved custom items under a **Custom** tab in the main store, with consistent tabs on every page.

## [1.8.2] - 2026-12-27
- Added stickers from an item's own pictures.
- Added support for underscores in item IDs.

## [1.8.1] - 2026-12-27
- Added choosing the front side of a 3D model.

## [1.8.0] - 2026-12-27
- Added exporting and importing items, **Available from day**, item IDs, folders, and in-app updates.

## [1.6.0] - 2026-12-27
- Added the text and layout editor, cropping, zoom, and matching shelf labels.

## [1.5.0] - 2026-12-27
- Added drawing pictures with ComfyUI.

## [1.4.0] - 2026-12-27
- Added the in-game **Item Maker** on the shop PC and a separate custom store view.

## [1.3.0] - 2026-12-27
- Added keychains, capsule toys (`gacha`), and card sets (`card_set`).

## [1.1.0] - 2026-12-27
- Initial release supporting custom items, decorations, and 3D models.
