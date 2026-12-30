# Generating Pictures with ComfyUI

Both editors include an optional **Make a picture** button powered by a local [ComfyUI](https://www.comfy.org/download) installation on your computer. It works for covers, spines, backs, pages, decorations, capsule toys, cards, backgrounds, and **Text and layout** elements. Everything else in the mod works fine without ComfyUI.

- [Set up ComfyUI](#set-up-comfyui)
- [Choose a pose](#choose-a-pose)
- [Paint your text](#paint-your-text)
- [Keep characters and scenes the same](#keep-characters-and-scenes-the-same)
- [Characters and series](#characters-and-series)
- [Share a series](#share-a-series)
- [Use your own models](#use-your-own-models)
- [Let your workflow follow a picture](#let-your-workflow-follow-a-picture)
- [Troubleshooting](#troubleshooting)
- [Good to know](#good-to-know)

## Set up ComfyUI

A graphics card with **6 GB VRAM or more** is recommended. Skip step 1 if ComfyUI is already installed.

1. **Install ComfyUI** from [comfy.org/download](https://www.comfy.org/download) and follow the installer. For the Windows portable build, grab it from [ComfyUI's GitHub page](https://github.com/comfyanonymous/ComfyUI), unzip it, and launch `run_nvidia_gpu.bat`.
2. **Start ComfyUI** and wait until its window or web page opens. Keep it running while generating pictures.
3. **Open the editor**, choose an item type, and press **Make a picture**. It automatically checks `http://127.0.0.1:8188` (standard) and `http://127.0.0.1:8000` (desktop app).
4. **Choose a model.** If you have none yet, press **Download Anima** to download Anima Turbo (a small anime model) plus its two helper files (5.6 GB total) into the correct folders.
5. **For transparent backgrounds**, press **Download BiRefNet** (0.44 GB) when offered. Keychains, cutouts, floor stickers, and capsule toys use it.
6. **Describe your picture** — for example, `1girl, witch, red cloak, holding a lantern, night forest, smile` — and generate.

## Choose a pose

Under **Pose** you can control how a character stands or sits. This works with **Anima** and with **SDXL** models (including Illustrious, NoobAI, and Pony).

1. The first time, press **Download it** when offered: **8 MB** for Anima (requires an up-to-date ComfyUI) or **2.5 GB** for SDXL models.
2. Press **Find poses online** to open a [pose gallery](https://ai-pose-depth-gallery.pages.dev/) by ギア (@giaaibusi). It is in Japanese and **also contains 18+ poses**. Open a pose and press its download button.
3. Press **Use my own pose** and select the downloaded file (or drag and drop it onto the desktop editor window).
4. **Describe the pose in your prompt too** (e.g. `sitting`, `waving`). This helps significantly, especially with Anima.

Tips and notes:

- Use **Closely** if the result ignores the pose, or **Loosely** if faces or colours suffer.
- On tall, narrow items (like a dakimakura or spine), wide arm/leg poses may be cropped at the sides — standing poses fit best.
- Pose images must be depth maps (greyscale, light figure on a dark background). [PoseMy.Art](https://posemy.art/) can create them too.
- Added poses stay in the mod's `Poses` folder on your PC and are never included in items or exports.
- The gallery author allows using poses one at a time for your own images, not redistributing them or bulk-downloading them — which is why none are bundled with this mod.

## Paint your text

Titles and sound effects can be rendered out of fire, ice, candy, gold, neon, and more. In **Text and layout** or on a manga page, add a text layer, choose a font, and press **Paint this text**. Pick a preset look or describe your own (e.g. `autumn leaves, orange and red`), generate a few options, and pick your favorite.

- The letters keep the font's exact shape, so spelling stays accurate — including Japanese. Thick fonts and short text work best.
- Backgrounds are transparent, and painted text can be moved, resized, and rotated like any image.
- Use **Paint it again** to regenerate or **Back to plain text** to revert and edit the wording.
- Uses the same helper file as poses (**8 MB** for Anima, **2.5 GB** for SDXL), which the editor offers to download if missing. Custom workflows cannot paint text.

## Keep characters and scenes the same

### Characters

To keep someone consistent across manga pages, save them once under **Characters** with a name, appearance description, and reference picture. Select them whenever they appear (up to **three** at once) and only describe what they are doing.

- **The text description does the work.** There is a box each for who they are, hair, eyes and face, body, and clothes, plus **Anything else**. Include every detail that shouldn't change. The picture is for you to recognise them — the models in the list do not see it, but [a workflow of your own can follow it](#let-your-workflow-follow-a-picture). Small details may still vary, so generate a few and pick the best.
- With two or three characters in one frame, models may mix up their traits. Putting them in separate panels is more reliable.

### Scenes

Save recurring locations under **Scene** the same way. Here **the picture itself counts**: new generations start from it to keep the room consistent.

- **Closely** keeps the room exact and makes characters smaller (great for establishing panels).
- **Loosely** gives characters more room.
- **Choose the part** selects which crop of the scene to show so every panel doesn't share the same camera angle. A picture without people works best as the base.

## Characters and series

**Characters and series**, at the bottom left in both editors, is where you look after your characters and scenes without making an item. It works without ComfyUI too; only **Make a picture** and **Make a sheet** need it.

- **Outfits:** a character can have other outfits, such as a uniform or winter clothes. An outfit takes the place of the usual clothes, so keep clothes out of the other boxes. The picture maker then asks what they wear.
- **Personality and story:** a note for you. The model does not read it.
- **Make a picture** draws a character or scene from what you wrote. Pick the one you like, and it becomes their picture. For a character, choose **Portrait** or **Full body** (a taller picture).
- **Make a sheet** draws a character from the front, the side, and the back in one wide picture and keeps it with them. Models do not always get all three views right, so make a few. **Choose a sheet** uses one you already have.
- **Series:** keeps together what belongs to one story — its characters, scenes, style, and what it is about. A character can be in several series, or in none.
- **In the picture maker,** choose the **Series** to show only its characters and scenes and to select its style. Characters and scenes you make there join the series. It stays chosen until you change it.
- **Copy the whole description** in the picture maker copies everything the model is told: your words, the characters, the scene, and the style.

A saved series also makes new items:

- **Next volume** opens a new item after the last volume. It counts the number in the title up and takes over the type, circle, rating, tags, prices, and folder. Without a volume yet, the button says **First volume**.
- **Volumes and products** lists every item that has the name of the series in its **Series** box. Click one to open it. If you rename the series, its older items stay in the list.
- **Put a character on something:** each character has buttons for a poster, cutout, keychain, tapestry, dakimakura, clear file, mouse pad, boxed figure, and floor sticker. Each opens a new item with the name filled in and the character already chosen for its picture. Nothing is kept until you save the item.

Characters from versions before 1.11.0 are still there. Everything about how they look is in **Anything else**; move the clothes to **Usual clothes** before you add outfits.

Characters, scenes, and series stay in `Characters`, `Scenes`, and `Series` inside the mod's folder on your PC and are never included in items or exports. They only leave your PC when you share a series yourself.

## Share a series

Open the series under **Characters and series** and press **Save as a file** at the bottom. You get one `.zip` with the series, its characters with their outfits and sheets, its scenes, all their pictures, and its style. Anyone who has the mod in version 1.11.0 or newer can add it.

- **Adding one from somebody else:** press **Open a series file**. You see everything in it first, and nothing is added until you press **Add series**.
- **Names you already use:** choose **Use mine** or **Keep both**. Your own characters and scenes are never replaced. If you already have a series with the same name, it gets the new ones.
- **Private notes:** what the series is about, and the personality and story of its characters, stay out unless you tick the box.
- **Hidden workflow data:** ComfyUI writes its workflow into the pictures it makes. That is taken out of the pictures in the file.
- **LoRAs** are not included. The editor tells you the name, so others can get it themselves.
- **Items** are not in the file. Share them with [Export](shop-and-sharing.md#exporting--importing-items).
- Only share characters and pictures you have permission to share.

## Use your own models

The model picker lists Stable Diffusion 1.5, SDXL (including Illustrious, NoobAI, and Pony), and Anima models found in ComfyUI. Place files in these subfolders inside ComfyUI's `models` directory, then reopen **Make a picture**:

| File | ComfyUI `models/` subfolder |
|---|---|
| Stable Diffusion 1.5 and SDXL models | `checkpoints` |
| LoRAs | `loras` |
| `anima-turbo-v1.2.safetensors` or another Anima model | `diffusion_models` |
| `qwen_3_06b_base.safetensors` (for Anima) | `text_encoders` |
| `qwen_image_vae.safetensors` (for Anima) | `vae` |
| `birefnet.safetensors` (background removal) | `background_removal` |
| `anima-lllite-depth-1.safetensors` (poses with Anima) | `model_patches` |
| `diffusers_xl_depth_full.safetensors` or other SDXL depth ControlNet (poses) | `controlnet` |

## Let your workflow follow a picture

Some models can draw a person from a picture. If you have such a workflow in ComfyUI, the editors can put the picture of your character into it:

1. In ComfyUI, double-click the title of the **Load Image** node that takes the person, and name it `Character`. Name it `Sheet` to get the character sheet instead.
2. Write `%prompt%` where the description goes, and save the workflow with **Export (API)**.
3. Select the file under **Your own workflow**, then choose a character who has a picture.

- For two or three people, name the nodes `Character 1`, `Character 2`, and `Character 3`, in the order you click them. If you choose fewer people, the last one is used again.
- Without a sheet, `Sheet` gets the picture, and the other way round.
- Such a workflow always needs a character with a picture. Keep another one for everything else.

## Troubleshooting

- **"ComfyUI is not running":** start ComfyUI, wait for it to finish opening, and press **Try again**.
- **Running, but not detected:** check the address in ComfyUI's browser window or settings, enter it under **Address of ComfyUI** (e.g. `http://127.0.0.1:8188`), and press **Connect**.
- **ComfyUI on another computer:** start it there with `--listen` and enter that machine's address (e.g. `http://192.168.1.20:8188`). Only do this on a trusted network. Model downloads cannot be sent to another computer, so install them there manually.
- **Model missing from the list:** verify its subfolder from the table above and restart ComfyUI. Other architectures (like Flux) require a custom workflow (see below).
- **"This needs a newer ComfyUI":** update ComfyUI. Background removal requires its `RemoveBackground` node.
- **Out of memory or very slow:** the game and ComfyUI share your GPU. Close the game and use `Custom Item Maker.exe` instead.

## Good to know

- **Transparency:** keychains, cutouts, floor stickers, and capsule toys automatically get transparent backgrounds. **Remove background** does the same for images you already have.
- **Aspect ratios:** every image is generated and finished to match the item slot's exact shape (shown in the window). Spines are narrow, so a wider picture is generated and you pick the crop.
- **Storage:** generated images are filtered by item type and side, and stored in `Generated` inside the mod's folder. The bin icon (or **Delete all**) permanently deletes them after confirmation; items already using an image keep their own copy. ComfyUI may retain a temporary copy until restarted.
- **Styles:** apply a consistent look across every picture in both editors using a built-in style or **New style** (including optional LoRAs matching your model family).
- **More settings:** set global positive/negative prompt additions, steps, and guidance (leave blank for model defaults).
- **Custom workflows:** to use another model type, build a workflow in ComfyUI, save it via **Export (API)**, and select it under **Your own workflow**. Supported placeholders: `%prompt%`, `%negative%`, `%width%`, `%height%`, `%seed%`.
- **Downloads & licences:** models come from Hugging Face ([Anima](https://huggingface.co/circlestone-labs/Anima), [BiRefNet](https://huggingface.co/Comfy-Org/BiRefNet)) and are verified before use. Anima's licence is non-commercial (see its page); BiRefNet is MIT-licensed.
- **Config file:** settings are stored in `BepInEx/config/CustomItems.ComfyUI.json`.
