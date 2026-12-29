# Rule-based overtaking and collision avoidance for opponents in racing games: game, data, and scripts

This package contains the Unity project with the source code, the Windows game built from it, the results of 8,024 simulated races, and the scripts for the paper
"Rule-Based Overtaking and Collision Avoidance for Opponents in Racing Games".
Authors: Aryo Pinandito, Muhammad Aminul Akbar, and Buce Trias Hanggara (Universitas Brawijaya).
Source: https://github.com/ameenul/racing-npc-overtaking. Every release is archived on Zenodo with a DOI. License of the data and scripts: CC BY 4.0, except the third-party material listed below.
No human player took part. No AI tool is needed to repeat the study.

## Repeat the study
Requirements: Windows 10 or 11 (64 bit), Python 3.10 or newer, and numpy (`python -m pip install numpy`).

| Command (run in this folder) | What it does | Time on a 16-thread PC |
|---|---|---|
| `RUN_QUICK_TEST.bat` (double click) | `check_tables.py` and `rerun.py quick` | 2 minutes |
| `python Skrip/check_tables.py` | computes Tables II to V from `Hasil` and compares them with the printed numbers | seconds |
| `python Skrip/check_tests.py` | computes the additional tests (Shapiro-Wilk, Friedman, Wilcoxon) and the values of Fig. 2 and compares them with the printed numbers; needs scipy (`python -m pip install scipy`) | seconds |
| `python Skrip/rerun.py quick` | repeats 30 races and compares each with the published race | 1 to 2 minutes |
| `python Skrip/rerun.py quick --game Unity_Project/Build/Menu.exe` | the same 30 races with a game you built yourself | 1 to 2 minutes |
| `python Skrip/rerun.py main` | repeats the 2,904 races of Tables II to IV | about 2 hours |
| `python Skrip/rerun.py large` | repeats the 2,560 races with large variation of pace | about 2 hours |
| `python Skrip/rerun.py small` | repeats the 2,560 races with small variation of pace | about 1.5 hours |

An interrupted run continues when the same command is started again. Use `--parallel 4` on a slower PC.
On the PC of the authors, 30 of 30 repeated races were identical to the published ones. Other PCs were not tested;
a different processor may cause small numerical differences.

Version 1.0.1 adds `check_tests.py`. The game, the project, and the data are the same as in version 1.0.0.

## Open the project in Unity
Requirements: Unity 6000.3.9f1 with Windows Build Support. The first import takes several minutes.
Use a short folder such as `C:\npc`, because long Windows paths can break the import of Unity packages.

1. Add the folder `Unity_Project` in Unity Hub and open it.
2. Open `Assets/Experiment.unity` and select the object `Overtaking Experiment`.
3. Choose the rules, circuit, driving mode, and starting order in the Inspector, then press Play. Keys 1 to 6 choose the car to follow.
4. The race is saved in `Unity_Project/Results`. Turn on `Fast` to run it as in the study.
5. After changing the code, use the menu `Experiment > Build game` and test the new game with `--game` (see the table above).

| Code | What it holds |
|---|---|
| `Assets/Scripts/AI/RacingDriver.cs` | the NPC driver: following, overtaking, the rules S, L, and B, and the rules of Onieva et al. |
| `Assets/Scripts/AI/CautionDriver.cs` | the pace c of a driver |
| `Assets/Scripts/Experiment/OvertakingExperiment.cs` | sets up a race, switches the rules on or off, and records the data |
| `Assets/Scripts/Vehicle/` | car physics; a driver reaches it only through `Car.SetControls` (steering, throttle, brake) |

The project holds only what the study needs. It is meant for programmers: there is no track generator, no menu, and no dynamic difficulty.
The published data were recorded with an earlier build that also held such unused parts. The game in this package gives the same races (see `CHECKS.md`).

## Names of the versions
The files use the working names from development.

| In the files | In the paper |
|---|---|
| dasar | Base |
| dasar2 | +S (side clearance) |
| dasar5 | +L (lane prediction) |
| dasar6 | +B (bend spacing) |
| tanpaJaga | +S+L |
| usulan | +S+L+B |
| fuzzy | Onieva, original |
| fuzzy5 | Onieva, adapted |
| mengalah | Yielding |
| lebar | Wide |
| garis | Dynamic line |

## Files
- `Unity_Project/`: the Unity project (see above).
- `Game/`: the game built from `Unity_Project`. The scripts start it without graphics.
- `Hasil/*_ukuran.csv`: one row per race. `urutan1`, `urutan1_satuan`, `urutan1_fuzzyasli`: Tables II to IV. `acak1`: large variation. `kecil1`: small variation.
- `Hasil/kurva_c.csv`: relation between c and lap time, used by `kecil.py`.
- `Skrip/`: scripts that run and measure the races.
- Raw recordings are not included (2 GB); `rerun.py` recreates them in `Data/`: position, speed, and c of every car during every race (`ticks.csv`), events (`events.csv`), and settings (`info.txt`).

Columns: `versi` version, `mode` driving mode, `sirkuit` circuit, `run` repetition, `senggol` contacts, `keras` hard contacts (50 km/h or more),
`respawn` cars returned to the track, `salip` overtakes of a slower car, `bersih` overtakes without contact within 5 s, `setara` overtakes between cars of the same level,
`urut` correct order, `dekat` share of time with less than 20 m to the next car, `waktu` race time in seconds,
`urutan` starting order from front to back (3 easy, 2 medium, 1 hard).

## Third-party material
Circuit centre lines: (c) OpenStreetMap contributors, Open Database License (ODbL 1.0), https://www.openstreetmap.org/copyright.
Car and track models: Kenney (CC0). Surface textures: ambientCG (CC0). Sounds: OpenGameArt (CC0) and own work.
Made with Unity. Circuit names belong to their owners; the study is not connected with the circuits.
