# Wing Riot • Campaign balance, 25 December 2026

**The largest change is at the Roost Gate.** On Hard, the intermediate pilot cleared Chapter 10 from Blade in 26 of 48 starts, up from 7. The peak reached 298 live enemy shots. The revised harpoon fan leaves a wider gap between its rounds. The largest remaining problem is the opening difficulty jump into Bone Gorge.

## Experiment

Compared `7a0295d` with `e5d4ba8` using the same driver, stock profiles and seeds 101–148. Each version has 4,320 chapter starts with Blade, 432 full campaign starts with power carry and one retry allowed per chapter, and 432 Chapter 4 starts hunting seals. All use four lives per attempt. Seeds vary reaction, aim, bombing and mistakes. The level scripts stay fixed. These results measure how control choices affect outcomes. Human completion rates remain unknown.

```sh
Tools/playtest.sh --seed 101 --seeds 48 --workers 6 --out Logs/Replay
python3 Tools/Playtest/check.py Logs/Replay
```

See [commands, fields and limitations](README.md). The local, ignored `Logs/Balance/{before,after}` folders hold all four raw CSVs plus summaries. `Logs/Balance/paired.csv` compares like seeds. All measurements used silent, managed production rules with no scene, special damage, privileged movement or extra lives. The offline branch search ran after a suspected trap and never fed the pilot.

## Independent starts

Clears rose from **2,925 to 3,062 of 4,320** (67.7% → 70.9%). There were 194 gains, 57 regressions and 2,868 wins in common. The final Storm Ray pass cost one beginner Easy win in Chapter 4. Beginner clears fell from 237 to 212, intermediate rose from 1,312 to 1,412, and expert rose from 1,376 to 1,438 out of 1,440 each.

Across 1,440 independent attempts per difficulty, clears rose from 1,024 to 1,086 on Easy, 985 to 1,030 on Normal and 916 to 946 on Hard.

Each triple shows **Easy / Normal / Hard** clears out of 48 per setting. Arrows compare old → new. A single value means no change in the displayed statistic. The last column pools all 432 starts per chapter.

| Chapter | Beginner | Intermediate | Expert | Clear % |
|---|---|---|---|---:|
| 1. Escape | 47/47/7 → 46/40/1 | 48/48/48 | 48/48/48 | 90.0 → 86.8 |
| 2. Bad to the Bone | 2/1/2 → 11/3/5 | 48/48/48 | 48/48/48 | 67.8 → 71.1 |
| 3. Hell’s Bells | 24/11/1 | 48/48/48 | 48/48/48 | 75.0 |
| 4. Ridin’ the Storm Out | 27/15/4 → 26/15/4 | 48/48/48 | 48/48/48 | 77.3 → 77.1 |
| 5. Self Control | 6/0/0 → 5/0/0 | 48/48/48 → 48/48/47 | 48/48/48 | 68.1 → 67.6 |
| 6. Screaming for Vengeance | 2/0/0 → 3/0/0 | 48/48/46 → 48/48/45 | 48/48/48 | 66.7 |
| 7. Hammer to Fall | 1/0/0 | 48/48/48 | 48/48/48 | 66.9 |
| 8. The Temples of Syrinx | 4/1/1 | 48/48/48 | 48/48/48 | 68.1 |
| 9. The Last in Line | 19/10/5 → 6/2/2 | 48/48/48 | 48/48/48 | 74.5 → 69.0 |
| 10. Bat Out of Hell | 0/0/0 | 5/6/7 → 48/46/26 | 23/30/27 → 48/48/46 | 22.7 → 60.6 |

The next table uses the intermediate profile across difficulties. Times in seconds average successful chapter runs or completed encounters, excluding the post-boss exit. Hits include failed attempts. Tight counts use all three profiles and include windows with zero straight exits. Different survivors can change the timing averages. Use the paired CSV to compare only matched clears.

| Chapter | Active | Mid | Final | Hits/start | Tight windows |
|---|---:|---:|---:|---:|---:|
| 1 | 432.7 → 448.5 | 27.1 → 42.8 | 149.6 → 149.7 | 0.11 → 0.15 | 12 → 14 |
| 2 | 656.2 → 534.5 | 101.2 → 90.3 | 315.0 → 204.2 | 0.01 → 0.02 | 0 → 1 |
| 3 | 480.4 | 76.7 | 163.7 | 0.04 | 5 |
| 4 | 484.3 | 63.2 | 189.1 | 0.09 → 0.1 | 3 |
| 5 | 461.0 → 460.4 | 78.8 → 78.5 | 142.3 → 142.1 | 0.49 → 0.31 | 60 → 17 |
| 6 | 488.1 → 486.8 | 76.4 | 171.7 → 170.4 | 1.02 → 0.68 | 9 → 10 |
| 7 | 477.7 | 66.7 | 171.0 | 0.22 | 13 |
| 8 | 522.2 | 76.7 | 205.5 | 0.17 | 53 |
| 9 | 503.3 → 505.7 | 73.8 → 75.6 | 189.5 → 190.1 | 0.08 → 0.17 | 12 → 16 |
| 10 | 442.5 → 433.9 | 72.3 | 130.5 → 121.6 | 3.79 → 1.67 | 326 → 135 |

## Why the changes matter

1. **Escape.** The Sentry could be killed during its sweep, taking just 27 seconds on average for the intermediate pilot. Its exposed lens now follows the shot, teaching the Gatekeeper’s gold vulnerability cue. The opportunity lasts 1.7 seconds per cycle. Beginner Normal lost seven clears. Check whether the new cue is sufficiently obvious.
2. **Bad to the Bone.** Shots through the painted chest behind the jaw could pass through both dragons. The vulnerable area follows the same bank as the drawing and excludes the outer wings. The Wyvern lost 111 seconds of intermediate fight time without a health cut.
3. **Hell’s Bells.** No tuning. The final took 164 seconds and had few tight windows. The slower echo and sniper combinations need a readability check before increasing density.
4. **Ridin’ the Storm Out.** A focused Normal trace across the 48 intermediate seeds found about 65 seconds per fight with both guns gone. Mean live shots fell from 40.9 to 2.9. A destroyable Storm Ray now flashes in from the opposite flank during disarmed lightning cycles, lifting that phase to 8.8. The guns stay disabled. The Queen is separate.
5. **Self Control.** A tilted Thorn Witch row descended almost as slowly as its caster. Successive walls closed each other’s openings. A constant downward component of 204 keeps the alternating gaps apart. The existing scripted pilot’s narrowest sampled gap increased from 10 to 45 units. One fewer Hard intermediate clear illustrates the tradeoff with faster rounds.
6. **Screaming for Vengeance.** The chain braked beside a vent. Moving the reversal to the midpoint increased the smaller nominal clearance from 8 to 46 units. Inferred chain hits fell from 111 to 52. Total clears stayed flat.
7. **Hammer to Fall.** No tuning. Normal final pressure rose naturally with the rotating ring. Intermediate hits fell relative to the forge. Inspect the angle changes before adding more fire.
8. **The Temples of Syrinx.** No tuning. The shortest observed burst interval was 0.267 s on the shared lock’s follow-up. The default target order favours the ring core. The alternate orders are measured below.
9. **The Last in Line.** A stationary weak-point lane largely bypassed the rear volley. After three introductory rows an additional marked lance contests a flank while the centre stays clear. The Warden’s fast keys angle inward and the second lock aims on both beats. The slower ranks still leave the dive corridor open. Threats to a one-second hold rose from 0.03% to 5.91% at the Ward and 4.23% to 8.47% at the Warden.
10. **Bat Out of Hell.** Battery windups used the Normal row count even on Easy and Hard. They now match actual rows. A short-range harpoon spacing of about 27 units pinched a 28-unit combined diameter. The new spacing exceeds 38 at the same starting height even on Hard. Easy, Normal and Hard fire one, two and three salvos per mark. Inferred Gate harpoon hits fell from 829 to 255. Shutters, rings, spirals and lock sequencing remain.

No boss health, sword progression, graze scoring, palette or art asset changes.

## Pressure and pacing

Intermediate, revised game. Patrol scores use [the campaign formula](../../CAMPAIGN.md#reading-the-pressure-score) on time-weighted completed patrol segments. Boss columns count average visible projectiles on Normal and the highest sampled final-boss count on Hard. They include failed fights.

| Chapter | Easy | Normal | Hard | Mid shots | Final shots | Hard peak |
|---|---:|---:|---:|---:|---:|---:|
| 1 | 21.0 | 29.1 | 44.3 | 7.0 | 12.1 | 36 |
| 2 | 31.5 | 42.3 | 53.6 | 11.2 | 20.4 | 32 |
| 3 | 42.2 | 53.6 | 68.2 | 15.1 | 32.2 | 66 |
| 4 | 37.8 | 52.6 | 65.0 | 24.2 | 29.0 | 77 |
| 5 | 47.3 | 61.3 | 76.0 | 31.8 | 47.0 | 125 |
| 6 | 45.6 | 60.5 | 84.5 | 35.3 | 53.4 | 96 |
| 7 | 51.2 | 69.6 | 83.5 | 37.8 | 75.2 | 121 |
| 8 | 54.0 | 74.6 | 90.7 | 45.9 | 81.2 | 212 |
| 9 | 63.0 | 81.3 | 99.5 | 59.7 | 109.6 | 196 |
| 10 | 81.9 | 102.0 | 116.4 | 79.1 | 148.2 | 298 |

Pressure rises from Easy to Hard throughout, and Chapter 10 is highest on all three settings. Chapter order has local dips, particularly 3 → 4 and 5 → 6. Guns that can be disabled and patrols that can be bombed change exposure. The separate [scripted regression](../../CAMPAIGN.md#difficulty-through-the-black-roost) still passes its increasing pressure and boss-density checks, with 90.9 / 180.5 seconds across 30 clears. The seeded intermediate results averaged 71.3 → 71.9 and 187.8 → 171.6 seconds against the 90 / 180 targets. Boss pace depends heavily on aim and surviving power.

## Campaign and optional route

Each column uses Easy / Normal / Hard. Runs stop after a second loss in a chapter. A retry resets the sword to Blade. A clear carries the remaining stage to the next chapter.

| Profile | Full clears out of 48 | Retries used | Queen reached | Queen defeated | Queen + chapter cleared |
|---|---|---|---|---|---|
| Beginner | 0/0/0 | 52/51/61 → 60/65/51 | 41/43/41 | 17/6/2 | 3/1/0 |
| Intermediate | 15/15/11 → 48/48/42 | 41/39/44 → 1/0/17 | 48/48/48 | 48/48/45 | 48/48/45 |
| Expert | 37/30/39 → 48/48/48 | 24/30/19 → 0/0/3 | 48/48/48 | 48/48/47 | 48/48/47 |

Full clears rose from **147 to 282 of 432**, with 361 → 197 retries. All 147 previous winners still cleared. Raw campaign hits include different amounts of play because later chapters disappear after a loss.

Queen columns use separate starts, 48 per cell. Two Hard beginners broke all seals but died before entry. Intermediate Queen kills took 119, 117 and 120 seconds on average. Both versions had 288 complete optional wins. Reaching her, defeating her and surviving the rest of the chapter are distinct outcomes.

## Chapter 8 target choice

In an additional 864 full chapter starts the intermediate pilot chose each of the six orders across all modes and seeds. The left core fires the beam, centre emits rings and right fires bursts. The pilot initially drifted onto the centre when asked to fire right because it kept returning for a beam crossing. Approaching the right target higher up while the beam core survives solved this control issue. No boss rules changed. Every completed run destroyed the cores in the requested order. All three losses were on Hard.

| Order | Clears / 144 | Mean final kill time (s) | Mean visible shots | Mean final hits |
|---|---:|---:|---:|---:|
| LCR | 144 | 196.4 | 126.4 | 0.48 |
| LRC | 143 | 197.1 | 133.3 | 0.38 |
| CLR | 144 | 205.5 | 81.3 | 0.14 |
| CRL | 144 | 207.3 | 33.0 | 0.70 |
| RLC | 142 | 199.6 | 104.4 | 1.16 |
| RCL | 144 | 210.3 | 33.1 | 0.85 |

Leaving the beam until last cuts the projectile count but can still punish a late crossing. Repeat with `Tools/playtest.sh --chapters 8 --config Logs/Balance/cores.json --seed 101 --seeds 48 --out Logs/CoreCheck`. The local summary is `Logs/Balance/cores.csv`. To recreate that config, copy the intermediate profile six times into a JSON array. For each row set both `Name` and `CoreOrder` to the order in the table.

## Validation and limits

Across both versions the primary matrix covered **16,416 chapter attempts** and about 2,068 active hours, excluding repeat runs. The runner detected no stalls, wrong boss order, missing patrol totals, hidden patrol fire, three-second offscreen guard events, bad carry, failed retry transitions or timeouts. The longest revised patrol lull without visible actors, recent shooters or bullets was 4.5 s. The longest gap between patrol entries was 9 s. The longest observed boss damage drought was 12.58 s. Roster totals can miss a like-for-like substitution.

| Independent attempts | Before | After |
|---|---:|---:|
| Hits / lives spent | 6,620 | 5,970 |
| Terminal losses | 1,395 | 1,258 |
| Gems picked up | 23,957 | 23,897 |
| Stages lost | 6,494 | 5,844 |
| Lost stages regained in the same attempt | 3,087 | 3,038 |
| Bombs dropped | 96,659 | 96,661 |
| Grazes | 208,083 | 213,837 |
| Total points | 111,825,150 | 112,466,000 |

Revised wins recovered 504 of 935 lost stages, averaging 25.3 s for those recovered. A final hit can leave no time to recover. Final boss segments alone lost 1,447 stages and collected 63 gems. The lost-stage count includes fatal hits. The expert pilot averaged 135.40 grazes and 34,107 points per attempt. Turning off the graze incentive alone gave 116.51 and 33,313.

The archived graze columns measured changes in the expiring combo and can fail the current nonnegative check. A counting-only replay of all 16,416 archived attempts matched scores, outcomes, lives and ending stages. The table totals lifetime graze events for the 4,320 independent chapter starts per revision. The comparison with the graze incentive off used a separate 1,440 revised starts. These historical results predate the dive timing fix and the chapter 8 patrol adjustment. Run the commands above for fresh reports on the current rules.

The gap screen found 1,325 → 644 tight windows and 131 → 8 with no straight exit across 8,693,920 → 8,414,154 probes in all modes. The revised pilot actually survived five of those eight. Alternate stick inputs starting 800 ms earlier escaped the other three in production rules. **No unavoidable hit was established.** The sampled paths cannot prove every pattern safe. Review Queen seeds 105 (beginner Hard, 161.375 s) and 119 (expert Easy, 170.042 s) and Gate seed 107 (intermediate Hard, independent start, 389.350 s). These are window end times from chapter entry.

Observed minimum warnings included 0.700 s after the searchlight lock, 1.475 s for lightning, 0.808 s for the brake, 0.867 s for the Ward rear gun and 0.783 s for the Gate harpoons. These are simulation intervals. Sprite contrast, occlusion and input latency require hands-on checks.

A temporary managed caller ran **141 NUnit cases** against production source, including the campaign pressure regression and rules across eleven fixtures. A four-worker rerun reproduced all four revised CSVs byte for byte against six workers. The runner’s black-box checks covered serial/parallel equality, subsets, invalid arguments, comparison mismatches, carry, retry, clear and loss ledgers. Unity Test Runner, asset loading, audio, physical controls, mobile performance and rendered frames were outside this run.

## Remaining issues, in priority order

1. **Beginner access and recovery.** The first two chapters accounted for 113 of 144 terminal beginner campaign losses (47 and 66). Easy Chapter 2 wins still required a mean 457 seconds on the Wyvern alone. A slower pilot can repeatedly lose power without seeing a recovery opportunity during the boss. Check player understanding of aim, chest hits and gem collection before changing enemy health or drop rules.
2. **Hard forge spike.** An additional sensitivity check used the arithmetic midpoint of beginner and intermediate parameters, with grazing off. Its revised Hard clears from Chapter 5 through 7 were 39, **9**, 43 of 48 (previously 34, 7, 43). The forge final caused 135 of 177 hits there. Check the returning chain and overlapping hammer fire. The same pilot cleared Easy Bone Gorge 47/48 and Hard Keep 47/48. Success is highly sensitive to the input policy. The extra paired results and settings are in `Logs/Balance/sensitivity.csv` and `sensitivity.json` (2,880 independent starts per version including the graze control).
3. **Late pacing and score.** Intermediate Gate kills averaged 122 seconds, short of 180, while average Hard hold threat remained 29%. Check for a dominant firing position before lengthening the fight. Judge whether the revised harpoons still reward near misses. Check how easily players recognise the required lock sequence and discover the choice of core order in Chapter 8.
4. **Calibration.** The beginner, intermediate and expert averaged 114.5 / 221.3, 71.9 / 171.6 and 61.9 / 156.9 seconds on successful mid / final fights. Beginners disproportionately failed before reaching late bosses. Compare real players’ aim, reactions, bomb habits and stage retention before treating any profile as a target audience.

## Human playtest checklist • pending

Keep audio muted. Record difficulty, device, chapter, stage at entry and at first hit, seconds to kill, failed cues and retries. Use 1280 × 800 and 16:9, then check touch controls on iPhone.

- [ ] **1–2** With a first-time player on Easy, distinguish sweep, lock, projectile and gold opening. Try both ends of the gate. Shoot through the Wyvern chest on each bank, then try a wingtip. Take a hit at low power and time the next pickup.
- [ ] **3–4** Read a sniper through the scenery and cross the Guardian echo. Try zero and three seals. Check the Queen’s bubble lock and return to the storm. Destroy both guns and track the Ray through lightning.
- [ ] **5–6** Cross alternating thorn rows near the aqueduct on both sides. Compare Normal and Hard chain reversals at both vents. Repeat once without bombs.
- [ ] **7–8** Follow moving rails, then read the cage direction through overlapping fire. Destroy each core first in separate attempts and check that surviving attacks accelerate without a false new lock.
- [ ] **9–10** Verify every rear warning has a matching shot. Stay on a side lock, then break toward the centre. On each difficulty count the marked harpoon salvos, graze one, break the last lock and confirm return to the cover.
- [ ] **Across devices** Check keyboard, controller and touch with shake off and on. Confirm sword carry across a chapter change, a four-hit loss, an immediate Blade retry and a chapter-card skip. Check frame pacing and hitbox visibility at the Gate peak.
