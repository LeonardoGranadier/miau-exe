using UnityEngine.InputSystem;

namespace ElGato
{
    // One place for every key the game reads. Nothing fires while the pause menu is open.
    //   Move: A/D or arrows · Interact: E or Enter (Space too, outside action scenes)
    //   Jump: Space, W or Up · Slide/Hide: S or Down · Skip dialogue: E, Space, Enter or click · Pause: Esc or P
    public static class Controls
    {
        static Keyboard K => PauseMenu.IsPaused ? null : Keyboard.current;

        // Raw keyboard for special keys; null while paused, so callers simply see "nothing pressed".
        public static Keyboard Kb => K;

        public static bool Left
        {
            get { var k = K; return k != null && (k.aKey.isPressed || k.leftArrowKey.isPressed); }
        }

        public static bool Right
        {
            get { var k = K; return k != null && (k.dKey.isPressed || k.rightArrowKey.isPressed); }
        }

        // allowSpace: false in scenes where Space means jump.
        public static bool InteractPressed(bool allowSpace = true)
        {
            var k = K;
            return k != null && (k.eKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || (allowSpace && k.spaceKey.wasPressedThisFrame));
        }

        public static bool JumpPressed
        {
            get { var k = K; return k != null && (k.spaceKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame); }
        }

        public static bool JumpHeld
        {
            get { var k = K; return k != null && (k.spaceKey.isPressed || k.wKey.isPressed || k.upArrowKey.isPressed); }
        }

        public static bool DownPressed
        {
            get { var k = K; return k != null && (k.sKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame); }
        }

        public static bool DownHeld
        {
            get { var k = K; return k != null && (k.sKey.isPressed || k.downArrowKey.isPressed); }
        }

        public static bool BackPressed
        {
            get { var k = K; return k != null && k.escapeKey.wasPressedThisFrame; }
        }

        public static bool SkipPressed()
        {
            if (PauseMenu.IsPaused) return false;
            var k = Keyboard.current;
            if (k != null && (k.eKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame)) return true;
            var m = Mouse.current;
            if (m != null && m.leftButton.wasPressedThisFrame) return true;
            var ts = Touchscreen.current;
            return ts != null && ts.primaryTouch.press.wasPressedThisFrame;
        }
    }
}
