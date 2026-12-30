# Item Maker Guide

The **Item Maker** lets you create and edit items right inside the game on the shop PC, or with the optional Windows desktop app `Custom Item Maker.exe`. Both editors work on the same `Items` folder.

- [Creating & editing items](#creating--editing-items)
- [Text, layout & cropping](#text-layout--cropping)
- [Manga pages](#manga-pages)
- [Black & white mode](#black--white-mode)
- [Reading your book](#reading-your-book)
- [Characters and series](#characters-and-series)

## Creating & editing items

Open **Item Maker** on the shop PC, pick a type, add a picture or 3D model and a title, and press **Save**. The item appears immediately under **Order stock → Custom** without restarting the game.

- **Keychains:** only need a PNG with a transparent background — the 3D charm is cut out automatically.
- **Capsule toys & card sets:** add all your pictures in one go. The machine header card, card frames, booster pack, and box are drawn for you.
- **Managing existing items:** open, edit, switch off/on, duplicate, and delete items you already have.
- **When changes apply:** edits show on newly ordered stock right away. Copies already on shelves may keep their old look until you reload your save. Storage rack labels update immediately on save.
- **Pricing & shelf tags:** an item's shelf price tag starts at its list price and follows list price changes. Prices set with the price gun stay until you change the list price again.
- **Available from day:** hides an item as locked in the store (with the unlock day shown) until that day of your save. Customers will not ask for it before then. Leave it empty to sell from day 1. Works for every item type.
- **Picture formats:** PNG, JPG, WebP, BMP, GIF, and TIFF. WebP pages and [moving screenshots](item-reference.md#moving-screenshots) of DVDs and PC games are saved as they are, unless you change them. Everything else that is not PNG or JPG is saved as PNG. AVIF cannot be read.
- **Drafts & shortcuts:** leaving the in-game app without saving keeps your edits until you quit the game. Press `Ctrl+S` to save and `Ctrl+N` to start a new item.

### Desktop editor (`Custom Item Maker.exe`)

If you downloaded a package that includes `Custom Item Maker.exe`, you'll find it next to `DoujinShopSimulator.exe`. It offers the same editor as a standalone Windows app, plus drag-and-drop file support. Anything you save there while the game is running loads the next time you click the **Custom** tab.

> [!NOTE]
> A few advanced fields can only be set by hand in `item.json` / item folders, and both editors preserve them: `pages_en`, `skin.png`, `print_run`, and the exact prize odds and card values of a series. See the [Item Reference](item-reference.md).

## Text, layout & cropping

Press **Edit cover, back and spine** in the game (**Edit pictures** or **Edit picture** for items without a spine), or **Text and layout** under any picture in the desktop program, to design a cover, spine, back, capsule toy header, or card.

- **Ready-made layouts:** one-click templates (*Action manga*, *Romance*, *Comedy*, *Dark tale*, *Magazine*, *Retro game*, *Simple*) that fill in your title, number, and circle — including matching spine and back art. Every piece can be adjusted afterwards.
- **Stickers from this item:** drop the item's own artwork onto the canvas (e.g. prizes on a machine card, cards on a pack, or the cover on a back). Stickers get a white outline you can toggle off. **All in a row** places up to 8 non-secret prizes at once. Stickers are copies, so re-add one if you later change its source picture.
- **Elements & controls:** add text, pictures, boxes, circles, bursts, speech bubbles, and barcodes. Drag to move, pull corners to resize, and drag the round handle to rotate. Text supports outlines, vertical spine text, and Japanese columns.
- **Editable layers:** your text stays editable when you reopen the item. If you overwrite the finished PNG manually outside the editor, the mod uses your file and discards the saved text layers.
- **Crop & enlarge:** **Crop** lets you frame the visible area (drag the frame, scroll to zoom) while keeping the full original image so you can re-crop anytime. **Enlarge** (or the magnifier on generated pictures) opens a zoomable, pannable view. In the in-game Item Maker, [moving screenshots](item-reference.md#moving-screenshots) of DVDs and PC games play when you click them to see them large.

### Fonts

The mod ships with **11 fonts** (including *Dela Gothic One*, *Rounded M+*, and *Yusei Magic*, which match the game's lettering) plus styles suited for action, romance, comedy, horror, and retro covers. Press **Add a font** to import your own `.ttf`, `.otf`, or `.ttc` file — it is copied into the mod's `Fonts` folder.

## Manga pages

For manga, doujinshi, and magazines, two buttons appear above the page list:

- **New manga page:** creates a paneled page. Pick a layout, then choose **Choose pictures** or **Make pictures** to fill panels in right-to-left reading order. Click any panel to swap its picture, pan/zoom what shows, or split it in two (straight or slanted).
- **Picture across two pages:** creates a two-page spread spanning the open book (with optional panels). Keep faces and text away from the dashed fold line.

On both single pages and spreads you can add:

- **Speech bubbles**, thought bubbles, shouts, whispers, and caption boxes (click to type; drag the red dot to move the tail)
- **Sound effects** in English or Japanese
- **Focus and speed lines**

Use the pencil icon under a page to edit it later, or to add bubbles and sound effects to existing pages. To move a page, use the arrows, or drag it to another place in the in-game Item Maker.

### Custom layouts & sound effects

- **Layouts:** add, move, resize, and split panels however you like, then click **Save this layout**. Saved files live in `Manga/Layouts` in the mod's folder.
- **Sound effects:** click **Make your own** (or style any text with a font, colours, and slant) and press **Save as a sound effect**. Saved files live in `Manga/Sounds`.

Both appear in the picker for every page. To share a layout or sound effect, just send that file and have the other person drop it into the same folder.

### Spread placement

Page 1 sits beside the title page; after that, pages 2–3 face each other, then 4–5, and so on. If a two-page spread lands on the wrong side of the fold, the editor warns you and offers a one-click button to insert an empty page before it.

## Black & white mode

Panels, pages, and covers can be styled like printed manga: **Manga dots**, **Light dots**, **Soft grey**, or **Only ink**. Apply it to a single panel or sticker, all pictures on a page, or the entire book (above the page list).

Speech bubbles and text keep their colours. Your original colour images are preserved, so **In colour** restores them at any time.

## Reading your book

Click **Read the book** above the page list to preview it open just like in the game: cover, title page, two-page spreads from right to left, and back cover. Navigate with the buttons or arrow keys, and scroll to zoom in.

## Characters and series

**Characters and series**, at the bottom left in both editors, keeps the characters, scenes, and style of a story together, and makes new items from them: the **Next volume** of a series, or a poster, keychain, or other product with one of its characters. See [Characters and series](comfyui.md#characters-and-series) and [Share a series](comfyui.md#share-a-series) in the ComfyUI guide. Everything except drawing the pictures works without ComfyUI.
