# ISSUE: the revive animation locks the player and cannot be interrupted

## Summary

When you revive a downed partner, the mod starts a crouch scenario on your character that runs for the length of the revive. Movement input does not break it, so once the animation starts you are stuck in it even when the revive should be abandoned (for example, under fire). The only way out was pressing the revive key or its menu row again.

## Steps to reproduce

1. Start RDR2 with the mod and a downed partner nearby (a second player, or the test partner in `.ingame` via `python tools/ingame.py prompts --no-deploy`).
2. Start the revive: hold the Revive prompt's button, or press `[Keys] Revive` (F7 by default).
3. While the crouch plays, try to walk or sprint away.

**Expected:** moving cancels the revive, the way any other task is broken by movement; the partner gets a "revive interrupted" notice.
**Actual:** movement is ignored until the scenario's fixed duration ends, so the player is locked in the animation.

## Cause

`src/Mod/TeamSupport.cs` `Interact` calls
`TASK.TASK_START_SCENARIO_IN_PLACE_HASH(PLAYER_PED_ID(), WORLD_HUMAN_CROUCH_INSPECT, SupportRules.ReviveMs + 1400, ...)`.
A scenario task owns the ped for that duration. `Cancel(true)` clears it and tells the partner, but it is only reached from `Interact` (pressing the key/menu row again); there is no movement check.

`Cancel` also skipped the clear mid kneel-in: `EndAnimation` only ran `if (Animating)`, and `Animating` is
`IS_PED_USING_SCENARIO_HASH`, false while the crouch is still kneeling in or just queued. Moving at
300 ms hit that window, so the cancel reset the state and left the 4.2 s scenario running. And when it did
run, `CLEAR_PED_TASKS` played the slow stand-up exit.

## Fix

`feat/native-prompts` adds, in `CoopScript`'s revive block:

- `if (_support.Phase == "helping" && _support.ElapsedMs > 300 && PadInput.Moving()) _support.Interrupt();`
- `TeamSupport.Interrupt()` → `Cancel(true)` (clears the task, sends the partner the "interrupted" notice).

On top of that, `Cancel` now decides the clear from the scenario's own lifetime
(`SupportRules.Mine(actor, playerPed, scenarioQueued, started, now)`), not from `Animating`, and uses
`CLEAR_PED_TASKS_IMMEDIATELY` so the kneel ends at once. A finished revive keeps the gentle stand-up.

The 300 ms grace keeps the walk-in to a partner from cancelling the revive the moment it starts.

## Acceptance

- Starting a revive and pushing the stick (or a movement key) within a second stands the player up and notifies the partner.
- Standing still for the whole scenario still completes the revive normally.
- A cancelled revive leaves the partner downed, not standing or revived.
- Release build: `dotnet build src/RDR2Coop.csproj -f net9.0 -c Release` gives `0 Error(s)`; `dotnet tests/bin/Release/net9.0/NetTests.dll` gives `0 failed`.
