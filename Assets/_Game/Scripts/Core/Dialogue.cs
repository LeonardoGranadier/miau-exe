using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ElGato
{
    // Who is talking in a Dialogue box. Portrait = a full-body sprite; the box shows its upper part.
    public class Speaker
    {
        public string Name;
        public Sprite Portrait;
        public Color Color = Palette.Glow;
        public bool FaceLeft; // mirror the portrait (most NPC art faces right)

        public Speaker(string name, Sprite portrait, Color color, bool faceLeft = false)
        {
            Name = name; Portrait = portrait; Color = color; FaceLeft = faceLeft;
        }
    }

    // Visual-novel style box at the bottom of the screen: portrait, name, typewriter text and choices.
    // Used by every chapter for NPC conversations and side missions.
    public class Dialogue : MonoBehaviour
    {
        RectTransform _root, _panel, _frame, _options;
        Image _portrait;
        TextMeshProUGUI _name, _text, _hint;
        float _shown;

        public bool IsOpen => _root.gameObject.activeSelf;

        RectTransform _steps;

        // Progress tracker at the top (e.g. interview stages). current = index of the active step.
        public void SetSteps(string[] steps, int current)
        {
            if (_steps != null) Destroy(_steps.gameObject);
            if (steps == null) { _steps = null; return; }
            _steps = UIKit.Panel(transform.parent, "Steps", Palette.WithAlpha(Palette.Ink, 0.92f), 26).rectTransform;
            float w = steps.Length * 230f;
            UIKit.Place(_steps, new Vector2(0.5f, 1f), new Vector2(0, -136), new Vector2(w, 64), new Vector2(0.5f, 1f));
            for (int i = 0; i < steps.Length; i++)
            {
                bool done = i < current, on = i == current;
                string mark = done ? "✓" : (i + 1).ToString();
                var l = UIKit.Label(_steps, $"<b>{mark}</b>  {steps[i]}", 24, done ? Palette.Success : on ? Palette.Glow : Palette.PropsLight,
                    TextAlignmentOptions.Center, on ? FontStyles.Bold : FontStyles.Normal);
                l.rectTransform.anchorMin = new Vector2(i / (float)steps.Length, 0f);
                l.rectTransform.anchorMax = new Vector2((i + 1) / (float)steps.Length, 1f);
                l.rectTransform.offsetMin = l.rectTransform.offsetMax = Vector2.zero;
            }
            UIKit.Pop(_steps, 0.04f, 0.2f);
        }

#if UNITY_EDITOR
        // Editor-only autoplay for automated checks: lines advance after AutoDelay, choices use AutoPick.
        public static bool AutoPlay;
        public static float AutoDelay = 1.2f;
        public static Func<string, string[], int> AutoPick = (q, o) => 0;
        static IEnumerator AutoWait() { float t = 0; while (t < AutoDelay) { t += Time.unscaledDeltaTime; yield return null; } }
#endif

        public static Dialogue Create(Transform canvas)
        {
            var d = UIKit.Node("Dialogue", canvas).gameObject.AddComponent<Dialogue>();
            d.Build();
            return d;
        }

        void Build()
        {
            _root = (RectTransform)transform;
            UIKit.Stretch(_root);
            _panel = UIKit.Panel(_root, "Box", Palette.WithAlpha(Palette.Ink, 0.94f), 30).rectTransform;
            _panel.anchorMin = new Vector2(0f, 0f);
            _panel.anchorMax = new Vector2(1f, 0f);
            _panel.pivot = new Vector2(0.5f, 0f);
            _panel.offsetMin = new Vector2(60, 24);
            _panel.offsetMax = new Vector2(-60, 234);
            _panel.GetComponent<Image>().raycastTarget = true;

            var frameImg = UIKit.Panel(_panel, "PortraitFrame", Palette.InkSoft, 24);
            _frame = frameImg.rectTransform;
            UIKit.Place(_frame, new Vector2(0f, 0.5f), new Vector2(18, 0), new Vector2(180, 178), new Vector2(0f, 0.5f));
            _frame.gameObject.AddComponent<RectMask2D>();
            _portrait = UIKit.Node("Portrait", _frame).gameObject.AddComponent<Image>();
            _portrait.preserveAspect = true;
            _portrait.raycastTarget = false;

            _name = UIKit.Label(_panel, "", 34, Palette.Glow, TextAlignmentOptions.Left, FontStyles.Bold);
            UIKit.TopStretch(_name.rectTransform, 44, 16, 220, 40);
            _text = UIKit.Label(_panel, "", 31, Palette.Paper, TextAlignmentOptions.TopLeft);
            UIKit.TopStretch(_text.rectTransform, 130, 62, 220, 40);
            _hint = UIKit.Label(_panel, "E / clique para continuar", 20, Palette.PropsLight, TextAlignmentOptions.Right);
            UIKit.Place(_hint.rectTransform, new Vector2(1f, 0f), new Vector2(-30, 10), new Vector2(500, 30), new Vector2(1f, 0f));

            _options = UIKit.Node("Options", _root);
            _options.anchorMin = _options.anchorMax = new Vector2(1f, 0f);
            _options.pivot = new Vector2(1f, 0f);
            _options.anchoredPosition = new Vector2(-80, 252);
            _options.sizeDelta = new Vector2(860, 10);
            _root.gameObject.SetActive(false);
        }

        void Show(Speaker s, string text)
        {
            _root.gameObject.SetActive(true);
            transform.SetAsLastSibling();
            _name.text = s.Name;
            _name.color = s.Color;
            bool hasArt = s.Portrait != null;
            _frame.gameObject.SetActive(hasArt);
            _name.rectTransform.offsetMin = new Vector2(hasArt ? 220 : 40, _name.rectTransform.offsetMin.y);
            _text.rectTransform.offsetMin = new Vector2(hasArt ? 220 : 40, _text.rectTransform.offsetMin.y);
            if (hasArt)
            {
                // Upper body: the sprite is 2.3x the frame height, anchored at the top of its head.
                _portrait.sprite = s.Portrait;
                float h = 178f * 2.3f, w = h * s.Portrait.rect.width / s.Portrait.rect.height;
                var rt = _portrait.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.sizeDelta = new Vector2(w, h);
                rt.anchoredPosition = new Vector2(0f, 6f);
                rt.localScale = new Vector3(s.FaceLeft ? -1f : 1f, 1f, 1f);
            }
            // Larger text when chosen in the options; it shrinks back only if a long line would not fit.
            float k = GameSave.TextScale;
            _text.enableAutoSizing = k > 1f;
            _text.fontSizeMin = 31f;
            _text.fontSizeMax = 31f * k;
            _text.fontSize = 31f * k;
            _name.fontSize = 34f * Mathf.Min(k, 1.2f);
            _text.text = text;
            _text.maxVisibleCharacters = 0;
            _shown = 0f;
            ClearOptions();
            UIKit.Pop(_panel, 0.03f, 0.2f);
            Sfx.Play("talk", 0.3f);
        }

        // Typewriter; returns when all text is visible (a tap reveals it at once).
        IEnumerator Reveal()
        {
            yield return null;
            int total = _text.text.Length;
            while (_text.maxVisibleCharacters < total)
            {
                if (Controls.SkipPressed()) { _text.maxVisibleCharacters = total; yield return null; break; }
                _shown += Time.unscaledDeltaTime * 55f;
                _text.maxVisibleCharacters = (int)_shown;
                yield return null;
            }
            _text.maxVisibleCharacters = 99999;
        }

        public IEnumerator Say(Speaker s, string text)
        {
            Show(s, text);
            _hint.gameObject.SetActive(true);
            yield return Reveal();
#if UNITY_EDITOR
            if (AutoPlay) { yield return AutoWait(); yield break; }
#endif
            while (!Controls.SkipPressed()) yield return null;
            yield return null;
        }

        // One choice among options. Returns the chosen index through the callback.
        public IEnumerator Ask(Speaker s, string text, string[] options, Action<int> chosen)
        {
            Show(s, text);
            _hint.gameObject.SetActive(false);
            yield return Reveal();
            int pick = -1, focus = 0;
            var cards = new List<Image>();
            for (int i = 0; i < options.Length; i++)
            {
                int n = i;
                var b = AddOption($"{i + 1}.  {options[i]}", Palette.Paper, Palette.Ink, options.Length - 1 - i, () => pick = n);
                cards.Add((Image)b.targetGraphic);
                // Hovering moves the keyboard focus too, so mouse and keys never disagree.
                var trigger = b.gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();
                var enter = new UnityEngine.EventSystems.EventTrigger.Entry { eventID = UnityEngine.EventSystems.EventTriggerType.PointerEnter };
                enter.callback.AddListener(_ => focus = n);
                trigger.triggers.Add(enter);
            }
#if UNITY_EDITOR
            if (AutoPlay) { yield return AutoWait(); pick = AutoPick(text, options); }
#endif
            while (pick < 0)
            {
                var k = Controls.Kb;
                if (k != null && !PauseMenu.IsPaused)
                {
                    for (int i = 0; i < options.Length && i < 9; i++)
                        if (k[UnityEngine.InputSystem.Key.Digit1 + i].wasPressedThisFrame) pick = i;
                    if (k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame) focus = (focus + 1) % options.Length;
                    if (k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame) focus = (focus + options.Length - 1) % options.Length;
                    if (k.enterKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame) pick = focus;
                }
                // Visible focus: cyan card with a marker.
                for (int i = 0; i < cards.Count; i++)
                    if (cards[i] != null) cards[i].color = i == focus ? Palette.Glow : Palette.Paper;
                yield return null;
            }
            Sfx.Play("tap", 0.4f);
            ClearOptions();
            chosen?.Invoke(pick);
            yield return null;
        }

        // Pick exactly `count` options (toggle on/off), then confirm.
        public IEnumerator Pick(Speaker s, string text, string[] options, int count, Action<List<int>> chosen)
        {
            Show(s, text);
            _hint.gameObject.SetActive(false);
            yield return Reveal();
            var picked = new List<int>();
            bool done = false;
            Button confirm = null;
            var labels = new List<TextMeshProUGUI>();
            var images = new List<Image>();
            void Refresh()
            {
                for (int i = 0; i < labels.Count; i++)
                {
                    bool on = picked.Contains(i);
                    labels[i].text = (on ? "[x]  " : "[  ]  ") + options[i];
                    images[i].color = on ? Palette.Glow : Palette.Paper;
                }
                confirm.interactable = picked.Count == count;
                confirm.GetComponentInChildren<TextMeshProUGUI>().text = picked.Count == count ? "Confirmar" : $"Escolha {count} ({picked.Count}/{count})";
            }
            confirm = AddOption("", Palette.Warn, Palette.Ink, 0, () => { if (picked.Count == count) done = true; });
            for (int i = 0; i < options.Length; i++)
            {
                int n = i;
                var b = AddOption(options[i], Palette.Paper, Palette.Ink, options.Length - i, () =>
                {
                    if (picked.Contains(n)) picked.Remove(n);
                    else if (picked.Count < count) picked.Add(n);
                    Refresh();
                });
                labels.Add(b.GetComponentInChildren<TextMeshProUGUI>());
                images.Add(b.GetComponent<Image>());
            }
            Refresh();
#if UNITY_EDITOR
            if (AutoPlay)
            {
                for (int i = 0; i < count; i++) { picked.Add(i); Refresh(); }
                yield return AutoWait();
                done = true;
            }
#endif
            while (!done) yield return null;
            Sfx.Play("tap", 0.4f);
            ClearOptions();
            picked.Sort();
            chosen?.Invoke(picked);
            yield return null;
        }

        Button AddOption(string label, Color bg, Color fg, int slot, UnityEngine.Events.UnityAction onClick)
        {
            // Stacked upwards from the box; slot 0 is the lowest. Numbers 1..9 also pick in Ask.
            var b = UIKit.Button(_options, label, bg, fg, 28, onClick, 20);
            var rt = (RectTransform)b.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(1f, 0f);
            rt.sizeDelta = new Vector2(860, 60);
            rt.anchoredPosition = new Vector2(0, slot * 68);
            var t = b.GetComponentInChildren<TextMeshProUGUI>();
            t.alignment = TextAlignmentOptions.Left;
            t.margin = new Vector4(24, 0, 16, 0);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.enableAutoSizing = true;
            t.fontSizeMin = 18;
            t.fontSizeMax = 28;
            UIKit.Pop(rt, 0.05f, 0.15f);
            return b;
        }

        void ClearOptions()
        {
            for (int i = _options.childCount - 1; i >= 0; i--) Destroy(_options.GetChild(i).gameObject);
        }

        public void Close()
        {
            SetSteps(null, 0);
            ClearOptions();
            _root.gameObject.SetActive(false);
        }

        // Card shown when a side mission is offered (objective and reward first, as the plan asks).
        public static void Offer(Transform canvas, SideMission m, Action accept, Action decline)
        {
            Confirm.Show(canvas, "Missão: " + m.Title,
                $"<b>{m.Npc}</b>\n{m.Objective}\n<color=#3A8F66>Recompensa: {m.Reward}</color>\n<size=22>(opcional)</size>",
                "Aceitar", "Agora não", accept, decline);
        }

        // Small banner at the top: "Nova missão" / "Missão concluída".
        public static void Banner(Transform canvas, string header, SideMission m, Color color)
        {
            var panel = UIKit.Panel(canvas, "MissionBanner", Palette.WithAlpha(Palette.Ink, 0.95f), 22).rectTransform;
            UIKit.Place(panel, new Vector2(0.5f, 1f), new Vector2(0, -22), new Vector2(700, 104), new Vector2(0.5f, 1f));
            var h = UIKit.Label(panel, header.ToUpperInvariant(), 22, color, TextAlignmentOptions.Center, FontStyles.Bold);
            UIKit.TopStretch(h.rectTransform, 30, 12, 20, 20);
            var t = UIKit.Label(panel, m.Title + "  ·  " + m.Npc, 32, Palette.Paper, TextAlignmentOptions.Center, FontStyles.Bold);
            UIKit.TopStretch(t.rectTransform, 50, 44, 20, 20);
            UIKit.Pop(panel, 0.08f, 0.3f);
            Sfx.Play("chime", 0.35f);
            var go = panel.gameObject;
            Tween.Delay(3.2f, () => { if (go != null) Destroy(go); });
        }
    }
}
