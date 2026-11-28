using UnityEngine;
using UnityEngine.EventSystems;

namespace ElGato
{
    // Squash on press + click sound, so every button feels physical.
    public class ButtonFeel : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        float _target = 1f, _current = 1f;

        public void OnPointerDown(PointerEventData e)
        {
            _target = 0.92f;
            Sfx.Play("tap", 0.35f);
        }

        public void OnPointerUp(PointerEventData e) => _target = 1f;
        public void OnPointerExit(PointerEventData e) => _target = 1f;

        void OnDisable()
        {
            _target = _current = 1f;
            transform.localScale = Vector3.one;
        }

        void Update()
        {
            _current = Mathf.Lerp(_current, _target, 1f - Mathf.Exp(-25f * Time.unscaledDeltaTime));
            transform.localScale = Vector3.one * _current;
        }
    }
}
