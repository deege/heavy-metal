using UnityEngine;
using static WingRiot.FlightBindings;
using UnityEngine.InputSystem;
#if UNITY_EDITOR_OSX || UNITY_STANDALONE_OSX
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.XInput;
#endif

namespace WingRiot
{
    internal readonly struct Controls
    {
        internal readonly Vector2 Move;
        internal readonly float ChapterAxis, DifficultyAxis;
        internal readonly bool Fire, Bomb, Confirm, Back;

#if UNITY_EDITOR_OSX || UNITY_STANDALONE_OSX
        /// <summary>Renamed Bluetooth Xbox Series pads lose the product name Unity matches on macOS.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        internal static void RegisterWirelessXbox()
        {
            InputSystem.RegisterLayoutMatcher<XboxGamepadMacOSWireless>(new InputDeviceMatcher()
                .WithInterface("HID").WithCapability("vendorId", 0x045e).WithCapability("productId", 0x0b13));
        }
#endif

        internal Controls(Keyboard keys, Gamepad pad, FlightBindings map = null, TouchControls touch = null)
        {
            map ??= new FlightBindings();
            Move = pad?.leftStick.ReadValue() ?? Vector2.zero;
            if (map.Held(Up, keys, pad) || keys?.upArrowKey.isPressed == true) Move += Vector2.up;
            if (map.Held(Down, keys, pad) || keys?.downArrowKey.isPressed == true) Move += Vector2.down;
            if (map.Held(Left, keys, pad) || keys?.leftArrowKey.isPressed == true) Move += Vector2.left;
            if (map.Held(Right, keys, pad) || keys?.rightArrowKey.isPressed == true) Move += Vector2.right;
            ChapterAxis = pad?.leftStick.ReadValue().x ?? 0;
            if (keys?.leftArrowKey.isPressed == true || pad?.dpad.left.isPressed == true) ChapterAxis = -1;
            if (keys?.rightArrowKey.isPressed == true || pad?.dpad.right.isPressed == true) ChapterAxis = 1;
            DifficultyAxis = pad?.leftStick.ReadValue().y ?? 0;
            if (keys?.upArrowKey.isPressed == true || pad?.dpad.up.isPressed == true) DifficultyAxis = 1;
            if (keys?.downArrowKey.isPressed == true || pad?.dpad.down.isPressed == true) DifficultyAxis = -1;
            Fire = map.Held(FlightBindings.Fire, keys, pad) || map.Held(Alternate, keys, pad);
            Bomb = map.Held(FlightBindings.Bomb, keys, pad);
            Confirm = keys?.enterKey.wasPressedThisFrame == true || keys?.spaceKey.wasPressedThisFrame == true ||
                pad?.buttonSouth.wasPressedThisFrame == true || pad?.startButton.wasPressedThisFrame == true;
            Back = keys?.escapeKey.wasPressedThisFrame == true;
            if (touch != null)
            {
                Move += touch.Move;
                Fire |= touch.Fire;
                Bomb |= touch.Bomb;
                Confirm |= touch.Confirm;
                Back |= touch.Back;
            }
        }
    }
}
