# Changelog

All notable changes to **Custom Items for Doujin Shop Simulator** are documented here.

The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

## 2026-12-30 [Unreleased]

### Added
- Added importing many pictures as one item, and working with several items at once, in the in-game Item Maker:
  - **One item** in the import turns a zip or folder of loose pictures into a manga, doujinshi, magazine, DVD, PC game, card set, or capsule toy series. It opens the full item page inside the import, with the cover, back, spine, and pages or cards already filled in.
  - Pictures used as cover, back, or spine stay among the pages. Pages, cards, and prizes can be dragged, left out, and put back.
  - **Select** above the item list deletes, duplicates, or exports several items or whole folders, with Shift for a range. Deleting all items of a folder removes the folder too, and empty folders can be deleted.
  - The import asks before adding many separate items and before closing with something not added yet, and has a **Back** button when it is done.
  - Pages can also be dragged to another place on the normal item page.
  - **Text and layout** in the game is now a filled button named after what it edits, such as **Edit cover, back and spine**.
  - Large imports stay responsive: pictures are only unpacked when they are shown, and cards are drawn one per frame.
  - Fixed the blank import list and the `CS0108` build warnings.
  - Updated [docs/shop-and-sharing.md](docs/shop-and-sharing.md) and [docs/item-maker.md](docs/item-maker.md).
  - Changed the rule in [AGENTS.md](AGENTS.md) for checking off backlog items: finished items are marked during the commit round.

### Changed
- Made the game start much faster with many items, and stopped the in-game Item Maker from freezing the game:
  - Finished pictures of products and card packs are kept in `BepInEx/cache/CustomItems` and used again at the next start. New and changed ones are made one after another while the game is already running.
  - Opening an item shows a loading icon while its files are read in the background. Pages, cards, and prizes are only unpacked when they are looked at.
  - Saving a large card set and reading a zip or folder no longer stop the game, and show their progress.
  - The pictures in the item list and on the item page are unpacked in the background, and those in the list are kept until their files change. Clicking a card or prize no longer builds the whole list anew.
  - Imports compare files by size first and in small pieces, and pictures that are not needed any more give their memory back at once.
  - Removed the `RegisterScreen` warning from the log.
  - Documented the kept pictures in [README.md](README.md) and [docs/shop-and-sharing.md](docs/shop-and-sharing.md).
  - Added a picture quality setting, two display bugs, and two remaining loading improvements to [backlog.md](backlog.md).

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
- Extended the rules in [AGENTS.md](AGENTS.md):
  - Existing items and saves keep working after an update, and an item field is changed everywhere in the same round.
  - Programs started for a check are closed again, and steps to try in the game are listed after UI and runtime changes.
  - New rules cover rule previews, cleaning up after a change, late results on screen, source files listed by hand, and `Done when:` lines in the backlog.
  - Corrected the build instructions: `CustomItems.dll` also builds on Linux. Only the desktop program needs Windows.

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
