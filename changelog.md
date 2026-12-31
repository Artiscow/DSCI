# Changelog

All notable changes to **Custom Items for Doujin Shop Simulator** are documented here.

Newest first. Every commit has its own entry with its title and date. Released versions of the original mod have their version number instead.

## Fixed deleted card sets staying in the binder and the card case - 2026-12-31
- A card set that is deleted or switched off in the Item Maker loses its tab in the binder and in the card case right away. Before, the tab stayed until the save was loaded again. When the set was the last one looked at, they open with the game's first set.
- Cards and packs of the set that are still in the shop keep working until the save is loaded again. Cards of it that were not shown before show their back instead of a white front, and write no errors to the log.
- The question before a card set is deleted in the in-game Item Maker says what leaves right away and what when the save is loaded again.
- Deleting a card set was tried in the game under Proton.
- Updated **Deleting card sets** in [docs/shop-and-sharing.md](docs/shop-and-sharing.md#good-to-know--troubleshooting), also with what happens to cards in a card case.
- Added to [backlog.md](backlog.md): the list of card sets that grows behind the other buttons in the binder, and cards in a card case that may lose their picture when their set is saved.

## Fixed deleted items being erased instead of moved to the Trash under Proton - 2026-12-31
- Under Proton, folders that the mod deletes are copied to the Trash of the Linux desktop, with a note of where they came from, and only then removed. This applies to **Delete**, to items that are replaced in an import, and to the old pages of an item that is saved. Before, Wine erased these folders for good without an error, because Steam's container keeps the game and the Trash on separate mounts.
- When the Trash cannot be written to, the item stays where it is and the Item Maker says so. On Windows, the Recycle Bin is used as before.
- Deleting was tried in the game under Proton-CachyOS. Outside the game, in the game's own Mono in Steam's container, names with special characters, two folders with the same name, saving changed pages, and a Trash that cannot be written to were tested. Deleting an item of 290 MB took 0.6 s. Not tried on Windows.
- Updated [docs/shop-and-sharing.md](docs/shop-and-sharing.md): where deleted items go on Linux, and what to do when KDE does not let the Trash be emptied.
- Added to [backlog.md](backlog.md): deleted card sets that stay in the binder, and measured times for NTFS and for the windows for files and folders under Proton. Evaluated there: the mod needs no file browser of its own under Proton, and there will be no desktop Item Maker for Linux.
- Removed finished and dropped items from [backlog.md](backlog.md).

## Fixed animated screenshots becoming still when saved, imported, or exported - 2026-12-31
- Animated GIF screenshots of DVDs and PC games are saved as they are, also after pages were moved and when an item is duplicated. Before, saving changed pages made a still PNG of them. For all other types, GIF pages are saved as PNG as before.
- **Export** packs animated GIF and WebP screenshots as they are, also without **Keep WebP pictures**. Still WebP pictures become PNG as before. The export windows say that the original mod and older versions cannot show moving screenshots when such an item is picked.
- Imports keep the animation, from zips, from loose pictures that become **One item**, and from DVDs and PC games of other programs.
- The picture editor says that an animated screenshot becomes a still picture when it is changed there.
- The GIF decoder moved from `source/Gif.cs` to `source/ItemMaker/Gif.cs`, because the desktop program uses it too.
- Tested outside the game, in the game's own Mono under Proton's Wine: the animated files were identical after saving, moving, exporting, and importing. The desktop program was only compiled, not run.
- Updated [docs/item-reference.md](docs/item-reference.md), [docs/item-maker.md](docs/item-maker.md), and [docs/shop-and-sharing.md](docs/shop-and-sharing.md).

## Added support for animated screenshots of DVDs and PC games - 2026-12-31
- Animated GIF and WebP files in the `pages/` folder of a DVD or PC game play when you inspect it and look at its screenshots. The large picture and its small one move together, and only the open screenshot plays. Above 4096 pixels they stand still.
- They also play in the large view of the in-game Item Maker, including screenshots that were not saved yet. The small pictures there and the desktop program show only the first picture.
- The pictures are unpacked beside the game, and only a few are in memory at a time. In a test outside the game, files of 1280 x 720 played at their full 25 pictures a second.
- GIF files are read by a small decoder in `source/Gif.cs`, because `System.Drawing` gets the size or the pictures of some of them wrong under Proton.
- Saving changed pages in an editor still turns a GIF into a still PNG. This is a separate item in [backlog.md](backlog.md).
- Added a part about moving screenshots to [docs/item-reference.md](docs/item-reference.md), and a note to [docs/item-maker.md](docs/item-maker.md).
- Removed finished items about performance from [backlog.md](backlog.md).

## Show the small pictures of pages faster in the Item Maker - 2026-12-30
- The small pictures of pages, cards, and prizes in the in-game Item Maker are kept in `BepInEx/cache/CustomItems/small`, about 10 KB each, so that a picture is only unpacked the first time. They are found by the content of the picture, also after pages were moved or an item was saved again. Those that were not used for 60 days are deleted.
- Pictures on the screen are made first, and up to eight at a time instead of three, depending on the processor. Very large pictures wait for each other, to save memory.
- In a test outside the game, the small pictures of 100 WebP pages were ready in 3.2 s instead of 7.5 s the first time, and in 0.2 s after a restart. For 100 PNG pages it was 2.1 s instead of 4.8 s, and 0.2 s after a restart.
- Updated the part about the cache folder in [README.md](README.md).
- Added the times before and after to [backlog.md](backlog.md).

## Open the newer window for Choose a folder and remember the place - 2026-12-30
- **Choose a folder** in an import opens Windows' newer file window, told to choose folders, instead of a small tree of folders. This applies to the game and the desktop program.
- The window opens where a folder was chosen last, also after a restart. If that place is gone, it opens in the nearest folder around it that is still there. The place is kept in `BepInEx/config/CustomItems.LastFolder.json`.
- Tested in the game under Proton, and outside the game in the game's own Mono under two versions of Proton. Not tried on Windows.
- Added to [backlog.md](backlog.md): making the windows for files and folders look the same under Proton.

## Keep the PNG of a WebP page when only its place changed - 2026-12-30
- The PNG files that are kept of WebP pages in `BepInEx/cache/CustomItems/pictures` are also found by the content of the page. After pages were moved, an item was saved again, or its folder was renamed, they go along with their pages and are not made again. In a test outside the game with 100 small pages, moving the first page to the end made no new files instead of 100, and took 0.3 s instead of 6.4 s.
- Pages with the same picture still have a PNG each, so that a picture across two pages meets at the fold.
- What was made of replaced pages is deleted after all pages have been looked at, instead of page by page.
- PNG files that were kept by earlier builds are made once more.
- Added the times before and after to [backlog.md](backlog.md).

## Read pictures beside the game after choosing One item - 2026-12-30
- After **One item** is chosen in an import, the pictures are read beside the game, four at a time, while a loading icon turns and the pictures are counted. In a test outside the game, 20 BMP pictures took 6.8 s instead of 26.0 s, and the longest stop was 6 ms instead of 1.6 s.
- WebP covers, backs, spines, cards, and prizes are turned into PNG beside the game too when the item is added. Adding 20 capsule toys took 3.5 s instead of 14.3 s, and 20 cards 7.4 s instead of 20.0 s. Drawing the cards still stops the game for up to 0.3 s.
- When the type is changed to a card set or capsule toys, the pictures that show first are prepared beside the game before the page changes.
- Pictures of more than 40 megapixels or 100 MB are unpacked one at a time, to save memory.
- The type cannot be changed while other work on the item is running, such as making all pages black and white.
- Added to [backlog.md](backlog.md): the times before and after, and keeping the pages of an import when the Item Maker is opened again while pictures are read.

## Keep WebP pages as WebP when an item is saved - 2026-12-30
- Pages that came as WebP and were not changed are saved as the same `.webp` files, also after pages were moved and when an item is duplicated. A page that is changed in the picture editor becomes a PNG. Covers, cards, prizes, and pages over 4096 px are saved as PNG as before.
- **One item** only reads the size of WebP pictures and unpacks them when they are looked at. Reading 100 of them took 0.08 s instead of 68.9 s in a test outside the game. For card sets and capsule toys, they are turned into PNG when the item is added.
- A WebP page and its `_mosaic` file always have the same format after saving, because the game only finds them then.
- When a page's file changes, the PNG that was kept of the old one in `BepInEx/cache/CustomItems/pictures` is deleted.
- A card or prize whose WebP is damaged is named in the message when the item cannot be saved.
- Updated the picture formats in [docs/item-maker.md](docs/item-maker.md) and [docs/item-reference.md](docs/item-reference.md#picture-formats).
- Added to [backlog.md](backlog.md): the times for **Read the pictures faster after choosing One item**, and not making the PNG of a WebP page again when only its place changed.

## Turn WebP pictures into PNG when an item is exported - 2026-12-30
- **Export** puts a PNG into the zip for each WebP, so that the original mod and older versions can show the pictures. The files in the item's own folder stay as they are. Where a PNG or JPG with the same name is there, that one counts and the WebP is left out.
- Cards and prizes that name a WebP in `item.json` have the name of the PNG in the zip.
- Added the option **Keep WebP pictures** to the export windows of both editors, for smaller zips.
- Packing happens in the background and shows a counter, so the game and the desktop program keep running.
- A WebP that cannot be read stops the export with a message that names the item and the file.
- Updated [Export](docs/shop-and-sharing.md#export) and [Picture formats](docs/item-reference.md#picture-formats).
- Added to [backlog.md](backlog.md): BMP, GIF, and TIFF pictures in exports, and that animated screenshots have to stay animated in them.

## Update backlog.md - 2026-12-30
- Moved WebP pictures in exports from **Keep WebP pages as WebP when an item is saved** into an item of its own in [backlog.md](backlog.md).
- Set the order of the three items about WebP pages, and what **Read the pictures faster after choosing One item** measures before and after them.

## Update backlog.md - 2026-12-30
- Added to [backlog.md](backlog.md): JPEG XL pictures, and keeping WebP pages as WebP when an item is saved.

## Read WebP, BMP, GIF, and TIFF pictures everywhere, and import comic files - 2026-12-30
- WebP, BMP, GIF, and TIFF pictures work wherever PNG and JPG do: in the file windows of both editors, in the importer, and in item folders that are filled by hand. Of a moving picture, the first frame is used.
- WebP is read by a decoder of the mod's own, [source/ItemMaker/WebP.cs](source/ItemMaker/WebP.cs), because neither the game nor Proton knows the format.
- Pictures the game cannot read are kept as PNG in `BepInEx/cache/CustomItems/pictures`, and the files in the item's folder stay as they are. A picture with the wrong ending, such as a WebP called `cover.png`, is read too.
- When a picture is there in several formats, PNG and JPG come first, so existing items look the same as before.
- **Import** reads comic files (`.cbz`).
- Added [Picture formats](docs/item-reference.md#picture-formats) to the item reference.
- Added to [backlog.md](backlog.md): AVIF pictures, animated screenshots, cancelling an import, faster reading for **One item**, and the window of **Choose a folder**. Removed the finished items there.

## Show the Item Maker inside the shop PC, and fix the decorations cart and import preview - 2026-12-30
- The Item Maker opens on top of the shop PC's desktop, like the game's own apps, with the wallpaper and the taskbar behind it. The taskbar can switch to it and away from it.
- Many different decorations in the cart no longer push **Buy all** out of the window. The chosen pieces are in a list that scrolls, and that keeps its place when a piece is removed. The game's own furniture page has it too.
- In **One item** imports, the preview and the scrollbar of the form begin at the top, level with **Import items**. The title and the buttons for choosing a file scroll with the form.

## [1.11.0] - 2026-12-30
- Release of the original mod, added to this fork with the commit `Merge remote-tracking branch 'upstream/main'`.
- Added **Characters and series** to both editors, to look after characters, scenes, and series without making an item. Characters have a box for each part of their looks, other outfits, a character sheet, and notes about their personality and story.
- A series keeps its characters, scenes, and style together. It opens its **Next volume** with the details filled in, and lists its volumes and products. A character can be put on a poster, keychain, tapestry, and other products.
- A series can be saved as one file for others, and opened from one. **Import** says where such a file belongs.
- The picture maker can be narrowed down to one series, and copies the whole description. ComfyUI workflows of your own can follow the picture or sheet of a character.
- In this fork, the covers in the new screen are read in the background, and opening an item from a series shows the loading icon.
- Put the new parts of the original README into [docs/comfyui.md](docs/comfyui.md), [docs/item-maker.md](docs/item-maker.md), and [docs/shop-and-sharing.md](docs/shop-and-sharing.md), and added the two new shared source files to the list in [AGENTS.md](AGENTS.md).

## Keep the order buttons in reach when an item has a long title - 2026-12-30
- Long titles no longer push **Place order** out of the window in the game's store. The panel beside the goods shows at most three lines of the title and two of the circle name, and ends them with "…".
- The same goes for the names in the cart for decorations, above **Buy all**, and for the name, the description, and the current finish of floors and walls, above **Buy and use**.
- Texts that fit look the same as before, and the title in `item.json` stays as it is.
- Added a bug to [backlog.md](backlog.md): many different decorations in the cart push **Buy all** out of the window.

## Keep the game running while items are duplicated, moved, and imported - 2026-12-30
- **Duplicate** and moving items to a folder show the loading icon while the open item is read in the background. After an import, the open item is read in the background too.
- **Duplicate** for several selected items draws and writes one picture after another instead of a whole item in one frame.
- Opening an item with hundreds of cards, prizes, or pages adds their small pictures over several frames.
- An import reads the IDs of the existing items once instead of again for every item. Adding 100 items beside 600 existing ones took 38 ms instead of 2269 ms in a test outside the game.
- Added a bug to [backlog.md](backlog.md): a long title pushes the **Buy** button out of the game's order panel.

## Add stricter "Done when" rules for backlog items - 2026-12-30
- Extended the `Done when:` rule in [AGENTS.md](AGENTS.md): it now also covers rewritten items, and says what counts as a condition, also where nothing shows on screen.
- An item that investigates something is done when its conclusion stands in the backlog.
- Backlog items are about one commit of work each, and are written for a reader who has never seen them.
- Conditions that are seen in the game are also the steps to try there, and the report says which were tried.

## Add 1.10.2 to the changelog, and give each commit its own entry - 2026-12-30
- Added the missing entry for version 1.10.2 of the original mod.
- Every commit now has its own entry in the changelog, with its title and date.
- Changed the rules in [AGENTS.md](AGENTS.md) to match: one changelog entry per commit, with the same title.

## [1.10.2] - 2026-12-30
- Release of the original mod, added to this fork with the commit `Merge remote-tracking branch 'upstream/main'`.
- Covers no longer get a blank price sticker.
- In languages other than English and Japanese, items show their English titles.

## Start much faster, and keep the game running while the Item Maker works - 2026-12-30
- Finished pictures of products and card packs are kept in `BepInEx/cache/CustomItems` and used again at the next start. New and changed ones are made one after another while the game is already running.
- Opening an item shows a loading icon while its files are read in the background. Pages, cards, and prizes are only unpacked when they are looked at.
- Saving a large card set and reading a zip or folder no longer stop the game, and show their progress.
- The pictures in the item list and on the item page are unpacked in the background, and those in the list are kept until their files change. Clicking a card or prize no longer builds the whole list anew.
- Imports compare files by size first and in small pieces, and pictures that are not needed any more give their memory back at once.
- Removed the `RegisterScreen` warning from the log.
- Documented the kept pictures in [README.md](README.md) and [docs/shop-and-sharing.md](docs/shop-and-sharing.md).
- Added a picture quality setting, two display bugs, and two remaining loading improvements to [backlog.md](backlog.md).

## Extend agent rules and correct the Linux build instructions - 2026-12-30
- Existing items and saves keep working after an update, and an item field is changed everywhere in the same round.
- Programs started for a check are closed again, and steps to try in the game are listed after UI and runtime changes.
- New rules cover rule previews, cleaning up after a change, late results on screen, source files listed by hand, and `Done when:` lines in the backlog.
- Corrected the build instructions: `CustomItems.dll` also builds on Linux. Only the desktop program needs Windows.

## Import many pictures as one item, and manage several items at once - 2026-12-30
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

## Keep the mod loaded after a forced restart, and stop large imports from freezing the game - 2026-12-30
- Fixed the mod disappearing after the game crashed or was closed by force. The game then restarts itself in a safer graphics mode, where BepInEx did not load. A small BepInEx patcher, `CustomItems.Restart.dll`, now keeps mods loaded in the restarted game. The mod puts it in `BepInEx/patchers` itself.
- Imported items are copied and added one per frame, with a counter, instead of all in a single frame.
- Documented the patcher and the `ignore_disable_switch` setting in [README.md](README.md), and the import counter in [docs/shop-and-sharing.md](docs/shop-and-sharing.md).
- Added rules to [AGENTS.md](AGENTS.md) about staying inside the project folder and when to check off backlog items.

## Restructure docs, add Linux install guide, backlog, changelog, and AGENTS.md - 2026-12-30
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
