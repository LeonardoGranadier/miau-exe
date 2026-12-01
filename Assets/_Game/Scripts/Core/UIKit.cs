using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace ElGato
{
    // Small helpers to build uGUI + TextMeshPro screens in code, styled from the Palette.
    public static class UIKit
    {
        // ---- Screen density. A monitor is ~96 dpi, a phone ~400: "13.5 px" reads fine on the first and is tiny on the
        // second. Dp(x) is x density-independent points (Android's dp, 160 per inch) in real screen pixels, so sizes built
        // with MinPx(px, dp) stay as they were on a PC and grow on a phone.
        public static float DpiOverride;   // > 0: pretend this density (Editor previews of the phone layout)
        public static float Dpi => DpiOverride > 0f ? DpiOverride : Screen.dpi;
        public static float Dp(float dp) => Dpi > 0f ? dp * Dpi / 160f : dp;
        public static float MinPx(float px, float dp) => Mathf.Max(px, Dp(dp));
        // A dense, small screen (a phone, not a tablet or monitor): its short side is under ~4 inches.
        public static bool Phone => Dpi >= 200f && Mathf.Min(Screen.width, Screen.height) / Dpi < 4f;

        public static Canvas CreateCanvas(string name, int order)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static RectTransform Node(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static Image Panel(Transform parent, string name, Color color, int radius = 28)
        {
            var rt = Node(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = SpriteFactory.UIRounded(radius);
            img.type = Image.Type.Sliced;
            img.color = color;
            return img;
        }

        public static TextMeshProUGUI Label(Transform parent, string text, float size, Color color,
            TextAlignmentOptions align = TextAlignmentOptions.Center, FontStyles style = FontStyles.Normal)
        {
            var rt = Node("Text", parent);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.fontStyle = style;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.raycastTarget = false;
            return t;
        }

        public static Button Button(Transform parent, string label, Color bg, Color fg, float fontSize,
            UnityAction onClick, int radius = 24)
        {
            var img = Panel(parent, "Button", bg, radius);
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var colors = b.colors;
            colors.normalColor = Palette.White;
            colors.highlightedColor = Palette.Gray(0.93f);
            colors.pressedColor = Palette.Gray(0.8f);
            colors.selectedColor = Palette.White;
            colors.disabledColor = Palette.WithAlpha(Palette.Gray(0.75f), 0.6f);
            b.colors = colors;
            var t = Label(img.transform, label, fontSize, fg, TextAlignmentOptions.Center, FontStyles.Bold);
            Stretch(t.rectTransform, 8, 8, 4, 4);
            img.gameObject.AddComponent<ButtonFeel>();
            if (onClick != null) b.onClick.AddListener(onClick);
            return b;
        }

        public static RectTransform Stretch(RectTransform rt, float left = 0, float right = 0, float top = 0, float bottom = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        // Full-width strip hanging from the top edge of the parent.
        public static RectTransform TopStretch(RectTransform rt, float height, float top, float left = 0, float right = 0)
        {
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(1, 1);
            rt.pivot = new Vector2(0.5f, 1);
            rt.offsetMin = new Vector2(left, -top - height);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot ?? anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        // Keep a world-following label (prompt, bubble) below the top HUD strip and inside the screen.
        public static Vector2 KeepBelowHud(RectTransform canvas, RectTransform label, Vector2 pos, float hudHeight = 190f)
        {
            float top = canvas.rect.height / 2f - hudHeight - label.sizeDelta.y;
            float half = canvas.rect.width / 2f - label.sizeDelta.x / 2f - 16f;
            return new Vector2(Mathf.Clamp(pos.x, -half, half), Mathf.Min(pos.y, top));
        }

        public static void Pop(RectTransform rt, float amount = 0.18f, float duration = 0.25f)
        {
            Tween.Run(duration, t =>
            {
                if (rt == null) return;
                float s = 1f + amount * Mathf.Sin(t * Mathf.PI) * (1f - t * 0.5f);
                rt.localScale = new Vector3(s, s, 1f);
            }, () => { if (rt != null) rt.localScale = Vector3.one; });
        }

        public static void Shake(RectTransform rt, Vector2 basePos, float amplitude, float duration)
        {
            if (GameSave.ReduceEffects) return;
            Tween.Run(duration, t =>
            {
                if (rt == null) return;
                float a = amplitude * (1f - t);
                rt.anchoredPosition = basePos + new Vector2(Random.Range(-a, a), Random.Range(-a, a) * 0.5f);
            }, () => { if (rt != null) rt.anchoredPosition = basePos; });
        }
    }
}
