# Silent campaign playtests

Run from the project root on a Mac with the .NET 10 SDK, the editor pinned in [ProjectVersion.txt](../../ProjectSettings/ProjectVersion.txt) and an existing import of this project. Set `UNITY_APP` if the editor lives outside the Hub default. The managed runner compiles the game's own `Assets/Escape/*.cs` against that editor's assemblies and the imported Input System. It uses local references only. It never starts Unity, loads a scene, creates an audio device or touches player builds.

```sh
Tools/playtest.sh
python3 Tools/Playtest/summary.py > Logs/Playtest/summary.csv
```

The default runs seeds 101–103 with all three profiles, difficulties and modes, one retry per campaign chapter and four workers. The shell command writes four CSVs under `Logs/Playtest`. Use a fresh `--out` directory for each comparison because those filenames are replaced. Python 3 is optional for summarizing and auditing.

```sh
# Isolate one pattern. --chapters alone selects independent starts.
Tools/playtest.sh --chapters 2,9-10 --profiles expert --difficulties Hard --seed 109 --seeds 1 --out Logs/Focus

# Include carry, losses and the separate Queen route.
Tools/playtest.sh --modes campaign,queen --retries 2 --workers 4 --out Logs/Runs

# Repeat the full matrix in BALANCE.md.
Tools/playtest.sh --seed 101 --seeds 48 --workers 6 --out Logs/Replay
python3 Tools/Playtest/summary.py Logs/Replay > Logs/Replay/summary.csv
python3 Tools/Playtest/check.py Logs/Replay
```

## What plays

- `chapter` enters through the cover and skips the selected chapter's card. Each attempt begins with four lives and Blade. Comma-separated `--chapters` accepts individual numbers and inclusive ranges.
- `campaign` begins at 1, confirms each clear, checks the carried sword stage, and ends on the return to the cover or exhausted retries. Retry goes straight to flight with Blade. Later chapters are absent when the run ends early.
- `queen` starts at 4, steers toward visible seals and bombs through the normal lock. Breaking all three earns the optional encounter before the mandatory bosses. A pilot can miss a seal, defeat the Queen and subsequently lose, or clear the chapter without summoning her. The report distinguishes these outcomes. The other modes avoid targeting seals. Chapter filters apply only to `chapter` when combining modes.

`--seed` names the first seed, `--seeds` the number of consecutive seeds. The input stream derives from seed, chapter and retry index. It is independent of worker count, mode, difficulty and selection order. The production waves remain authored. Keep the same SDK, editor, profiles and seeds for comparisons. To compare revisions, run the same harness on both revisions and keep their report directories separate.

The pilot holds movement, sword fire and bomb input through the normal `Flight.Tick` loop at 120 Hz. `Run.Update` handles the transitions. A decision samples visible positions, bullet velocities, lock indicators and encounter cues. A short constant-velocity estimate scores the intended stick, a hold and eight dodges. It cannot see future spawn tables or replay results. Position, damage, pickup attraction, shot cadence, grazing, collision and invulnerability all belong to the game.

Copy [profiles.json](profiles.json) and pass `--config path/to/file.json` to add or tune profiles. Select them with `--profiles beginner,intermediate,expert` and select difficulties with `--difficulties Easy,Normal,Hard`.

| Field | Meaning |
|---|---|
| Name | Unique alphanumeric selector |
| Interval | Ticks between decisions with ±25% jitter. Defaults are about 192, 92 and 42 ms |
| Error, Lead | Aim noise in game units with momentum, and fraction of estimated target lead |
| Lapse, BombChance | Per-decision chances of missing a response and bombing an eligible lock |
| Horizon, Buffer | Extrapolation seconds and clearance outside the combined radii |
| Graze | Reward a short predicted flyby 8–12 units outside contact |
| CoreOrder | Optional Chapter 8 target preference. Use a permutation of `LCR` for left beam, centre ring and right burst. The default follows the production target. With this field set the pilot uses a higher flank for the right core while the left beam is present. `events.csv` records the actual order of core kills, which can differ with stray shots. |

## Read the evidence

Join raw rows on `mode,profile,difficulty,seed,chapter,retry`. Retry is zero-based. Times are simulated seconds from flight entry. Positions are in the 1280 × 800 playfield with the origin at bottom centre. Card time, menus, display frame rate, hit-stop and hardware latency are outside this clock.

| File | Interpretation |
|---|---|
| attempts.csv | One row per life pool. `seconds` includes the exit sequence. `active_s` excludes it. Lives lost equal hits. `loss` means all four were spent. Stage numbers run 1–6. `recovered` counts returns to a lost stage within the attempt, with mean delay in `recovery_s`. Zero recoveries means no delay sample. |
| encounters.csv | Contiguous `route1`, optional `queen` and `climb`, `mini`, `route2`, `final` and `exit` rows when reached. Use finished boss rows for time-to-kill. Failed fights still contribute to hits and pressure. `dry_s` is the longest time without boss or flank damage. |
| events.csv | Hit positions, before/after stages, route time excluding boss pauses, live shot counts and diagnostics. Hit source is inferred from same-tick impact sparks and nearby contact hazards. A boss name can denote a contact or environmental hit. |
| warnings.csv | Count, minimum and mean observed cue-to-activation time by encounter. Includes sweep and lock, tail, surge, lightning, chain, vent, beam, dive and gate cues. Excludes cancelled cues and most routine patrol fire. A repeat burst may share its first lock. |
| summary.csv | Optional aggregate. Campaign rows at chapter 0 use one start per seed and include time spent on retries. Chapter and encounter rows count all attempts that reached them. `queen` measures the fight alone and `optional-route` requires both the Queen and chapter clear. `avg_clear_s` excludes losses. |

Enemy and bullet densities sample at 10 Hz. Foes include visible mobile enemies, bridge guards and active gun posts. Boss bodies are separate. Shooters are distinct patrol sources firing in the last two seconds. Overlap groups entries in three-second beats plus the ground battery. `firing_ticks` counts hostile muzzle ticks including bosses. `lull_s` measures the longest muzzle pause and `quiet_s` requires no visible patrols, recent shooters or bullets. Use quiet time on patrol rows. `p10_travel_s` samples bullet age on downward crossings of y=160. A zero means no samples. `hold_pct` measures one-second stationary positions threatened by recorded shots. Gates, chain contact and beams can still force movement.

The 30 Hz gap screen tries a hold plus eight half-speed and eight full-speed headings over 0.4 seconds, starting outside invulnerability. `tight` means at most two survived and includes `blocked` when none survived. `worst_s` marks the end of the tightest sampled window. The screen uses remaining rounds, so impacts, bends and contacts need verification. Each blocked event records a surviving real pilot or replays from chapter entry with unchanged fire and bomb inputs, changing only the last 400 or 800 ms of stick input. It also tests moving for the first 400 ms and releasing the stick for the last 400 ms. `review` means no tested branch escaped. A blocked flag alone cannot prove an unavoidable hit. These diagnostic branches never affect scores or decisions.

## Regression checks

```sh
python3 Tools/Playtest/check.py
python3 Tools/Playtest/check.py Logs/Balance/before Logs/Balance/after
python3 Tools/Playtest/compare.py Logs/Balance/before Logs/Balance/after > Logs/Balance/paired.csv
```

The first command runs small serial, parallel and filtered comparisons plus invalid-argument checks. Passing folders audits existing ledgers, timers, hits, power, bosses, retries and carry. The last command pairs starts by scenario and seed and rejects mismatched selections or streams. Use identical profile settings and retry budgets. `gained` counts losses that became clears and `lost` counts clears that became losses. The active time delta uses only seeds that cleared both versions, with retries included for campaigns. Hits and retries count all starts. A Queen win requires her defeat and the subsequent chapter clear.

In Unity, run the existing EditMode suites including `CampaignBalanceTests`, `FarShoreTests` and `ChainForgeTests` for authored mechanics.

Inspect `events.csv` for hidden fire and guards off screen for three seconds. The runner fails for invalid transitions or positions, missing bosses, wrong route times, unexpected roster totals, a 16-second spawn drought, 60 seconds without boss progress, a 20-second exit stall or a 20-minute chapter timeout. Long misses by a poor aim profile can trigger the progress limit. `Attempt.ExpectedPatrols` records observed guard entries on completed patrols by difficulty. Review those counts when intentionally changing formations. Counts alone cannot catch a same-size substitution.

See [the measured comparison and human checklist](BALANCE.md).
