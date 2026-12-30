# Backlog

Ideas and improvements identified for performance, Linux/Proton experience, and documentation.

## Features (Importing & Formats)

- [ ] **Import a zip/folder of images as a single item**
  - Currently, `Import.Look()` ([source/ItemMaker/Share.cs](source/ItemMaker/Share.cs#L155-L160)) creates a separate 0-page `manga` item for each loose image when a folder/zip has no `item.json` or `cover`/`front` image.
  - Add an option during import to bundle all images in a zip or folder into **one** `manga`, `doujin`, `magazine`, or `card_set` (sorted in filename order; e.g., first image as cover and the rest as pages, or each image as a card).
- [ ] **Expand image format support beyond PNG/JPG**
  - At runtime, `Plugin.cs` ([source/Plugin.cs](source/Plugin.cs#L201)) only loads `.png`, `.jpg`, and `.jpeg` (and the in-game picker in [source/InGame/Kit.cs](source/InGame/Kit.cs#L204) omits `.webp`), whereas the desktop editor and importer ([source/ItemMaker/Model.cs](source/ItemMaker/Model.cs#L223), [source/ItemMaker/Share.cs](source/ItemMaker/Share.cs#L90)) already list `.bmp`, `.gif`, `.tif`, `.tiff`, and `.webp` (converting on import).
  - Support additional formats consistently across the in-game picker, importer, and direct item loading (including `.webp`, `.avif`, `.bmp`, `.gif`, `.tif`/`.tiff`, and potentially `.cbz`/archive pages where helpful).

## Performance (Startup & Loading)

- [x] **Measure overall startup cost**
  - Observed in `BepInEx/LogOutput.log` (v1.9.0, Linux/Proton): **108 items read in `76,362 ms` (~707 ms/item)** — 105 of them are 0-page `manga` items (`001 1`–`105 05`), plus 1 example manga and 2 framed posters.
  - Still to profile: break down per-item time inside `Item.Load` / `Art.BuildSkin()` (image decode vs. 2048×2048 pixel fill vs. mipmaps & CPU `Texture2D.Compress(false)`).
- [ ] **Disk-cache generated packaging skins**
  - Currently, `Plugin.Ready()` ([source/Plugin.cs](source/Plugin.cs#L82-L96)) loads every enabled item synchronously on the main thread and `Art.BuildSkin()` ([source/Art.cs](source/Art.cs#L83-L148)) rebuilds a 2048×2048 sheet (CPU pixel loops, mipmaps, CPU `Compress(false)`) on every game launch with no disk cache.
  - Cache built skins (e.g., keyed by source file sizes/mtimes, format, and model) so unchanged items skip rebuilding on startup.
- [ ] **Consider deferring or amortizing item loading**
  - Evaluate whether non-critical textures or pages can load lazily instead of all at once during the first catalogue/furniture load.

## Performance (Importing & In-Game Editor)

- [ ] **Move `Import.Read` and `Import.Add` off the main thread**
  - In [source/InGame/MakerShare.cs](source/InGame/MakerShare.cs#L43-L45), `Work(...)` uses `schedule.Execute(...).StartingIn(60)`, which still runs on the main/UI thread and freezes the game during unzipping, folder scanning, file comparisons, and copying.
  - Run file I/O on a background thread and marshal only UI updates and `Live.Update` back to the main thread.
- [ ] **Avoid full `File.ReadAllBytes` + byte-by-byte comparison in `Import.Compare`**
  - [source/ItemMaker/Share.cs](source/ItemMaker/Share.cs#L327) reads whole files into memory with `File.ReadAllBytes(...).SequenceEqual(...)`.
  - Stream comparisons or short-circuit by size/timestamp/hash for large packs.
- [ ] **Promptly dispose temporary `BitmapSource` instances**
  - [source/InGame/Windows.cs](source/InGame/Windows.cs#L343-L348) triggers a blocking `GC.Collect(); GC.WaitForPendingFinalizers();` once held bitmap memory crosses 500 MB.
  - Free preview/thumbnail bitmaps eagerly after encoding or uploading to GPU textures to avoid GC stalls.
- [ ] **Lazy-load or cache thumbnails in the Import and Item Maker panels**
  - Avoid decoding every cover image synchronously when opening large packs or long item lists.
- [ ] **Add guardrails for accidental bulk bare-image imports**
  - Loose images imported as separate 0-page manga items can easily pile up (e.g., 105 items from one folder). Add a confirmation/warning when importing many items at once, and/or multi-select deletion in the editor.
- [ ] **Silence the `RegisterScreen` HarmonyX warning**
  - `MakerApp.Open()` ([source/InGame/MakerApp.cs](source/InGame/MakerApp.cs#L37)) looks up `HsUIRoot.RegisterScreen` (which triggers a warning on this game version) before falling back to the `screens` field.

## Linux / Proton Experience

- [ ] **Verify native Linux filesystem recommendation in docs (optional)**
  - Add a troubleshooting note for Linux/Proton users to keep the game folder (`Items/`) on a native filesystem (`ext4`/`btrfs`) rather than NTFS, where scanning/reading many small files is noticeably slower under Proton.
- [ ] **Investigate smoother file/folder dialogs under Wine/Proton**
  - In-game dialogs call Win32 `comdlg32.dll` (`GetOpenFileNameW`/`GetSaveFileNameW` in [source/InGame/Kit.cs](source/InGame/Kit.cs#L212-L213)) and `shell32.dll` (`SHBrowseForFolderW` in [source/ItemMaker/Share.cs](source/ItemMaker/Share.cs#L404-L405), `SHFileOperationW` in [source/InGame/Windows.cs](source/InGame/Windows.cs#L514)).
  - Look into improving dialog responsiveness or offering a lightweight fallback/in-game browser when running under Proton/Wine.
- [ ] **Long-term: evaluate a cross-platform desktop Item Maker**
  - `Custom Item Maker.exe` currently uses Windows-only WPF ([source/ItemMaker/build.bat](source/ItemMaker/build.bat)).
  - The game itself runs under Proton so `CustomItems.dll` stays Windows/Mono, while a native Linux desktop editor would require a cross-platform UI port (e.g., Avalonia). Low priority while the in-game Item Maker covers core workflows.

## Documentation & Release Packaging

- [ ] **Update auto-updater for `docs/`**
  - [source/ItemMaker/Updates.cs](source/ItemMaker/Updates.cs#L152) currently extracts only `CustomItems.dll`, `README.md`, `source/`, and `Fonts/` (and `Tidy()` at [line 194](source/ItemMaker/Updates.cs#L194) cleans `Fonts` and `source`).
  - Add `rest.StartsWith("docs/")` to `Target()` and `"docs"` to `Tidy()`, and include `docs/` in release zip packaging if you want in-app updates to keep `docs/` in sync.
