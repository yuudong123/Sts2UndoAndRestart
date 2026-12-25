# Undo And Restart

**English** | [한국어](README.ko.md)

A Slay the Spire 2 mod that adds undo, redo, floor restart and an action history tab to combat.

## Install

- **Steam Workshop:** subscribe on the [Workshop page](https://steamcommunity.com/sharedfiles/filedetails/?id=3747517414).
- **Manual:** download `UndoAndRestart-<version>.zip` from [Releases](https://github.com/yuudong123/Sts2UndoAndRestart/releases) and extract it into the game's `mods` folder, so that the files end up in `mods/UndoAndRestart/`.

One release supports both game branches: the main branch (`0.111`) and the beta branch (`0.115` and later).

## Controls

| Action | Default key | On-screen button |
| --- | --- | --- |
| Undo | Left arrow | Beside the energy orb |
| Redo | Right arrow | Beside the energy orb |
| Restart floor | `F5` | Top bar, left of the top-right icons |

- **Keys and controller:** change the keys, or bind controller buttons, in the game's input settings. A bound controller button keeps its game action too, so pick one you rarely use in combat. Controller buttons cannot be bound while Steam Input handles the controller.
- **Mouse side buttons:** `M4` (undo) and `M5` (redo) can be turned on in the mod settings.
- **Moving the buttons:** drag the undo and redo buttons anywhere. Hold the restart button to slide it along the top bar.

## Features

- **Undo and redo:** step back and forth through every card, potion and end of turn in the current combat.
- **Action history tab:** shows the cards and potions you used as a grid. Click one to go back to that point.
- **Card choices:** screens that ask you to pick cards are undo points too, so you can go back and pick something else.
- **Restart floor:** starts the current room again from its save.

## Mod settings

- Maximum number of undo points
- Action history tab on or off
- Undo points at card choices on or off
- Mouse side buttons on or off
- Undo/redo buttons and restart button on or off, separately
- Reset button positions

The mod's text is available in English, Korean, Japanese, Simplified Chinese and Traditional Chinese.

## Multiplayer

You can join multiplayer lobbies with the mod installed, but undo, redo and floor restart work only in singleplayer.

## Development

- [Architecture](docs/ARCHITECTURE.en.md): snapshot engine, restore order and main flows
- [C# file specification](docs/CS_FILE_SPEC.en.md): what each source file does
- [Building and packaging](docs/BUILDING.md): the two builds, packaging and version numbers
- [Audit records](docs/audits/): checks made for each game update
