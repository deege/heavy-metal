# Wing Riot

Escape is the first level of a vertical 2D bullet hell set in a cliffside prison. A clear targets 4:30–5:30 of flight, depending on boss fights. Pausing stops the clock.

Open this folder in Unity **6000.7.0f1**, load `Assets/Scenes/Escape.unity` and press Play. Use a 16:10 Game view (1280×800 recommended). Start Escape, then confirm again to skip the chapter. Retry starts in flight.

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

Run all EditMode tests in Window → General → Test Runner. They include simulated input and a deterministic playthrough.

## Art

Local media lives at `../../media/heavy-metal/`. See `01 Early concepts` for the supplied designs, `Source` for editable Blender scenes and illustrations, and `Captures` for gameplay checks. Runtime art is in `Assets/Resources/Art`. Characters and machinery are original Blender sprites. The cover, logo and chapter illustrations are AI-assisted. Reference rights remain with their owners.

The current heroine and bat are in `Source/Ironworks/Rider.blend` alongside the enemy models and fragments. `NightFlight.py` renders eight frames each for level flight, left bank and right bank. The explosion animation is in `Source/Detonation.blend`.

The prison uses selected POLYGON Dark Fortress pieces by Synty Studios under the project's [Synty Store license](https://syntystore.com/pages/licences-overview). Keep editable scenes private. `Source/PrisonDistricts.blend` contains the route in frames 1–17. Its Python script builds on `PrisonWorld.blend` and `PrisonWorld.py` and renders to `Source/DistrictRenders`. Unity uses the flattened scenery and `Resources/Flow` masks for animated water and molten metal.

Audio cues are synthesized in Unity. No licensed recordings.

Replace `Assets/Resources/Art/Logo.png` to rebrand the title independently of the unlettered `Cover.png`. The app name is the Product Name in Player Settings.
