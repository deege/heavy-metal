using UnityEngine;
using UnityEngine.InputSystem;

namespace WingRiot
{
    /// <summary>Owns the settings overlay. While it consumes input the underlying run stays frozen.</summary>
    internal sealed class ControlsMenu
    {
        internal FlightBindings Map { get; private set; }
        internal bool Open { get; private set; }
        internal bool Listening { get; private set; }
        internal int Row { get; private set; }
        internal string Feedback { get; private set; }
        internal static int EffectsRow => FlightBindings.Labels.Length;
        internal static int EffectCount => Effects.Length;
        internal static int ResetRow => EffectsRow + EffectCount;
        const string Options = "WingRiot.Effects";
        static readonly string[] Effects = { "SCREEN SHAKE", "FLASHES", "VIBRATION" };
        int disabled = PlayerPrefs.GetInt(Options);

        internal string EffectLabel(int index) => Effects[index] + ((disabled & (1 << index)) == 0 ? "  ON" : "  OFF");

        internal void Toggle(int index)
        {
            disabled ^= 1 << index;
            PlayerPrefs.SetInt(Options, disabled);
            PlayerPrefs.Save();
        }

        internal void Apply(FlightFeedback feel)
        {
            feel.Shake = (disabled & 1) == 0;
            feel.Flashes = (disabled & 2) == 0;
            feel.Vibration = (disabled & 4) == 0;
        }
        internal static int DoneRow => ResetRow + 1;
        internal static int ExitRow => DoneRow + 1;
        bool stickHeld;

        internal ControlsMenu(string saved) => Map = FlightBindings.Read(saved);

        internal void Show()
        {
            Row = 0;
            Feedback = null;
            Open = true;
        }

        internal void Close() => Listening = Open = false;

        /// <summary>Consume opening, capture and closing frames so none can start or end a flight.</summary>
        internal bool Handle(Run run, Keyboard keys, Gamepad pad)
        {
            bool flight = run.Page == Page.Flight;
            bool tab = keys?.tabKey.wasPressedThisFrame == true;
            bool start = pad?.startButton.wasPressedThisFrame == true;
            float stick = pad?.leftStick.ReadValue().y ?? 0;
            bool tilted = Mathf.Abs(stick) > .6f;
            bool flick = tilted && !stickHeld;
            stickHeld = tilted;
            if (!Open)
            {
                if (!flight && run.Page != Page.Cover) return false;
                if (!tab && !(flight ? start : pad?.buttonNorth.wasPressedThisFrame == true)) return false;
                Show();
                return true;
            }

            bool cancel = keys?.escapeKey.wasPressedThisFrame == true || start || tab;
            if (Listening)
            {
                if (cancel) Listening = false;
                else if (Map.Capture(Row, keys, pad))
                {
                    Listening = false;
                    Save();
                }
                return true;
            }
            if (cancel)
            {
                Open = false;
                return true;
            }

            int count = (flight ? ExitRow : DoneRow) + 1;
            bool up = keys?.upArrowKey.wasPressedThisFrame == true || keys?.wKey.wasPressedThisFrame == true ||
                pad?.dpad.up.wasPressedThisFrame == true || flick && stick > 0;
            bool down = keys?.downArrowKey.wasPressedThisFrame == true || keys?.sKey.wasPressedThisFrame == true ||
                pad?.dpad.down.wasPressedThisFrame == true || flick && stick < 0;
            if (up || down)
            {
                Row = (Row + (up ? -1 : 1) + count) % count;
                Feedback = null;
            }
            if (keys?.enterKey.wasPressedThisFrame == true || pad?.buttonSouth.wasPressedThisFrame == true)
            {
                Feedback = null;
                if (Row < EffectsRow) Listening = true;
                else if (Row < ResetRow) Toggle(Row - EffectsRow);
                else if (Row == ResetRow)
                {
                    Map = new FlightBindings();
                    disabled = 0;
                    PlayerPrefs.SetInt(Options, 0);
                    Save();
                }
                else
                {
                    Open = false;
                    if (Row == ExitRow) run.Update(0, false, true);
                }
            }
            return true;
        }

        void Save()
        {
            PlayerPrefs.SetString(FlightBindings.Preference, JsonUtility.ToJson(Map));
            PlayerPrefs.Save();
            Feedback = "SAVED";
        }
    }
}
