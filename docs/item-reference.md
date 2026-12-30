# Item Format & Manual Reference

Everything you need to create or edit items by hand inside `Items/`.

- [Add an item by hand](#add-an-item-by-hand)
- [Files in an item folder](#files-in-an-item-folder)
- [Picture formats](#picture-formats)
- [Fields in `item.json`](#fields-in-itemjson)
- [Formats & cover sizes](#formats--cover-sizes)
- [Clear files & mouse pads](#clear-files--mouse-pads)
- [Keychains](#keychains)
- [Capsule toys (`gacha`)](#capsule-toys-gacha)
- [Card sets (`card_set`)](#card-sets-card_set)
- [Decorations](#decorations)
- [Floors & wallpapers](#floors--wallpapers)
- [3D models](#3d-models)

## Add an item by hand

1. Copy `Items/example-starlight-courier` and rename the copy. If its `item.json` contains an `id`, change it too.
2. Replace `cover.png` with your image (PNG, JPG, or another of the [picture formats](#picture-formats)).
3. Edit `item.json`.
4. Open **Order stock → Custom** on the shop PC (or restart the game). The item appears in both new and existing saves.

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

| File | Required | Description |
|---|---|---|
| `item.json` | Yes | Item metadata (see below) |
| `cover.png` | Yes | Front image. Cropped to format aspect ratio (decorations and keychains are not cropped) |
| `model.glb` | See notes | Custom 3D model for `figure_loose` and `prop`. Also supports `.vrm`, `.gltf`, `.obj`, `.stl` |
| `back.png`, `spine.png` | No | Back and spine art. Auto-generated from the cover if omitted. For clear files and mouse pads, see [Clear files & mouse pads](#clear-files--mouse-pads) |
| `pages/1.png, 2.png, ...` | No | Sample pages (`manga`, `doujin`, `magazine`) or screenshots (`dvd`, `game`) |
| `pages_en/` | No | English pages, if different from Japanese pages in `pages/` |
| `edit/` | No | Managed by the editors: editable text layers and uncropped originals. Item still works without it, but text can no longer be edited |
| `skin.png` | No | Full square packaging sheet in the game's own layout. Replaces all automatic art |

## Picture formats

Wherever this page names a `.png` file, these formats work too: **PNG, JPG, WebP, BMP, GIF, and TIFF**. Of a moving GIF or WebP, the first picture is used, except for the [screenshots of DVDs and PC games](#moving-screenshots). AVIF cannot be read; save such pictures as PNG or JPG first.

- **PNG and JPG are used as they are.** The mod makes a PNG of every other picture and keeps it in `BepInEx/cache/CustomItems`. Your own file stays as it is. A picture larger than 4096 pixels is made smaller for this.
- **One file for each picture:** when the same name is there in several formats (`cover.png` and `cover.webp`), PNG and JPG come first, then WebP, BMP, GIF, and TIFF.
- **Saving in an editor** keeps WebP pages as they are, unless you change them in the picture editor. [Moving screenshots](#moving-screenshots) of DVDs and PC games stay as they are too, also as GIF. WebP covers, cards, and prizes, pages over 4096 pixels, and all other BMP, GIF, and TIFF pictures become PNG.
- **For people with the original mod or an older version,** [Export](shop-and-sharing.md#export) puts a PNG into the zip for each WebP, except for moving screenshots. Save items with BMP, GIF, or TIFF pictures in an editor before you export them. These versions only read PNG and JPG inside an item.

### Moving screenshots

A moving GIF or WebP in the `pages/` folder of a `dvd` or `game` plays when you inspect the item and look at its screenshots. It starts again after the last picture.

- **Only the open screenshot plays.** The others stand still in the row of small pictures. The large picture and its small one move together.
- **Add it like any other screenshot** in an editor, or put the file into the folder by hand, for example `pages/1.gif`. Saving keeps the file as it is. When you change the screenshot in the picture editor, it becomes a still picture.
- **In the editors:** in the in-game Item Maker, it also plays when you click the screenshot to see it large. The small pictures there and the desktop program show only the first picture.
- **[Export](shop-and-sharing.md#export)** packs moving screenshots as they are, also when **Keep WebP pictures** is not checked. The original mod and older versions cannot show them.
- **Size:** 1280 x 720 is a good size. Larger ones need a faster processor, and may play slower than they should. Above 4096 pixels they stand still.

## Fields in `item.json`

| Field | Required | Description |
|---|---|---|
| `format` | Yes | Format name — see [Formats & cover sizes](#formats--cover-sizes) |
| `title`, `title_ja` | No | Display names. Defaults to the folder name if omitted |
| `circle` | No | Circle, author, or maker |
| `heat` | No | Rating: `0` all ages, `1` mild, `2` ecchi, `3` 18+, `4` hardcore, `5` extreme (default `0`) |
| `retail`, `wholesale` | No | List price and order cost in yen. Defaults derive from format and heat |
| `from_day` | No | Save day when the item unlocks (e.g. `12`). Sold from day 1 if omitted |
| `rush`, `rush_days` | No | Release rush: `"small"`, `"big"`, or `"huge"`, and duration in days (default `7`) |
| `sale_day`, `sale_days` | No | Sale start day and duration in days (default `7`) |
| `sale_off`, `sale_every` | No | Wholesale discount percentage during the sale, and repeat interval in days |
| `spreads` | No | Starting page numbers of two-page spreads, e.g. `[2, 4]`. First page is right half, second is left half |
| `tags` | No | Customer interest tags. Built-in tags (`romance`, `comedy`, `fantasy`, `scifi`, `idol`, `maid`, ...) participate in game trends |
| `hype` | No | Starting popularity, `0` to `1` |
| `quality` | No | Quality score, `0` to `100` (default `50`) |
| `appeal` | No | Appeal per customer type, `0` to `1`, e.g. `{"collector": 0.9, "tourist": 0.2}` |
| `series` | No | Shared series name between a product and a cutout so the cutout boosts nearby sales |
| `height` | No | Height in metres for decorations and custom 3D models. For floors/wallpapers, tile repeat height |
| `model_turn`, `model_tilt` | No | Rotates or tips a 3D model (in degrees). Also supported on prizes with a model |
| `look` | No | Decorations only: shop look bonus, `0` to `10` (not for floors/wallpapers) |
| `model_from` | No | Reuse the model of a built-in product of the same format, e.g. `"goods_file_yukemuri"` or `"fig3d_kimono"` |
| `id` | No | Save identifier (`a–z`, digits, `-`, `_`). Defaults to folder name. **Changing it creates a new item in saves** |

## Formats & cover sizes

| `format` | Recommended cover size |
|---|---|
| `manga` | 1000 × 1422 |
| `doujin`, `magazine` | 1000 × 1412 |
| `goods` | 800 × 1200 (clear file: 1000 × 1427, mouse pad: 1220 × 1000) |
| `keychain` | Any shape, transparent PNG, ≥ 1000 px on the longer side |
| `dvd` | 1000 × 1407 |
| `game` | 1050 × 1500 |
| `tapestry` | 1030 × 1456 |
| `dakimakura` | 1000 × 2400 (keep subject centered) |
| `figure` (boxed) | 1000 × 1455 |
| `figure_loose` | 900 × 1500 |

> [!NOTE]
> Game rating rules still apply: heat `3` requires the 2F 18+ floor, and heat `4–5` require the back room. Every format also needs a shelf that accepts it.

## Clear files & mouse pads

These hang in a clear bag with a printed header card on top, using up to three images:

| Slot | File | Clear file | Mouse pad |
|---|---|---|---|
| Cover | `cover.png` | Front of the file | Top of the pad |
| Back | `back.png` | Back of the file | Back of the header card (pad underside is plain rubber) |
| Header card | `spine.png` | Front of card (1000 × 225) | Front of card (1000 × 206) |

If `spine.png` is omitted, a card with the title in the cover's main colour is generated automatically.

## Keychains

A `keychain` becomes an acrylic charm cut from `cover.png` in the game's standard keychain packaging:

- Cut along the opaque outline with a thin white border and clear acrylic margin (outer padding doesn't matter).
- The ring hole is added automatically near the top center.
- Transparent interior gaps remain clear. Floating pieces (like a heart) stay encased in acrylic; parts very far from the main shape are dropped.
- The header card displays `title_ja` (or `title`) in the image's main colour.
- An opaque image without transparency becomes a rectangle.

## Capsule toys (`gacha`)

A `gacha` item defines a prize series for capsule machines. Order it under **Custom → Capsule toys**, open the carton, and load a machine.

```json
{
  "title": "Lucky Cats",
  "circle": "Cat Works",
  "format": "gacha",
  "kind": "keychain",
  "price": 300,
  "prizes": [
    { "no": 1, "name": "Red cat" },
    { "no": 2, "name": "Blue cat" },
    { "no": 3, "name": "Gold cat", "secret": true }
  ]
}
```

| `kind` | Capsule contents | Assets |
|---|---|---|
| `keychain` | Acrylic keychains | Transparent PNG |
| `strap` | Phone straps | Transparent PNG |
| `acst` | Acrylic stands | Transparent PNG |
| `badge` | Can badges | Any image (center crop is used) |
| `minifig` | Small figures | 3D model per prize (image-only prizes become acrylic stands) |

- Prize files are named `prizes/1.png`, `prizes/2.png`, … (and `prizes/1.glb`, … for 3D models).
- `price` is per spin (`200`, `300`, `400`, or `500` yen). Wholesale cost is half per capsule.
- `header.png` (1024 × 1024) is the machine window card; defaults to the first prize (the editor draws one).
- `"secret": true` makes a prize rarer and hidden from the preview. `weight` manually sets relative odds.
- Straps, keychains, and stands are cut as one connected piece, so detached parts are dropped.
- Keep each prize's `no` unchanged once used — saves track prizes by number.

## Card sets (`card_set`)

A `card_set` adds a set to the **YOIBANA** card game. Booster packs and boxes appear under **Custom** (from day 1 or `from_day`). You can sell them or open them — cards enter your binder, sell as singles, and work in decks and duels.

```json
{
  "title": "Moonlit Cats",
  "format": "card_set",
  "code": "MC01",
  "retail": 660,
  "cards": [
    { "no": 1, "name": "Alley Cat", "rarity": "C", "element": "moon" },
    { "no": 2, "name": "Roof Queen", "rarity": "UR", "element": "ember", "cost": 5, "attack": 8, "health": 9, "flavor": "It only naps on roofs." }
  ]
}
```

| Card field | Description |
|---|---|
| `no` | `1` to `999`. Image is `cards/<no>.png` (756 × 1056). Keep unchanged once used |
| `name`, `name_ja` | Card display names |
| `rarity` | `C`, `UC`, `R`, `SR`, `UR`, or `SEC` |
| `element` | `moon`, `ember`, `tide`, `thorn`, or `shade` |
| `cost`, `attack`, `health` | Duel stats (defaults derive from rarity) |
| `flavor`, `flavor_ja` | Card flavor text |
| `value`, `foil_value` | Single-card price in yen (defaults derive from rarity) |

- **Minimum 5 cards** per set (each pack holds 5). Decks hold 20 cards (max 2 copies each, max 1 per `UR` or `SEC`).
- `retail` is the price per pack; a box contains 20 packs.
- Created by hand, card images are used as-is. The editor draws frames, names, and numbers — check **My pictures are finished cards** if yours already include them.
- `pack.png` (832 × 1324) and `box.png` (1580 × 960) supply pack and box fronts (defaults to a card; the editor draws them).
- Missing rarities fall back to the next lower rarity in packs.
- Every rarity except `SEC` also has a foil version.
- The game treats all card packs as at least mild (heat `1`).

## Decorations

Sold under **Custom → Decorations** at the item's `retail` price:

| `format` | Description | Usual height | Default price |
|---|---|---|---|
| `poster_framed` | Framed wall poster | 0.77 m | 2400 |
| `poster` | Poster taped to a wall | 0.77 m | 800 |
| `poster_hanging` | Two-sided ceiling poster | 0.65 m | 1800 |
| `cutout` | Cardboard cutout on a base | 1.70 m | 12000 |
| `floor_sticker` | Floor sticker | 0.60 m | 600 |
| `prop` | Custom 3D model on the floor | 0.80 m | 9000 |
| `floor` | Whole-room floor | 1.00 m | 20000 |
| `wallpaper` | Whole-room wallpaper | 1.00 m | 15000 |

Cutouts and floor stickers are cut along the edge of a transparent PNG (small detached pieces are dropped). Heat `2+` decorations can only go in 18+ areas. For a `prop`, `cover.png` is used only as its store thumbnail.

## Floors & wallpapers

- `cover.png` tiles across the entire floor or wall — seamless textures look best.
- `height` controls one tile's height in metres (up to `4 m`); width scales with aspect ratio. Walls are roughly `2.75 m` tall, so `height: 2.75` runs floor to ceiling (on 1F, posters cover the top 50 cm).
- Purchase under **Order stock → Custom → Floors and walls** (pick the room, then floor or walls). Buy once to use in any room and swap back for free.
- Purchased floors and wallpapers also appear in the built-in **Interior** app.

## 3D models

- **Formats:** **GLB** is recommended. VRM, glTF, OBJ (with `.mtl` and textures alongside it), and STL also work.
- **Other formats (FBX, BLEND, PMX, etc.):** open in Blender and export as uncompressed GLB.
- **Orientation:** rotate the model in the editor preview until the front faces you, then click **This side is the front**. Use the **Turn** slider for fine adjustments and **Tip it over** for models lying flat.
- **Limitations:** static pose only (no animation). Colour textures and normal maps (except on transparent materials) are used; glass and emissive/glow effects are not. Textures must be PNG or JPG.
- **Size caps:** figures up to `0.4 m` tall × `0.3 m` wide; props up to `2.3 m` tall. Larger models are scaled down automatically.
