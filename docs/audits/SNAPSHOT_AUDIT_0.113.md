# STS2 0.113 Snapshot Audit

## Scope

This audit targets the STS2 `0.113.0` public-beta runtime, Steam build
`26625880`, game commit `16ac0fe3`, `sts2.dll` SHA-256
`a6cc282c52b96ad2e01d5692b1144b33aa8e3ba4e969582f648ecb13b2f751d7`. The previous
audited runtime was `0.111.0`; `0.112` was never published on the beta branch.

The 0.111 build of the mod loads on 0.113 but every restore fails with
`MissingMethodException: NCreature.ToggleIsInteractable` and rolls back, so
undo and redo do nothing until this release.

## Compatibility Changes

- Card selectors moved from static `CardSelectCmd` state into the run:
  `RunManager.Instance.CardSelectorStack` keeps one stack per player plus a
  single local selector. Choice replay now uses `UseSelector(player, ...)` or
  `UseLocalSelector(...)` for turn-hook replay.
- `MonsterModel.IsHealthBarVisible` was renamed `IsInteractable`.
- `NCreature.ToggleIsInteractable` was replaced by
  `SetIsInteractable(on, changeVisibilityImmediately)`. Interactability is now
  node state made of `_interactionAllowed` (gameplay: flee, reattach) and
  `_interactionAllowedBecauseAlive` (cleared by the death animation, set again
  only by a revive animation). Restores capture the first flag with the creature
  visuals and reset the second from the model, so an enemy restored from before
  its death stays targetable.
- `NCreature.OstyScaleToSize` was renamed `ScaleAndPositionOsty`.
- `NPotionContainer.UpdateNavigation` was removed; potion and relic focus
  navigation is rebuilt by the now public `NTopBar.UpdateNavigation`. The old
  reflective call had become a silent no-op.
- `NPlayerHand.Add` now refuses a second holder for the same card model, also
  counting holders that await the play queue, and frees the new node. Hand
  rebuilds retire awaiting holders for restored hand cards first and treat a
  refused node as a restore failure instead of touching a pooled node again.
- `CombatTurnState.PlayersThatCannotUnEndTurn` is new and is cleared with the
  other end-turn sets.
- Keyboard-only navigation follows the player's keyboard-only direction
  bindings (`NInputManager.IsKbOnlyDirectionalKey`) instead of fixed arrow keys;
  the default Left/Right fallback uses the same test.
- `CardModel.ReplayCountChanged` is raised after restore.

## New Gameplay State

- Fool arrows. `PlayerCombatState._arrows` holds `ArrowSlot` objects whose
  status (Retrieved, Away, Destroyed) changes as arrows are shot, impaled and
  dislodged, and `ImpaledPower` stores the same slot objects. The object-graph
  copy cloned the slots, so after any restore the power and the player pointed
  at different slots. `ArrowSlot` is now an identity type; the player's slot
  list, status and `DestroyAfterImpaled` are captured and restored after the
  piles (adding a Shoot card to a combat pile can grant a slot). The arrow bar
  is refreshed through the slot and player events, and arrows stuck in
  creatures are dropped without their retrieve animation and recreated from
  each `ImpaledPower`, the way `ArrowCmd` creates them.

## Timeline Fix

- Ending the turn after an undo kept the old redo branch. The next turn-start
  capture was discarded as being inside redo history, so the new turn had no
  checkpoint and redo jumped back to the abandoned timeline after the enemy
  turn. `EndPlayerTurnAction` now starts a branch like other player actions.

## Reviewed Without Changes

- Every Harmony target resolves with the same signature on 0.113.
- No new fire-and-forget card VFX type holds an `NCard`; the tracked VFX types
  are unchanged. `NCardTrailVfx.FadeOut` is no longer async but still returns a
  task.
- `TweenHelper.AwaitFinished` now resumes with `Killed` when a tween is killed
  instead of waiting forever. Restores kill presentation tweens, so game
  coroutines waiting on them now continue; covered by the headless scenarios.
- `NPlayerHand.UpdateHandDisabledState` runs on every combat state change.
  Covered by the hand-selection replay scenarios.
- New run models (`RunModels`, `Dominion`) hold no combat state.

## Verification

- `dotnet build -c Release` against the 0.113 runtime: zero warnings, zero errors.
- All 204 Harmony targets and reflected member names were checked against the
  0.113 decompile; only `NPotionContainer.UpdateNavigation` had disappeared.
- 19 headless combat scenarios (undo/redo round trips, exhaust and power VFX in
  flight, hand and upgrade choices with replay, extra turns, enemy death
  animation, end turn and RNG replay, potions, Fool arrows, three seeded random
  sessions) pass on 0.113 with no restore errors in the log. The 0.111 build
  fails all restore scenarios on 0.113.

In-game checks are still required for visuals, rebound hotkeys, M4/M5, F5 floor
restart and multiplayer blocking.

## 0.113.1 Patch

- 19 decompiled files changed; none is a Harmony target or a reflected member.
  `NImpaledArrowVfx` gained Crusher/Rocket anchor slots, which Undo reaches
  through the game's own `NImpaledArrowVfx.Create`.
- Mod 0.113.1.1 also fixes F5 floor restart resetting the undo history after
  the restored combat had already started, which dropped the checkpoint of a
  start-of-turn card choice (Gambling Chip, Knowledge Demon's Dread dominion).
- 33 headless scenarios pass on 0.113.1, including all twelve Dread dominions,
  Gambling Chip and the on-screen buttons. F5 restart itself is only covered
  in game.
- Mod 0.113.1.2 hides the on-screen buttons on the frame the combat starts
  ending instead of on the next history refresh.

## 0.114.0 Beta Patch

- Game v0.114.0 (commit a7b9a9c0, build 26909018, sts2.dll SHA-256
  ddceb879…826c5d). 209 decompiled files changed, mostly Fool cards, the
  hotkey manager, damage results and saves.
- Compile break: `ArrowStatus.Destroyed` and `ArrowSlot.DestroyAfterImpaled`
  were removed (Quietus no longer destroys its arrow). The snapshot now keeps
  only each arrow slot's status, and every slot on an Impaled power gets its
  arrow back on restore.
- All 213 Harmony targets and reflected names resolve as on 0.113.1.
- `NHotkeyManager` now blocks hotkeys behind modals and the pause menu stack.
  Undo reads its keys in `NGame._Input`, so this does not affect it.
- 35 headless scenarios plus two new seeded random sessions over the Fool
  card pool (`fuzz-fool-1`, `fuzz-fool-2`, with Twin Shot, Optimism, Growth,
  Arrow Stab and Quietus among the drawn cards) pass on 0.114.0.

- Mod 0.114.0.2 ships one mod folder for both game branches: the loader
  (`UndoAndRestart.dll`) loads `UndoAndRestart.Beta.dll` on game 0.113+ and
  `UndoAndRestart.Main.dll` (branch `release-0.111`) on older games. 37 headless
  scenarios pass through the loader on 0.114.0; on the saved 0.111.0 game the
  loader picks the Main build and it initializes without errors.

- Mod 0.114.0.3: `MonsterModel` keeps the run RNG set (`_runRng`) by reference,
  and the object-graph snapshot cloned it, so after any restore each enemy rolled
  moves from its own copy of `MonsterAi` and intents drifted from a run without
  the undo (player report: potion undo, Exoskeletons, turn 4). `RunRngSet` and
  `PlayerRngSet` are now kept as references. `potion-rng-1/2` replay four turns
  after six potion undos against a clean F5 reload; `potion-hidden` checks the
  shared RNG set. Controller buttons for Undo / Redo / Restart: `controller-bindings`.

## 0.115.0 Beta Patch

- Game v0.115.0 (commit 5b7e59a8, build 27301894, sts2.dll SHA-256
  395dc110…3bdbbf0). 287 decompiled files changed: Fool and Necrobinder cards,
  Melodies, the end-of-turn action queue, stats and saves, mod loading.
- `ActionSynchronizerCombatState` gained `PreEndTurnPhaseOne` and
  `EndTurnPhaseOneFlush`, which shifts the values of `EndTurnPhaseOne` and
  `NotPlayPhase`. A build compiled against 0.114 passes the wrong state on
  restore, so the beta build must be rebuilt for 0.115. The hook-action hold
  (`ActionQueueSet._isHoldingHookActions`) is released by the game on
  `PlayPhase` / `NotPlayPhase`, which every restore sets.
- Stampede can auto-play an Attack that opens a choice at end of turn. The mod
  keeps no checkpoint for it, and undo is blocked until it is answered, because
  interrupting it would end the combat turn loop.
- Melodies are now read from the combat history (`MelodiesLostEntry` marks a
  reset); the history is part of the snapshot, so no change was needed.
- All 213 Harmony targets and reflected names resolve as on 0.114.0.
- Workshop rules (megacrit.com/sts2-mod-rules) reject code that loads a DLL by
  path. Mod 0.115.0.1 drops the loader: `UndoAndRestart.dll` is now the
  main-branch build itself (branch `release-0.111`) and
  `UndoAndRestart.Beta.dll` is listed in the manifest's `extra_dlls`, which
  game 0.115 loads before the main DLL. On a beta game the main-branch build
  stays idle and calls the beta build's initializer (`BuildSelector`).
- Headless suite on 0.115.0 with both DLLs loaded (results `20261211-110812`,
  `20261211-114504`): 42 scenarios pass, including `mod-settings` (the settings
  panel and the mouse side-button option, after a player report). `potion-rng-1/2`
  need about 4.5 minutes each; the runner's per-scenario limit is now 420 s.
- Mod 0.115.0.2: the top bar restart button saved its moved position as a
  fraction of the top bar width, while the map, deck and pause icons are
  anchored to the right end. After the width changed (aspect ratio setting, or
  the window size with Auto), a moved button covered the map and deck buttons.
  The position is now saved as the distance left of those icons
  (`ScreenRestartButtonOffset`; the old `ScreenRestartButtonX` is ignored) and
  the button cannot be moved onto them. Checked by `restart-button-aspect`
  (content widths 1680, 1920 and 2580), which failed 6 of 12 checks before.
- Mod 0.115.0.3: after an undo, saving and loading in a "?" room could turn it
  into a different room (event, shop or fight). The game saves before it rolls
  the room type and rolls again on load, using `RunState.Odds.UnknownMapPoint`,
  whose Rng is the same object as `RunState.Rng.UnknownMapPoint`. The snapshot
  restored `RunRngSet` by putting new Rng objects into its dictionary, so the
  odds kept advancing the old object while the save stored the new one, one
  roll behind. `RunRngSet` is now restored in place
  (`ToSerializable` / `LoadFromSerializable`). Checked by `run-rng-identity`,
  which failed on 0.115.0.2. The F5 floor restart reloads the same save and
  was affected the same way.
- Mod 0.115.0.3: the top bar Restart Floor button has its own option
  (`EnableRestartButton`). Configs saved before it inherit
  `EnableScreenButtons`, which used to hide both. The one-time feature
  announcement on the main menu was removed.
- Mod 0.115.0.4: `RunState._allCards` also holds cards that are in no pile (a
  card waiting as a reward, a card stolen by Thieving Hopper). Restore cleared
  the owner of such cards, so they could no longer be given back. It now clears
  the owner only of cards in a live pile that the snapshot did not capture.
  Checked by `floating-card` and `stolen-card`, which failed on 0.115.0.3.
- Mod 0.115.0.4: the first turn made two identical snapshots, so undo was
  offered before the first action. The capture on `SetCombatState(PlayPhase)`
  was removed; `TurnStarted` and `PlayerActionsDisabledChanged` cover it.
  Checked by `first-turn-snapshot`, which failed on 0.115.0.3.
- Mod 0.115.0.4: snapshots store field values in arrays that share one field
  list per type, and referenced models are collected during the clone walk. In
  `perf-snapshots` (244 cards, 300 snapshots) the history takes 161 MB instead
  of 325 MB and a capture 2.5 ms instead of 4.4 ms (median).
- Headless suite on 0.115.0: 47 scenarios, no failed check. The 0.111 build was
  only load-tested.
