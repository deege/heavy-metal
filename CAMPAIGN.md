# Wing Riot

The chapter titles follow the song list. Boss names are working names. Each flight targets 4:30–5:30 before optional encounters.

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

## Difficulty through the Black Roost

Run `CampaignBalanceTests.MeasureRoute` in EditMode for a comparable flight through each chapter. The pilot holds fire, moves horizontally and skips bombs to keep the optional Queen out of the comparison. Each chapter starts with four lives.

| Chapter | What to learn | Visible shots P95 | Travel P10 | Opening P10 |
|---|---|---:|---:|---:|
| Escape | Move when the beam stops and return through the gate | 22 | 1.63 s | 186 |
| Bad to the Bone | Follow the opening between drifting pairs | 22 | 1.40 s | 178 |
| Hell’s Bells | Read the answer to each volley before crossing | 38 | 1.32 s | 174 |
| Ridin’ the Storm Out | Leave the lightning lane during a broadside | 28 | 1.32 s | 147 |
| Self Control | Let the faster reflection pass before reversing | 40 | 1.21 s | 154 |
| Screaming for Vengeance | Time the second wave and duck the reversing chain | 31 | 1.10 s | 146 |
| Hammer to Fall | Follow the moving gap until the key forces a change | 28 | 1.08 s | 144 |
| The Temples of Syrinx | Cross during the beam break and choose which core to silence | 42 | 1.20 s | 120 |
| The Last in Line | Plan the next crossing under rear fire and leave the marked dive lane | 37 | 1.15 s | 127 |
| Bat Out of Hell | Follow the jaws, leave the aimed lane and slip between the rings | 173 | 1.16 s | 117 |

These are automated simulation results. P95 shows the 95th percentile of visible hostile rounds. P10 shows the faster or narrower tenth of observations. Travel measures projectile age on downward crossings of y = 160 and excludes advance warnings. Opening measures the widest horizontal space near the saddle that stayed clear of bullets for half a second, in 1280 × 800 game units. It accounts for the saddle hitbox and excludes enemies, lightning, beams, gates and chains. Use playtests to judge how readable the combined hazards feel.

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
