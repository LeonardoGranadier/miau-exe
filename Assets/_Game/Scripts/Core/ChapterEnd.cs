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

        public static RectTransform Show(Transform parent, int chapter, string headline, Color headlineColor, Stat[] stats,
            string teaser, Action replay)
        {
            GameSave.CompleteChapter(chapter);
            Sfx.Play("fanfare", 0.4f);

            var card = UIKit.Stretch(UIKit.Node("ChapterEnd", parent));
            var small = UIKit.Label(card, $"FIM DO CAPÍTULO {chapter}", 34, Palette.Glow, TextAlignmentOptions.Center, FontStyles.Bold);
            UIKit.Place(small.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -70), new Vector2(1600, 50));
            var title = UIKit.Label(card, GameSave.ChapterNames[chapter - 1], 82, Palette.Paper, TextAlignmentOptions.Center, FontStyles.Bold);
            UIKit.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -122), new Vector2(1700, 110));
            var head = UIKit.Label(card, headline, 34, headlineColor, TextAlignmentOptions.Center);
            UIKit.Place(head.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -236), new Vector2(1600, 56));
            UIKit.Pop(title.rectTransform, 0.08f, 0.5f);

            // Summary panel: two columns of label/value
            if (stats != null && stats.Length > 0)
            {
                int rows = Mathf.CeilToInt(stats.Length / 2f);
                var panel = UIKit.Panel(card, "Summary", Palette.WithAlpha(Palette.Wall, 0.9f), 26).rectTransform;
                UIKit.Place(panel, new Vector2(0.5f, 1f), new Vector2(0, -312), new Vector2(1240, 40 + rows * 64));
                for (int i = 0; i < stats.Length; i++)
                {
                    int col = i % 2, row = i / 2;
                    var cell = UIKit.Node("Stat", panel);
                    UIKit.Place(cell, new Vector2(col == 0 ? 0f : 0.5f, 1f), new Vector2(30, -20 - row * 64), new Vector2(570, 60), new Vector2(0f, 1f));
                    var l = UIKit.Label(cell, stats[i].Label, 26, Palette.PropsLight, TextAlignmentOptions.Left);
                    UIKit.Stretch(l.rectTransform, 0, 220, 0, 0);
                    var v = UIKit.Label(cell, stats[i].Value, 30, Palette.Paper, TextAlignmentOptions.Right, FontStyles.Bold);
                    UIKit.Stretch(v.rectTransform, 300, 20, 0, 0);
                }
            }

            if (!string.IsNullOrEmpty(teaser))
            {
                var tz = UIKit.Label(card, teaser, 30, Palette.Warn, TextAlignmentOptions.Center, FontStyles.Italic);
                UIKit.Place(tz.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 200), new Vector2(1600, 60), new Vector2(0.5f, 0f));
            }

            // Buttons
            if (chapter < GameSave.ChapterCount)
            {
                var next = UIKit.Button(card, $"Continuar: Capítulo {chapter + 1}", Palette.Glow, Palette.Ink, 32,
                    () => GameSave.LoadChapter(chapter + 1), 30);
                UIKit.Place((RectTransform)next.transform, new Vector2(0.5f, 0f), new Vector2(-180, 70), new Vector2(500, 90), new Vector2(0.5f, 0f));
            }
            var again = UIKit.Button(card, "Jogar de novo", Palette.Props, Palette.Paper, 28, () => replay?.Invoke(), 26);
            UIKit.Place((RectTransform)again.transform, new Vector2(0.5f, 0f), new Vector2(chapter < GameSave.ChapterCount ? 250 : -170, 70), new Vector2(300, 90), new Vector2(0.5f, 0f));
            var menu = UIKit.Button(card, "Menu", Palette.Props, Palette.Paper, 28, GameSave.ToMenu, 26);
            UIKit.Place((RectTransform)menu.transform, new Vector2(0.5f, 0f), new Vector2(chapter < GameSave.ChapterCount ? 500 : 170, 70), new Vector2(180, 90), new Vector2(0.5f, 0f));
            Debug.Log($"[Chapter{chapter}] End card shown.");
            return card;
        }
    }
}
