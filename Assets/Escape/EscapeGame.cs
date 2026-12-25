using UnityEngine;
using UnityEngine.InputSystem;

namespace WingRiot
{
    /// <summary>Scene entry point for Escape. The camera frames the same lane at every resolution.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class EscapeGame : MonoBehaviour
    {
        readonly Run run = new();
        ControlsMenu controls;
        TouchControls touch;
        Texture2D launchLogo;
        FlightView view;
        FlightAudio cues;
        Camera lens;
        float remainder;
        FlightFeedback feedback;
        bool pendingFire, pendingBomb, chapterHeld;
        GUIStyle text;
        static readonly Color Ink = new(.043f, .035f, .085f, .94f);
        static readonly Color Paper = new(.92f, .96f, 1);
        static readonly Color Amber = new(1, .66f, .19f);
        static readonly Color Red = new(.86f, .085f, .16f);

        void Awake()
        {
            controls = new ControlsMenu(PlayerPrefs.GetString(FlightBindings.Preference));
            if (Application.platform == RuntimePlatform.IPhonePlayer) touch = new TouchControls();
            lens = GetComponent<Camera>();
            if (touch == null) view = new FlightView(transform);
            else StartCoroutine(LoadPhoneView());
            cues = new FlightAudio(gameObject.AddComponent<AudioSource>());
            Application.targetFrameRate = 60;
        }

        /// <summary>Present the logo before the iOS launch deadline and separate art loading from the first font scan.</summary>
        System.Collections.IEnumerator LoadPhoneView()
        {
            launchLogo = Resources.Load<Texture2D>("Art/Logo");
            yield return null;
            yield return null;
            view = new FlightView(transform);
            yield return null;
            launchLogo = null;
        }

        void OnDestroy() => view?.Release();
        void OnDisable() => feedback?.Silence();

        void OnApplicationFocus(bool focused)
        {
            if (!focused) feedback?.Silence();
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) feedback?.Silence();
            if (paused && touch != null && run.Page == Page.Flight && !controls.Open) controls.Show();
        }

        void Update()
        {
            if (view == null || launchLogo != null) return;
            var keys = Keyboard.current;
            var pad = Gamepad.current;
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 800f);
            var size = new Vector2(1280, 800) * scale;
            lens.pixelRect = new Rect((new Vector2(Screen.width, Screen.height) - size) / 2, size);
            touch?.Read(Touchscreen.current, lens.pixelRect, Screen.safeArea, run, controls);
            if (!controls.Handle(run, keys, pad))
            {
                var input = new Controls(keys, pad, controls.Map, touch);
                bool back = input.Back || (run.Page == Page.Lost || run.Page == Page.Clear || run.Page == Page.Chapter) && pad?.buttonEast.wasPressedThisFrame == true;
                Advance(input, back, Mathf.Min(Time.deltaTime, .1f));
            }
            else pendingFire = pendingBomb = false;
            var active = run.Level?.Feel;
            if (feedback != active) feedback?.Silence();
            feedback = active;
            if (active != null)
            {
                controls.Apply(active);
                if (controls.Open || run.Page != Page.Flight) active.Silence();
                else active.Observe(run.Level);
            }
            view.Render(run);
            cues.Play(run, controls.Open);
        }

        void Advance(Controls input, bool back, float dt)
        {
            bool vertical = Mathf.Abs(input.DifficultyAxis) > Mathf.Abs(input.ChapterAxis);
            bool tilted = Mathf.Max(Mathf.Abs(input.ChapterAxis), Mathf.Abs(input.DifficultyAxis)) > .6f;
            if (tilted && !chapterHeld)
            {
                if (vertical) run.SelectDifficulty(input.DifficultyAxis > 0 ? 1 : -1);
                else run.Select(input.ChapterAxis > 0 ? 1 : -1);
            }
            chapterHeld = tilted;
            run.Update(dt, input.Confirm, back);
            if (run.Page == Page.Flight)
            {
                remainder += run.Level.Feel.FrameTime(dt);
                // A short press can fall entirely between two 120 Hz flight ticks.
                pendingFire |= input.Fire;
                pendingBomb |= input.Bomb;
                while (remainder >= Flight.Step)
                {
                    run.Level.Tick(input.Move, pendingFire || input.Fire, pendingBomb || input.Bomb);
                    pendingFire = pendingBomb = false;
                    remainder -= Flight.Step;
                }
                run.Update(0, false, false);
            }
            else
            {
                remainder = 0;
                pendingFire = pendingBomb = false;
            }
        }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            if (view == null || launchLogo != null)
            {
                Box(0, 0, Screen.width, Screen.height, Color.black);
                if (launchLogo != null)
                    GUI.DrawTexture(new Rect(Screen.width * .25f, Screen.height * .2f, Screen.width * .5f, Screen.height * .6f),
                        launchLogo, ScaleMode.ScaleToFit);
                return;
            }
            text ??= new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter, padding = new RectOffset(), fontStyle = FontStyle.BoldAndItalic
            };
            var area = lens.pixelRect;
            GUI.matrix = Matrix4x4.TRS(area.position, Quaternion.identity, Vector3.one * (area.width / 1280));
            bool pad = Gamepad.current != null;
            string confirm = pad ? "ENTER  /  A" : "ENTER";
            if (controls.Open) DrawControls();
            else if (touch != null && run.Page == Page.Cover)
            {
                TouchButton(TouchControls.Chapter, "<   " + run.Title + "   >", run.Title.Length > 22 ? 19 : 24);
                TouchButton(TouchControls.Mode, "<   " + run.Mode.ToString().ToUpperInvariant() + "   >");
                TouchButton(TouchControls.Start, "START", 30, true);
                TouchButton(TouchControls.Settings, "SETTINGS", 24);
                Label(235, 756, 19, "HOLD TO FIRE    /    DRAG TO STEER", Paper);
            }
            else if (run.Page == Page.Cover)
            {
                Label(207, 509, 16, "LEFT  /  RIGHT     SELECT LEVEL", Amber);
                Banner(207, 575, 386, "<  " + run.Title + "  >", run.Chapter is 6 or 8 or 9 or 10 ? 17 : run.Chapter == 4 ? 21 : 24);
                Box(14, 619, 386, 39, Ink);
                Label(207, 638, 18, "UP  /  DOWN     " + run.Mode.ToString().ToUpperInvariant(), Amber);
                Label(207, 682, 19, confirm + "    START", Paper);
                Label(207, 717, 17, (pad ? "TAB  /  Y" : "TAB") + "    SETTINGS", Amber);
                var map = controls.Map;
                Label(215, 760, 15, map.Name(FlightBindings.Fire, pad) + " / " + map.Name(FlightBindings.Alternate, pad) + "    FIRE       " +
                    map.Name(FlightBindings.Bomb, pad) + "    BOMB", Paper);
            }
            else if (run.Page == Page.Chapter)
            {
                Box(1008, 727, 258, 54, Ink);
                Label(1137, 754, 18, touch != null ? "TAP TO SKIP" : confirm + "    SKIP", Paper);
            }
            else if (run.Page == Page.Flight)
            {
                if (!(run.Level.Cavern?.Released > 0)) Hud(run.Level);
                if (touch != null)
                {
                    TouchButton(touch.Pause, "PAUSE", 20);
                    TouchButton(touch.BombButton, "BOMB", 23, run.Level.Ground.Remaining <= 0);
                    if (touch.Fire)
                    {
                        var origin = touch.Anchor;
                        var thumb = origin + new Vector2(touch.Move.x, -touch.Move.y) * TouchControls.Radius;
                        Box(origin.x - 24, origin.y - 2, 48, 4, Amber);
                        Box(origin.x - 2, origin.y - 24, 4, 48, Amber);
                        Box(thumb.x - 10, thumb.y - 10, 20, 20, Paper);
                    }
                }
            }
            else
            {
                bool clear = run.Page == Page.Clear;
                Box(0, 0, 1280, 800, new Color(.025f, .015f, .06f, .72f));
                Label(640, 246, 22, run.Title + "    /    " + run.Mode.ToString().ToUpperInvariant(), Amber);
                Label(640, 321, 82, clear ? Run.Endings[run.Chapter - 1] : "SHOT DOWN", Paper);
                Label(640, 401, 24, "SCORE     " + run.Level.Score.ToString("D6"), Paper);
                Banner(640, 504, 462, clear ? (run.Last ? "MAIN MENU" : Run.Titles[run.Chapter]) : "RETRY", clear && run.Chapter is 5 or 7 ? 22 : 29);
                if (touch != null)
                {
                    if (!clear || !run.Last) TouchButton(TouchControls.Menu, "MAIN MENU");
                }
                else Label(640, 570, 18, confirm + (clear ? "    CONTINUE       •       ESC / B    MENU" : "    RETRY       •       ESC / B    MENU"), Paper);
            }
        }

        void DrawControls()
        {
            bool flight = run.Page == Page.Flight;
            Box(0, 0, 1280, 800, new Color(.02f, .01f, .055f, .65f));
            Box(224, 42, 832, 716, Ink);
            Box(224, 42, 832, 6, Red);
            if (touch != null && Gamepad.current == null && Keyboard.current == null)
            {
                Label(640, 196, 46, flight ? "PAUSED   /   SETTINGS" : "SETTINGS", Paper);
                Label(640, 310, 28, "Hold anywhere to fire", Paper);
                Label(640, 378, 28, "Drag your thumb to steer", Paper);
                Label(640, 446, 28, "Tap BOMB to hit ground targets", Amber);
                DrawTouchActions(flight);
                return;
            }
            Label(640, 95, 40, flight ? "PAUSED   /   SETTINGS" : "SETTINGS", Paper);
            Label(640, 136, 16, "Arrows and left stick always move.    Tab or Start pauses in flight.", Paper);
            Label(400, 183, 16, "ACTION", Amber);
            Label(660, 183, 16, "KEYBOARD", Amber);
            Label(904, 183, 16, "GAMEPAD", Amber);
            int last = touch != null ? ControlsMenu.EffectsRow - 1 : flight ? ControlsMenu.ExitRow : ControlsMenu.DoneRow;
            for (int i = 0; i <= last; i++)
            {
                bool action = i < ControlsMenu.EffectsRow;
                int y = 213 + i * 35 + (action ? 0 : 9);
                bool selected = i == controls.Row;
                bool capture = selected && controls.Listening;
                Box(258, y - 16, 764, 32, selected ? Red : new Color(.24f, .22f, .34f, .48f));
                if (selected) Box(258, y - 16, 6, 32, Amber);
                if (action)
                {
                    Label(400, y, 18, FlightBindings.Labels[i], Paper);
                    if (capture) Label(780, y, 18, "PRESS A KEY OR BUTTON", Color.white);
                    else
                    {
                        Label(660, y, 18, controls.Map.Name(i, false), Paper);
                        Label(904, y, 18, controls.Map.Name(i, true), Paper);
                    }
                }
                else if (i < ControlsMenu.ResetRow) Label(640, y, 17, controls.EffectLabel(i - ControlsMenu.EffectsRow), Amber);
                else Label(640, y, 18, i == ControlsMenu.ResetRow ? "RESTORE DEFAULTS" :
                    i == ControlsMenu.ExitRow ? "END FLIGHT   /   MAIN MENU" : flight ? "RESUME" : "DONE", Paper);
            }
            if (touch != null)
            {
                DrawTouchActions(flight);
                return;
            }
            string hint = controls.Listening ? "Existing bindings swap.    Esc or Start cancels." :
                "UP / DOWN    SELECT          ENTER / A    CHOOSE          ESC / START    CLOSE";
            Label(640, 676, 16, hint, Paper);
            var pad = Gamepad.current;
            string status = controls.Feedback ?? (pad == null ? "KEYBOARD" : "GAMEPAD CONNECTED");
            if (pad != null)
                foreach (var button in FlightBindings.Buttons)
                    if (pad[button].isPressed)
                    {
                        status = "GAMEPAD INPUT    /    " + FlightBindings.ButtonName(button);
                        break;
                    }
            Label(640, 719, 16, status, Amber);
        }

        void DrawTouchActions(bool flight)
        {
            for (int i = 0; i < 3; i++)
                TouchButton(TouchControls.Option(i), controls.EffectLabel(i), 19, controls.Row == ControlsMenu.EffectsRow + i);
            if (controls.Row == ControlsMenu.ResetRow) Label(640, 490, 17, "RESTORE DEFAULTS", Amber);
            TouchButton(TouchControls.Resume, flight ? "RESUME" : "DONE", 26, controls.Row == ControlsMenu.DoneRow);
            if (flight) TouchButton(TouchControls.Exit, "END FLIGHT", 26, controls.Row == ControlsMenu.ExitRow);
        }

        void Hud(Flight level)
        {
            if (level.Shore?.Revealed == true) return;
            Box(21, 21, 199, 80, Ink);
            Label(120, 45, run.Chapter is 6 or 8 or 9 or 10 ? 10 : run.Chapter == 4 ? 12 : 15, run.Title, Paper);
            for (int i = 0; i < 4; ++i) Box(38 + 43 * i, 69, 36, 13, i < level.Life ? Red : Color.gray);
            Box(21, 104, 199, 38, Ink);
            GUI.DrawTexture(new Rect(28, 106, 34, 34), view.PowerIcon(level.Power));
            bool changed = level.Time - level.PowerChangedAt < 1.2f;
            if (changed && level.PowerDropped) Label(111, 123, 14, "POWER DOWN", Amber);
            else Label(111, 123, 15, changed ? "POWER UP" : "SWORD", Color.cyan);
            Label(181, 123, 17, (level.Power + 1) + " / " + (Flight.MaxPower + 1), Paper);
            Box(1060, 21, 199, 80, Ink);
            Label(1159, 43, 15, "S C O R E", Amber);
            Label(1159, 72, 28, level.Score.ToString("D6"), Paper);
            if (level.Chain > 0)
            {
                Box(1060, 152, 199, 35, Ink);
                if (level.Feel.Flashes && level.Time - level.MilestoneAt < .76f)
                {
                    Box(1057, 149, 202, 4, Red);
                    Portrait(view.RiderPanel(level.Frame), 1090, 168, 66, 46);
                    Chrome(1187, 167, 18, $"{level.Milestone} GRAZE");
                }
                else Label(1159, 168, 16, $"GRAZE   {level.Chain}    ×{level.Multiplier}", Color.cyan);
                Box(1060, 184, 199 * (1 - (level.Time - level.LastGraze) / Flight.ChainWindow), 3, Color.cyan);
            }
            if (level.Chapter >= 6)
            {
                Box(1060, 104, 199, 38, Ink);
                float scroll = level.Ground.Scroll;
                string district = level.Cavern != null ? Roost.District(scroll) :
                    level.Fortress != null ? Keep.District(scroll) :
                    level.Temple != null ? Syrinx.District(scroll) :
                    level.Aviary != null ? Aviary.District(scroll) : ChainForge.District(scroll);
                Label(1159, 123, 15, district, Amber);
            }
            if (level.Shore != null)
            {
                Box(1060, 104, 199, 38, Ink);
                Label(1159, 123, 15, (level.Ground.Scroll / 800) switch
                {
                    < 2.5f => "CLIFF HAVEN",
                    < 6.5f => "THE VINEYARDS",
                    < 8.5f => "HIGH AQUEDUCT",
                    < 13.5f => "COPPER HEIGHTS",
                    _ => "ROYAL CAUSEWAY"
                }, Amber);
            }
            if (level.Coast != null && level.Time < DrownedCoast.SummonAt)
            {
                Box(1060, 104, 199, 44, Ink);
                bool awake = level.Coast.Seals == DrownedCoast.RequiredSeals;
                Label(1099, 126, 16, awake ? "AWAKE" : "SEALS", awake ? new Color(1, .53f, .81f) : Paper);
                view.SealIndicators(level.Coast, level.Time);
            }
            var boss = level.Boss;
            if (level.Ground.Target != null && level.Ground.Remaining <= 0)
            {
                Box(21, 145, 199, 38, Ink);
                Label(120, 164, 17, touch != null ? "TAP BOMB" : controls.Map.Name(FlightBindings.Bomb, Gamepad.current != null) + "    BOMB", Amber);
            }
            if (level.Duel is Duel duel)
            {
                Box(398, 4, 484, 43, Ink);
                Label(553, 20, duel is CounterweightDuel ? 15 : 19, duel.Name, Paper);
                BossPlate(level, duel.Name);
                Label(796, 20, 16, duel.Cue, Amber);
                return;
            }
            if (level.Coast?.Boss is CoastBoss sea)
            {
                Box(398, 4, 484, 43, Ink);
                Label(553, 20, 19, sea.Queen ? "ABYSSAL QUEEN" : "STORM FLAGSHIP", Paper);
                BossPlate(level, sea.Queen ? "ABYSSAL QUEEN" : "STORM FLAGSHIP");
                Label(796, 20, 16, sea.Cue, Amber);
                return;
            }
            if (boss == null) return;
            Box(398, 4, 484, 43, Ink);
            Label(553, 20, 19, boss.Gate ? "GATEKEEPER" : "SEARCHLIGHT SENTRY", Paper);
            BossPlate(level, boss.Gate ? "GATEKEEPER" : "SEARCHLIGHT SENTRY");
            string cue = boss.Warning ? (boss.Clock < Searchlights.Lock ? "SWEEP" : "LOCKED") :
                !boss.Open ? "VOLLEY" : boss.Gate ? "WINCH OPEN" : "LENS OPEN";
            Label(796, 20, 16, cue, Amber);
        }

        void BossPlate(Flight f, string title)
        {
            var fx = f.Feel;
            Box(415, 34, 450, 7, Color.black);
            Box(415, 34, 450 * fx.TrailingHealth, 7, Amber);
            Box(415, 34, 450 * fx.Health, 7, Red);
            float t = f.Time - fx.Arrival;
            if (t >= 1.72f) return;
            float x = Mathf.Lerp(-245, 215, Mathf.SmoothStep(0, 1, Mathf.Min(t, 1.72f - t) * 4));
            const float y = 202;
            if (f.Saddle.x < -154 && Mathf.Abs(f.Saddle.y - (800 - y)) < 110) return;
            foreach (var bullet in f.Bullets)
                if (bullet.Position.x < -165 && Mathf.Abs(bullet.Position.y - (800 - y)) < 95) return;
            Box(x - 197, y - 34, 400, 68, Red);
            Box(x - 208, y - 30, 404, 60, Ink);
            Box(x - 204, y - 28, 392, 2, Paper);
            Box(x - 191, y + 25, 389, 2, Amber);
            if (view.Portrait is Sprite image) Portrait(image, x - 156, y, 86, 67);
            Chrome(x + 39, y, Mathf.Min(25, 425 / title.Length), title);
        }

        static void Portrait(Sprite image, float x, float y, float width, float height)
        {
            var uv = image.rect;
            var tex = image.texture;
            float w = Mathf.Min(width, height * uv.width / uv.height);
            float h = w * uv.height / uv.width;
            GUI.DrawTextureWithTexCoords(new Rect(x - w/2, y - h/2, w, h), tex,
                new Rect(uv.x / tex.width, uv.y / tex.height, uv.width / tex.width, uv.height / tex.height));
        }

        /// <summary>Clip the upper reflection to the same glyphs for a sharp metal horizon.</summary>
        void Chrome(float x, float y, int size, string title)
        {
            Label(x, y + 3, size, title, Red);
            Label(x, y, size, title, new Color(.53f,.69f,.84f));
            GUI.BeginGroup(new Rect(x - 200, y - size, 400, size));
            text.normal.textColor = Paper;
            GUI.Label(new Rect(-280, 0, 960, size * 2), title, text);
            GUI.EndGroup();
        }

        void TouchButton(Rect rect, string title, int size = 25, bool active = false)
        {
            Box(rect.x, rect.y, rect.width, rect.height, active ? Red : Ink);
            Box(rect.x, rect.yMax - 4, rect.width, 4, Amber);
            Label(rect.center.x, rect.center.y, size, title, Paper);
        }

        void Banner(float x, float y, float width, string title, int size = 34)
        {
            Box(x - width / 2 + 6, y - 28, width, 68, Ink);
            Box(x - width / 2, y - 34, width, 68, Amber);
            Box(x - width / 2, y - 31, width, 62, Red);
            Label(x, y, size, title, Paper);
        }

        static void Box(float x, float y, float w, float h, Color tint)
        {
            GUI.color = tint;
            GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        void Label(float x, float y, int size, string title, Color color)
        {
            text.fontSize = size;
            var rect = new Rect(x - 480, y - size, 960, size * 2);
            text.normal.textColor = Color.black;
            GUI.Label(new Rect(rect.position + new Vector2(2, 2), rect.size), title, text);
            text.normal.textColor = color;
            GUI.Label(rect, title, text);
        }
    }
}
