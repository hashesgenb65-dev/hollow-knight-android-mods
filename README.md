# Hollow Knight (Android) – Modding API fixes & mods

Small mods for the **Hollow Knight Modding API** that I wrote and debugged on an Android port of the game
(IL2CPP, Modding API `1.5.78.11833-77`). They are packaged in one assembly, `AutoRegenAPI.dll`.

> **Unofficial and untested beyond one device.** Everything here was developed and tested on a single phone and
> one third-party Android port. It is not affiliated with Team Cherry. Back up your saves before trying anything.

## What's in it

| Part | What it does | Where you see it |
|------|--------------|------------------|
| **AutoRegen** | Heals one mask at a time after you take damage. Settings: seconds per mask, SOUL cost, and separate toggles for environmental / enemy / boss damage. | Mods menu → *AutoRegen Options* |
| **StagTravel** | Workaround for a broken Stag Station menu on this port. Pick a station and the mod loads that station's room directly (no Stag ride). | Mods menu → *StagTravel Options* (Destination / Travel / Arrival) |
| **StagDiag** | Diagnostic logging (scene loads, game state, script/FSM state changes) **plus** a fix that un-sticks pickup animations that otherwise freeze the game (Mask Shards, Soul Vessel Fragments). | Writes to `ModLog.txt`; no menu |

See [`docs/FINDINGS.md`](docs/FINDINGS.md) for how each problem was diagnosed.

## Install (Android)

1. Build `AutoRegenAPI.dll` (below) or download it from the Releases page if one is provided.
2. Copy **only** that DLL to:
   `Android/data/<game package>/files/Mods/AutoRegenAPI/AutoRegenAPI.dll`
   (the package name depends on the port; on mine it is `com.TeamCherry.HollowKnight`).
3. Fully close and reopen the game. The version tags in the top-right corner should list the mods.

Do not copy any `UnityEngine.*.dll` files to the phone.

## Build

You need the [.NET SDK](https://dotnet.microsoft.com/download) (8.0 works) on a PC.

```bash
# 1. Get the Modding API release that matches your game (this repo does not ship it)
#    https://github.com/hk-modding/api/releases  ->  moddingapi.v77.windows.zip
unzip moddingapi.v77.windows.zip -d api77
cp api77/Assembly-CSharp.dll refs/

# 2. Build
dotnet build -c Release
# -> bin/Release/net472/AutoRegenAPI.dll
```

The Unity type definitions are pulled from NuGet at build time (`UnityEngine.Modules`, compile-time only).
`refs/` is git-ignored because `Assembly-CSharp.dll` contains the game's code and must not be redistributed.

## Known limitations

- **StagTravel arrival is a workaround.** After the room loads, the game doesn't finish placing you by itself, so the
  mod finishes the entry after ~3 seconds (you see a short black screen). Tested on Forgotten Crossroads and a couple
  of other stations I had unlocked.
- Stations marked **?** in the menu use room names I couldn't confirm. A wrong name is rejected or fails harmlessly
  in testing, but I haven't verified every case. **King's Station is not in the list yet.**
- The root causes appear to be missing/stripped scripts on this specific port (for example `Could not find FSM: Enough Geo`
  in the game log). These mods work around the symptoms; they are not a general fix for the port.
- Tested only with Modding API `1.5.78.11833-77`.
- **AutoRegen has had the least testing.** Its behavior was reconstructed from the original mod's settings, so timings and
  what counts as environmental damage may differ from the original.

## Credits

- **AutoRegen** is an independent re-implementation for the Modding API, inspired by the BepInEx mod
  *HollowKnight.AutoRegen* by Aarón Daw. No code from that mod was copied; the behavior was rebuilt from its
  settings and descriptions.
- Built on the [Hollow Knight Modding API](https://github.com/hk-modding/api).
- *Hollow Knight* is © Team Cherry. This project is a fan modding effort and is not affiliated with or endorsed by them.

## License

MIT – see [`LICENSE`](LICENSE).
