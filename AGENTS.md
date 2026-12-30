# Custom Items for Doujin Shop Simulator: guidance for coding agents

This file is loaded automatically by coding agents that follow the `AGENTS.md` standard. Read it before making changes.

## What this repo is

An unofficial BepInEx 5 mod for *Doujin Shop Simulator* that lets players add custom products, decorations, floors, wallpapers, capsule toys (`gacha`), and **YOIBANA** card sets (`card_set`), with both an in-game **Item Maker** and an optional Windows desktop app (`Custom Item Maker.exe`).

**When you pick up work:** check [changelog.md](changelog.md) for the latest state, [backlog.md](backlog.md) for open work, and the relevant guide under `docs/`.

## Repo structure

- `source/` - the BepInEx mod (`CustomItems.csproj`, compiled to `CustomItems.dll` against the game's `Managed/` assemblies and BepInEx DLLs, which are not included in the repo).
- `source/InGame/` - the in-game Item Maker UI and Windows compatibility shims (`Kit.cs`, `Windows.cs`, `Maker*.cs`).
- `source/ItemMaker/` - the standalone Windows WPF editor (`Custom Item Maker.exe`, built with `source/ItemMaker/build.bat`) plus shared modules compiled into the mod (`Model.cs`, `Sets.cs`, `Shapes.cs`, `Facts.cs`, `Comfy.cs`, `Stories.cs`, `StoryPack.cs`, `Fonts.cs`, `Artwork.cs`, `Manga.cs`, `Tones.cs`, `WebP.cs`, `Reader.cs`, `Events.cs`, `Songs.cs`, `Words.cs`, `Updates.cs`, `Share.cs`).
- `source/Restart/` - a small BepInEx patcher (`CustomItems.Restart.dll`) that keeps mods loaded when the game restarts itself after a crash. It is embedded in `CustomItems.dll`, which puts it in `BepInEx/patchers`.
- `source/shared/` - shared 3D model, decoration, and charm helpers (`ModelFile.cs`, `Decor.cs`, `Charm.cs`).
- `Fonts/` - bundled fonts (SIL Open Font License, see `Fonts/LICENSES.txt`).
- `Items/example-starlight-courier/` - the single tracked example item.
- `docs/` - detailed user and reference documentation (`item-maker.md`, `comfyui.md`, `shop-and-sharing.md`, `item-reference.md`).
- `README.md`, `backlog.md`, `changelog.md` - overview/install, open ideas/fixes, and the history of commits and releases.

## Non-negotiable rules

- **An update never breaks existing items or saves:** an item, exported zip or save made with an earlier version keeps working.
  - A field in `item.json` is never removed or given a new meaning unless the code still reads the old form.
  - The ID of a saved item changes only when the user changes it, and the `no` of a saved prize or card never changes. How an ID is made from `id` or the folder name stays as it is.
  - A copy, and an imported item kept beside an existing one, are new items and get a new ID.
- **An item field is changed everywhere in the same round:**
  - where the mod reads it (`source/Plugin.cs`, `Gacha.cs`, `Cards.cs`, `Decoration.cs`, `Surface.cs`, `Live.cs`),
  - `source/ItemMaker/Model.cs`: `Load`, `ToJson`, and the `Known` list (or `mine` for a prize or card field), otherwise the old value is written back over the new one,
  - the in-game editor (`source/InGame/Maker*.cs`) and the desktop editor (`source/ItemMaker/MainWindow.cs`, `Entries.cs`, `ui.xaml`),
  - `docs/item-reference.md`.
  - If an editor does not support the field yet, it must still keep it on save, and the gap goes in the backlog.

## Verification

Report results honestly. Never claim a build or runtime check passed if it was not run.

- **Docs-only (`.md`) changes:** run mechanical checks on the changed docs:
  - verify every local file link and `#anchor` resolves to an existing file/heading,
  - check markdown formatting and consistency across `README.md` and `docs/`,
  - confirm no unintended deletions of existing user-facing information.
- **Code changes (`source/`):**
  - `CustomItems.dll` builds on Windows and Linux with the .NET SDK:
    - On Windows, inside the game's `BepInEx/plugins/CustomItems` folder: `source/build.bat`.
    - Anywhere else: `dotnet build source/CustomItems.csproj -c Release -o "<output folder>" "-p:GameDir=<game folder>/" --disable-build-servers`. The game folder holds `DoujinShopSimulator_Data/Managed` and `BepInEx/core`, and the path must end with a slash.
    - Build into a folder the user has named or a temporary folder under the Git-ignored `obj/`, never into the game folder unasked.
  - `Custom Item Maker.exe` (`source/ItemMaker/build.bat`) needs Windows with the .NET SDK and .NET Framework 4 (WPF).
  - If `dotnet` is missing in a sandboxed editor, look for it on the host (Flatpak: `flatpak-spawn --host`). Where something cannot be built, state clearly that it was not, and check syntax/types/call sites carefully by reading the code.
  - After a change to the UI or to what happens in the game, list short steps to try in the game, and say plainly that they have not been tried, unless they were.
  - When changing shared files in `source/ItemMaker/` or `source/shared/`, check compatibility with **both** the WPF desktop app and the mod's in-game shims (`source/InGame/Windows.cs`).
- **Close what you start:** stop any game, ComfyUI server, build server or other program you started for a check, and confirm that it is gone. Never stop one the user started.
- **Keep docs in sync:** when changing item fields, formats, UI labels, install steps, or release packaging (such as `docs/` in `source/ItemMaker/Updates.cs`), update the matching doc in the same round.

## Workflow: commit and push

Committing and pushing are **always done manually by the user** (for example, via GitHub Desktop). The agent prepares and reviews; it never runs `git commit`, `git push`, `git tag`, or creates releases itself.

- Keep backlog items unchecked while the work is still going on. The agent marks finished items `[x]` during the «commit» round, before proposing the commit message, so that the backlog is part of the same commit.
- **Every new or rewritten backlog item ends with a `Done when:` line**, as its last sub-bullet:
  - Each condition says what a person does and what they then see. «Works» is not a condition. Where nothing shows on screen, it names what can be measured or read, such as a time or a line in the log.
  - An item that investigates or evaluates is done when its conclusion stands under it in the backlog: the items that follow from it, or the reason nothing does.
  - An item is about one commit of work. If its `Done when:` grows past a handful of conditions, the item is split.
  - An item is written for a reader who has never seen it: whole sentences in plain words, what the code does today, naming the files, and what must come first, if anything.
  - Conditions that are seen in the game are also the steps to try there (see Verification), and the report says which of them were tried.

- **«commit» closes a work round:**
  1. Add a new entry at the top of [changelog.md](changelog.md): `## <commit title> - <YYYY-MM-DD>`, with the title of the commit to be proposed and today's date, and beneath it bullets with what was done in this round.
     - Every commit has its own entry. A committed entry gets no new bullets, and several commits never share a heading.
     - If the top entry is not committed yet (`git diff HEAD -- changelog.md` shows it), this round belongs to the same commit: add to that entry and adjust its heading, instead of adding a second one.
     - A merged release of the original mod gets one entry per version, `## [<version>] - <release date>`, at the place of the merge commit, with a first bullet that names the merge commit.
  2. Update [backlog.md](backlog.md): mark completed tasks `[x]`, and adjust tasks that were narrowed or newly uncovered.
  3. Run verification matching the diff (see Verification above).
  4. Propose a commit message (title in a code block, optional description in a separate block only when needed). The title is the heading of the new changelog entry, word for word. If one changes, change the other. Never include attribution lines such as `Co-Authored-By`. No git commands.

- **«push» triggers push preparation:**
  1. Review the full diff against the rules in this file.
     - For code changes, run an independent review with a fresh agent when available and fix real findings before proposing the final message.
     - For docs-only changes, run the mechanical checks instead.
  2. Confirm [changelog.md](changelog.md) and [backlog.md](backlog.md) reflect everything in the push: every commit in it (`git log`) has its own entry with the same title, and a heading that differs is corrected. Flag any local files that should stay out of an upstream PR (for example, keep PRs small and focused).
  3. Report verification results honestly (including anything that could not be built or tested in this environment).
  4. Propose a final commit message if anything remains uncommitted. Never push yourself.

- **Manual commits and pushes at any time are normal:** they are never treated as a deviation. A commit made without a «commit» round gets its entry in the next round, at its place in the order.

## Working rules

- **Do not edit on questions or research requests:** if the user asks a question, requests an explanation, or asks to investigate/plan something, read only and reply in text without modifying files. Make edits only on a clear directive.
- **Stay inside the project folder:** never create, change or delete files outside this repository unless the user has given permission for that specific folder. Give the user the steps instead.
- **Stop after completing what was asked:** never start the next backlog item or refactor unasked. Report what changed and stop.
- **Preview rule text:** show new or changed rules for this file as a draft in the chat, and write them in only after approval.
- **Clean up after a change:** in the same round, remove code that the change left unused, and search `source/`, `docs/`, `README.md` and `backlog.md` for the old name or label. Unused code that was already there is reported, not removed.
- **A new or renamed source file is listed by hand:** add it to `source/ItemMaker/build.bat` if the desktop program uses it, and to the shared list in `source/CustomItems.csproj` if it is in `source/ItemMaker/` and the mod uses it.
- **A late result never overwrites a newer one on screen:** before showing the result of background or multi-frame work, check that the element or panel that asked for it is still open and has not asked again. Work that writes files (save, import, delete, duplicate, ComfyUI pictures) always runs to its end, also when its screen is closed.
- **No attribution in project docs:** write what was done in `changelog.md` and docs as plain, impersonal facts (not who requested, chose, or found it).
- **Keep code comments short and descriptive:** describe what the code does, not the history of a bug or fix.
- **Respect local/user data and upstream pointers:** do not touch user items in `Items/` (other than `example-starlight-courier`), do not commit generated files or binaries (`*.dll`, `*.exe`, `*.zip`, `Generated/`), and do not change the upstream release URLs in `source/ItemMaker/Updates.cs` unless explicitly asked.
- **Cross-platform awareness:** keep in mind that the mod runs under Windows/Mono inside Proton on Linux as well as on Windows. Avoid adding unnecessary main-thread I/O or Windows-only assumptions without considering the in-game shims.
