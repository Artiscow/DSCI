# Custom Items for Doujin Shop Simulator

Every folder in `Items` becomes a product you can order, shelve and sell, or a decoration for your shop.

## Install

1. Install [BepInEx 5](https://github.com/BepInEx/BepInEx/releases) (the `win_x64` version 5.4) into the game folder, next to `DoujinShopSimulator.exe`, and start the game once.
2. Unzip this mod into the same folder, so that `Custom Item Maker.exe` lies next to `DoujinShopSimulator.exe`.
3. Start the game.

## Add an item with Custom Item Maker

Start `Custom Item Maker.exe` in the game folder. Choose a type, add a picture or 3D model and a title, press Save, and restart the game.
It opens and changes the items you already have, too. A few rare things are only possible by hand, and the app leaves them as they are:
`pages_en`, `skin.png`, `id` and `print_run`.

The source is in `source/ItemMaker`, and `build.bat` there rebuilds the EXE.

## Add an item by hand

1. Copy `Items/example-starlight-courier` and rename the copy.
2. Replace `cover.png` with your picture (PNG or JPG).
3. Edit `item.json`.
4. Restart the game. The item is on the order site of its distributor, in new and existing saves.

```json
{
  "title": "Starlight Courier",
  "circle": "Example Circle",
  "format": "manga",
  "heat": 0,
  "tags": ["scifi", "romance"],
  "retail": 700
}
```

## Files in an item folder

| File | Needed | What it is |
|---|---|---|
| `item.json` | yes | The item's details, see below |
| `cover.png` | yes | The front. It is cropped to the shape of the format. For decorations it is the picture itself, not cropped |
| `model.glb` | see text | Your own 3D model, for `figure_loose` and `prop`. Also `.vrm`, `.gltf`, `.obj`, `.stl` |
| `back.png`, `spine.png` | no | Back and spine art. Without them they are made from the cover |
| `pages/1.png, 2.png, ...` | no | Sample pages (manga, doujin, magazine) or screenshots (dvd, game) |
| `pages_en/` | no | English pages, if they differ from the Japanese ones in `pages` |
| `skin.png` | no | A full square packaging sheet in the game's own layout. Replaces all the automatic art |

## Fields in item.json

| Field | Needed | What it does |
|---|---|---|
| `format` | yes | See the table of formats |
| `title`, `title_ja` | no | Names. Without a title the folder name is used |
| `circle` | no | The circle, author or maker |
| `heat` | no | Rating: 0 all ages, 1 mild, 2 ecchi, 3 18+, 4 hardcore, 5 extreme. Default 0 |
| `retail`, `wholesale` | no | List price and your cost in yen. Defaults come from format and heat |
| `tags` | no | What customers look for. Tags the game already uses (romance, comedy, fantasy, scifi, idol, maid, ...) take part in its trends |
| `hype` | no | 0 to 1, how popular it starts out |
| `quality` | no | 0 to 100, default 50 |
| `limited` | no | `true` sells it through the back route |
| `appeal` | no | Per customer type, 0 to 1, e.g. `{"collector": 0.9, "tourist": 0.2}` |
| `series` | no | Give a product and a cutout the same series, and the cutout helps sell it nearby |
| `height` | no | Height in metres, for decorations and own 3D models |
| `model_turn`, `model_tilt` | no | Turns or tips a 3D model, in degrees |
| `look` | no | Decorations: how much they add to the shop's look, 0 to 10 |
| `model_from` | no | Use the model of one of the game's products of the same format, e.g. `"goods_key_bunny"` or `"fig3d_kimono"` |
| `id` | no | Default is the folder name. **Changing it makes it a different item to your saves** |

## Formats

| `format` | Good cover size | Ordered from |
|---|---|---|
| `manga` | 1000 x 1422 | Nekomata, from the start |
| `doujin`, `magazine` | 1000 x 1412 | Nekomata, from the start |
| `goods` | 800 x 1200 | Nekomata, from the start |
| `dvd` | 1000 x 1407 | Nekomata; heat 3+ Sanji Direct, shop level 7 |
| `game` | 1050 x 1500 | Nekomata; heat 3+ Sanji Direct, shop level 7 |
| `tapestry` | 1030 x 1456 | Kurofune, shop level 4 |
| `dakimakura` | 1000 x 2400, keep the subject central | Kurofune, shop level 4 |
| `figure` (boxed) | 1000 x 1455 | Kurofune, shop level 4 |
| `figure_loose` | 900 x 1500 | Kurofune, shop level 4 |

The game's own rules still apply: heat 3 needs the 2F 18+ floor, heat 4 and 5 the back room, `limited`
items shop level 9. A format also needs a shelf that takes it.

## Decorations

These are sold in the shop PC's **Furniture** app under **Decorations**. `retail` is their price.

| `format` | What it is | Usual height | Price |
|---|---|---|---|
| `poster_framed` | Framed poster on a wall | 0.77 m | 2400 |
| `poster` | Poster taped to a wall | 0.77 m | 800 |
| `poster_hanging` | Two-sided poster from the ceiling | 0.65 m | 1800 |
| `cutout` | Cardboard cutout on a base | 1.70 m | 12000 |
| `floor_sticker` | Sticker on the floor | 0.60 m | 600 |
| `prop` | Your own 3D model on the floor | 0.80 m | 9000 |

Cutouts and floor stickers are cut along the edge of a PNG with a see-through background. Separate small
pieces are dropped. Heat 2 and up only goes in 18+ areas. For a `prop`, `cover.png` is just its picture in the Furniture app.

## 3D models

- **GLB** is best. VRM, glTF, OBJ (with its .mtl and textures next to it) and STL work too.
- FBX, BLEND, PMX and others: open them in Blender and export as GLB, without compression.
- Models are shown in the pose they were saved in. There is no animation.
- The colour texture is used, and the normal map unless the material is see-through. Glass and glow are not. Textures must be PNG or JPG.
- Figures can be up to 0.4 m high and 0.3 m wide, props 2.3 m high. Larger models are made smaller.

## Good to know

- To switch an item off, start its folder name with `_`.
- If you delete an item, its shelved copies are gone the next time you load, and any boxes of it stay behind as useless boxes. Sell or bin them first. The rest of the save is fine.
- `figure_loose` without `model_from` or a model file is a flat stand-up of your cover.
- If you delete a decoration, the ones in your shop are gone the next time you load.
- With the mosaic setting on, the game shows pages of heat 2+ items only if there is a `1_mosaic.png` next to `1.png`.
- If an item does not appear, `BepInEx/LogOutput.log` says why (search for "Custom Items").
- The source is in `source`. `build.bat` rebuilds it with the .NET SDK.
- To run the game without mods, rename `winhttp.dll` in the game folder.

## Build it yourself

You need the .NET SDK and the game with BepInEx installed. The code has to be in `BepInEx/plugins/CustomItems` in the game folder,
because it is built against the game's own files, which are not included here. Then run `source/build.bat` for the mod
and `source/ItemMaker/build.bat` for Custom Item Maker.

This is an unofficial fan-made mod, not connected to the makers of the game.
