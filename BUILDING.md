# Building PeglinMaxSpeed

## Requirements

- Windows with **Peglin** installed (the build references the game's own DLLs, which can't be shared in this repo).
- **BepInEx 5** installed in the game folder ([BepInExPack_Peglin](https://thunderstore.io/c/peglin/p/BepInEx/BepInExPack_Peglin/)).
- **.NET 8 SDK** (`winget install Microsoft.DotNet.SDK.8`).

The project expects the game at the default Steam location,
`C:\Program Files (x86)\Steam\steamapps\common\Peglin`. If yours is elsewhere, add `-p:GamePath="D:\Games\Peglin"`
to the build commands (or `-GamePath` to `pack.ps1`).

## Build

```
dotnet build PeglinMaxSpeed.csproj -c Release
```

The build copies the DLL into the game's `BepInEx\plugins\PeglinMaxSpeed\` folder. Restart Peglin after building.

## Tests

```
dotnet test tests/PeglinMaxSpeed.Tests.csproj
```

The speed list rules (parsing `Speeds`, choosing the menu options, labels, cycling), the framerate ceiling and the
hint wording live in `src/Core` with no Unity references, so they can be tested without the game. GitHub Actions runs
them on every push (`.github/workflows/tests.yml`); the mod itself can't be built there because it needs the game's
DLLs.

## In-game checklist

The game-side code can only be checked by playing. Run the physics checks at **1x, 3x and 6x**, with
`FixPhysics = true` and then `false`: seeing the bug with the fix off proves the check can catch it.

1. **Startup log** (`BepInEx/LogOutput.log`): `PeglinMaxSpeed 1.2.0 loaded (17 patches applied).` with no "Couldn't apply", "Skipped", "wasn't
   found", "No timed wait found" or "No frame wait found" warnings. A failed patch only shows up here.
2. **Aiming line:** with a ghost orb, fire the same shot at each speed. The orb follows the aiming line at all speeds
   (fix on); at 6x with the fix off it drifts from the line.
3. **Orb speed cap:** with bouncy pegs or a speed relic, fire into wall corners at 6x. No orb passes through a peg or
   wall in 10 shots.
4. **Dull pegs:** bounce an orb rapidly between two dull pegs at 6x. Hits count the same as the same shot at 1x.
5. **Long peg:** hit one at 6x. It vanishes about 0.5s later with no second bounce, and still does at 1x.
6. **Slime-only peg:** pop one at 6x. Its colliders come back about 0.25s later.
7. **Flickering peg:** it turns solid at the same point in its fade at 3x and 6x, the fade freezes when paused, and
   flickering starts after its random start delay at every speed.
8. **New bomb mid-shot** (with a rigged or one-hit bomb relic) at 6x: the relic effect is there before the orb's next
   hit.
9. **Speed cycling** (Speedup Controls = toggle): the key and the speed button both go 1x → 2x → 3x → 5x → 6x → 10x → 15x → 1x and
   the label beside the button updates. Nothing happens while paused. Options > Cancel keeps the current speed, and a
   restart keeps it. In hold mode the key works as normal; `CycleSpeeds = false` gives the game's on/off toggle.
10. **Act 4 boss:** sped up, reach phase 2. Speedup turns off for the cutscene and comes back at the same speed.
11. **Starting a run:** sped up at 5x, quit to the main menu and Continue: the run starts at 5x. Same after restarting the
    game, and for a new run. At 1x when you left, it starts at 1x. `RememberSpeedup = false` gives the game's 1x start.
12. **Options menu:** shows 2x, 3x, 5x, 6x, 10x and 15x. **Speedup Controls** sits below the speed row, and the line
    under the speed reads "Speed is limited by your framerate: 6x needs 60 fps, 10x needs 100 fps, 15x needs 150 fps.
    Higher speeds can cause game slowdowns. For example, 10x will run at 6x if your device cannot handle the speed up
    amount." A saved 1.5x becomes 2x. That line replaces the game's 3x warning, but only while both `FixPhysics` and
    `HideSpeedWarning` are on; with either off, the game's own warning behaves as usual. `Speeds = 16,20` logs a warning
    and brings back the game's 1.5x, 2x, 3x, and a saved 5x or 6x then becomes 3x.
13. **Framerate ceiling:** while sped up on a page that can't hold the framerate, `LogOutput.log` gets one line per
    chosen speed such as `At about 52 fps, 15x runs at about 5.2x: ...`. It is written even with `EnableLogging = false`.

## Project layout

| Path | What's there |
|---|---|
| `src/Core/` | Pure speed list, framerate ceiling, hint wording, timing and run-start rules, unit tested |
| `src/Plugin.cs` | Entry point, all config settings, and loading each patch on its own |
| `src/ModLog.cs` | Info logging that the `EnableLogging` setting can switch off |
| `src/GameAccess.cs` | Looks up the game's private fields and methods without crashing if a game update renamed them |
| `src/PhysicsFixes.cs` | Moves the game's per-frame collision rules onto the physics step |
| `src/PegTimerFixes.cs` | Moves the timed peg behaviours (long, slime-only, flickering, bomb) onto the physics step |
| `src/SpeedCeilingWatch.cs` | Logs the speed actually reached when the framerate can't deliver the chosen one |
| `src/SpeedCycle.cs` | The speedup key and speed button step through every speed |
| `src/SpeedMemory.cs` | Starts each run at the speedup state you left at (the game tries to but always starts at 1x) |
| `src/SpeedMenu.cs` | Sets the options menu speeds, orders the speedup rows, puts the hint line under Speedup Amount, fixes a saved speed that isn't an option |
| `tests/` | xUnit tests for `src/Core` |
| `thunderstore/manifest.json` | Thunderstore package metadata |
| `pack.ps1` | Builds the Thunderstore zip |

## Releasing a new version

1. Bump the version in `src/Plugin.cs` (`Version`), `PeglinMaxSpeed.csproj` (`<Version>`) and
   `thunderstore/manifest.json` (`version_number`).
2. Add the changes to `CHANGELOG.md` under a `## <version>` heading (`pack.ps1` checks for it).
3. If the mod was updated for a new Peglin version, update `SupportedGameVersion` in `src/Plugin.cs`.
4. Run `powershell -ExecutionPolicy Bypass -File pack.ps1`. It checks the versions and changelog match, runs the tests, builds
   Release, and writes `dist/PierreMarais-PeglinMaxSpeed-<version>.zip`.
5. Commit, tag `v<version>`, push, and create a GitHub release with the zip:
   `gh release create v<version> dist/PierreMarais-PeglinMaxSpeed-<version>.zip --notes "..."`.
6. Upload the same zip to Thunderstore (Peglin community, team `PierreMarais`).
