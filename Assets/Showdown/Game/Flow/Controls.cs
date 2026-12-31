using UnityEngine;
using UnityEngine.InputSystem;

namespace Showdown.Game
{
    /// <summary>Klavye, fare ve oyun kolu tuşlarının tek listesi.</summary>
    public static class Controls
    {
        const float MouseDegrees = 0.16f, StickDegrees = 150f;

        /// <summary>İsim yazılırken kısayollar çalışmasın.</summary>
        public static bool Typing;

        static Keyboard Keys => Typing ? null : Keyboard.current;

        public static bool Confirm =>
            (Keys != null && (Keys.spaceKey.wasPressedThisFrame || Keys.enterKey.wasPressedThisFrame || Keys.numpadEnterKey.wasPressedThisFrame))
            || (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame);

        public static bool Next =>
            (Keys != null && (Keys.rightArrowKey.wasPressedThisFrame || Keys.downArrowKey.wasPressedThisFrame || Keys.dKey.wasPressedThisFrame))
            || (Gamepad.current != null && (Gamepad.current.dpad.right.wasPressedThisFrame || Gamepad.current.dpad.down.wasPressedThisFrame));

        public static bool Previous =>
            (Keys != null && (Keys.leftArrowKey.wasPressedThisFrame || Keys.upArrowKey.wasPressedThisFrame || Keys.aKey.wasPressedThisFrame))
            || (Gamepad.current != null && (Gamepad.current.dpad.left.wasPressedThisFrame || Gamepad.current.dpad.up.wasPressedThisFrame));

        public static bool Pause =>
            (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            || (Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame);

        public static bool ToggleLog => Keys != null && Keys.lKey.wasPressedThisFrame;

        /// <summary>Basılı tutulurken oyun hızlanır.</summary>
        public static bool FastForward =>
            (Keys != null && Keys.leftShiftKey.isPressed) || (Gamepad.current != null && Gamepad.current.rightTrigger.ReadValue() > 0.5f);

        /// <summary>Kamera dönüşü, derece.</summary>
        public static Vector2 Look
        {
            get
            {
                Vector2 look = Vector2.zero;
                Mouse mouse = Mouse.current;
                if (mouse != null && (mouse.rightButton.isPressed || mouse.middleButton.isPressed)) look += mouse.delta.ReadValue() * MouseDegrees;
                if (Gamepad.current != null) look += Gamepad.current.rightStick.ReadValue() * (StickDegrees * Time.unscaledDeltaTime);
                return look;
            }
        }

        /// <summary>Yaklaşma: tekerlek yukarı pozitif.</summary>
        public static float Zoom
        {
            get
            {
                float zoom = 0;
                if (Mouse.current != null) zoom += Mathf.Clamp(Mouse.current.scroll.ReadValue().y, -1, 1);
                if (Keys != null) zoom += ((Keys.eKey.isPressed ? 1 : 0) - (Keys.qKey.isPressed ? 1 : 0)) * 6 * Time.unscaledDeltaTime;
                return zoom;
            }
        }

        public static bool Clicked(out Vector2 position)
        {
            Mouse mouse = Mouse.current;
            position = mouse != null ? mouse.position.ReadValue() : Vector2.zero;
            return mouse != null && mouse.leftButton.wasPressedThisFrame;
        }
    }
}
