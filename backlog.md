# Backlog

Ideas and improvements identified for performance, Linux/Proton experience, and documentation.

**Completion status:** Keep backlog items unchecked while the work is still going on. Finished items are marked `[x]` during the commit round, before the commit message is proposed.

## Features (Importing & Formats)

- [x] **Import a zip/folder of images as a single item**
  - Currently, `Import.Look()` ([source/ItemMaker/Share.cs](source/ItemMaker/Share.cs#L155-L160)) creates a separate 0-page `manga` item for each loose image when a folder/zip has no `item.json` or `cover`/`front` image.
  - Add an option during import to bundle all images in a zip or folder into **one** `manga`, `doujin`, `magazine`, or `card_set` (sorted in filename order; e.g., first image as cover and the rest as pages, or each image as a card).
- [ ] **Expand image format support beyond PNG/JPG**
  - At runtime, `Plugin.cs` ([source/Plugin.cs](source/Plugin.cs#L221)) only loads `.png`, `.jpg`, and `.jpeg` (and the in-game picker in [source/InGame/Kit.cs](source/InGame/Kit.cs#L204) omits `.webp`), whereas the desktop editor and importer ([source/ItemMaker/Model.cs](source/ItemMaker/Model.cs#L223), [source/ItemMaker/Share.cs](source/ItemMaker/Share.cs#L90)) already list `.bmp`, `.gif`, `.tif`, `.tiff`, and `.webp` (converting on import).
  - Support additional formats consistently across the in-game picker, importer, and direct item loading (including `.webp`, `.avif`, `.bmp`, `.gif`, `.tif`/`.tiff`, and potentially `.cbz`/archive pages where helpful).
- [x] **Select several items to delete, duplicate or export**
  - Keep selection responsive without rebuilding thumbnails after each click; support Shift-click ranges, explicit **Select all** and **Deselect all** controls, and selecting or clearing all items inside a folder. Empty folders must also be selectable and deletable. Deleting all items in a folder removes the folder too.
- [ ] **Bring One item import to the desktop program**
  - `Custom Item Maker.exe` can only import loose pictures as separate items, and its picture button is still called **Text and layout**.
- [ ] **Automatic Spline creator**
  - Automatically selects colour based on the first image in the folder, takes the title and adds it as the spline text.
  - Should not interfere with the editor already in DSCI.
- [ ] **Add a picture quality setting: Normal / High**
  - The loss shows when a single book is picked up and when its pages are read. On the shelf the game shrinks every product's texture to 1024 px, so a setting changes little there.
  - **Products up close:** the print is made on a 2048 px texture ([source/Art.cs](source/Art.cs#L17)), which leaves a manga cover about 1140 x 1660 px. **High** uses 4096 px when the cover is larger than that, the better compression (`Compress(true)`), and uncompressed covers in the shop's menus. A print then takes about 11 MB instead of 2.7 MB of graphics memory and disk space.
  - **Pages:** the mod does not compress them. The game's `BookPrinter` draws every page 1700 px high, with about 1530 px of that for the picture, and shrinks larger pictures without in-between sizes (mipmaps). Find out whether a patch beside the ones in [source/Book.cs](source/Book.cs) can raise the page height and shrink more cleanly, and what that costs in memory.
  - The setting has to count in the stamp of the kept pictures ([source/Kept.cs](source/Kept.cs)), so that switching it makes them anew.
  - Done when: with **High**, a book with a cover and pages over 2000 px high looks visibly sharper in the hand and while reading than with **Normal**, and switching back brings the old look and memory use back.

## Performance (Startup & Loading)

- [x] **Measure overall startup cost**
  - Observed in `BepInEx/LogOutput.log` (v1.9.0, Linux/Proton): **108 items read in `76,362 ms` (~707 ms/item)** — 105 of them are 0-page `manga` items (`001 1`–`105 05`), plus 1 example manga and 2 framed posters.
  - Still to profile: break down per-item time inside `Item.Load` / `Art.BuildSkin()` (image decode vs. 2048×2048 pixel fill vs. mipmaps & CPU `Texture2D.Compress(false)`).
- [x] **Disk-cache generated packaging skins**
  - Currently, `Plugin.Ready()` ([source/Plugin.cs](source/Plugin.cs#L101-L116)) loads every enabled item synchronously on the main thread and `Art.BuildSkin()` ([source/Art.cs](source/Art.cs#L83-L148)) rebuilds a 2048×2048 sheet (CPU pixel loops, mipmaps, CPU `Compress(false)`) on every game launch with no disk cache.
  - Cache built skins (e.g., keyed by source file sizes/mtimes, format, and model) so unchanged items skip rebuilding on startup.
- [x] **Consider deferring or amortizing item loading**
  - With several hundred items the window stands still for minutes at startup, long enough for the system to offer to end the game.
  - Evaluate whether non-critical textures or pages can load lazily instead of all at once during the first catalogue/furniture load.

## Performance (Importing & In-Game Editor)

- [x] **Move `Import.Read` off the main thread**
  - Adding items is spread over frames, one item at a time. Reading a zip or folder still runs in one go in [source/InGame/MakerImport.cs](source/InGame/MakerImport.cs#L100), which freezes the game during unzipping, folder scanning, and file comparisons.
  - Redrawing the item list after an import also still decodes every thumbnail in one frame.
- [x] **Avoid full `File.ReadAllBytes` + byte-by-byte comparison in `Import.Compare`**
  - [source/ItemMaker/Share.cs](source/ItemMaker/Share.cs#L364) reads whole files into memory with `File.ReadAllBytes(...).SequenceEqual(...)`.
  - Stream comparisons or short-circuit by size/timestamp/hash for large packs.
- [x] **Promptly dispose temporary `BitmapSource` instances**
  - [source/InGame/Windows.cs](source/InGame/Windows.cs#L343-L348) triggers a blocking `GC.Collect(); GC.WaitForPendingFinalizers();` once held bitmap memory crosses 500 MB.
  - Free preview/thumbnail bitmaps eagerly after encoding or uploading to GPU textures to avoid GC stalls.
- [x] **Lazy-load or cache thumbnails in the item list**
  - The import list, pages, cards, and prizes load their thumbnails a few at a time. `RefreshList()` in [source/InGame/MakerScreen.cs](source/InGame/MakerScreen.cs#L827) still decodes every cover at once.
- [x] **Save large card sets without freezing the game**
  - The import saves one picture per frame with `Item.Saving(...)`. The normal **Save item** button still draws all cards in one frame.
- [x] **Add guardrails for accidental bulk bare-image imports**
  - Loose images imported as separate 0-page manga items can easily pile up (e.g., 105 items from one folder). Add a confirmation/warning when importing many items at once, and/or multi-select deletion in the editor.
- [x] **Silence the `RegisterScreen` HarmonyX warning**
  - `MakerApp.Open()` ([source/InGame/MakerApp.cs](source/InGame/MakerApp.cs#L37)) looks up `HsUIRoot.RegisterScreen` (which triggers a warning on this game version) before falling back to the `screens` field.
- [x] **Show a loading icon while an item is opened in the Item Maker**
  - Clicking an item with many pictures stopped the game until all of them were read and unpacked.
- [x] **Show the loading icon for the remaining actions in the Item Maker**
  - Clicking an item loads it in the background. **Duplicate**, moving the open item to a folder, and finishing an import still freeze the game while the item loads.
  - Opening a set with hundreds of cards can also stutter briefly, because all its small pictures are placed at once.
  - For the fix: `Bring()` in [source/InGame/MakerScreen.cs](source/InGame/MakerScreen.cs) does the background loading. Opening an item clears the status text, so messages such as "This is a copy" have to be shown afterwards.
  - Done when: duplicating a set with 280 cards, and moving it to a folder, both show the loading icon while the game keeps running.
- [x] **Read the existing items only once per import**
  - `Import.Steps()` ([source/ItemMaker/Share.cs](source/ItemMaker/Share.cs)) looks for an item with the same ID by reading every `item.json` again for each item it adds, so large imports get slower with every item there is.
  - Done when: importing a zip with 100 items into a folder with several hundred takes about as long as into an empty one.

## Linux / Proton Experience

- [ ] **Verify native Linux filesystem recommendation in docs (optional)**
  - Add a troubleshooting note for Linux/Proton users to keep the game folder (`Items/`) on a native filesystem (`ext4`/`btrfs`) rather than NTFS, where scanning/reading many small files is noticeably slower under Proton.
- [ ] **Investigate smoother file/folder dialogs under Wine/Proton**
  - In-game dialogs call Win32 `comdlg32.dll` (`GetOpenFileNameW`/`GetSaveFileNameW` in [source/InGame/Kit.cs](source/InGame/Kit.cs#L212-L213)) and `shell32.dll` (`SHBrowseForFolderW` in [source/ItemMaker/Share.cs](source/ItemMaker/Share.cs#L411-L412), `SHFileOperationW` in [source/InGame/Windows.cs](source/InGame/Windows.cs#L514)).
  - Look into improving dialog responsiveness or offering a lightweight fallback/in-game browser when running under Proton/Wine.
- [ ] **Long-term: evaluate a cross-platform desktop Item Maker**
  - `Custom Item Maker.exe` currently uses Windows-only WPF ([source/ItemMaker/build.bat](source/ItemMaker/build.bat)).
  - The game itself runs under Proton so `CustomItems.dll` stays Windows/Mono, while a native Linux desktop editor would require a cross-platform UI port (e.g., Avalonia). Low priority while the in-game Item Maker covers core workflows.

## Documentation & Release Packaging

- [ ] **Update auto-updater for `docs/`**
  - [source/ItemMaker/Updates.cs](source/ItemMaker/Updates.cs#L152) currently extracts only `CustomItems.dll`, `README.md`, `source/`, and `Fonts/` (and `Tidy()` at [line 194](source/ItemMaker/Updates.cs#L194) cleans `Fonts` and `source`).
  - Add `rest.StartsWith("docs/")` to `Target()` and `"docs"` to `Tidy()`, and include `docs/` in release zip packaging if you want in-app updates to keep `docs/` in sync.

## Bugs & Build Warnings

- [x] **Bring back the unfinished import and multi-select work**
  - **One item** imports with previews, page controls and picture editing, and selecting several items to delete, duplicate or export. The blank import list came from a scroll view with a height of 0.
- [x] **Return to the Item Maker front page after importing**
  - After an import finishes, provide a clear way to return to the Item Maker front page.
- [x] **Remove existing CS0108 name-hiding warnings**
  - Rename the local `name` fields in [MakerEditor.cs](source/InGame/MakerEditor.cs#L69) and [MakerShare.cs](source/InGame/MakerShare.cs#L78) that hide `VisualElement.name`. These warnings do not affect runtime behavior.
- [x] "Edit Text" is actually an editor for both the front and back cover, and the spline. It should be named as such and the button needs a fill to show its more important function
- [x] In import "One item" cards has no preview of the images. It would also need the full editor as the cards has on new item
- [x] Clicking "Close" after importing just closes the import instead of warning and asking to save or close.
- [x] **Use the full height for the preview in One item imports**
  - The preview on the right, and the scrollbar beside it, only start below **These pictures become**. The space above them stays empty, and the details under the preview have to be scrolled. `Host()` ([source/InGame/MakerImport.cs](source/InGame/MakerImport.cs#L25)) puts the form and the preview together into the row under the panel's head.
  - Done when: choosing a folder of pictures and **One item** shows the preview at the top right, level with the title **Import items**, and the scrollbar runs along the whole height of the form.
- [x] **Show the Item Maker inside the shop PC**
  - The Item Maker's window appears over the view of the player's character instead of over the desktop of the shop PC. The game's own apps open on top of its desktop screen, `(UiScreen)202`. For an added app, the game's `PcDesktopScreen.Launch` closes that screen first. `BeforeLaunch()` ([source/InGame/MakerApp.cs](source/InGame/MakerApp.cs#L37)) opens the Item Maker without closing it.
  - Done when: opening the Item Maker on the shop PC shows its window with the PC's wallpaper behind it, like the game's own apps, also after closing and opening it again.
- [x] **Keep the Buy button in reach when an item has a long title**
  - In the game's store (**Order stock** on the shop PC), the panel on the right shows the chosen item. A title that is too long takes so much room there that the **Buy** button is pushed out of the window, and the item cannot be ordered from that panel.
  - The panel belongs to the game (`OrderScreen`, filled by its method `RefreshDetail`), not to this mod. The mod makes it easy to run into, because the Item Maker allows titles of up to 120 characters, and an `item.json` written by hand or by another program has no limit at all.
  - [source/Store.cs](source/Store.cs) already patches `RefreshDetail`, so a fix can start there: limit the title in this panel to a few lines, or let the text above the button scroll. The title itself stays as it is in `item.json`. Check the pages for decorations, floors and walls, and capsule toys too, since they have panels of their own.
  - Done when: choosing an item with a title of 120 characters under **Order stock → Custom** shows the **Buy** button inside the window, and clicking it works, on every page of the **Custom** tab. An item with a short title looks the same as before.
- [x] **Keep Buy all in reach when many decorations are in the cart**
  - On the store's page for decorations (**Order stock → Custom → Decorations** on the shop PC), the cart on the right lists every chosen piece above the **Buy all** button. The list does not scroll, so with many different pieces it pushes the button out of the window, also when their names are short.
  - The cart belongs to the game (`DepthPcScreen`, filled by its method `FillCart`), and the game's own furniture page uses it too. [source/Store.cs](source/Store.cs) already patches `FillCart` to limit each name to two lines. A fix can start there and put the lines into a scroll view of limited height.
  - Done when: with 20 different decorations in the cart, **Buy all** is inside the window and buys them, and every line of the cart can be reached by scrolling. A cart with two or three pieces looks the same as before.
