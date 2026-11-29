using TMPro;
using UnityEngine;

namespace ElGato
{
    // A speech bubble on a screen-space canvas that follows a character's head, with typewriter text.
    public class SpeechBubble : MonoBehaviour
    {
        public Transform target;
        public float headHeight = 3.9f;
        public float sideOffset = 0.1f; // world units to the right of the target
        public Camera cam;

        RectTransform _rt, _canvasRect;
        TextMeshProUGUI _text;
        CanvasGroup _group;
        float _until, _visible;
        string _speaker;

        public bool IsShowing => Time.time < _until;

        public static SpeechBubble Create(RectTransform canvas, Camera cam, Transform target, float headHeight,
            string speaker = null, Color? tint = null)
        {
            var bg = UIKit.Panel(canvas, "Bubble_" + (speaker ?? "cat"), tint ?? Palette.Paper, 30);
            var rt = UIKit.Place(bg.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560, 100), new Vector2(0.5f, 0f));
            var tail = UIKit.Panel(rt, "Tail", tint ?? Palette.Paper, 6).rectTransform;
            UIKit.Place(tail, new Vector2(0.5f, 0f), new Vector2(0, 2), new Vector2(34, 34), new Vector2(0.5f, 0.5f));
            tail.localRotation = Quaternion.Euler(0, 0, 45f);
            tail.SetAsFirstSibling();

            var b = bg.gameObject.AddComponent<SpeechBubble>();
            b._rt = rt;
            b._canvasRect = canvas;
            b.cam = cam;
            b.target = target;
            b.headHeight = headHeight;
            b._speaker = speaker;
            b._text = UIKit.Label(rt, "", 30, Palette.Ink);
            UIKit.Stretch(b._text.rectTransform, 24, 24, 14, 14);
            b._group = bg.gameObject.AddComponent<CanvasGroup>();
            b._group.alpha = 0f;
            b._group.blocksRaycasts = false;
            return b;
        }

        public void Say(string text, float seconds)
        {
            string full = string.IsNullOrEmpty(_speaker) ? text : $"<b>{_speaker}:</b> {text}";
            float k = GameSave.TextScale;
            _text.fontSize = 30f * k;
            _rt.sizeDelta = new Vector2(560f * Mathf.Min(k, 1.25f), _rt.sizeDelta.y);
            _text.text = full;
            float h = _text.GetPreferredValues(full, _rt.sizeDelta.x - 48f, 0f).y + 30f;
            _rt.sizeDelta = new Vector2(_rt.sizeDelta.x, Mathf.Max(70f, h));
            _visible = 0f;
            _text.maxVisibleCharacters = 0;
            _until = Time.time + seconds;
            UIKit.Pop(_rt, 0.1f, 0.25f);
            Sfx.Play("talk", 0.3f);
        }

        public void Hide() => _until = 0f;

        void LateUpdate()
        {
            bool show = Time.time < _until && target != null;
            _group.alpha = Mathf.MoveTowards(_group.alpha, show ? 1f : 0f, Time.deltaTime * 6f);
            if (_group.alpha <= 0f || target == null || cam == null) return;

            var screen = cam.WorldToScreenPoint(target.position + new Vector3(sideOffset, headHeight, 0f));
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, screen, null, out var pos);
            float half = _canvasRect.rect.width / 2f - _rt.sizeDelta.x / 2f - 20f;
            pos.x = Mathf.Clamp(pos.x, -half, half);
            float top = _canvasRect.rect.height / 2f - _rt.sizeDelta.y - 20f;
            pos.y = Mathf.Min(pos.y, top);
            _rt.anchoredPosition = pos;
            _visible += Time.deltaTime * 50f;
            _text.maxVisibleCharacters = (int)_visible;
        }
    }
}
