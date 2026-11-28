using UnityEngine;
using UnityEngine.EventSystems;

namespace ElGato
{
    // On-screen button that reports while it is held (touch movement).
    public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public bool Held { get; private set; }

        public void OnPointerDown(PointerEventData e) => Held = true;
        public void OnPointerUp(PointerEventData e) => Held = false;
        public void OnPointerExit(PointerEventData e) => Held = false;
        void OnDisable() => Held = false;
    }
}
