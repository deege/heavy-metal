# Wing Riot

The chapter titles follow the song list. Boss names are working names. A chapter includes roughly four minutes of travel, a 90-second mid-boss and a 180-second final boss. These are averages. A player who lands more hits can finish sooner.

The wardens sell access to the sky and treat bats as inventory. The ordered rows of numbered cages and one empty cage tell that story without dialogue.

## Side A · The escape

| Chapter | Place | Mid-boss | Final boss |
|---|---|---|---|
| 1. Escape | Cliffside Prison | Searchlight Sentry sweeps, stops and fires a fan along the lit lane. Its lens opens until the next sweep. | Gatekeeper drops sections between opposing sweeps. Slip through and shoot the winch. |
| 2. Bad to the Bone | Bone Gorge | Ribcage Rider dives between ribs, fires across the gap and climbs out opposite. | Bone Wyvern weaves through the skeleton, alternating broad fans. A late tail sweep forces a lane change through the last fan. |
| 3. Hell’s Bells | The Bell Towers | Twin Gargoyles dive over the canal and trade staggered volleys. | The Cathedral Guardian and its gargoyles fire three crossing spreads. A slow ring expands from its rose window. At half health, a second ring follows with a gap down the centre. The warning gets out before she silences it. |
| 4. Ridin’ the Storm Out | The Stormline | Lightning silhouettes Cloudbreaker before it bursts through a cloud bank and fires. | Storm Flagship calls escorts from the flanks and below. Lightning marks lanes while the broadside travels. Once both guns fall, a Storm Ray joins the escort during lightning cycles. |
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

The main shot always travels straight from the sword tip. Each upgrade opens with a spread, followed by two single shots. Holding fire repeats that three-shot cycle. Every shard travels independently, deals one hit and fades at its range limit. Moving closer lets more shards reach the same target.

| Stage | Shot | Spread count including center | Side pattern | Shard range | Center shots/s |
|---:|---|---:|---|---:|---:|
| 1 | Blade | 1 | Straight diamond | — | 9.2 |
| 2 | Fork | 2 | One shard alternates left and right at 14° | 140 | 10.0 |
| 3 | Trident | 3 | Fixed pair at ±16° | 161 | 10.9 |
| 4 | Wing | 4 | Pair sweeps from ±12° to ±33° and back, with one alternating outer shard at 46° | 182 | 12.0 |
| 5 | Twin Wing | 5 | Two fixed pairs at ±14° and ±32° | 203 | 13.3 |
| 6 | Crown | 7 | Three pairs alternate between ±12°/25°/38° and ±18°/31°/44° | 224 | 15.0 |

A winged green gem advances the sword one stage. Every second eligible patrol kill drops one. Kills below y = 100, while a gem is falling or within 18 seconds of a drop do not count. The gem drifts toward the rider and pulls in within 105 units of the saddle.

Losing a life drops the sword one stage, down to Blade. Hits during invulnerability cost nothing. Continuing after a clear carries the remaining stage into the next chapter. A retry or a start from the main menu begins at Blade.

## Difficulty through the Black Roost

Easy leaves breaks in patrols, Normal uses the full formations and Hard adds reinforcements. Seals stay available in every mode. Bosses change volley spacing, shot counts and overlapping waves. The selected difficulty carries through retries and chapter changes.

Run `CampaignBalanceTests.CampaignPressureAndBossPacing` in EditMode to repeat the comparison. For consistent comparisons, the pilot starts each chapter independently with four lives and Blade, holds fire, collects gems by contact and skips bombs. The three scores below are for patrols only, excluding boss fights and scripted exits. Boss columns show mean visible hostile shots on Normal and average fight length across all three modes.

| Level | Easy | Normal | Hard | Mid / final shots | Mid / final seconds |
|---:|---:|---:|---:|---:|---:|
| 1 | 21.8 | 26.8 | 44.5 | 7.2 / 12.2 | 94.3 / 181.1 |
| 2 | 36.3 | 48.0 | 59.2 | 11.2 / 20.4 | 87.3 / 167.1 |
| 3 | 38.4 | 51.4 | 64.9 | 15.1 / 32.3 | 91.1 / 177.5 |
| 4 | 40.5 | 54.3 | 69.2 | 24.4 / 40.6 | 94.5 / 180.4 |
| 5 | 46.9 | 61.7 | 77.1 | 26.6 / 46.7 | 95.6 / 178.8 |
| 6 | 48.2 | 64.7 | 81.7 | 35.4 / 53.5 | 86.7 / 179.0 |
| 7 | 52.5 | 74.5 | 91.0 | 38.0 / 75.3 | 87.0 / 185.5 |
| 8 | 54.4 | 76.4 | 91.9 | 46.2 / 83.9 | 97.4 / 186.6 |
| 9 | 65.2 | 80.5 | 97.3 | 59.5 / 109.7 | 89.8 / 190.4 |
| 10 | 81.7 | 99.9 | 110.7 | 79.6 / 164.7 | 85.5 / 178.1 |

Across 30 simulated clears, mid-bosses averaged 90.9 seconds and final bosses 180.5 seconds. Individual encounters ranged from 67.5 to 116.5 seconds and 165.6 to 201.6 seconds respectively. The optional Queen is measured separately by `CoastTests.ClearCoast`.

The [seeded playtest report](Tools/Playtest/BALANCE.md) compares three reaction profiles, including bombing, retries, power carry and the optional Queen. The scripted pilot above uses its own aiming policy and provides a separate regression check.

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
| Escape | Move when the beam stops and return through the gate | 14 | 1.76 s | 200 |
| Bad to the Bone | Follow the opening between drifting pairs | 18 | 1.39 s | 185 |
| Hell’s Bells | Read the answer to each volley before crossing | 29 | 1.23 s | 182 |
| Ridin’ the Storm Out | Leave the lightning lane during a broadside | 25 | 1.29 s | 140 |
| Self Control | Let the faster reflection pass before reversing | 35 | 1.38 s | 168 |
| Screaming for Vengeance | Time the second wave and duck the reversing chain | 31 | 1.07 s | 156 |
| Hammer to Fall | Follow the moving gap until the key forces a change | 34 | 0.96 s | 137 |
| The Temples of Syrinx | Cross during the beam break and choose which core to silence | 35 | 1.23 s | 119 |
| The Last in Line | Plan the next crossing under rear fire and leave the marked dive lane | 35 | 1.14 s | 120 |
| Bat Out of Hell | Follow the jaws, leave the aimed lane and slip between the rings | 53 | 1.17 s | 117 |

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
