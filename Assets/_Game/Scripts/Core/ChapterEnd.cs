using System.Collections.Generic;
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ElGato
{
    // Modal "are you sure?" box.
    public static class Confirm
    {
        public static void Show(Transform canvas, string title, string body, string yes, string no, Action onYes, Action onNo = null)
        {
            var root = UIKit.Stretch(UIKit.Node("Confirm", canvas));
            root.gameObject.AddComponent<Image>().color = Palette.WithAlpha(Palette.Ink, 0.8f);
            var panel = UIKit.Panel(root, "Panel", Palette.Paper, 32).rectTransform;
            UIKit.Place(panel, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760, 380));
            var t = UIKit.Label(panel, title, 42, Palette.Ink, TextAlignmentOptions.Center, FontStyles.Bold);
            UIKit.TopStretch(t.rectTransform, 60, 30, 30, 30);
            var b = UIKit.Label(panel, body, 28, Palette.InkSoft);
            UIKit.TopStretch(b.rectTransform, 110, 100, 40, 40);
            var y = UIKit.Button(panel, yes, Palette.Live, Palette.White, 30, () =>
            {
                UnityEngine.Object.Destroy(root.gameObject);
                onYes?.Invoke();
            }, 22);
            UIKit.Place((RectTransform)y.transform, new Vector2(0.5f, 0f), new Vector2(-170, 34), new Vector2(300, 76), new Vector2(0.5f, 0f));
            var n = UIKit.Button(panel, no, Palette.Props, Palette.Paper, 30, () =>
            {
                UnityEngine.Object.Destroy(root.gameObject);
                onNo?.Invoke();
            }, 22);
            UIKit.Place((RectTransform)n.transform, new Vector2(0.5f, 0f), new Vector2(170, 34), new Vector2(300, 76), new Vector2(0.5f, 0f));
            UIKit.Pop(panel, 0.06f, 0.25f);
        }
    }

    // The end-of-chapter screen used by every chapter: result, a summary of your choices and numbers,
    // a line teasing what comes next, and Continue / Replay / Menu.
    public static class ChapterEnd
    {
        public class Stat
        {
            public string Label, Value;
            public Stat(string label, string value) { Label = label; Value = value; }
        }

        // Returns the left text column (over the closing art) so a chapter can add its own extra box.
        public static RectTransform Show(Transform parent, int chapter, string headline, Color headlineColor, Stat[] stats,
            string teaser, Action replay)
        {
            GameSave.CompleteChapter(chapter);
            Sfx.Play("fanfare", 0.4f);

            var art = ChapterCard.EndingArt(chapter);
            RectTransform frame, card;
            if (art != null)
            {
                frame = ChapterCard.Backdrop(parent, art, out _);
                frame.parent.name = "ChapterEnd";
                card = ChapterCard.LeftColumn(frame, 0.05f, 0.49f);
            }
            else
            {
                frame = UIKit.Stretch(UIKit.Node("ChapterEnd", parent));
                card = ChapterCard.LeftColumn(frame, 0.2f, 0.8f);
            }

            float y = 0f;
            var small = UIKit.Label(card, $"FIM DO CAPÍTULO {chapter}", 30, Palette.Glow, TextAlignmentOptions.Left, FontStyles.Bold);
            UIKit.TopStretch(small.rectTransform, 40, y);
            y += 44;
            var title = UIKit.Label(card, GameSave.ChapterNames[chapter - 1], 74, Palette.Paper, TextAlignmentOptions.Left, FontStyles.Bold);
            title.enableAutoSizing = true;
            title.fontSizeMin = 40;
            title.fontSizeMax = 74;
            UIKit.TopStretch(title.rectTransform, 90, y);
            y += 96;
            var head = UIKit.Label(card, headline, 30, headlineColor, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            head.enableAutoSizing = true;
            head.fontSizeMin = 22;
            head.fontSizeMax = 30;
            UIKit.TopStretch(head.rectTransform, 84, y);
            y += 96;
            UIKit.Pop(title.rectTransform, 0.06f, 0.4f);

            // Summary: one row per number that was really recorded (no fake zeros for missing data).
            var shown = new List<Stat>();
            if (stats != null)
                foreach (var st in stats)
                    if (st != null && !string.IsNullOrEmpty(st.Value) && st.Value != "-") shown.Add(st);
            if (shown.Count > 0)
            {
                const float row = 50f;
                var panel = UIKit.Panel(card, "Summary", Palette.WithAlpha(Palette.Ink, 0.72f), 22).rectTransform;
                UIKit.TopStretch(panel, 24 + shown.Count * row, y);
                for (int i = 0; i < shown.Count; i++)
                {
                    var cell = UIKit.Node("Stat", panel);
                    UIKit.TopStretch(cell, row, 12 + i * row, 26, 26);
                    var l = UIKit.Label(cell, shown[i].Label, 25, Palette.PropsLight, TextAlignmentOptions.Left);
                    UIKit.Stretch(l.rectTransform, 0, 0, 0, 0);
                    var v = UIKit.Label(cell, shown[i].Value, 29, Palette.Paper, TextAlignmentOptions.Right, FontStyles.Bold);
                    UIKit.Stretch(v.rectTransform, 0, 0, 0, 0);
                    CountUp(v, shown[i].Value, 0.15f + i * 0.08f);
                }
            }

            if (!string.IsNullOrEmpty(teaser))
            {
                var tz = UIKit.Label(card, teaser, 26, Palette.Warn, TextAlignmentOptions.BottomLeft, FontStyles.Italic);
                tz.enableAutoSizing = true;
                tz.fontSizeMin = 20;
                tz.fontSizeMax = 26;
                tz.rectTransform.anchorMin = new Vector2(0f, 0f);
                tz.rectTransform.anchorMax = new Vector2(1f, 0f);
                tz.rectTransform.pivot = new Vector2(0f, 0f);
                tz.rectTransform.offsetMin = new Vector2(0, 104);
                tz.rectTransform.offsetMax = new Vector2(0, 184);
            }

            // Buttons along the bottom of the column: primary (cyan) first.
            bool hasNext = chapter < GameSave.ChapterCount;
            float x0 = 0f;
            if (hasNext)
            {
                var next = UIKit.Button(card, $"Continuar: Cap. {chapter + 1}", Palette.Glow, Palette.Ink, 28,
                    () => GameSave.LoadChapter(chapter + 1), 26);
                BottomButton(next, x0, 0.44f);
                x0 = 0.46f;
            }
            var again = UIKit.Button(card, "Jogar de novo", Palette.Props, Palette.Paper, 26, () => replay?.Invoke(), 24);
            BottomButton(again, x0, hasNext ? 0.79f : 0.48f);
            var menu = UIKit.Button(card, "Menu", Palette.Props, Palette.Paper, 26, GameSave.ToMenu, 24);
            BottomButton(menu, hasNext ? 0.81f : 0.5f, hasNext ? 1f : 0.75f);
            Debug.Log($"[Chapter{chapter}] End card shown.");
            return card;
        }

        static void BottomButton(UnityEngine.UI.Button b, float xMin, float xMax)
        {
            var rt = (RectTransform)b.transform;
            rt.anchorMin = new Vector2(xMin, 0f);
            rt.anchorMax = new Vector2(xMax, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.offsetMin = new Vector2(0, 0);
            rt.offsetMax = new Vector2(0, 84);
            var t = b.GetComponentInChildren<TextMeshProUGUI>();
            t.enableAutoSizing = true;
            t.fontSizeMin = 18;
            t.fontSizeMax = t.fontSize;
        }

        // Plain numbers count up quickly (0.6 s); anything else ("3 de 5", "Sincero") just appears.
        static void CountUp(TextMeshProUGUI label, string value, float delay)
        {
            if (!int.TryParse(value, out int target) || target <= 1) return;
            label.text = "0";
            Tween.Delay(delay, () => Tween.Run(0.6f, t =>
            {
                if (label != null) label.text = Mathf.RoundToInt(target * Tween.OutCubic(t)).ToString();
            }, null, true));
        }
    }
}
