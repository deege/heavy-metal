# Wing Riot

The chapter titles follow the song list. Boss names are working names. A chapter includes roughly four minutes of travel, a 90-second mid-boss and a 180-second final boss. These are averages. A player who lands more hits can finish sooner.

The wardens sell access to the sky and treat bats as inventory. The ordered rows of numbered cages and one empty cage tell that story without dialogue.

## Side A · The escape

| Chapter | Place | Mid-boss | Final boss |
|---|---|---|---|
| 1. Escape | Cliffside Prison | Searchlight Sentry sweeps, stops and fires a fan along the lit lane. | Gatekeeper drops sections between opposing sweeps. Slip through and shoot the winch. |
| 2. Bad to the Bone | Bone Gorge | Ribcage Rider dives between ribs, fires across the gap and climbs out opposite. | Bone Wyvern weaves through the skeleton, alternating broad fans. A late tail sweep forces a lane change through the last fan. |
| 3. Hell’s Bells | The Bell Towers | Twin Gargoyles dive over the canal and trade staggered volleys. | The Cathedral Guardian and its gargoyles fire three crossing spreads. A slow ring expands from its rose window. At half health, a second ring follows with a gap down the centre. The warning gets out before she silences it. |
| 4. Ridin’ the Storm Out | The Stormline | Lightning silhouettes Cloudbreaker before it bursts through a cloud bank and fires. | Storm Flagship calls escorts from the flanks and below. Lightning marks lanes while the broadside travels. |
| 5. Self Control | The Far Shore | Millwing Squadron threads fast bursts through slow spreads. | The Pursuer starts with escorts, then alternates a spiral and aimed bursts before overlapping them. Only after the duel does the prison transport pass below. |

The Drowned Coast is the opening of chapter 4. The Abyssal Queen is a secret encounter before the climb above the clouds.

In Self Control, the warning from the Bell Towers has reached the Crown. Its patrols defend the Far Shore, while villagers continue working beside the canal. The Pursuer retreats on her white eagle. The rose and windmill insignia on the prison transport reveals who profits from the numbered cages. The rider turns back.

## Side B · The raid

Increase what the player has to read. Give each new threat a distinct cue and leave a way through.

| Chapter | Place | Mid-boss | Final boss |
|---|---|---|---|
| 6. Screaming for Vengeance | Chain Forge | Stamping Press throws sparks on each strike. Attack between drops. | The Forgemaster swings a glowing chain over furnace fire and signals a late reversal. |
| 7. Hammer to Fall | The Aviary | Rail Marshal slides gun platforms in opposite directions, moving the gap. | After three single volleys, opposite cages fire together. At half health the Jailer also marks the rider with his key. Defeat frees the first bats. |
| 8. The Temples of Syrinx | Sci-fi temples | Temple Sentinel sweeps a beam across an expanding ring. | The Three Cores sweep, emit rings and aim bursts. Destroy them in any order. Surviving cores accelerate and lost attacks stay gone. |
| 9. The Last in Line | Warden’s Keep | The Last Ward closes barricades against rear fire. Preview the next opening before the current one shuts. | The Chief Warden sends an armored bat through narrowing volleys. Break both harness locks in either order to free it and open the mountain. |
| 10. Bat Out of Hell | The Black Roost | The Counterweight Guardian fires through alternating shutters. Its defeat leaves the gate closing. | The Roost Gate reverses a spiral between shutter drops while twin pipe batteries rake the sides. Breaking the left lock adds aimed bursts. Breaking the right adds curling scythes. Shatter the crown to free the swarm. |

## Sword power

| Stage | Shot | Silhouette | Shots per second |
|---:|---|---|---:|
| 1 | Blade | Cyan diamond with a white core | 9.2 |
| 2 | Fork | Two points joined at the tail | 10.0 |
| 3 | Trident | Central blade flanked by two shorter points | 10.9 |
| 4 | Wing | Swept cyan barbs below the trident | 12.0 |
| 5 | Twin Wing | Second pair of violet barbs | 13.3 |
| 6 | Crown | Gold outer points and a white star | 15.0 |

Each shot travels straight from the sword tip and hits once. A winged green gem advances the sword one stage. Every second eligible patrol kill drops one. Kills below y = 100, while a gem is falling or within 18 seconds of a drop do not count. The gem drifts toward the rider and pulls in within 105 units of the saddle. Hits preserve power. A new flight starts at Blade.

## Difficulty through the Black Roost

Easy leaves breaks in patrols, Normal uses the full formations and Hard adds reinforcements. Seals stay available in every mode. Bosses change volley spacing, shot counts and overlapping waves. The selected difficulty carries through retries and chapter changes.

Run `CampaignBalanceTests.CampaignPressureAndBossPacing` in EditMode to repeat the comparison. The pilot starts each chapter with four lives, holds fire, collects gems by contact and skips bombs. The three scores below are for patrols only. Boss columns show mean visible hostile shots on Normal and average fight length across all three modes.

| Level | Easy | Normal | Hard | Mid / final shots | Mid / final seconds |
|---:|---:|---:|---:|---:|---:|
| 1 | 21.3 | 28.0 | 43.2 | 7.2 / 12.2 | 91.7 / 183.1 |
| 2 | 37.4 | 49.2 | 60.7 | 11.2 / 20.4 | 89.8 / 179.2 |
| 3 | 40.1 | 53.8 | 68.9 | 15.1 / 32.3 | 91.1 / 178.6 |
| 4 | 42.9 | 56.3 | 70.1 | 24.4 / 42.5 | 86.6 / 174.0 |
| 5 | 44.8 | 59.2 | 73.5 | 27.3 / 47.1 | 88.6 / 174.7 |
| 6 | 48.3 | 66.0 | 83.0 | 35.4 / 53.5 | 89.9 / 179.1 |
| 7 | 55.5 | 77.5 | 90.7 | 37.8 / 75.3 | 87.0 / 177.3 |
| 8 | 55.9 | 80.0 | 98.0 | 45.9 / 84.6 | 94.2 / 188.5 |
| 9 | 65.6 | 82.5 | 103.7 | 58.8 / 109.3 | 90.8 / 184.8 |
| 10 | 79.2 | 93.6 | 108.7 | 79.6 / 163.0 | 90.5 / 179.5 |

Across 30 simulated clears, mid-bosses averaged 90.0 seconds and final bosses 179.9 seconds. Individual encounters ranged from 67.6 to 112.3 seconds and 167.6 to 209.6 seconds respectively. The optional Queen is measured separately by `CoastTests.ClearCoast`.

### Reading the pressure score

The pilot samples every 0.1 seconds. Each of the following contributes 25 points at the stated reference value, with no cap.

- **Movement** reaches 25 points when 20% of sampled saddle positions would intersect a visible bullet path within the next second if held.
- **Attackers** reaches 25 points at three distinct enemies firing in the preceding two seconds on average.
- **Formations** reaches 25 points when two or more groups fire in 75% of samples. The test estimates groups from three-second entry intervals and counts ground guns as one battery.
- **Projectiles** reaches 25 points at a mean of 25 hostile rounds on screen.

The test requires increasing combined pressure and checks both boss densities independently in each mode and chapter. Individual factors can dip as patterns change. These measurements omit contact hazards, gates and beams, so they cannot establish how readable a fight feels to a player.

### Normal route checks

`CampaignBalanceTests.MeasureRoute` checks the travel time of bullets crossing y = 160 and the widest nearby opening that stays clear for half a second, allowing for the saddle hitbox. P10 marks the faster or narrower tenth of observations. P95 marks the upper five percent of visible shot counts. These checks exclude boss fights.

| Chapter | What to learn | Visible shots P95 | Travel P10 | Opening P10 |
|---|---|---:|---:|---:|
| Escape | Move when the beam stops and return through the gate | 13 | 1.76 s | 201 |
| Bad to the Bone | Follow the opening between drifting pairs | 18 | 1.37 s | 186 |
| Hell’s Bells | Read the answer to each volley before crossing | 29 | 1.22 s | 180 |
| Ridin’ the Storm Out | Leave the lightning lane during a broadside | 26 | 1.29 s | 140 |
| Self Control | Let the faster reflection pass before reversing | 35 | 1.37 s | 173 |
| Screaming for Vengeance | Time the second wave and duck the reversing chain | 31 | 1.03 s | 156 |
| Hammer to Fall | Follow the moving gap until the key forces a change | 38 | 0.94 s | 131 |
| The Temples of Syrinx | Cross during the beam break and choose which core to silence | 39 | 1.21 s | 120 |
| The Last in Line | Plan the next crossing under rear fire and leave the marked dive lane | 39 | 1.12 s | 120 |
| Bat Out of Hell | Follow the jaws, leave the aimed lane and slip between the rings | 49 | 1.16 s | 118 |

## Original chapter palettes

Use these sRGB colors for the environment, from shadow through midtone to accent. The rider, saddle, hostile fire and warning cues keep their combat colors.

| Chapter | Shadow | Midtone | Accent |
|---|---|---|---|
| 1. Escape | Iron `#171A22` | Slate `#414C60` | Torch amber `#E8A34A` |
| 2. Bad to the Bone | Dry earth `#332021` | Terracotta `#A4563D` | Bone `#E8D1A7` |
| 3. Hell’s Bells | Blackwater `#102B2A` | Verdigris `#42766A` | Tarnished brass `#B29A5C` |
| 4. Ridin’ the Storm Out | Midnight violet `#1F1836` | Storm purple `#65547F` | Lavender `#B9A6D8` |
| 5. Self Control | Dusty wine `#553647` | Dusk rose `#C98386` | Peach `#F3B887` |
| 6. Screaming for Vengeance | Coal `#251814` | Oxide `#8F351F` | Molten orange `#FF781E` |
| 7. Hammer to Fall | Forest black `#1B261E` | Moss `#526344` | Parchment `#C9BD91` |
| 8. The Temples of Syrinx | Black glass | Ivory stone | Acid-green circuitry |
| 9. The Last in Line | Black plum `#21121F` | Crimson `#821E41` | Cold silver `#A7A8B9` |
| 10. Bat Out of Hell | Deep indigo `#10152C` | Mineral blue `#293C68` | Moonstone `#D8DFEB` |

Chapter 8 has no approved hex values yet.

[Original ten-level lineup](https://chatgpt.com/?messageId=Sentinel_044ccdf76218819188cfb3f4bcc48f82)
