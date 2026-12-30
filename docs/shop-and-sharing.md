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

### Import

Click **Import** to add items from a `.zip` file or from a folder (searched recursively). You'll preview everything found and choose what to import. Items are added one by one with a counter, and appear under **Custom** when it is done.

- **Packs:** multiple items stay grouped in a folder named after the pack.
- **Conflicts:** if an item ID already exists, choose whether to keep yours, replace it (the old one goes to the Recycle Bin), or keep both.
- **Other tools' formats:** best-effort import for single-item JSON files or JSON lists that specify a title and picture path. Missing details (such as format or rating) are noted with the assumed defaults so you can review them afterward.
- **Image-only folders:** detected as manga and only imported when you check them.
- **Capsule toys & card sets:** can only be imported if created for this mod.
- **Safety:** only images, 3D models, and item metadata are read; programs and other files inside a pack are ignored.
- **Without the editor:** unzip a pack created with **Export** directly into the `Items` folder.

## Folders and item IDs

- **Nested folders:** organize items inside `Items` as deeply as you like (e.g. `Items/My series/Volumes/volume-1`). Any folder containing `item.json` is treated as an item. Folders appear as collapsible groups in the item list (their open/closed state is remembered).
- **Managing folders:** use **New folder** to group items, the pencil icon to rename/edit/remove a folder (keeping its items), or drag an item onto a folder. Duplicates are saved beside the original.
- **Item IDs vs. folder names:** saves identify items by **ID**, not folder name. A new item generates an ID from its title and keeps it even if you later rename the title.
- **Avoid changing IDs on active saves:** changing an item's ID makes saves treat it as a brand-new item, losing existing shop stock/history for the old one. Pick the ID before first selling it.
- **Folder naming:** by default, a folder follows the item's title. A folder you named yourself keeps its name. Changing the ID renames the folder to the new ID.
- **Items made before v1.7.0:** these don't have an explicit `id` yet and use their folder name. **Save them once in the editor before renaming their folder.** Moving them into another folder is always safe.
- **ID rules:** lowercase letters, digits, `-`, and `_` (capitals are lowercased; spaces and symbols become `-`). Duplicate IDs aren't allowed, and `my-item` counts as the same ID as `my_item`. If you duplicated a folder manually, the editor flags both items so you can rename one.
- **Quick disable:** prefix any folder name with `_` to switch off everything inside it.

## Good to know & troubleshooting

- **Switching items off:** press **Switch off** in the editor, or start the item's (or parent folder's) name with `_`.
- **Deleting regular items:** shelved copies disappear on the next save load, and shipping boxes remain as useless boxes — sell or bin them first. The rest of your save stays fine.
- **Deleting capsule series:** machines holding it stop until you load another series, and leftover cartons stay as useless boxes.
- **Deleting card sets:** their packs, boxes, and cards are removed.
- **Deleting decorations:** placed copies vanish on the next load.
- **Deleting floors or wallpapers:** rooms using them revert to the shop's default look on the next load. Re-adding them later requires buying them again.
- **`figure_loose` fallback:** without `model_from` or a 3D model file, it renders as a flat stand-up of your cover.
- **Mosaic setting:** with mosaics enabled, the game only shows pages of heat 2+ items if a `1_mosaic.png` exists beside `1.png` (and so on).
- **Item not showing up?** Search `BepInEx/LogOutput.log` for `Custom Items` to see why.
- **Running without mods:** rename `winhttp.dll` in the game folder.
