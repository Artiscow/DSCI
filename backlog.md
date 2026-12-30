# Backlog

Ideas and improvements identified for performance, Linux/Proton experience, and documentation.

**Completion status:** Keep backlog items unchecked while the work is still going on. Finished items are marked `[x]` during the commit round, before the commit message is proposed.

## Features

- [x] **Expand image format support beyond PNG/JPG**
  - The game itself only reads PNG and JPG. WebP, BMP, GIF, and TIFF pictures work in both editors, in the importer, and in item folders that are filled by hand, and the importer reads `.cbz` files.
  - AVIF is an item of its own below.
- [ ] **Find out whether AVIF pictures can be read (low priority)**
  - AVIF pictures cannot be chosen or imported, and are ignored in item folders. Neither the game nor Proton has a decoder for them, and a decoder of our own would have to cover the whole AV1 video format, which is many times the work of [source/ItemMaker/WebP.cs](source/ItemMaker/WebP.cs).
  - Look for a decoder in plain C# with a licence that fits this project, and check that it runs in the game's Mono and in .NET Framework 4.
  - Done when: under this item stands either the decoder to use and an item for building it in, or the reason why AVIF stays out.
- [ ] **Find out whether JPEG XL pictures can be read (low priority)**
  - JPEG XL pictures (`.jxl`) cannot be chosen or imported, and are ignored in item folders. The mod has no decoder for them. They are often smaller than WebP and PNG files of the same quality.
  - There are two ways to look at: a decoder in plain C#, which would probably be several times the size of [source/ItemMaker/WebP.cs](source/ItemMaker/WebP.cs), or the official library libjxl as a Windows DLL that comes with the mod. For the DLL, find out whether it loads in the game on Windows and under Proton and in `Custom Item Maker.exe`, how much larger it makes a release, and whether its licence fits this project.
  - A DLL might be a way to read AVIF too, so this is best looked at together with the AVIF item above.
  - Done when: under this item stands either the decoder to use and an item for building it in, or the reason why JPEG XL stays out.
- [ ] **Play animated screenshots of DVDs and PC games**
  - A DVD or PC game shows the pictures in its `pages/` folder as screenshots when its samples are opened in the shop. An animated GIF or WebP there shows only its first frame: [source/Plain.cs](source/Plain.cs) makes a still PNG of it, and [source/ItemMaker/WebP.cs](source/ItemMaker/WebP.cs) reads only the first frame.
  - The game loads each screenshot once with `MockProducts.LoadTextureOwned`, which [source/Book.cs](source/Book.cs) already patches. The large picture and its small preview below use the same texture, so changing that texture should move both.
  - `WebP.cs` has to read all frames, with their durations and the way each one is laid over the last. For GIF, find out whether `System.Drawing` gives all frames and durations under Proton too. Frames are unpacked beside the game, and only a few are kept in memory at a time.
  - Only the open screenshot plays. Covers, the pages of books, cards, and prizes stay still pictures.
  - This item is about files that are put into the folder by hand. The editors come in the next item.
  - Done when:
    - Opening the samples of a DVD with an animated GIF and an animated WebP in `pages/` shows both moving at the speed they have in a web browser, and starting again after the last frame.
    - Going to another screenshot stops the one before, and closing the samples gives its memory back.
    - A screenshot of 1280 x 720 with 100 frames plays without the game visibly stuttering, on Linux under Proton too.
    - DVDs and PC games with still screenshots look the same as before.
- [ ] **Keep animated screenshots when an item is saved, imported, or exported**
  - First comes **Play animated screenshots of DVDs and PC games**.
  - Both editors turn every GIF into a still PNG when it is opened (`Pic.Load` in [source/ItemMaker/Model.cs](source/ItemMaker/Model.cs)). Saving changed pages then replaces the animated file in the item's folder, and the old one goes to the Recycle Bin. A WebP page keeps its original file (`Pic.Kept`) and is written back as it was, so GIF needs the same. Importing loose pictures ([source/ItemMaker/Share.cs](source/ItemMaker/Share.cs)) makes still pictures of GIF files too.
  - For DVDs and PC games, the original file has to stay with its page and be written back as it was. A page that is changed in the picture editor becomes a still picture, and the editor says so before that. For all other types, GIF pages are saved as PNG as they are now.
  - **Export** has to keep the animation too. Today `Export.Write` in [source/ItemMaker/Share.cs](source/ItemMaker/Share.cs) turns every WebP into a still PNG, unless **Keep WebP pictures** is checked. Animated WebP and GIF screenshots of DVDs and PC games have to go into the zip as they are, also without that option. Still WebP pictures become PNG as they do now.
  - The original mod and older versions of this fork cannot show such a screenshot. A PNG with the same name beside it does not help, because this version would then show the PNG. The export windows should say so when an item has animated screenshots.
  - Done when:
    - Adding an animated GIF as a screenshot of a DVD in the in-game Item Maker and saving shows it moving in the shop. The same works with the desktop program.
    - Moving that screenshot to another place among the pages and saving again keeps it moving.
    - Exporting an item with an animated GIF and an animated WebP, without checking **Keep WebP pictures**, gives a zip with both files unchanged. After importing it, both screenshots move. A still WebP in the same item is a PNG in the zip.
    - Changing that screenshot in the picture editor shows a note that it becomes a still picture.
- [x] **Turn WebP pictures into PNG when an item is exported**
  - This is the first of three items that build on each other. After it come **Keep WebP pages as WebP when an item is saved** and then **Read the pictures faster after choosing One item**.
  - The original mod and older versions of this fork cannot read WebP inside an item. **Export** (`Export.Write` in [source/ItemMaker/Share.cs](source/ItemMaker/Share.cs)) copies the files of an item as they are, so WebP files that were put into the folder by hand already end up in the zip today. Once pages are saved as WebP, this would happen to many more items.
  - Export has to put a PNG into the zip in place of each WebP, and leave the item's own folder as it is. Where a folder has a PNG or JPG with the same name beside the WebP, that one counts and the WebP is left out. A new option in the export windows of both editors keeps the WebP files, for smaller zips between players who have this version.
  - Done when:
    - Exporting an item with WebP files in `pages/` gives a zip without `.webp` files, and its item shows all pages in version 1.11.0 of the original mod. The item's own folder still has its WebP files.
    - Exporting it with the new option checked gives a zip with the `.webp` files in it, and importing that zip into this version shows all pages.
    - Both work the same in the in-game Item Maker and in the desktop program.
- [ ] **Turn BMP, GIF, and TIFF pictures into PNG when an item is exported (low priority)**
  - **Export** (`Export.Write` in [source/ItemMaker/Share.cs](source/ItemMaker/Share.cs)) turns WebP pictures into PNG, but copies BMP, GIF, and TIFF files that were put into an item's folder by hand as they are. The original mod and older versions of this fork cannot read those inside an item either.
  - `AsPng` in the same file gives the WebP files their new names. The other formats need the same, in the order in which the mod chooses between files with the same name (`Pic.Types` in [source/ItemMaker/Model.cs](source/ItemMaker/Model.cs)).
  - An animated GIF loses its movement this way. Once **Play animated screenshots of DVDs and PC games** is done, animated GIF screenshots have to stay as they are in the zip, as described in **Keep animated screenshots when an item is saved, imported, or exported**.
  - Done when: exporting an item with a BMP, a GIF, and a TIFF file in `pages/` gives a zip with only PNG and JPG pictures, and its item shows all pages in version 1.11.0 of the original mod. The item's own folder still has its files.
- [x] **Keep WebP pages as WebP when an item is saved**
  - First come **Turn WebP pictures into PNG when an item is exported**, so that no zip gets pages the original mod cannot read, and the times before the change for **Read the pictures faster after choosing One item**, because this item changes them.
  - Both editors turn every WebP into a PNG when it is opened (`Pic.Load` and `Pic.Later` in [source/ItemMaker/Model.cs](source/ItemMaker/Model.cs)), and saving changed pages writes these PNG files into the item's folder. They are often several times larger than the WebP files were.
  - The original file has to stay with its page and be written back as it was. The mod can already show it: [source/Plain.cs](source/Plain.cs) keeps a PNG of it for the game in `BepInEx/cache/CustomItems/pictures`. That copy takes disk space too, so the gain is in smaller item folders and zips, not in less space overall.
  - `Pic.Later` should then only read the size of a WebP and unpack it when it is looked at, as it does with PNG and JPG. This takes a large part of the work out of **Read the pictures faster after choosing One item**.
  - `Pic.Bytes` is always a PNG or JPG today, and saving, the picture editor, and ComfyUI rely on that. Every place that uses it has to be checked.
  - This is about pages that are not changed. A page that is cropped or gets text becomes a new picture as it does now, because the mod cannot write WebP. Covers, cards, and prizes are saved as PNG as they are now, also when a cover is the same picture as a page, and so are pages over 4096 px.
  - **Keep animated screenshots when an item is saved, imported, or exported** needs the original file to stay with its page too, and can build on `Pic.Kept`.
  - Done when:
    - Importing a folder of WebP pictures as **One item** and saving it as a manga leaves `.webp` files in `pages/` that are identical to the originals, and the pages can be read in the shop. Adding WebP pages in the desktop program and saving gives the same.
    - Moving a page to another place and saving again keeps all pages as `.webp`, in the new order.
    - Adding text to one page and saving changes only that page to PNG or JPG.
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
- [ ] **Add a cancel button while an import is reading pictures or adding items**
  - There is no cancel button when importing, or while the pictures are read after **One item** is chosen. **Close** does nothing during that time either, because `Close()` in [source/InGame/MakerImport.cs](source/InGame/MakerImport.cs) returns at once while work is going on. With a wrong folder of many pictures the only way is to wait.
  - Cancelling while files are searched or read leaves nothing behind. Cancelling while items are added finishes the item that is being written, so that no half item is left, and keeps those that are done.
  - Done when:
    - Pressing **Cancel** while a large zip is searched stops it, and another file can be chosen right away.
    - Pressing **Cancel** while the pictures for **One item** are read goes back to **Separate items** with the same list.
    - Pressing **Cancel** while 20 items are added stops after the current one, and the status says how many were added. Those are in the store, and no `.import-` folder is left in `Items/`.

## Performance (Startup & Loading)

## Performance (Importing & In-Game Editor)

- [x] **Read the pictures faster after choosing One item**
  - **Keep WebP pages as WebP when an item is saved** came first and changed the times. Both were measured outside the game, with the game's own Mono under Proton's Wine, by reading 100 pictures of 1200 x 1700 px with `Pic.Later`:
    - Before: 100 WebP took 68.9 s, about 0.7 s for each, and 100 JPG took 0.1 s. Of one WebP, unpacking took about 0.2 s and packing as PNG about 0.4 s. The rest was copying it and unpacking the PNG for the preview.
    - After: 100 WebP took 0.08 s and 100 JPG took 0.07 s. A large preview is only made when a page is looked at, on the main thread: about 0.3 s for a WebP and 0.1 s for a JPG.
  - After **One item** is clicked in an import, `Preparing()` in [source/InGame/MakerImport.cs](source/InGame/MakerImport.cs) read all pictures one after another on the game's main thread. Reading, unpacking, and converting now happen beside the game, four pictures at a time (`Import.Pictures`, `Import.Sides`, `Import.Unpack`, and `Import.Finish` in [source/ItemMaker/Share.cs](source/ItemMaker/Share.cs)). Measured the same way with 20 pictures each, with the longest time the main thread stood still:
    - Reading BMP: from 26.0 s with stops of 1.6 s to 6.8 s with stops of 6 ms. TIFF is about the same.
    - Adding 20 capsule toys from WebP: from 14.3 s with stops of 1.0 s to 3.5 s with stops of 14 ms.
    - Adding 20 cards from WebP: from 20.0 s with stops of 1.6 s to 7.4 s with stops of 0.3 s. What is left is drawing the cards, which stays on the main thread.
    - Adding a manga of 20 WebP pages with a WebP cover, back, and spine stops for at most 16 ms. Those three were turned into PNG on the main thread before, which should have taken about 0.6 s each by the times above.
  - Done when:
    - The times before and after stand under this item, and 100 WebP pictures of that size are ready in a quarter of the time or less.
    - The game keeps running while they are read, and the loading icon turns without stopping.
    - The pages have the same order as before, and pictures that cannot be read are still named and left out.
- [x] **Do not make the PNG of a WebP page again when only its place changed**
  - The game cannot read WebP, so [source/Plain.cs](source/Plain.cs) keeps a PNG of every WebP page in `BepInEx/cache/CustomItems/pictures`. A page's PNG was found by the place, the size, and the time of its file. Saving an item with changed pages writes all of its pages new, so all PNG files were made again, also for pages that did not change. This took about 0.6 s for each page, beside the game. Renaming an item's folder did the same.
  - Two things had to be kept in mind: reading every WebP at each start would take too long with many items, and [source/Book.cs](source/Book.cs) finds a page's number through `Plain.Origin`, so two pages with the same picture must not share one PNG.
  - The name of a PNG now also has a part for the content of its WebP. When a page's file is new, the WebP is read, and a PNG of the same content that its old place no longer needs is renamed for the new place. If it is still needed there, it is copied, so that every page has its own. A WebP whose PNG is there is still not read at the start. Measured outside the game, with the game's own Mono under Proton's Wine and 100 small pages: after moving the first page to the end, 100 new files in 6.4 s became no new file in 0.3 s.
  - The PNG files get new names when pages move, but keep their dates. To see which ones are new, sort the folder by date.
  - Done when: after a WebP book with 100 pages was opened in the shop, moving its first page to the end and saving makes no new files in `BepInEx/cache/CustomItems/pictures`, or at most one. A picture across two pages still meets at the fold, also in a book that has the same picture twice.
- [x] **Show the small pictures of the pages faster in the in-game Item Maker**
  - When an item was opened, the small pictures under **Pages** appeared slowly. `NextSmall()` in [source/InGame/MakerParts.cs](source/InGame/MakerParts.cs) unpacked every whole page to make them, three at a time and in the order of the pages, and forgot them when another item was opened.
  - Nearly all of the time went into unpacking: about 35 ms for a page of the example item, and for a page of 1200 x 1700 px 45 ms as JPG, 130 ms as PNG, and 200 ms as WebP. Making it smaller took less than 10 ms.
  - The small pictures are now kept in `BepInEx/cache/CustomItems/small` by [source/InGame/MakerSmalls.cs](source/InGame/MakerSmalls.cs), about 10 KB each. They are found by the content of the page, and deleted when they were not used for 60 days. Those on the screen are made first, and up to eight at a time, depending on the processor. Very large pages wait for each other, to save memory.
  - Cards and prizes use the same code.
  - Measured outside the game, with the game's own Mono under Proton's Wine on a processor with 16 threads, until all small pictures were ready. Handing them to the graphics card is not included:

    | Pages | Before, every time | Now, the first time | Now, after a restart |
    | --- | --- | --- | --- |
    | 4 of the example item | 0.14 s | 0.13 s | 0.09 s |
    | 100 JPG | 1.8 s | 0.9 s | 0.2 s |
    | 100 PNG | 4.8 s | 2.1 s | 0.2 s |
    | 100 WebP | 7.5 s | 3.2 s | 0.2 s |

  - For the example item, the small pictures are only a part of the wait: reading the item takes about 0.09 s, and drawing the turning model about 0.12 s, during which the game stands still.
  - Done when:
    - The times before and after stand under this item, for the 4 pages of the example item and for a book with 100 pages, opened for the first time and once more after a restart of the game.
    - Opening an item a second time, also after a restart, shows the small pictures that are on the screen without a visible wait.
    - Scrolling and typing stay smooth while the small pictures of a book with 100 pages are made.
    - A page that was changed, replaced, or moved shows its right small picture, also after saving and opening the item again.

## Linux / Proton Experience

- [ ] **Verify native Linux filesystem recommendation in docs (optional)**
  - Add a troubleshooting note for Linux/Proton users to keep the game folder (`Items/`) on a native filesystem (`ext4`/`btrfs`) rather than NTFS, where scanning/reading many small files is noticeably slower under Proton.
- [ ] **Investigate smoother file/folder dialogs under Wine/Proton**
  - In-game dialogs call Win32 `comdlg32.dll` (`GetOpenFileNameW`/`GetSaveFileNameW` in [source/InGame/Kit.cs](source/InGame/Kit.cs#L225-L226)), Windows' newer file window for folders (`IFileOpenDialog` in `FolderDialog`, [source/ItemMaker/Share.cs](source/ItemMaker/Share.cs)), and `shell32.dll` (`SHFileOperationW` in [source/InGame/Windows.cs](source/InGame/Windows.cs#L529)).
  - Look into improving dialog responsiveness or offering a lightweight fallback/in-game browser when running under Proton/Wine.
- [ ] **Long-term: evaluate a cross-platform desktop Item Maker**
  - `Custom Item Maker.exe` currently uses Windows-only WPF ([source/ItemMaker/build.bat](source/ItemMaker/build.bat)).
  - The game itself runs under Proton so `CustomItems.dll` stays Windows/Mono, while a native Linux desktop editor would require a cross-platform UI port (e.g., Avalonia). Low priority while the in-game Item Maker covers core workflows.

## Documentation & Release Packaging

- [ ] **Update auto-updater for `docs/`**
  - [source/ItemMaker/Updates.cs](source/ItemMaker/Updates.cs#L152) currently extracts only `CustomItems.dll`, `README.md`, `source/`, and `Fonts/` (and `Tidy()` at [line 194](source/ItemMaker/Updates.cs#L194) cleans `Fonts` and `source`).
  - Add `rest.StartsWith("docs/")` to `Target()` and `"docs"` to `Tidy()`, and include `docs/` in release zip packaging if you want in-app updates to keep `docs/` in sync.

## Bugs & Build Warnings

- [x] **Open the newer window for Choose a folder, and remember the last folder**
  - In an import, **Choose a folder** used to open a small tree of folders that started at the top every time. This came from Windows' old `SHBrowseForFolderW`, so it was the same on Windows and under Proton. `FolderDialog` in [source/ItemMaker/Share.cs](source/ItemMaker/Share.cs) now opens Windows' newer file window (`IFileOpenDialog`), told to choose folders. The mod and the desktop program share it.
  - Wine does not remember the last folder in this window, so the place is kept in `BepInEx/config/CustomItems.LastFolder.json`.
  - It was tested in the game under Proton, and outside the game in the game's own Mono under Proton-CachyOS and Proton Experimental. The desktop program's copy was tested under Proton Experimental. It has not been tried on Windows.
  - Done when:
    - In the game under Proton and on Windows, and in the desktop program on Windows, **Choose a folder** opens the new window, and the import reads the folder that is chosen.
    - Opening it a second time shows the place where a folder was chosen last, also after the game was restarted.
    - Cancelling it changes nothing, and it comes back to the front when the game is clicked or after going to the desktop and back.
- [ ] **Make the windows for files and folders look the same under Proton**
  - Under Proton, **Choose a zip file** and **Choose a folder** still look different, because Wine draws the window of `GetOpenFileNameW` ([source/InGame/Kit.cs](source/InGame/Kit.cs)) in an older style than `IFileOpenDialog`. On Windows both should have the same style.
  - `Dialogs.Choose` and `Dialogs.Save` in [source/InGame/Kit.cs](source/InGame/Kit.cs) could use the newer window too. This changes every file window in the game, so the file types, choosing several files, and the question before a file is replaced have to keep working.
  - Done when:
    - In the game under Proton, **Choose a zip file** and **Choose a folder** open windows with the same layout.
    - Choosing one picture, choosing several pictures at once, and saving an export over an existing zip, with the question first, work as before.
- [ ] **Keep the pages of an import when the Item Maker is opened again while pictures are read**
  - Leaving the Item Maker while an import is working keeps the import open. When the Item Maker is opened again, `OnOpen()` in [source/InGame/MakerScreen.cs](source/InGame/MakerScreen.cs) reads the last saved item from its folder again if nothing is unsaved. It does not check whether an import is open.
  - If the import finishes reading its pictures in that short time, it shows its own new item first, and the saved item then opens over it, inside the import. This was found by reading the code and has not been seen in the game.
  - `OnOpen()` should leave the item alone while an import is open, and what was asked for before the import showed its item should not be shown any more.
  - Done when:
    - With a saved item open, importing many BMP pictures as **One item**, leaving the Item Maker while they are read, and opening it again shows the imported pictures when they are ready, however the moment is chosen.
    - Closing the import without adding it shows the saved item again, with nothing changed.
