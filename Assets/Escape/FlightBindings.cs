using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace WingRiot
{
    /// <summary>Flight bindings only. Menu navigation stays available even after a bad remap.</summary>
    [Serializable]
    internal sealed class FlightBindings
    {
        internal const string Preference = "Escape.FlightBindings.v1";
        internal const int Fire = 0, Alternate = 1, Bomb = 2, Up = 3, Down = 4, Left = 5, Right = 6;
        internal static readonly string[] Labels = { "SHOOT", "SHOOT  /  ALT", "BOMB", "UP", "DOWN", "LEFT", "RIGHT" };
        internal static readonly GamepadButton[] Buttons =
        {
            GamepadButton.South, GamepadButton.East, GamepadButton.West, GamepadButton.North,
            GamepadButton.LeftTrigger, GamepadButton.RightTrigger, GamepadButton.LeftShoulder, GamepadButton.RightShoulder,
            GamepadButton.LeftStick, GamepadButton.RightStick, GamepadButton.DpadUp, GamepadButton.DpadDown,
            GamepadButton.DpadLeft, GamepadButton.DpadRight, GamepadButton.Select
        };
        static readonly string[] Names = { "A", "B", "X", "Y", "LT", "RT", "LB", "RB", "L3", "R3", "D-PAD UP", "D-PAD DOWN", "D-PAD LEFT", "D-PAD RIGHT", "VIEW" };
        [SerializeField] Key[] keys = { Key.Space, Key.Z, Key.X, Key.W, Key.S, Key.A, Key.D };
        [SerializeField] GamepadButton[] buttons =
        {
            GamepadButton.South, GamepadButton.RightTrigger, GamepadButton.East,
            GamepadButton.DpadUp, GamepadButton.DpadDown, GamepadButton.DpadLeft, GamepadButton.DpadRight
        };

        internal bool Held(int row, Keyboard keyboard, Gamepad pad) =>
            keyboard != null && keyboard[keys[row]].isPressed || pad != null && pad[buttons[row]].isPressed;

        internal static string ButtonName(GamepadButton button) => Names[Array.IndexOf(Buttons, button)];
        internal string Name(int row, bool pad) => pad ? ButtonName(buttons[row]) : keys[row].ToString().ToUpperInvariant();

        static bool Allowed(Key key) => key > Key.None && key <= Key.OEM5 &&
            key != Key.Escape && key != Key.Tab && key != Key.UpArrow && key != Key.DownArrow &&
            key != Key.LeftArrow && key != Key.RightArrow;

        /// <summary>Swap conflicts within one device so no other action loses its binding.</summary>
        static void Assign<T>(T[] slots, int row, T value)
        {
            int previous = Array.IndexOf(slots, value);
            if (previous >= 0) slots[previous] = slots[row];
            slots[row] = value;
        }

        /// <summary>Capture only a fresh press. Held triggers and stick drift cannot win a rebind.</summary>
        internal bool Capture(int row, Keyboard keyboard, Gamepad pad)
        {
            if (keyboard != null)
                foreach (var key in keyboard.allKeys)
                    if (key.wasPressedThisFrame && Allowed(key.keyCode))
                    {
                        Assign(keys, row, key.keyCode);
                        return true;
                    }
            if (pad != null)
                foreach (var button in Buttons)
                    if (pad[button].wasPressedThisFrame)
                    {
                        Assign(buttons, row, button);
                        return true;
                    }
            return false;
        }

        /// <summary>Reject invalid indices or duplicates before handing saved values to the Input System.</summary>
        internal static FlightBindings Read(string json)
        {
            if (string.IsNullOrEmpty(json)) return new FlightBindings();
            FlightBindings map;
            try { map = JsonUtility.FromJson<FlightBindings>(json); }
            catch (ArgumentException) { return new FlightBindings(); }
            if (map?.keys?.Length != Labels.Length || map.buttons?.Length != Labels.Length) return new FlightBindings();
            for (int i = 0; i < Labels.Length; i++)
                if (!Allowed(map.keys[i]) || Array.IndexOf(Buttons, map.buttons[i]) < 0 ||
                    Array.IndexOf(map.keys, map.keys[i]) != i || Array.IndexOf(map.buttons, map.buttons[i]) != i)
                    return new FlightBindings();
            return map;
        }
    }
}
