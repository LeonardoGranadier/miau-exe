using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ElGato
{
    // Cinematic chapter screens. The art (Resources/Chapters/Open_N, End_N) has El Gato on the right and
    // free space on the left, where all the text and buttons are drawn by code. The art keeps its 16:9 shape:
    // wider screens get side bars, narrower screens get top/bottom bars, nothing is stretched or cut.
    public static class ChapterCard
    {
        public static Sprite OpeningArt(int chapter) => Resources.Load<Sprite>($"Chapters/Open_{chapter}");
        public static Sprite EndingArt(int chapter) => Resources.Load<Sprite>($"Chapters/End_{chapter}");

        static Sprite _shade;

        // Left-to-right darkening so text on the left half always reads well, even over bright art.
        static Sprite Shade()
        {
            if (_shade != null) return _shade;
            var t = new Texture2D(256, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int x = 0; x < 256; x++)
            {
                float f = x / 255f;
                float a = Mathf.Lerp(0.9f, 0f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.25f, 0.68f, f)));
                t.SetPixel(x, 0, new Color(Palette.Ink.r, Palette.Ink.g, Palette.Ink.b, a));
            }
            t.Apply();
            _shade = Sprite.Create(t, new Rect(0, 0, 256, 1), new Vector2(0.5f, 0.5f));
            return _shade;
        }

        // Full-screen 16:9 art with letterbox bars. Returns the art frame: put text inside it so it follows the art.
        public static RectTransform Backdrop(Transform parent, Sprite art, out Image artImage)
        {
            var root = UIKit.Stretch(UIKit.Node("ChapterArt", parent));
            root.gameObject.AddComponent<Image>().color = Palette.Ink; // letterbox bars
            var frame = UIKit.Node("Frame", root);
            frame.anchorMin = Vector2.zero;
            frame.anchorMax = Vector2.one;
            frame.offsetMin = frame.offsetMax = Vector2.zero;
            var fit = frame.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = 16f / 9f;
            artImage = UIKit.Node("Art", frame).gameObject.AddComponent<Image>();
            UIKit.Stretch(artImage.rectTransform);
            artImage.sprite = art;
            artImage.raycastTarget = false;
            var shade = UIKit.Node("Shade", frame).gameObject.AddComponent<Image>();
            UIKit.Stretch(shade.rectTransform);
            shade.sprite = Shade();
            shade.raycastTarget = false;
            frame.gameObject.AddComponent<RectMask2D>();
            return frame;
        }

        // A text column on the left part of the art frame (fractions of the frame width).
        public static RectTransform LeftColumn(RectTransform frame, float from = 0.055f, float to = 0.5f)
        {
            var col = UIKit.Node("Column", frame);
            col.anchorMin = new Vector2(from, 0.06f);
            col.anchorMax = new Vector2(to, 0.94f);
            col.offsetMin = col.offsetMax = Vector2.zero;
            return col;
        }

        // Opening: chapter number, big title, one line. Max 3 s, any key/click skips. Falls back to text only.
        public static IEnumerator Opening(Transform parent, int chapter, string small, string big, string tagline, float hold) =>
            Opening(parent, OpeningArt(chapter), small, big, tagline, hold);

        // Same card with any art (the extra modes have their own).
        public static IEnumerator Opening(Transform parent, Sprite art, string small, string big, string tagline, float hold)
        {
            RectTransform card, col;
            Image artImage = null;
            if (art != null)
            {
                card = Backdrop(parent, art, out artImage);
                col = LeftColumn(card);
            }
            else
            {
                card = UIKit.Stretch(UIKit.Node("Card", parent));
                col = LeftColumn(card, 0.1f, 0.9f);
            }

            // One text block (number, title, line) so the three always stay together, vertically centred.
            var block = UIKit.Label(col,
                $"<color=#5CE1E6><size=34><b>{small}</b></size></color>\n<line-height=110%><size=92><b>{big}</b></size></line-height>\n<color=#F2B134><size=36>{tagline}</size></color>",
                36, Palette.Paper, TextAlignmentOptions.Left);
            Anchor(block.rectTransform, 0.15f, 0.85f);
            var hint = UIKit.Label(col, "E / clique para pular", 22, Palette.PropsLight, TextAlignmentOptions.BottomLeft);
            Anchor(hint.rectTransform, 0f, 0.06f);
            Sfx.Play("chime", 0.35f);

            // Art fades in and settles (300 ms), the title slides in softly; the text never blocks input.
            var groupGo = col.gameObject.AddComponent<CanvasGroup>();
            groupGo.alpha = 0f;
            groupGo.blocksRaycasts = false;
            float t = 0f, total = Mathf.Min(hold, 3f);
            bool skipped = false;
            yield return null;
            while (t < total && !skipped)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / 0.32f);
                if (artImage != null)
                {
                    artImage.color = new Color(1f, 1f, 1f, k);
                    float z = Mathf.Lerp(1.04f, 1f, Tween.OutCubic(Mathf.Clamp01(t / 1.2f)));
                    artImage.rectTransform.localScale = new Vector3(z, z, 1f);
                }
                float k2 = Tween.OutCubic(Mathf.Clamp01((t - 0.15f) / 0.4f));
                groupGo.alpha = k2;
                col.anchoredPosition = new Vector2(Mathf.Lerp(-40f, 0f, k2), 0f);
                if (t > 0.3f && Controls.SkipPressed()) skipped = true;
                yield return null;
            }
            Object.Destroy(card.parent != null && card.name == "Frame" ? card.parent.gameObject : card.gameObject);
        }

        static void Anchor(RectTransform rt, float yMin, float yMax)
        {
            rt.anchorMin = new Vector2(0f, yMin);
            rt.anchorMax = new Vector2(1f, yMax);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        // "CAPÍTULO 4" -> 4 (0 if there is no number).
        public static int ChapterFrom(string label)
        {
            int n = 0;
            foreach (var ch in label) if (char.IsDigit(ch)) n = n * 10 + (ch - '0');
            return n;
        }
    }
}
