using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace ElGato
{
    public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public bool Held { get; private set; }

        public void OnPointerDown(PointerEventData e) => Held = true;
        public void OnPointerUp(PointerEventData e) => Held = false;
        public void OnPointerExit(PointerEventData e) => Held = false;
        void OnDisable() => Held = false;

        // Safety net: if the release event was lost (a cancelled touch, a notification, a screen that popped up
        // over the button), let go as soon as no finger or mouse button is down anywhere.
        void Update()
        {
            if (!Held) return;
            var ts = Touchscreen.current;
            if (ts != null)
                foreach (var t in ts.touches)
                    if (t.press.isPressed) return;
            var m = Mouse.current;
            if (m != null && m.leftButton.isPressed) return;
            var p = Pen.current;
            if (p != null && p.tip.isPressed) return;
            Held = false;
        }
    }
}
