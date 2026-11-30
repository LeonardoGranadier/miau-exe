using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ElGato
{
    // Comic-style cutscenes: full-screen 16:9 panels that drift slowly (calm, never dizzy), a caption typed at the
    // bottom and optional overlays (stamps, counters, pictures) popping in. Tap / E / space finishes the caption or
    // goes to the next panel; the "Pular" button (or Esc) skips the whole scene. Lives on its own canvas on top of
    // everything, so any chapter can play one.
    public static class Storyboard
    {
        public class Panel
        {
            public string Art;                 // Resources path (Chapters/Open_1, Regions/Run_City_R1...)
            public Sprite Sprite;              // or a sprite directly
            public string Caption;
            public float Hold = 3.4f;          // seconds after the caption is fully typed
            public Vector2 Pan;                // drift at the end, as a share of the frame (0.03 = 3%)
            public float Zoom = 1.06f;         // zoom at the end (starts at 1)
            public Vector2 Focus = new Vector2(0.5f, 0.5f); // zoom pivot on the art
            public float Dim;                  // 0..1 darkening of the art
            public Color Flash;                // a = 0 for none
            public string Sfx;
            public Func<RectTransform, IEnumerator> Extra; // overlays, run alongside the caption
        }

        public static bool Playing { get; private set; }

        public static IEnumerator Play(IList<Panel> panels)
        {
            Playing = true;
            var canvas = UIKit.CreateCanvas("Storyboard", 80);
            var root = (RectTransform)canvas.transform;
            root.gameObject.AddComponent<Image>().color = Color.black;

            bool skipAll = false;
            var skip = UIKit.Button(root, "Pular  ▸▸", Palette.WithAlpha(Palette.Ink, 0.75f), Palette.Paper, 26, () => skipAll = true, 22);
            var srt = (RectTransform)skip.transform;
            UIKit.Place(srt, new Vector2(1f, 1f), new Vector2(-30, -30), new Vector2(200, 70), new Vector2(1f, 1f));

            RectTransform prev = null;
            bool calm = GameSave.ReduceEffects;
            for (int i = 0; i < panels.Count && !skipAll; i++)
            {
                var p = panels[i];
                var art = p.Sprite != null ? p.Sprite : !string.IsNullOrEmpty(p.Art) ? Resources.Load<Sprite>(p.Art) : null;

                // 16:9 frame, letterboxed, under the skip button
                var frame = UIKit.Node("Panel" + i, root);
                frame.SetSiblingIndex(srt.GetSiblingIndex());
                UIKit.Stretch(frame);
                var fit = frame.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                fit.aspectRatio = 16f / 9f;
                frame.gameObject.AddComponent<RectMask2D>();
                var group = frame.gameObject.AddComponent<CanvasGroup>();
                group.alpha = 0f;
                group.blocksRaycasts = false;

                Image img = null;
                if (art != null)
                {
                    img = UIKit.Node("Art", frame).gameObject.AddComponent<Image>();
                    UIKit.Stretch(img.rectTransform);
                    img.rectTransform.pivot = p.Focus;
                    img.sprite = art;
                    img.raycastTarget = false;
                    if (p.Dim > 0f) img.color = new Color(1f - p.Dim, 1f - p.Dim, 1f - p.Dim, 1f);
                }
                var overlay = UIKit.Stretch(UIKit.Node("Overlay", frame));

                // caption band at the bottom
                TextMeshProUGUI caption = null;
                if (!string.IsNullOrEmpty(p.Caption))
                {
                    var band = UIKit.Panel(frame, "Caption", Palette.WithAlpha(Palette.Ink, 0.82f), 26).rectTransform;
                    band.anchorMin = new Vector2(0.08f, 0.04f);
                    band.anchorMax = new Vector2(0.92f, 0.2f);
                    band.offsetMin = band.offsetMax = Vector2.zero;
                    caption = UIKit.Label(band, p.Caption, 40, Palette.Paper, TextAlignmentOptions.Center);
                    UIKit.Stretch(caption.rectTransform, 36, 36, 10, 10);
                    caption.enableAutoSizing = true;
                    caption.fontSizeMin = 24;
                    caption.fontSizeMax = 40;
                    caption.maxVisibleCharacters = 0;
                }

                if (!string.IsNullOrEmpty(p.Sfx)) ElGato.Sfx.Play(p.Sfx, 0.5f);
                if (p.Flash.a > 0f) TweenFlash(root, p.Flash);
                var extra = p.Extra != null ? TweenRunner.Instance.StartCoroutine(p.Extra(overlay)) : null;

                float t = 0f, typed = 0f, done = -1f, fade = 0.55f;
                int total = caption != null ? caption.textInfo.characterCount : 0;
                if (caption != null) { caption.ForceMeshUpdate(); total = caption.textInfo.characterCount; }
                float life = (total / 38f) + p.Hold; // drift lasts the whole panel
                bool next = false;
                while (!next && !skipAll)
                {
                    t += Time.unscaledDeltaTime;
                    float k = Mathf.Clamp01(t / fade);
                    group.alpha = k;
                    if (prev != null)
                    {
                        var pg = prev.GetComponent<CanvasGroup>();
                        if (pg != null) pg.alpha = 1f - k;
                        if (k >= 1f) { UnityEngine.Object.Destroy(prev.gameObject); prev = null; }
                    }
                    if (img != null && !calm)
                    {
                        float m = Tween.InOutSine(Mathf.Clamp01(t / life));
                        float z = Mathf.Lerp(1f, p.Zoom, m);
                        img.rectTransform.localScale = new Vector3(z, z, 1f);
                        img.rectTransform.anchoredPosition = new Vector2(p.Pan.x * frame.rect.width, p.Pan.y * frame.rect.height) * m;
                    }
                    if (caption != null && t > fade * 0.6f && caption.maxVisibleCharacters < total)
                    {
                        typed += Time.unscaledDeltaTime * 38f;
                        caption.maxVisibleCharacters = Mathf.Min(total, (int)typed);
                        if (caption.maxVisibleCharacters >= total) done = t;
                    }
                    else if (done < 0f && (caption == null || caption.maxVisibleCharacters >= total) && t > fade) done = t;

                    if (t > 0.35f && Controls.SkipPressed())
                    {
                        if (caption != null && caption.maxVisibleCharacters < total) { caption.maxVisibleCharacters = total; done = t; }
                        else next = true;
                    }
                    var kb = Controls.Kb;
                    if (kb != null && kb.escapeKey.wasPressedThisFrame) skipAll = true;
                    if (done >= 0f && t - done >= p.Hold) next = true;
                    yield return null;
                }
                if (extra != null && TweenRunner.Instance != null) TweenRunner.Instance.StopCoroutine(extra);
                if (prev != null) UnityEngine.Object.Destroy(prev.gameObject);
                prev = frame;
            }

            // fade the last panel to black, then leave
            if (prev != null && !skipAll)
            {
                var pg = prev.GetComponent<CanvasGroup>();
                for (float t = 0f; t < 0.5f; t += Time.unscaledDeltaTime) { pg.alpha = 1f - t / 0.5f; yield return null; }
            }
            UnityEngine.Object.Destroy(canvas.gameObject);
            Playing = false;
        }

        static void TweenFlash(RectTransform root, Color c)
        {
            var f = UIKit.Node("Flash", root).gameObject.AddComponent<Image>();
            UIKit.Stretch(f.rectTransform);
            f.raycastTarget = false;
            float peak = GameSave.ReduceEffects ? Mathf.Min(c.a, 0.25f) : c.a;
            Tween.Run(0.6f, k => { if (f != null) f.color = new Color(c.r, c.g, c.b, peak * (1f - k)); }, () => { if (f != null) UnityEngine.Object.Destroy(f.gameObject); }, true);
        }

        // ---------------- Overlay helpers ----------------

        static void At(RectTransform rt, Vector2 anchor, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = size;
        }

        // A rubber stamp slammed onto the panel.
        public static IEnumerator Stamp(RectTransform parent, string text, Color color, Vector2 anchor, float angle, float size = 64f, float delay = 0f)
        {
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            if (parent == null) yield break;
            var box = UIKit.Panel(parent, "Stamp", Palette.WithAlpha(Palette.Ink, 0.55f), 14).rectTransform;
            var label = UIKit.Label(box, $"<b>{text}</b>", size, color);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.ForceMeshUpdate();
            At(box, anchor, new Vector2(label.preferredWidth + 60f, size * 1.45f));
            UIKit.Stretch(label.rectTransform);
            var outline = box.gameObject.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = new Vector2(4, -4);
            box.localRotation = Quaternion.Euler(0f, 0f, angle);
            ElGato.Sfx.Play("tap", 0.7f);
            for (float t = 0f; t < 0.22f; t += Time.unscaledDeltaTime)
            {
                if (box == null) yield break;
                float s = Mathf.Lerp(1.8f, 1f, Tween.OutCubic(t / 0.22f));
                box.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            if (box != null) box.localScale = Vector3.one;
        }

        // A number counting up ("0 → 100.000").
        public static IEnumerator Counter(RectTransform parent, string format, int from, int to, float seconds, Vector2 anchor, float size = 70f, float delay = 0f)
        {
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            if (parent == null) yield break;
            var box = UIKit.Panel(parent, "Counter", Palette.WithAlpha(Palette.Ink, 0.8f), 22).rectTransform;
            At(box, anchor, new Vector2(900, size * 1.6f));
            var label = UIKit.Label(box, "", size, Palette.Warn, TextAlignmentOptions.Center, FontStyles.Bold);
            UIKit.Stretch(label.rectTransform);
            var cul = System.Globalization.CultureInfo.GetCultureInfo("pt-BR");
            int last = -1;
            for (float t = 0f; t <= seconds; t += Time.unscaledDeltaTime)
            {
                if (label == null) yield break;
                int v = Mathf.RoundToInt(Mathf.Lerp(from, to, Tween.OutCubic(t / seconds)));
                label.text = string.Format(cul, format, v);
                if (v / Mathf.Max(1, (to - from) / 8) != last) { last = v / Mathf.Max(1, (to - from) / 8); ElGato.Sfx.Play("tap", 0.25f); }
                yield return null;
            }
            if (label != null) label.text = string.Format(cul, format, to);
            ElGato.Sfx.Play("fanfare", 0.45f);
        }

        // Lines typed like a terminal, top left.
        public static IEnumerator Terminal(RectTransform parent, string[] lines, Color color, float delay = 0f)
        {
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            if (parent == null) yield break;
            var box = UIKit.Panel(parent, "Terminal", Palette.WithAlpha(Color.black, 0.78f), 16).rectTransform;
            box.anchorMin = new Vector2(0.05f, 0.56f);
            box.anchorMax = new Vector2(0.5f, 0.94f);
            box.offsetMin = box.offsetMax = Vector2.zero;
            var label = UIKit.Label(box, "", 34, color, TextAlignmentOptions.TopLeft);
            UIKit.Stretch(label.rectTransform, 26, 26, 20, 20);
            string shown = "";
            foreach (var line in lines)
            {
                for (int c = 1; c <= line.Length; c++)
                {
                    if (label == null) yield break;
                    label.text = shown + line.Substring(0, c) + "_";
                    yield return new WaitForSecondsRealtime(0.035f);
                }
                shown += line + "\n";
                ElGato.Sfx.Play("tap", 0.3f);
                yield return new WaitForSecondsRealtime(0.35f);
            }
            if (label != null) label.text = shown;
        }

        // A small card (picture + line) sliding in, e.g. a review quote.
        public static IEnumerator Badge(RectTransform parent, string text, Color accent, Vector2 anchor, float angle = 0f, float delay = 0f)
        {
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            if (parent == null) yield break;
            var box = UIKit.Panel(parent, "Badge", Palette.WithAlpha(Palette.Ink, 0.88f), 22).rectTransform;
            At(box, anchor, new Vector2(620, 150));
            var stripe = UIKit.Panel(box, "Stripe", accent, 8).rectTransform;
            stripe.anchorMin = new Vector2(0f, 0.1f); stripe.anchorMax = new Vector2(0f, 0.9f);
            stripe.offsetMin = new Vector2(14, 0); stripe.offsetMax = new Vector2(26, 0);
            var label = UIKit.Label(box, text, 32, Palette.Paper, TextAlignmentOptions.Left);
            UIKit.Stretch(label.rectTransform, 48, 20, 10, 10);
            label.enableAutoSizing = true; label.fontSizeMin = 20; label.fontSizeMax = 32;
            box.localRotation = Quaternion.Euler(0f, 0f, angle);
            ElGato.Sfx.Play("chime", 0.35f);
            var start = box.anchoredPosition;
            for (float t = 0f; t < 0.35f; t += Time.unscaledDeltaTime)
            {
                if (box == null) yield break;
                float k = Tween.OutBack(t / 0.35f);
                box.localScale = new Vector3(k, k, 1f);
                yield return null;
            }
            if (box != null) box.localScale = Vector3.one;
        }

        // Runs several overlays at once.
        public static IEnumerator All(params IEnumerator[] items)
        {
            var running = new List<Coroutine>();
            foreach (var it in items) running.Add(TweenRunner.Instance.StartCoroutine(it));
            foreach (var c in running) yield return c;
        }
    }
}
