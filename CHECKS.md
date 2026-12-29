# Checks of the game against the published data (30 December 2026)

The published races were recorded with an earlier build. The game in `Game/` is built from `Unity_Project/`, which holds only the code the study needs.
All checks ran on one PC (Windows 11). They compare every value of `ticks.csv` (position, speed, c, and state of all cars, ten times per second) with the published race.

| Check | Result |
|---|---|
| 30 races of `rerun.py quick` (all 11 versions) | 30 of 30 identical |
| 120 other races: 4 starting orders, one circuit each, both driving modes, all 11 versions; and one run of each variation of pace | 120 of 120 identical |
| Play in the Unity editor, `Fast` on (one race, 5 laps) | identical |
| Play in the Unity editor at normal speed (one race, 1 lap) | identical up to the end of the lap |

The remaining published races were not repeated with this build.
