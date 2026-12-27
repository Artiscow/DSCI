# Custom Items for Doujin Shop Simulator

Every folder in `Items` becomes a product you can order, shelve and sell, a decoration, a floor or a wallpaper for your shop, a series of capsule toys,
or a set for the game's YOIBANA card game with its own booster packs and boxes.

The mod adds an app to the shop PC, **Item Maker**, where you make items while you play. You buy them in **Order stock**, under the **Custom** tab.

## Install

1. Install [BepInEx 5](https://github.com/BepInEx/BepInEx/releases) (the `win_x64` version 5.4) into the game folder, next to `DoujinShopSimulator.exe`, and start the game once.
2. Unzip this mod into the same folder, so that `Custom Item Maker.exe` lies next to `DoujinShopSimulator.exe`.
3. Start the game.

## Make an item in the game

Open **Item Maker** on the shop PC. Choose a type, add a picture or 3D model and a title, and press Save. The item is in the store at once, under **Custom**, without a restart.
For a **keychain**, all it needs is a PNG with a transparent background: it cuts the 3D charm out of it.
For **capsule toys** and **card sets**, add all the pictures in one go. The machine card, the card frames, the pack and the box are drawn for you.

- It opens and changes the items you already have, too. You can switch them off and on, duplicate and delete them.
- Changes show on what you buy from then on. Copies already in your shop may keep their old look until you load the save again.
- **Available from day** makes an item wait: until that day of your save, the store shows it as locked with the day it comes, and customers do not ask for it. Left empty, it is sold from the first day. It works for every type of item.
- On the shelf, an item's price tag starts at its list price and follows when you change the list price. A price you set yourself with the price gun stays until then. The labels on storage racks show the new name and picture as soon as you save.
- If you leave the app without saving, your changes wait there until you quit the game.
- Ctrl+S saves, Ctrl+N starts a new item.

`Custom Item Maker.exe` in the game folder is the same editor as a Windows program. Use whichever you like, both work on the same `Items` folder.
There you can also drop files onto the window. What you save there while the game runs is loaded when you next press the **Custom** tab.

A few rare things are only possible by hand, and the editors leave them as they are:
`pages_en`, `skin.png` and `print_run`, and the exact odds and card values of a series.

## Text, layout and cropping

Press **Text and layout** under the pictures to put words on a cover, spine or back, or on a capsule toy or card.

- **Ready-made** gives you a finished look in one click: Action manga, Romance, Comedy, Dark tale, Magazine, Retro game or Simple. It uses the title, number and circle you filled in and also makes the spine and the back. You can change every part afterwards.
- **Stickers from this item** puts the item's own pictures on the one you are making: prizes or cards on the machine or pack picture, or the cover on a back. They are cut out with a white edge, which you can switch off. **All in a row** places up to 8 prizes at once, without the secret ones. A sticker is a copy, so put it on again after changing a prize's picture.
- Add text, pictures, boxes, circles, bursts, speech bubbles and a barcode. Drag them to move them. The corners change the size, the round handle turns them.
- Text can have an outline, run down the spine, or stand in Japanese columns.
- Your text stays editable when you open the item again. If you replace the finished picture file by hand, the mod uses your file and forgets the text.
- **Crop** under a picture lets you choose which part shows: drag the frame, and scroll to make it smaller or larger. The whole picture is kept, so you can choose again later.
- **Enlarge** shows a picture large. Scroll to zoom in and drag to look around. The magnifier on a generated picture does the same.

There are 11 fonts. Dela Gothic One, Rounded M+ and Yusei Magic look like the game's own lettering, the others suit action, romance, comedy, horror and retro covers.
**Add a font** adds your own (TTF, OTF or TTC). It is copied to `Fonts` in the mod's folder.

## Let ComfyUI draw the pictures

Both editors have a **Make a picture** button. You describe the picture, [ComfyUI](https://www.comfy.org/download) on your own computer draws a few, and you pick one.
It works for every picture: covers, spines, backs, pages, decorations, capsule toys and cards. It can also fill a background or add a picture in **Text and layout**. This is optional, everything else works without it.

### Set up ComfyUI

You need a computer that can run it. A graphics card with 6 GB of memory or more is best. Skip step 1 if you already have ComfyUI.

1. **Install it.** Get ComfyUI from [comfy.org/download](https://www.comfy.org/download) and follow its installer. If you prefer the portable version for Windows, get it from [ComfyUI's GitHub page](https://github.com/comfyanonymous/ComfyUI), unzip it, and start it with `run_nvidia_gpu.bat`.
2. **Start it** and wait until its own window or web page opens. Leave it running while you make pictures.
3. **Open the editor**, choose a type, and press **Make a picture**. It finds ComfyUI by itself at `http://127.0.0.1:8188` (the usual address) and `http://127.0.0.1:8000` (the desktop app).
4. **Choose a model.** If you have none, press **Download Anima** in the editor. It fetches Anima Turbo, a small anime model, and its two helper files (5.6 GB) and puts them in the right folders.
5. **For transparent backgrounds**, press **Download BiRefNet** (0.44 GB) when the editor offers it. Keychains, cutouts, floor stickers and capsule toys use it.
6. **Describe the picture**, for example `1girl, witch, red cloak, holding a lantern, night forest, smile`, and press the button.

### Use your own models

The list shows the Stable Diffusion 1.5, SDXL (also Illustrious, NoobAI and Pony) and Anima models that ComfyUI has. Put files into these folders inside ComfyUI's `models` folder, then open **Make a picture** again:

| File | Folder |
|---|---|
| Stable Diffusion 1.5 and SDXL models | `checkpoints` |
| LoRAs | `loras` |
| `anima-turbo-v1.2.safetensors` or another Anima model | `diffusion_models` |
| `qwen_3_06b_base.safetensors` (for Anima) | `text_encoders` |
| `qwen_image_vae.safetensors` (for Anima) | `vae` |
| `birefnet.safetensors` (removes backgrounds) | `background_removal` |

### If it does not work

- **"ComfyUI is not running"**: start ComfyUI, wait until it has opened, and press "Try again".
- **It runs, but is not found**: look at the address of ComfyUI's web page, or in its settings, and type it in under "Address of ComfyUI", for example `http://127.0.0.1:8188`. Then press "Connect".
- **ComfyUI is on another computer**: start it there with `--listen`, and type in that computer's address, for example `http://192.168.1.20:8188`. Only do this in a network you trust. The editor cannot download models to another computer, so put them there yourself.
- **Your model is not in the list**: check its folder in the table above, and restart ComfyUI. Other kinds, such as Flux, only work with your own workflow, see below.
- **"This needs a newer ComfyUI"**: update ComfyUI. Removing backgrounds needs its RemoveBackground node.
- **It runs out of memory or is very slow**: the game and ComfyUI share the graphics card. Close the game and use `Custom Item Maker.exe`.

### Good to know about pictures

- For keychains, cutouts, floor stickers and capsule toys the background is made transparent. **Remove background** does the same with a picture you already have.
- Each picture is made for the item you are working on and finished in exactly its shape. The window tells you the size. A spine is so narrow that a wider picture is drawn, and you choose which part of it shows.
- You only see the pictures made for the kind of item and side you are filling. They are kept in `Generated` in the mod's folder.
- The bin on a picture, or **Delete all**, deletes them from your computer for good, after asking. Items that already use a picture keep their own copy. ComfyUI may keep a temporary copy until it is restarted.
- A **style** gives all your pictures the same look. Choose a ready-made one, or press "New style" and describe your own. It can include a LoRA from ComfyUI, made for the kind of model you use. The chosen style is used for every picture, in both editors, until you change it.
- "More settings" has the words that are always added or kept out, the steps and the guidance. Left empty, they suit the model.
- To use any other kind of model, build a workflow for it in ComfyUI, save it with **Export (API)** and choose it under "Your own workflow". Write `%prompt%` where the description goes. `%negative%`, `%width%`, `%height%` and `%seed%` work too.
- The downloads come from Hugging Face ([Anima](https://huggingface.co/circlestone-labs/Anima), [BiRefNet](https://huggingface.co/Comfy-Org/BiRefNet)) and are checked before use. Anima's licence allows non-commercial use of the model, read it on its page. BiRefNet is under the MIT licence.
- Your settings are kept in `BepInEx/config/CustomItems.ComfyUI.json`.

## New versions

When the game or `Custom Item Maker.exe` starts, it asks GitHub for the number of the latest version. If yours is older, the game tells you once, and both editors show an **Update now** button.
Press it to download the new version from this mod's GitHub page and put it in place. It is used the next time you start the game. Your items, your own fonts and your settings stay as they are.
Nothing is downloaded or changed by itself. To switch this off, untick "Tell me about new versions" in either editor. Then it does not contact GitHub at all.

## The Custom tab

Everything custom is sold in **Order stock** on the shop PC, under the **Custom** tab next to the suppliers. It has four pages: goods and cards, decorations, floors and walls, and capsule toys.
The game's own tabs and apps only sell the game's own things. Nothing under Custom needs a shop level. Items with an "Available from day" are locked until that day.

## Add an item by hand

1. Copy `Items/example-starlight-courier` and rename the copy. If its `item.json` has an `id`, change that too.
2. Replace `cover.png` with your picture (PNG or JPG).
3. Edit `item.json`.
4. Open **Order stock** on the shop PC and press **Custom**, or restart the game. The item is there, in new and existing saves.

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

## Share items, and add items from others

**Export**, in both editors, packs one or more items into a zip file that you can upload or send. Tick what should go in and choose where to save it.
Your editable text and uncropped pictures stay out unless you tick the box for them. Only share pictures and models you are allowed to share.

**Import** adds items from a zip file or from a folder. A folder is searched with everything in it. You see what was found and choose what to add. The new items are under **Custom** at once.

- Several items stay together in a folder with the name of the pack.
- If you already have an item with the same ID, you choose: leave yours, replace it (the old one goes to the Recycle Bin), or keep both.
- **Items made with another program** are read as well as possible: a JSON file per item, or one with a list of items, that gives a title and names a picture. If something is missing, such as the type or the rating, the list says what was assumed. Check those items after adding them.
- Folders with only pictures are found too. They become manga, and are only added when you tick them.
- Capsule toys and card sets can only be imported when they were made for this mod.
- Only pictures, 3D models and item details are read. Programs and other files in a pack are ignored.
- Without the editor: unzip a pack made with Export into the `Items` folder.

## Folders and IDs

- Keep your items in as many folders inside `Items` as you like, as deep as you like, for example `Items/My series/Volumes/volume-1`. Every folder with an `item.json` is an item. The editors show which folder an item is in, and a duplicate is saved next to the first one.
- Saves know an item by its **ID**, not by its folder. You can see and change it in the editor under "Item ID". A new item gets one made from its title, and it stays the same when you change the title.
- **If you change the ID, saves see a new item**, and your shop loses what it has of the old one. Best choose it before you first sell the item.
- The folder is named after the title and follows it when you change the title. A folder you named yourself keeps its name.
- Items made before version 1.7.0 have no ID of their own yet, and use their folder name. **Save them once in the editor before you rename their folder.** Moving it to another folder is always fine.
- An ID can have small letters, digits, `-` and `_`. Capitals become small letters, and spaces and other signs become `-`.
- Two items cannot have the same ID, and `my-item` and `my_item` count as the same. If you copied a folder by hand, the editor marks both items. Give one of them another ID.
- To switch off everything in a folder, start its name with `_`.

## Files in an item folder

| File | Needed | What it is |
|---|---|---|
| `item.json` | yes | The item's details, see below |
| `cover.png` | yes | The front. It is cropped to the shape of the format. For decorations and keychains it is the picture itself, not cropped |
| `model.glb` | see text | Your own 3D model, for `figure_loose` and `prop`. Also `.vrm`, `.gltf`, `.obj`, `.stl` |
| `back.png`, `spine.png` | no | Back and spine art. Without them they are made from the cover |
| `pages/1.png, 2.png, ...` | no | Sample pages (manga, doujin, magazine) or screenshots (dvd, game) |
| `pages_en/` | no | English pages, if they differ from the Japanese ones in `pages` |
| `edit/` | no | Made by the editors: your text and the uncropped pictures. Without it the item works, but its text can no longer be changed |
| `skin.png` | no | A full square packaging sheet in the game's own layout. Replaces all the automatic art |

## Fields in item.json

| Field | Needed | What it does |
|---|---|---|
| `format` | yes | See the table of formats |
| `title`, `title_ja` | no | Names. Without a title the folder name is used |
| `circle` | no | The circle, author or maker |
| `heat` | no | Rating: 0 all ages, 1 mild, 2 ecchi, 3 18+, 4 hardcore, 5 extreme. Default 0 |
| `retail`, `wholesale` | no | List price and your cost in yen. Defaults come from format and heat |
| `from_day` | no | The day of the save it is sold from, for example `12`. Without it, it is there from the first day |
| `tags` | no | What customers look for. Tags the game already uses (romance, comedy, fantasy, scifi, idol, maid, ...) take part in its trends |
| `hype` | no | 0 to 1, how popular it starts out |
| `quality` | no | 0 to 100, default 50 |
| `appeal` | no | Per customer type, 0 to 1, e.g. `{"collector": 0.9, "tourist": 0.2}` |
| `series` | no | Give a product and a cutout the same series, and the cutout helps sell it nearby |
| `height` | no | Height in metres, for decorations and own 3D models. For a floor or wallpaper, the height of one picture before it repeats |
| `model_turn`, `model_tilt` | no | Turns or tips a 3D model, in degrees. Prizes with a model can have them too |
| `look` | no | Decorations: how much they add to the shop's look, 0 to 10. Not for floors and wallpapers |
| `model_from` | no | Use the model of one of the game's products of the same format, e.g. `"goods_file_yukemuri"` or `"fig3d_kimono"` |
| `id` | no | What saves know the item by, letters a to z, digits and dashes. Default is the folder name. **Changing it makes it a different item to your saves** |

## Formats

| `format` | Good cover size |
|---|---|
| `manga` | 1000 x 1422 |
| `doujin`, `magazine` | 1000 x 1412 |
| `goods` | 800 x 1200 |
| `keychain` | Any shape, PNG with a transparent background, 1000 or more on the longer side |
| `dvd` | 1000 x 1407 |
| `game` | 1050 x 1500 |
| `tapestry` | 1030 x 1456 |
| `dakimakura` | 1000 x 2400, keep the subject central |
| `figure` (boxed) | 1000 x 1455 |
| `figure_loose` | 900 x 1500 |

The game's own rules for ratings still apply: heat 3 needs the 2F 18+ floor, heat 4 and 5 the back room.
A format also needs a shelf that takes it.

## Keychains

A `keychain` is an acrylic charm made from `cover.png`, in the same kind of pack as the game's own keychains.

- The charm is cut along the edge of the picture, with a thin white border and a margin of clear acrylic. Empty space around the picture does not matter.
- The hole for the ring is placed by itself, near the middle at the top.
- See-through gaps inside the picture stay clear. Loose parts, like a floating heart, are held by the acrylic. Parts very far from the rest are left out.
- The card shows `title_ja`, or `title` if there is none, in the picture's main colour.
- A picture without a transparent background becomes a rectangle.

## Capsule toys

A `gacha` item is a series of prizes for the capsule machines. Order it under **Custom**, **Capsule toys**, open the carton and load a machine.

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

| `kind` | What is in the capsules | Pictures |
|---|---|---|
| `keychain` | Acrylic keychains | PNG with a transparent background |
| `strap` | Phone straps | PNG with a transparent background |
| `acst` | Acrylic stands | PNG with a transparent background |
| `badge` | Can badges | Any, the middle is used |
| `minifig` | Small figures | A 3D model for each. A prize with only a picture becomes an acrylic stand |

- The pictures are `prizes/1.png`, `prizes/2.png` and so on, the models `prizes/1.glb` and so on.
- `price` is one turn: 200, 300, 400 or 500. You pay half of it per capsule.
- `header.png` (1024 x 1024) is the card in the machine's window. Without it the first prize is shown. The editor draws one.
- A `secret` prize is rarer and not shown. `weight` sets the odds of a prize by hand, compared with the others.
- Straps, keychains and stands are cut in one piece, so parts that do not touch the rest are left out.
- Keep a prize's `no` once you have used it: your save knows it by that number.

## Card sets

A `card_set` item is a set for YOIBANA, the card game. Its booster packs and boxes are under **Custom** from the first day, or from the day you choose.
You can sell them or open them. The cards go in the binder, sell as singles and work in decks and duels.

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

| Field of a card | What it does |
|---|---|
| `no` | 1 to 999. Its picture is `cards/<no>.png` or `.jpg`, 756 x 1056. Keep it once you have used it |
| `name`, `name_ja` | Names |
| `rarity` | `C`, `UC`, `R`, `SR`, `UR` or `SEC` |
| `element` | `moon`, `ember`, `tide`, `thorn` or `shade` |
| `cost`, `attack`, `health` | For duels. Without them they come from the rarity |
| `flavor`, `flavor_ja` | Text for the card |
| `value`, `foil_value` | What a single is worth in yen. Without them they come from the rarity |

- A set needs at least 5 cards, because a pack holds 5. A deck is 20 cards, with at most two of each, and one of each `UR` and `SEC`.
- `retail` is one pack. A box holds 20 packs.
- By hand, the mod shows your pictures as they are. The editor draws the frame, name and numbers onto them. Tick "My pictures are finished cards" if they already have that.
- `pack.png` (832 x 1324) and `box.png` (1580 x 960) are the fronts of the pack and the box. Without them a card is used. The editor draws them.
- If a set has no cards of a rarity, the next lower one takes its place in the packs.
- Every rarity but `SEC` also comes as a foil.
- The game counts all card packs as at least mild (heat 1).

## Decorations

These are sold under **Custom**, **Decorations**. `retail` is their price.

| `format` | What it is | Usual height | Price |
|---|---|---|---|
| `poster_framed` | Framed poster on a wall | 0.77 m | 2400 |
| `poster` | Poster taped to a wall | 0.77 m | 800 |
| `poster_hanging` | Two-sided poster from the ceiling | 0.65 m | 1800 |
| `cutout` | Cardboard cutout on a base | 1.70 m | 12000 |
| `floor_sticker` | Sticker on the floor | 0.60 m | 600 |
| `prop` | Your own 3D model on the floor | 0.80 m | 9000 |
| `floor` | The floor of a whole room | 1.00 m | 20000 |
| `wallpaper` | All walls of a room | 1.00 m | 15000 |

Cutouts and floor stickers are cut along the edge of a PNG with a see-through background. Separate small
pieces are dropped. Heat 2 and up only goes in 18+ areas. For a `prop`, `cover.png` is just its picture in the store.

## Floors and wallpapers

- `cover.png` repeats over the whole floor or all walls. A seamless texture works best, because then no edges show.
- `height` is how tall one picture is in the shop, up to 4 metres. The width follows from the picture's shape. Walls are about 2.75 m high, so a wallpaper with a height of 2.75 goes from the floor to the ceiling. On the 1F, posters cover the top 50 cm.
- Buy them in **Order stock > Custom > Floors and walls**. Choose the room, then floor or walls. You pay once, use it in every room you have, and can switch back for free.
- The ones you bought are also in the game's own **Interior** app.

## 3D models

- **GLB** is best. VRM, glTF, OBJ (with its .mtl and textures next to it) and STL work too.
- FBX, BLEND, PMX and others: open them in Blender and export as GLB, without compression.
- **Choose the front:** turn the model in the preview until you see its front, then press "This side is the front". That side faces the customer. The Turn slider is for fine changes, and "Tip it over" is for models that lie down.
- Models are shown in the pose they were saved in. There is no animation.
- The colour texture is used, and the normal map unless the material is see-through. Glass and glow are not. Textures must be PNG or JPG.
- Figures can be up to 0.4 m high and 0.3 m wide, props 2.3 m high. Larger models are made smaller.

## Good to know

- To switch an item off, press "Switch off" in the editor, or start its folder name with `_`.
- If you delete an item, its shelved copies are gone the next time you load, and any boxes of it stay behind as useless boxes. Sell or bin them first. The rest of the save is fine.
- `figure_loose` without `model_from` or a model file is a flat stand-up of your cover.
- If you delete a capsule series, machines that hold it stand still until you load another series, and its cartons stay behind as useless boxes. If you delete a card set, its packs, boxes and cards are gone.
- If you delete a decoration, the ones in your shop are gone the next time you load.
- If you delete a floor or wallpaper, the rooms that had it get the shop's own look back the next time you load. If you add it again later, you have to buy it again.
- With the mosaic setting on, the game shows pages of heat 2+ items only if there is a `1_mosaic.png` next to `1.png`.
- If an item does not appear, `BepInEx/LogOutput.log` says why (search for "Custom Items").
- The source is in `source`. `build.bat` rebuilds it with the .NET SDK.
- To run the game without mods, rename `winhttp.dll` in the game folder.

## Build it yourself

You need the .NET SDK and the game with BepInEx installed. The code has to be in `BepInEx/plugins/CustomItems` in the game folder,
because it is built against the game's own files, which are not included here. Then run `source/build.bat` for the mod
and `source/ItemMaker/build.bat` for Custom Item Maker.

The fonts in `Fonts` are under the SIL Open Font License, see `Fonts/LICENSES.txt`.

This is an unofficial fan-made mod, not connected to the makers of the game.
