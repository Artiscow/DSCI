# Shop Features, Sharing & Organization

- [The Custom tab & sales tracking](#the-custom-tab--sales-tracking)
- [Release rushes and sales](#release-rushes-and-sales)
- [Shop music](#shop-music)
- [Exporting & importing items](#exporting--importing-items)
- [Folders and item IDs](#folders-and-item-ids)
- [Good to know & troubleshooting](#good-to-know--troubleshooting)

## The Custom tab & sales tracking

All custom items are purchased in **Order stock** on the shop PC under the **Custom** tab (next to the suppliers). It has five pages:

1. Goods and cards
2. Decorations
3. Floors and walls
4. Capsule toys
5. Sales

The **Sales** page tracks units sold, revenue, and profit after costs for each custom item — for today, the last 7 or 28 days, or all time.

The game's built-in tabs and apps only list official items. Nothing under **Custom** requires a shop level, though items with **Available from day** stay locked until that day.

## Release rushes and sales

Found under **Price** in both editors:

- **Release rush:** increases customer demand during an item's first days in the store. Set the strength and duration.
- **Sale:** starting on a chosen day, lowers your wholesale order cost for several days while boosting demand. Can optionally repeat on a schedule.

The game notifies you on the day a rush or sale begins, and active ones appear on the **Sales** page.

## Shop music

Click **Shop music** under the item list to add your own `.mp3`, `.ogg`, or `.wav` tracks. They shuffle in your shop — with or without the game's built-in music — with adjustable volume. In-game, press **Next song** to skip.

Tracks are stored in the mod's `Music` folder. They stay on your PC and are never included in exported packs.

## Exporting & importing items

### Export

Click **Export** in either editor to bundle one or more items into a shareable `.zip`. Check the items you want and pick a save location. Editable text layers and uncropped originals are excluded unless you tick the option to include them. Only share pictures and models you have permission to share.

- **WebP pictures** go into the zip as PNG, because the original mod and older versions cannot read WebP inside an item. The files in your own item's folder stay as they are.
- **Keep WebP pictures** makes the zip smaller. Tick it only when the people you share with have a version of the mod that reads WebP.
- **[Moving screenshots](item-reference.md#moving-screenshots)** of DVDs and PC games are packed as they are, as GIF or WebP. The original mod and older versions cannot show them, and the export window says so when you pick such an item.
- **Other BMP, GIF, and TIFF files** that you put into an item's folder by hand are packed as they are. Save the item in an editor first to turn them into PNG.

### Import

Click **Import** to add items from a `.zip` file, a comic file (`.cbz`), or from a folder (searched recursively). You'll preview everything found and choose what to import. Items are added one by one with a counter, and appear under **Custom** when it is done.

- **Packs:** multiple items stay grouped in a folder named after the pack.
- **Conflicts:** if an item ID already exists, choose whether to keep yours, replace it (the old one goes to the Recycle Bin), or keep both.
- **Other tools' formats:** best-effort import for single-item JSON files or JSON lists that specify a title and picture path. Missing details (such as format or rating) are noted with the assumed defaults so you can review them afterward.
- **Series files:** a zip with a series and its characters is not imported here. Open it under **Characters and series** with **Open a series file** (see [Share a series](comfyui.md#share-a-series)).
- **Loose pictures:** a zip or folder with only pictures can become separate items (one manga for each picture, only imported when you check them) or, in the game, [one item together](#one-item-from-many-pictures).
- **Comic files:** a `.cbz` is a zip with one picture for each page, so it is read as loose pictures. In the game, choose **One item** to get one book. A `.cbr` has to be unpacked first.
- **Picture formats:** PNG, JPG, WebP, BMP, GIF, and TIFF.
- **Many at once:** in the game, adding more than one item asks first, because each becomes a product of its own.
- **Capsule toys & card sets:** a finished set can only be imported if it was created for this mod. Loose pictures can become a new one.
- **Leaving:** in the game, **Close** asks first when something you chose is not added yet. After adding, **Back** returns to the Item Maker.
- **Safety:** only images, 3D models, and item metadata are read; programs and other files inside a pack are ignored.
- **Without the editor:** unzip a pack created with **Export** directly into the `Items` folder.

#### One item from many pictures

*In the in-game Item Maker only.* When everything in the zip or folder is loose pictures, choose **One item** next to **These pictures become**. The normal page of an item opens inside the import, already filled with your pictures. Everything on it works as described in the [Item Maker guide](item-maker.md): picture and page tools, details, tags, prices, release rush, sales, and more options. The choice stays until you press **Separate items**.

- **Types:** manga, doujinshi, magazine, DVD, PC game, card set (at least 5 pictures), or capsule toys. Pictures are sorted by name, folder by folder, with `2` before `10`.
- **Cover, back and spine:** pictures named `cover`/`front`, `back`, or `spine` are used for these, otherwise the first picture is the cover. To choose another one, click the cover, back, or spine and then one of the pages below, or press **Choose a file instead**. These pictures also stay among the pages until you remove them there.
- **Pages, cards, or prizes:** drag a picture to another place or use the arrows, and press **×** to leave one out. Pictures you left out can be put back.
- **Cards & capsule toys:** a file name becomes the name of the card or prize when it is more than a number. Click a card or prize to change its name, rarity, texts, and values.
- **Adding:** **Add 1 item** saves it and puts it in the store. If you already have an item with the same ID, choose whether to replace yours or keep both.

## Folders and item IDs

- **Nested folders:** organize items inside `Items` as deeply as you like (e.g. `Items/My series/Volumes/volume-1`). Any folder containing `item.json` is treated as an item. Folders appear as collapsible groups in the item list (their open/closed state is remembered).
- **Managing folders:** use **New folder** to group items, the pencil icon to rename/edit/remove a folder (keeping its items), or drag an item onto a folder. Duplicates are saved beside the original.
- **Several items at once:** in the game, press **Select** above the item list and check items or whole folders, then **Duplicate**, **Export**, or **Delete** them. Hold Shift to check everything between two items. Deleting all items of a folder removes the folder too, and empty folders can be checked and deleted as well. What you delete goes to the Recycle Bin. On Linux that is the Trash in your home folder, where you can restore it.
- **Item IDs vs. folder names:** saves identify items by **ID**, not folder name. A new item generates an ID from its title and keeps it even if you later rename the title.
- **Avoid changing IDs on active saves:** changing an item's ID makes saves treat it as a brand-new item, losing existing shop stock/history for the old one. Pick the ID before first selling it.
- **Folder naming:** by default, a folder follows the item's title. A folder you named yourself keeps its name. Changing the ID renames the folder to the new ID.
- **Items made before v1.7.0:** these don't have an explicit `id` yet and use their folder name. **Save them once in the editor before renaming their folder.** Moving them into another folder is always safe.
- **ID rules:** lowercase letters, digits, `-`, and `_` (capitals are lowercased; spaces and symbols become `-`). Duplicate IDs aren't allowed, and `my-item` counts as the same ID as `my_item`. If you duplicated a folder manually, the editor flags both items so you can rename one.
- **Quick disable:** prefix any folder name with `_` to switch off everything inside it.

## Good to know & troubleshooting

- **Switching items off:** press **Switch off** in the editor, or start the item's (or parent folder's) name with `_`.
- **Deleting regular items:** shelved copies disappear on the next save load, and shipping boxes remain as useless boxes — sell or bin them first. The rest of your save stays fine.
- **Empty Trash is greyed out (Linux with KDE):** KDE may not notice that the mod put something into an empty Trash. Move any other file to the Trash in Dolphin, or run `ktrash6 --empty` in a terminal. Emptying the Trash deletes everything in it for good.
- **Deleting capsule series:** machines holding it stop until you load another series, and leftover cartons stay as useless boxes.
- **Deleting card sets:** the set disappears from the store, the binder, and the card case right away. Its packs, booster boxes, and single cards that are still in the shop disappear on the next save load; until then, cards that were not shown before only show their back. The save remembers the cards in your binder, so they return when you restore the set or import it again with the same ID. Cards in a card case are not remembered, so put them back into the binder first. Switching a card set off does the same.
- **Deleting decorations:** placed copies vanish on the next load.
- **Deleting floors or wallpapers:** rooms using them revert to the shop's default look on the next load. Re-adding them later requires buying them again.
- **`figure_loose` fallback:** without `model_from` or a 3D model file, it renders as a flat stand-up of your cover.
- **Mosaic setting:** with mosaics enabled, the game only shows pages of heat 2+ items if a `1_mosaic.png` exists beside `1.png` (and so on). Both files need the same format.
- **Item not showing up?** Search `BepInEx/LogOutput.log` for `Custom Items` to see why.
- **Products without their print right after the start?** New and changed products, and all of them after an update of the mod or the game, get their pictures one after another while the game is already running. It can stutter until they are done. The next start uses the kept pictures.
- **Running without mods:** rename `winhttp.dll` in the game folder.
