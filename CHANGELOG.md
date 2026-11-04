# Changelog

## 1.2.0

- The Options menu's Speedup Amount row explains the framerate limit in the line under it: speed is capped by your framerate, with the fps each of the top speeds needs; higher speeds can cause game slowdowns; and 10x runs at 6x when the device cannot handle the speed up amount. It replaces the game's 3x speed warning.
- Speedup Controls now sits directly below the Speedup Amount row.
- Upgrading from 1.0.0: an existing config keeps its old `Speeds` list, so add `10,15` to it (or delete the line) to get the new speeds.

## 1.1.0

- Speeds up to 15x: the default list is 2x, 3x, 5x, 6x, 10x and 15x, and the speedup key cycles through all of them. How fast a speed really plays depends on the framerate (about 0.1 x fps), because the game lets one frame cover at most 0.1 seconds of game time.
- Writes the speed actually reached to the log when the framerate is too low for the chosen speed to play at full speed.

## 1.0.0

- First release: fixes the collision bugs at 3x speed and faster (orb speed cap, ghost orbs, dull pegs, and long, slime-only, flickering and bomb peg timers), offers 1x, 2x, 3x, 5x and 6x speeds, makes the speedup key cycle through them, starts each run at the speed you left at, and hides the 3x speed warning.
