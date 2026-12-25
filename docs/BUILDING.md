# Building and packaging

## The two builds

The mod folder holds two full builds. No DLL is loaded by path, as the Workshop rules require.

| DLL | Branch | Game | How it is loaded |
| --- | --- | --- | --- |
| `UndoAndRestart.dll` | `release-0.111` | main branch, `0.111` | By every game version. On a beta game it only starts the other build. |
| `UndoAndRestart.Beta.dll` | `main` | beta branch, `0.115` and later | By the beta game, through `extra_dlls` in the manifest. The `0.111` game ignores it. |

The manifest `UndoAndRestart.json` and the `language/` files of a release come from `main`.

## Build

Run in a checkout of each branch:

```text
dotnet build Undo.csproj -c Release
```

The project needs the game's own DLLs. Pass `-p:Sts2InstallDir=<game folder>` to choose the game to build against; `release-0.111` must be built against a `0.111` game.

## Package

After both builds, run in the `main` checkout:

```text
python -I tools/package_release.py <path to UndoAndRestart.dll> <output folder>
```

This makes `<output folder>/UndoAndRestart/` (the mod folder) and `UndoAndRestart-<version>.zip`.

## Version numbers

`<game version>.<mod patch number>`: the first release for game `0.115.0` is `0.115.0.1`, and each later mod update for the same game version raises the last number.
