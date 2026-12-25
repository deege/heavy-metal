# Wing Riot

Wing Riot is a vertical 2D bullet hell. All ten chapters are playable in [campaign order](CAMPAIGN.md). Allow about 8½ minutes per chapter, plus three minutes for the optional Abyssal Queen.

## Created
- Created on 2026-12-20 12:04:04 -0700.
- First commit on 2026-12-21 14:34:20 -0700.

## Getting Started

Open this folder in Unity **6000.7.0f1**, load `Assets/Scenes/Escape.unity` and press Play. Use a 16:10 Game view (1280×800 recommended). Use the arrows, D-pad or left stick on the title screen. Left/Right selects one of ten chapters. Up/Down changes difficulty from the Normal default to Hard/Easy. Confirm to start or skip the chapter. Confirm after a clear to advance. Chapter 10 returns to the menu. Retry restarts the current flight immediately.

With the editor closed, run `Tools/build-mac.sh` to keep the two latest successful Mac builds at `Builds/Wing Riot.app` and `Builds/Previous/Wing Riot.app`.

On iPhone, turn to landscape. Tap either side of the chapter and difficulty rows to change them. Tap Start, then tap anywhere to skip the comic. Hold a thumb down to fire and drag it like a stick to steer. Tap Bomb with another finger for ground attacks. Pause lets you resume or end the flight.

| Action | Keyboard | Gamepad |
| --- | --- | --- |
| Move | WASD or arrows | Left stick or D-pad |
| Fire (hold) | Space or Z | South (A/Cross) or right trigger |
| Bomb ground targets | X | East (B/Circle) |
| Confirm / retry | Enter or Space | South or Start |
| Settings on title / pause in flight | Tab | Y on title / Start in flight |
| Return to menu from flight | Esc | Start → End Flight |

Controller X starts unassigned. In Settings, select a row with up/down, press Enter or A, then press the new key or button. Conflicting bindings swap and changes save locally. Esc or Start cancels or closes. Arrows, left stick and menu shortcuts stay available. Use Restore Defaults to reset.

Collect the green winged gems to upgrade the sword from Blade to Crown in five steps. From Fork onward, every third shot adds short-range shards. Fly closer to land more hits. The HUD shows the current shot and stage. Each damaging hit costs one stage, down to Blade. Continue after a clear to keep your remaining power. Retrying or starting from the menu resets the sword to Blade.

Open Settings on the title screen or pause in flight to toggle Screen Shake, Flashes and Vibration. Each choice saves automatically. Disabling flashes also hides comic impact and milestone effects.

Graze enemy shots near the saddle for 25 points each. Every five grazes raise the graze multiplier by one, up to ×5. Damage or a 2.5-second gap ends the chain.

Dodge with the circled star behind the rider. Gold brackets mark bomb targets. Bomb skull-marked powder kegs for 250 points. Time the blast to catch nearby fliers, ground defenders and bridge guards. Guards award 100 points each. When a guard's lantern flares, sidestep or bomb the guard before it fires. You can keep firing while bombing.

**1. Escape** — Sidestep the gargoyle's purple arrows. The bronze skull bell fires two fans with a gap down the middle. Harriers ride mechanical hawks and fire parallel shots from their wing guns. Amber beams warn of incoming fans. Shoot the Sentry’s gold-ringed lens after it fires. Fly through the gate opening and fire into the exposed winch.

**2. Bad to the Bone** — Bone Gorge has 11 fliers and four ground enemies. Bomb the Bone Ballista, Ossuary Mortar, Crag Scorpion and Grave Oracle before their orange rings close. Lead the Ribcage Rider across the gorge. Move away from the Wyvern’s hollow tail markers before the spine sweeps in.

**3. Hell’s Bells** — Eleven fliers patrol the canal. Sidestep the Chimera’s marked dive and watch for timed mines and returning blades. Bomb Watchmen, Braziers, Capstans and Basilisks on docks and bridges. Sidestep the gold sight when a rooftop sniper locks on, or bomb the firing deck. Track the gold target as the Twin Gargoyles dive. Shoot the Cathedral Guardian’s rose window when the gold ring appears. At half health, slip through the centre of the slower echo after the Great Toll.

**4. Ridin’ the Storm Out** — Face 11 fliers and four bombable surface enemies. Bomb the three pink-ringed seals on the Drowned Coast. Each darkens the sea and opens an eye beneath the score. All three awaken the optional Abyssal Queen. Destroy both arms and attack her heart. Lightning silhouettes warn of Cloudbreaker and incoming patrols. Break the Escort’s shield with three shots and dodge the Dragoon’s spear on its return. Destroy the Storm Flagship’s guns and fire into the engine. Watch for a Storm Ray on the opposite flank during lightning cycles. Leave purple lanes before lightning strikes.

**5. Self Control** — Bomb the five types of royal defenses. Powder wagons damage nearby patrols. Release fire when the Rose Duelist raises her shield. Break a Millwing rotor to silence its escort or aim straight for the lion. Wait for the Pursuer’s lance sight to stop tracking before dodging. After the duel, watch the transport pass below.

**6. Screaming for Vengeance** — Select left five times from Escape to raid the Chain Forge. Bomb fuse carts beside the nail batteries. Watch the Stamping Press throw sparks and shoot its blue lens between drops. Aim for the Forgemaster’s visor. Duck below his chain, avoid the glowing vents and watch for red arrows before the chain reverses.

**7. Hammer to Fall** — Select left four times from Escape. Dodge the marked dives and bomb the powder trains beside the Twin Batteries. Each battery locks both barrels on your last marked position. Move when the sight stops tracking. Follow the Rail Marshal’s narrowing gap and shoot the locomotive lens. Beyond the Marshal, let the skiff’s spear split around you. Watch for a gap in the Dryad’s falling thorns. At the Cage Lifts, wait for the second battery round before returning to the mark. Hit the Jailer’s chest lock while the cage guns rotate. Leave the key’s marked lane to free the first six bats.

**8. The Temples of Syrinx** — Select left three times from Escape. Bomb six types of temple defenses. Watch for halos returning off the walls, ink splitting into rings and the Oracle’s eyes taking a second aim. Cross during the break in the Temple Sentinel’s green beam. In the Inner Sanctum, destroy the three masks in any order. The left controls the beam, the centre the expanding rings and the right the aimed bursts. The surviving cores speed up.

**9. The Last in Line** — Select left twice from Escape. Bomb the defenses along the walls. At the Last Ward, follow the opening between the teeth and watch the pale brackets for the next gap. Move out of the Chief Warden’s marked dive lane. Break the two harness locks in either order to free the bat and open the mountain.

**10. Bat Out of Hell** — Select left once from Escape. Bomb the six types of ledge defenses. Follow the pale brackets through the Counterweight Guardian’s shutters and shoot its winch. At the Roost Gate, break the glowing locks from left to right, then hit the crown. Follow the gaps in the reversing spiral. Dodge the fast shots in the side volleys, then leave the marked lane before the harpoons fire. The right lock adds scythes that curl against the spiral.

Run all EditMode tests in Window → General → Test Runner. They include simulated input and deterministic clears of all ten chapters. See [campaign balance](CAMPAIGN.md#difficulty-through-the-black-roost) for the three-mode comparison.

For silent campaign playtests, run `Tools/playtest.sh` from the project root. See the [runner and reports](Tools/Playtest/README.md) and [before/after findings](Tools/Playtest/BALANCE.md).

## Art

The [Escape kickoff](https://chatgpt.com/?messageId=Sentinel_9f2ee42be39c8191ae7df1fd38cac675) covers the first build. Its playtest checks searchlight warnings, the gate opening and the exposed winch at 1280×800 and 16:9.

Local media lives at `../../media/heavy-metal/`. See `01 Early concepts` for the supplied designs, `Source` for editable Blender scenes and illustrations, and `Captures` for gameplay checks. Runtime art is in `Assets/Resources/Art`. The Bob studies are experiments. Characters and machinery are original Blender sprites. The cover and logo are AI-assisted. Reference rights remain with their owners.

The heroine and bat are in `Source/Ironworks/Rider.blend`. `NightFlight.py` renders 16 frames each for level flight, left bank and right bank at 28 fps. `Noctule.py` rigs the continuous wing and tail membrane using the painted dorsal view in `01 Early concepts/Giant-Bat-Reference-Flight.png`. The explosion animation is in `Source/Detonation.blend`. In `Source/SideA/Escape`, `Breakout.py` renders the painted enemies and boss mechanisms. `Pack.swift` keeps Escape's versions of shared enemies separate. The AI-assisted turnarounds and material atlas live in `01 Early concepts/Model references`.

The prison uses selected POLYGON Dark Fortress pieces by Synty Studios under the project's [Synty Store license](https://syntystore.com/pages/licences-overview). Keep editable scenes private. `Source/SideA/Escape/Stonework.py` maps painted textures onto the meshes from `Source/PrisonDistricts.blend` and the separate moving assemblies. Unity layers the renders and uses `Resources/Flow` masks for animated water and molten metal.

The wordless chapter cards use AI-assisted illustrations. The Unity chapter shader applies the [campaign palettes](CAMPAIGN.md#original-chapter-palettes) separately from the combat cues. In `Source/SideA/BoneGorge`, `Ossuary.py` renders the animated cast from Blender meshes painted with the AI-assisted turnarounds in `01 Early concepts/Bone Gorge`. `Badlands.py` textures the original `Overpass.py` rock and fossil scenes, including licensed Dark Fortress geometry. Only the rendered sprites ship. See `Captures/Side A/Bone Gorge/Painted` for gameplay and the lineup.

In `Source/SideA`, `Chapters.py` builds the airship. `BellCity/Painted/Canals.py` textures the 16 original canal districts, including licensed Dark Fortress statues, and renders the mill wheel separately. `Concert.py` and `Toll.py` in the same folder animate all 16 enemies and the Cathedral Guardian. They use three-view references in `01 Early concepts/Hells Bells` and painted details from the project’s AI-assisted Escape, Bone Gorge, Hell’s Bells and Chain Forge sheets. See `Captures/Side A/Hells Bells/Painted` for the lineup and gameplay.

Combat effects and ten chapter ambience loops in `Assets/Resources/Audio` were edited from original OpenAI Sound recordings. The source reels and edit script live in the media folder under `Source/Flight Audio`. Unity synthesizes the warning, bell and chapter cues.

Early coastal concept sheets are in `03 Drowned Coast concepts`. In `Source/Coast`, Blender 5.2.3 scripts `Tide.py`, `Rogues.py` and `Shore.py` build original enemies and coastal scenes using the Level 1 tools. The scenery adapts selected licensed POLYGON Pirates, Ancient Empire and Dark Fortress meshes. Only flattened renders go into Unity. The coastal illustration is retained in the media archive. Bat anatomy references are in `01 Early concepts`.

In `Source/SideA/Stormline`, `Fleet.py` builds the five storm patrols. In its `Painted` folder, `Monsoon.py` fits painted details from the project’s AI-assisted concept sheets to the 15 enemies and three bosses. `Shoals.py` textures the 12 coastal scenes and `Pack.swift` checks the frames and packs the patrols. See `01 Early concepts/Stormline` for three-view studies and `Captures/Side A/Stormline/Painted` for the lineup and gameplay.

In `Source/SideA/FarShore`, `Court.py` and `Pursuer.py` animate the cast. `Estates.py` builds the districts and transport with original models and licensed Synty POLYGON assets from Pirates, Ancient Empire and Fantasy Village. In `Painted`, `RoseCourt.py` and `Fresco.py` apply details from the project’s AI-assisted concept art to the original rigs and scenery. Masque.py animates the guards. Depth.py and Elevation.swift bake the riverbanks and rooftop heights for parallax. Only rendered assets and the two AI-assisted comic panels ship. See `01 Early concepts/Far Shore` for three-view studies and `Captures/Side A/Self Control/Painted/Mounts` for the lineup and gameplay.

In `Source/SideB/ChainForge`, `Foundry.py`, `Cast.py` and `Attack.py` animate 16 enemies and two bosses using the AI-assisted three-view sheets in `06 Screaming for Vengeance concepts`. `Relief/Refinish.py` maps ImageGen paint onto the original `Works.py` and `Rigging.py` models and renders separate decks and machinery for parallax. Selected Synty POLYGON Dungeon Realms meshes use the project's Synty Store license. Only renders ship. See `Captures/Side B/Chain Forge/Relief` for gameplay.

In `Source/SideB/Aviary`, Blender scripts `Mechanisms.py`, `Joints.py` and `Outfit.py` animate jointed, painted parts. `Canopy.py` renders the rail forest. `Ordnance.py` renders the twelve projectile designs in `AviaryRounds.png`. The AI-assisted three-view studies, paint atlas and chapter card live in `07 Hammer to Fall concepts`. Rail, chain and cage meshes from POLYGON Dungeon Realms and Dungeon use the project’s Synty Store licenses. Only rendered images ship. See `Captures/Side B/Aviary/Articulation` for the animated lineup.

In `Source/SideB/Syrinx`, `Mechanisms.py` and `Joints.py` animate jointed, painted parts using the five AI-assisted three-view sheets in `08 The Temples of Syrinx concepts/Model references`. `Canticle.py` renders twelve projectiles. `Precincts.py` applies original paint to the galleries and selected Synty Store assets from POLYGON Ancient Egypt and Dungeon. Only rendered art enters Unity. See `Captures/Side B/Syrinx/Articulation` for the animated lineup.

In `Source/SideB/Keep`, `Mechanisms.py` and `Joints.py` use the AI-assisted front, overhead and side sheets in `09 The Last in Line concepts/Model references`. `FlightBones.py` rigs the same bat for the mounted and freed takes. `Precincts.py` applies painted materials to original masonry and selected Synty Store POLYGON Dark Fortress models. Only rendered sprites enter Unity. See `Captures/Side B/Keep` for the flight comparison, lineup and gameplay frames.

Replace `Assets/Resources/Art/Logo.png` to rebrand the title independently of the unlettered `Cover.png`. The app name is the Product Name in Player Settings.

In `Source/SideB/Roost`, `Mechanisms.py` and `Joints.py` animate the 16 enemies and both bosses from the five AI-assisted three-view sheets in `10 Bat Out of Hell concepts/Model references`. `06.png` is the revised Cave Cantor portrait. `Flock.py` renders the Noctule rig from behind, and `Viaduct.py` builds the foreground towers for the sunrise. `Quarry.py` textures the shaft and machinery using original geometry and selected Synty Store POLYGON Dungeon, Dungeon Realms and Dark Fortress meshes. Only the rendered artwork goes into Unity.
