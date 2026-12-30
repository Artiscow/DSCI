# Custom Items for Doujin Shop Simulator: guidance for coding agents

This file is loaded automatically by coding agents that follow the `AGENTS.md` standard. Read it before making changes.

## What this repo is

An unofficial BepInEx 5 mod for *Doujin Shop Simulator* that lets players add custom products, decorations, floors, wallpapers, capsule toys (`gacha`), and **YOIBANA** card sets (`card_set`), with both an in-game **Item Maker** and an optional Windows desktop app (`Custom Item Maker.exe`).

**When you pick up work:** check [changelog.md](changelog.md) for the latest state, [backlog.md](backlog.md) for open work, and the relevant guide under `docs/`.

## Repo structure

- `source/` - the BepInEx mod (`CustomItems.csproj`, compiled to `CustomItems.dll` against the game's `Managed/` assemblies and BepInEx DLLs, which are not included in the repo).
- `source/InGame/` - the in-game Item Maker UI and Windows compatibility shims (`Kit.cs`, `Windows.cs`, `Maker*.cs`).
- `source/ItemMaker/` - the standalone Windows WPF editor (`Custom Item Maker.exe`, built with `source/ItemMaker/build.bat`) plus shared modules compiled into the mod (`Model.cs`, `Sets.cs`, `Shapes.cs`, `Facts.cs`, `Comfy.cs`, `Fonts.cs`, `Artwork.cs`, `Manga.cs`, `Tones.cs`, `Reader.cs`, `Events.cs`, `Songs.cs`, `Words.cs`, `Updates.cs`, `Share.cs`).
- `source/Restart/` - a small BepInEx patcher (`CustomItems.Restart.dll`) that keeps mods loaded when the game restarts itself after a crash. It is embedded in `CustomItems.dll`, which puts it in `BepInEx/patchers`.
- `source/shared/` - shared 3D model, decoration, and charm helpers (`ModelFile.cs`, `Decor.cs`, `Charm.cs`).
- `Fonts/` - bundled fonts (SIL Open Font License, see `Fonts/LICENSES.txt`).
- `Items/example-starlight-courier/` - the single tracked example item.
- `docs/` - detailed user and reference documentation (`item-maker.md`, `comfyui.md`, `shop-and-sharing.md`, `item-reference.md`).
- `README.md`, `backlog.md`, `changelog.md` - overview/install, open ideas/fixes, and release history.

## Verification

Report results honestly. Never claim a build or runtime check passed if it was not run.

- **Docs-only (`.md`) changes:** run mechanical checks on the changed docs:
  - verify every local file link and `#anchor` resolves to an existing file/heading,
  - check markdown formatting and consistency across `README.md` and `docs/`,
  - confirm no unintended deletions of existing user-facing information.
- **Code changes (`source/`):**
  - Building `CustomItems.dll` and `Custom Item Maker.exe` requires the .NET SDK on Windows inside the game's `BepInEx/plugins/CustomItems` folder (`source/build.bat` and `source/ItemMaker/build.bat`).
  - If the current environment does not have the game assemblies or WPF toolchain (for example, on Linux), state clearly that the build could not be executed and check syntax/types/call sites carefully by reading the code.
  - When changing shared files in `source/ItemMaker/` or `source/shared/`, check compatibility with **both** the WPF desktop app and the mod's in-game shims (`source/InGame/Windows.cs`).
- **Keep docs in sync:** when changing item fields, formats, UI labels, install steps, or release packaging (such as `docs/` in `source/ItemMaker/Updates.cs`), update the matching doc in the same round.

## Workflow: commit and push

Committing and pushing are **always done manually by the user** (for example, via GitHub Desktop). The agent prepares and reviews; it never runs `git commit`, `git push`, `git tag`, or creates releases itself.

- Keep backlog items unchecked while the work is still going on. The agent marks finished items `[x]` during the «commit» round, before proposing the commit message, so that the backlog is part of the same commit.

- **«commit» closes a work round:**
  1. Update [changelog.md](changelog.md) under `[Unreleased]` with one concise entry summarizing what was done in this round (additional fixes in the same round are bullets in that entry).
  2. Update [backlog.md](backlog.md): mark completed tasks `[x]`, and adjust tasks that were narrowed or newly uncovered.
  3. Run verification matching the diff (see Verification above).
  4. Propose a commit message (title in a code block, optional description in a separate block only when needed). Never include attribution lines such as `Co-Authored-By`. No git commands.

- **«push» triggers push preparation:**
  1. Review the full diff against the rules in this file.
     - For code changes, run an independent review with a fresh agent when available and fix real findings before proposing the final message.
     - For docs-only changes, run the mechanical checks instead.
  2. Confirm [changelog.md](changelog.md) and [backlog.md](backlog.md) reflect everything in the push, and flag any local files that should stay out of an upstream PR (for example, keep PRs small and focused).
  3. Report verification results honestly (including anything that could not be built or tested in this environment).
  4. Propose a final commit message if anything remains uncommitted. Never push yourself.

- **Manual pushes at any time are normal:** commits that reach GitHub before a push preparation are never treated as a deviation and do not need extra changelog entries.

## Working rules

- **Do not edit on questions or research requests:** if the user asks a question, requests an explanation, or asks to investigate/plan something, read only and reply in text without modifying files. Make edits only on a clear directive.
- **Stay inside the project folder:** never create, change or delete files outside this repository unless the user has given permission for that specific folder. Give the user the steps instead.
- **Stop after completing what was asked:** never start the next backlog item or refactor unasked. Report what changed and stop.
- **No attribution in project docs:** write what was done in `changelog.md` and docs as plain, impersonal facts (not who requested, chose, or found it).
- **Keep code comments short and descriptive:** describe what the code does, not the history of a bug or fix.
- **Respect local/user data and upstream pointers:** do not touch user items in `Items/` (other than `example-starlight-courier`), do not commit generated files or binaries (`*.dll`, `*.exe`, `*.zip`, `Generated/`), and do not change the upstream release URLs in `source/ItemMaker/Updates.cs` unless explicitly asked.
- **Cross-platform awareness:** keep in mind that the mod runs under Windows/Mono inside Proton on Linux as well as on Windows. Avoid adding unnecessary main-thread I/O or Windows-only assumptions without considering the in-game shims.
