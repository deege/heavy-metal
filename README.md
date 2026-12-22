# Wing Riot

Wing Riot is a vertical 2D bullet hell. Escape takes you through a cliffside prison. The Drowned Coast takes you past the blockade and into a maelstrom. Each level targets 4:30–5:30 of flight, depending on boss fights.

Open this folder in Unity **6000.7.0f1**, load `Assets/Scenes/Escape.unity` and press Play. Use a 16:10 Game view (1280×800 recommended). Select either level with Left/Right, the D-pad or the left stick. Confirm to start or skip the chapter. Confirm after Escape to continue to Level 2. Retry restarts the current flight immediately.

With the editor closed, run `Tools/build-mac.sh` to keep the two latest successful Mac builds at `Builds/Wing Riot.app` and `Builds/Previous/Wing Riot.app`.

| Action | Keyboard | Gamepad |
| --- | --- | --- |
| Move | WASD or arrows | Left stick or D-pad |
| Fire (hold) | Space or Z | South (A/Cross) or right trigger |
| Bomb ground targets | X | East (B/Circle) |
| Confirm / retry | Enter or Space | South or Start |
| Controls on title / pause in flight | Tab | Y on title / Start in flight |
| Return to menu from flight | Esc | Start → End Flight |

Controller X starts unassigned. In Controls, select a row with up/down, press Enter or A, then press the new key or button. Conflicting bindings swap and changes save locally. Esc or Start cancels or closes. Arrows, left stick and menu shortcuts stay available. Use Restore Defaults to reset.

Dodge with the circled star behind the rider. Gold brackets mark bomb targets. Powder barrels award 250 points and bridge guards award 100 each. When a guard's lantern flares, sidestep or bomb the guard before it fires. One blast can catch both guards. You can keep firing while bombing.

Sidestep the gargoyle's purple arrows. The bronze skull bell fires two fans with a gap down the middle. Harriers ride mechanical hawks and fire parallel shots from their wing guns. Amber beams warn of incoming fans. Fly through the gate opening and fire into the exposed winch.

On the coast, bomb boats, archers, Reef Crushers and surfaced eels. Follow the chevrons to spot charges and harpoons. Break the Leviathan's guns to thin the broadside and shoot the open engine. Destroy both arms to raise the Queen. Move off the bubbling circle before she strikes, then fire at the exposed heart.

Run all EditMode tests in Window → General → Test Runner. They include simulated input and deterministic clears of both levels.

## Art

Local media lives at `../../media/heavy-metal/`. See `01 Early concepts` for the supplied designs, `Source` for editable Blender scenes and illustrations, and `Captures` for gameplay checks. Runtime art is in `Assets/Resources/Art`. Characters and machinery are original Blender sprites. The cover, logo and chapter illustrations are AI-assisted. Reference rights remain with their owners.

The current heroine and bat are in `Source/Ironworks/Rider.blend` alongside the enemy models and fragments. `NightFlight.py` renders eight frames each for level flight, left bank and right bank. `Breakout.py` renders Escape's animated machines, bridge guards and independently aimed boss lamps. The explosion animation is in `Source/Detonation.blend`.

The prison uses selected POLYGON Dark Fortress pieces by Synty Studios under the project's [Synty Store license](https://syntystore.com/pages/licences-overview). Keep editable scenes private. `Source/PrisonDistricts.blend` contains the route in frames 1–17. Its Python script builds on `PrisonWorld.blend` and `PrisonWorld.py` and renders to `Source/DistrictRenders`. Unity uses the flattened scenery and `Resources/Flow` masks for animated water and molten metal.

Audio cues are synthesized in Unity. No licensed recordings.

Level 2 concept sheets are in `03 Drowned Coast concepts`. In `Source/Coast`, Blender 5.2.3 scripts `Tide.py`, `Rogues.py` and `Shore.py` build original enemies and coastal scenes using the Level 1 tools. The scenery adapts selected licensed POLYGON Pirates, Ancient Empire and Dark Fortress meshes. Only flattened renders go into Unity. The new chapter card and corrected illustrations are AI-assisted. Bat anatomy references are in `01 Early concepts`.

Replace `Assets/Resources/Art/Logo.png` to rebrand the title independently of the unlettered `Cover.png`. The app name is the Product Name in Player Settings.
