# Backlog

Ideas and improvements identified for performance, Linux/Proton experience, and documentation.

**Completion status:** Keep backlog items unchecked while the work is still going on. Finished items are marked `[x]` during the commit round, before the commit message is proposed.

## Features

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


## Linux / Proton Experience

- [ ] **Recommend a native Linux file system in the docs (optional)**
  - The docs do not say where the game should be installed on Linux. On an NTFS drive, which is often shared with Windows, reading many small files is slower.
  - Measured outside the game under Proton-CachyOS, with 1,500 files of 60 KB each: reading them took about 0.6 s on NTFS and 0.25 s on btrfs, and only looking them up took about 0.58 s and 0.14 s. Only the NTFS driver `ntfs-3g` was tested, not the ones in the Linux kernel.
  - Done when: **Install (Linux)** in [README.md](README.md#install-linux) has a short note that recommends installing the game on a Linux file system such as ext4 or btrfs instead of NTFS, and says that many small files are read more slowly there.
- [x] **Investigate smoother file/folder dialogs under Wine/Proton**
  - The question was whether the windows for files and folders are slow under Proton, and whether the mod needs a file browser of its own there. The windows are opened by `Dialogs` in [source/InGame/Kit.cs](source/InGame/Kit.cs) (`GetOpenFileNameW` and `GetSaveFileNameW`) and `FolderDialog` in [source/ItemMaker/Share.cs](source/ItemMaker/Share.cs) (`IFileOpenDialog`).
  - Measured outside the game under Proton-CachyOS, on a virtual screen: in a folder with 10 files, both windows were there in less than 0.1 s after the first time. In a folder with 3,000 files, the window for files took about 0.2 s, and could be used after 0.5 s. The window for folders took about 4 s.
  - Conclusion: no file browser of its own is needed. The slow case only concerns places with thousands of loose files.
  - Done when: the conclusion stands under this item.
- [x] **Long-term: evaluate a cross-platform desktop Item Maker**
  - `Custom Item Maker.exe` uses WPF, which only exists on Windows ([source/ItemMaker/build.bat](source/ItemMaker/build.bat)). The question was whether there should be a version for Linux.
  - Conclusion: no. It would need a new user interface, for example with Avalonia, that has to be kept up beside the two editors there are now. The in-game Item Maker runs under Proton and covers the main work.
  - Done when: the conclusion stands under this item.

## Documentation & Release Packaging

- [ ] **Update auto-updater for `docs/`**
  - [source/ItemMaker/Updates.cs](source/ItemMaker/Updates.cs#L152) currently extracts only `CustomItems.dll`, `README.md`, `source/`, and `Fonts/` (and `Tidy()` at [line 194](source/ItemMaker/Updates.cs#L194) cleans `Fonts` and `source`).
  - Add `rest.StartsWith("docs/")` to `Target()` and `"docs"` to `Tidy()`, and include `docs/` in release zip packaging if you want in-app updates to keep `docs/` in sync.

## Bugs & Build Warnings

- [x] **Move deleted items to the Trash under Proton instead of erasing them**
  - Under Proton, a deleted item is erased for good, while the Item Maker says that it was moved to the Recycle Bin. This happens with **Delete**, with replacing items in an import, and with the old `pages/` folder when changed pages are saved. Single files, such as a song, do reach the Trash.
  - `ToBin` in [source/InGame/Windows.cs](source/InGame/Windows.cs#L533) asks `SHFileOperationW` to use the bin. Wine then moves the folder to `.local/share/Trash` in the player's home folder. Steam runs the game in a container where the game and the Trash are separate mounts, and Wine cannot move a folder from one to the other. It deletes the folder instead and reports no error. The same happens when the game is on another drive.
  - This was seen with the mod's own code in Steam's container under Proton-CachyOS.
  - Under Wine, the mod has to put folders into the Trash itself: copy the folder to `Trash/files`, write its `.trashinfo` file to `Trash/info`, and delete the original only when the copy is complete. The environment variable `WINEHOMEDIR` gives the home folder. If the copy fails, the original stays and the Item Maker says so. On Windows nothing changes.
  - Deleting items was tried in the game under Proton-CachyOS. Two folders with the same name, saving changed pages, and a Trash that cannot be written to were tested outside the game, in Steam's container, and a plain delete there under Proton Experimental too. It has not been tried on Windows.
  - Done when:
    - Deleting an item in the game under Proton shows its folder in the Trash of the Linux desktop, with all files in it, and **Restore** there brings it back to its place in `Items/`.
    - Replacing an item in an import, and saving an item after a page was changed, leave the old item and the old `pages` folder in the Trash.
    - Deleting two items whose folders have the same name keeps both in the Trash.
    - When the Trash cannot be written to, deleting an item shows a message and the item is still there.
    - On Windows, a deleted item is in the Recycle Bin as before.
- [x] **Remove a deleted card set from the binder and the card case right away**
  - When a card set is deleted in the Item Maker, its packs and boxes disappear from the store, but its tab stays in the binder and in the card case until the save is loaded again. The tab shows the set's code and full title, which cannot be shortened any more, because the item is gone from the Item Maker. Cards of the set that were not shown before are white, and each one writes an error to `BepInEx/LogOutput.log`.
  - `Take` in [source/Live.cs](source/Live.cs) only forgets the set when a save is loaded, so that cards of it that are still in the shop do not break. The game builds the tabs from `TcgSet.LoadShipped`, and `AfterShipped` in [source/Cards.cs](source/Cards.cs) adds all sets of the mod to it, deleted ones too.
  - `AfterShipped` should leave out deleted sets, while the game can still look one up by its ID (`BeforeLoad`). The binder and the card case remember which set they showed last (`setId` in the game's `TcgBinder` and `TcgCaseScreen`), and have to go to the game's first set when that one was deleted.
  - The cards the player owns stay in the save, as they do now.
  - Done when:
    - Deleting a card set and opening the binder, without loading the save again, shows no tab for it. The same goes for the card case, and also when that set was the last one looked at in either of them.
    - With a card of the deleted set in the card case and one of its packs on a shelf, the shop goes on without errors in `BepInEx/LogOutput.log`, and the save can be loaded again.
    - Restoring the folder of the set, or importing the set again, brings back its tab and the cards the player had.
    - Switching a card set off in the Item Maker removes its tab too, and switching it on brings it back.
    - **Deleting card sets** in [docs/shop-and-sharing.md](docs/shop-and-sharing.md#good-to-know--troubleshooting) says what disappears right away and what when the save is loaded again.
- [ ] **Keep the pages of an import when the Item Maker is opened again while pictures are read**
  - Leaving the Item Maker while an import is working keeps the import open. When the Item Maker is opened again, `OnOpen()` in [source/InGame/MakerScreen.cs](source/InGame/MakerScreen.cs) reads the last saved item from its folder again if nothing is unsaved. It does not check whether an import is open.
  - If the import finishes reading its pictures in that short time, it shows its own new item first, and the saved item then opens over it, inside the import. This was found by reading the code and has not been seen in the game.
  - `OnOpen()` should leave the item alone while an import is open, and what was asked for before the import showed its item should not be shown any more.
  - Done when:
    - With a saved item open, importing many BMP pictures as **One item**, leaving the Item Maker while they are read, and opening it again shows the imported pictures when they are ready, however the moment is chosen.
    - Closing the import without adding it shows the saved item again, with nothing changed.
- [ ] **Keep the list of card sets in the binder from growing behind the other buttons**
  - The binder shows one button for each card set, with the set's code and full title, in the same row as the filters for owned cards and rarity, the search field, and the order. With more than one custom set, even with short titles, the list grows to the right and lies behind those buttons, so that sets and filters cannot be read or clicked.
  - The game builds the row in `TcgBinder.Rebuild` with `TcgBinder.Seg`, which has no limit for its width, because the game only has two sets of its own. The card case uses the same list (`TcgCaseScreen.Rebuild`), next to the number of cards in the case and the close button, and probably has the same problem. That has not been seen in the game.
  - The mod already runs code before both `Rebuild` methods, in [source/Cards.cs](source/Cards.cs). Code that runs after them can give the list (`tcg-filter__sets`) a place of its own or a limited width, for example with short names and scrolling.
  - Done when:
    - With ten custom card sets, some of them with long titles, every set can be chosen in the binder, under **Cards** and under **Decks**, and no button lies behind another one. The same goes for the card case.
    - The set that is open can be recognised, and its full title can be read somewhere.
    - Choosing a set far back in the list keeps it in view after the page is built again.
    - In the card case, a controller can still switch between all sets with the buttons that do so today.
    - Without custom card sets, the binder and the card case look as they do without the mod.
- [ ] **Keep the picture of cards in a card case when their card set is saved**
  - When a card set is saved in the Item Maker, or comes back after it was deleted, `Drop` in [source/Cards.cs](source/Cards.cs) calls `TcgCard.Forget` for each card that was shown. The game then destroys the material of that card, and cards that stand in a card case still use it. They probably look pink or blank until the save is loaded again. This was found by reading the code and has not been seen in the game.
  - After the set was taken in, `Put` in [source/Live.cs](source/Live.cs) should give the cards that are in the shop their new material (`TcgCard.Apply`), as `Repaint` does for other products.
  - Done when:
    - With a card of a custom set in a card case, changing the picture of that card in the Item Maker and saving shows the new picture in the card case right away.
    - Deleting that set and restoring it, without loading the save again, leaves the card in the card case with its picture.
