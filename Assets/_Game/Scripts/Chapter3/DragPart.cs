using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ElGato
{
    // A PC part you drag (mouse or finger) onto its slot on the motherboard.
    public class DragPart : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public string id;
        public Func<DragPart, Vector2, bool> Dropped; // screen position -> placed?
        public bool Locked;

        RectTransform _rt;
        Canvas _canvas;
        Vector2 _home;

        void Awake()
        {
            _rt = (RectTransform)transform;
            _canvas = GetComponentInParent<Canvas>().rootCanvas;
        }

        public void RememberHome() => _home = _rt.anchoredPosition;

        public void OnBeginDrag(PointerEventData e)
        {
            if (Locked) return;
            _rt.SetAsLastSibling();
            _rt.localScale = Vector3.one * 1.08f;
            Sfx.Play("tap", 0.35f);
        }

        public void OnDrag(PointerEventData e)
        {
            if (Locked) return;
            _rt.anchoredPosition += e.delta / _canvas.scaleFactor;
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (Locked) return;
            _rt.localScale = Vector3.one;
            if (Dropped != null && Dropped(this, e.position)) return;
            var from = _rt.anchoredPosition;
            Tween.Run(0.25f, t => { if (_rt != null) _rt.anchoredPosition = Vector2.Lerp(from, _home, Tween.OutCubic(t)); });
        }
    }
}
