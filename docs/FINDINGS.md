# How the problems were found

All three issues were diagnosed from logs (`ModLog.txt`, `Player.log`) and screen recordings. I couldn't attach a
debugger on the phone, so I added logging to the mod itself and iterated.

## 1. Stag Station menu does nothing

- Symptom: choosing a destination closes the menu; the Stag never leaves.
- `Player.log` shows `Could not find FSM: Enough Geo` each time. The port also logs `Making UI menu lean`, which
  suggests it strips parts of the UI that this flow depends on.
- Logging scene transitions showed the game never even *starts* a transition from the original menu.
- **Workaround (StagTravel):** a Mods-menu picker that calls `GameManager.BeginSceneTransition` directly with the
  station's scene name and the Stag arrival gate (`door_stagExit`).
  - First attempt left the screen black. Logging `gameState` and `Time.timeScale` showed the clock was stuck at `0`
    because closing the pause menu doesn't resume time on this port. Resuming time explicitly fixed the load.
  - The entry still stalls in `EXITING_LEVEL`, so the mod finishes the entry by hand after ~3 s.

## 2. Game freezes after buying a Mask Shard / Vessel Fragment

- Symptom: purchase succeeds, a white flash stays on the HUD, input is dead.
- Game state and time scale were normal (`PLAYING`, `timeScale=1`), so it wasn't the stuck clock from #1.
- To see what was stuck, StagDiag reads PlayMaker FSM states by reflection and logs each change. The timeline for
  `Heart Container UI` (and later `Vessel Fragment UI`) ended in the state **Tween Mover** and never advanced.
- **Fix:** if an FSM sits in `Tween Mover` for 3 s, read its transition list by reflection and send its own forward
  event (`WAIT`). The pickup sequence then completes (new mask / vessel appears, control returns).

## 3. AutoRegen

Not a bug fix: a Modding API reimplementation of a BepInEx mod that couldn't load on this port (the log showed
`Could not load type 'BepInEx.BaseUnityPlugin'`). Uses `ModHooks.AfterTakeDamageHook` and `HeroUpdateHook`.
