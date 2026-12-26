using UnityEngine;
using UnityEngine.InputSystem;

namespace WingRiot
{
    /// <summary>Routes touches in the same 1280×800 coordinates used to draw the HUD.</summary>
    internal sealed class TouchControls
    {
        internal static readonly Rect Chapter = new(16, 452, 438, 84);
        internal static readonly Rect Mode = new(16, 548, 438, 84);
        internal static readonly Rect Start = new(16, 644, 224, 84);
        internal static readonly Rect Settings = new(252, 644, 202, 84);
        internal static readonly Rect Continue = new(405, 457, 470, 94);
        internal static readonly Rect Menu = new(485, 576, 310, 84);
        internal static readonly Rect Resume = new(275, 603, 350, 94);
        internal static readonly Rect Exit = new(655, 603, 350, 94);
        internal static Rect Option(int i) => new(262 + 255 * i, 505, 245, 78);
        internal Rect Pause, BombButton;
        internal Vector2 Move, Anchor;
        internal bool Fire, Bomb, Confirm, Back;
        internal const float Radius = 76;
        int pilot;

        /// <summary>Reserve the right margin for buttons, keeping them clear of the display cutout.</summary>
        internal void Read(Touchscreen screen, Rect area, Rect safe, Run run, ControlsMenu controls)
        {
            float scale = area.width / 1280;
            float right = (safe.xMax - area.x) / scale - 6;
            Pause = new Rect(right - 110, 34, 110, 92);
            BombButton = new Rect(right - 110, 507, 110, 138);
            Move = Vector2.zero;
            Fire = Bomb = Confirm = Back = false;
            if (screen == null || controls.Open || run.Page != Page.Flight) pilot = 0;
            if (screen == null) return;
            foreach (var touch in screen.touches)
            {
                bool began = touch.press.wasPressedThisFrame;
                if (!began && !touch.press.isPressed) continue;
                var pixel = touch.position.ReadValue();
                var point = new Vector2(pixel.x - area.x, area.yMax - pixel.y) / scale;
                if (controls.Open || run.Page != Page.Flight)
                {
                    if (!began) continue;
                    Tap(point, run, controls);
                    return;
                }

                int id = touch.touchId.ReadValue();
                if (began)
                {
                    if (Pause.Contains(point))
                    {
                        controls.Show();
                        pilot = 0;
                        Fire = Bomb = false;
                        return;
                    }
                    if (BombButton.Contains(point))
                    {
                        Bomb = true;
                        continue;
                    }
                    if (pilot == 0)
                    {
                        pilot = id;
                        Anchor = point;
                    }
                }
                if (id != pilot || !touch.press.isPressed) continue;
                // Let the thumb travel past full tilt without a long return trip to reverse direction.
                var offset = Vector2.ClampMagnitude(point - Anchor, Radius);
                Anchor = point - offset;
                Move = new Vector2(offset.x, -offset.y).normalized * Mathf.InverseLerp(8, Radius, offset.magnitude);
                Fire = true;
            }
            if (!Fire) pilot = 0;
        }

        void Tap(Vector2 point, Run run, ControlsMenu controls)
        {
            if (controls.Open)
            {
                for (int i = 0; i < ControlsMenu.EffectCount; i++)
                    if (Option(i).Contains(point)) controls.Toggle(i);
                if (Resume.Contains(point)) controls.Close();
                else if (run.Page == Page.Flight && Exit.Contains(point))
                {
                    controls.Close();
                    Back = true;
                }
            }
            else if (run.Page == Page.Cover)
            {
                if (Settings.Contains(point)) controls.Show();
                if (Chapter.Contains(point)) run.Select(point.x < Chapter.center.x ? -1 : 1);
                if (Mode.Contains(point)) run.SelectDifficulty(point.x < Mode.center.x ? -1 : 1);
                Confirm = Start.Contains(point);
            }
            else if (run.Page == Page.Chapter) Confirm = true;
            else
            {
                Confirm = Continue.Contains(point);
                Back = Menu.Contains(point);
            }
        }
    }
}
