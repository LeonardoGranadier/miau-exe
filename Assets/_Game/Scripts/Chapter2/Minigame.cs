using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ElGato
{
    // Base for the office minigames: a window with title, instructions and a timer bar.
    // Subclasses build their content in Build() and call Finish(success) once.
    public abstract class Minigame : MonoBehaviour
    {
        protected RectTransform Window, Content;
        protected TextMeshProUGUI Instructions;
        protected float Duration = 10f;
        protected float TimeLeft;
        protected bool Running;

        Action<bool> _done;
        Image _timerFill;
        CanvasGroup _group;
        bool _finished;

        protected abstract string Title { get; }
        protected abstract string HowTo { get; }
        protected abstract void Build();
        protected virtual void Tick(float dt) { }
        protected virtual void OnTimeUp() => Finish(false);

        public static T Open<T>(Transform canvas, Action<bool> done) where T : Minigame
        {
            var rt = UIKit.Stretch(UIKit.Node(typeof(T).Name, canvas));
            var dim = rt.gameObject.AddComponent<Image>();
            dim.color = Palette.WithAlpha(Palette.Ink, 0.82f);
            var game = rt.gameObject.AddComponent<T>();
            game._done = done;
            game.Setup();
            return game;
        }

        void Setup()
        {
            _group = gameObject.AddComponent<CanvasGroup>();
            Window = UIKit.Panel(transform, "Window", Palette.Paper, 36).rectTransform;
            UIKit.Place(Window, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1240, 860));

            var bar = UIKit.Panel(Window, "TitleBar", Palette.Props, 10).rectTransform;
            UIKit.TopStretch(bar, 80, 0);
            var title = UIKit.Label(bar, Title, 40, Palette.Paper, TextAlignmentOptions.Center, FontStyles.Bold);
            UIKit.Stretch(title.rectTransform, 20, 20, 0, 0);

            Instructions = UIKit.Label(Window, HowTo, 28, Palette.InkSoft);
            UIKit.TopStretch(Instructions.rectTransform, 44, 92, 40, 40);

            var timerBg = UIKit.Panel(Window, "TimerBg", Palette.ScreenBg, 14).rectTransform;
            UIKit.TopStretch(timerBg, 28, 144, 60, 60);
            _timerFill = UIKit.Panel(timerBg, "TimerFill", Palette.Glow, 12);
            var fr = _timerFill.rectTransform;
            fr.anchorMin = Vector2.zero;
            fr.anchorMax = Vector2.one;
            fr.pivot = new Vector2(0f, 0.5f);
            fr.offsetMin = new Vector2(3, 3);
            fr.offsetMax = new Vector2(-3, -3);

            Content = UIKit.Node("Content", Window);
            UIKit.Stretch(Content, 40, 40, 190, 40);

            Build();
            Duration *= GameSave.Pick(1.3f, 1f, 0.85f);
            TimeLeft = Duration;
            StartCoroutine(Intro());
        }

        IEnumerator Intro()
        {
            _group.alpha = 0f;
            Window.localScale = Vector3.one * 0.85f;
            float t = 0f;
            while (t < 0.3f)
            {
                t += Time.deltaTime;
                float k = Tween.OutBack(Mathf.Clamp01(t / 0.3f));
                _group.alpha = Mathf.Clamp01(t / 0.2f);
                Window.localScale = Vector3.one * Mathf.LerpUnclamped(0.85f, 1f, k);
                yield return null;
            }
            Window.localScale = Vector3.one;

            // 3-2-1
            var count = UIKit.Label(Content, "", 160, Palette.Props, TextAlignmentOptions.Center, FontStyles.Bold);
            UIKit.Stretch(count.rectTransform);
            for (int i = 3; i > 0; i--)
            {
                count.text = i.ToString();
                UIKit.Pop(count.rectTransform, 0.2f, 0.3f);
                Sfx.Play("tap", 0.5f);
                yield return new WaitForSeconds(0.55f);
            }
            count.text = "VAI!";
            Sfx.Play("chime", 0.4f);
            yield return new WaitForSeconds(0.4f);
            Destroy(count.gameObject);
            Running = true;
            OnStart();
        }

        protected virtual void OnStart() { }

        void Update()
        {
            if (!Running || _finished) return;
            TimeLeft -= Time.deltaTime;
            float k = Mathf.Clamp01(TimeLeft / Duration);
            var fr = _timerFill.rectTransform;
            fr.anchorMax = new Vector2(Mathf.Max(0.02f, k), 1f);
            _timerFill.color = k > 0.3f ? Palette.Glow : Palette.Danger;
            Tick(Time.deltaTime);
            if (TimeLeft <= 0f && !_finished) OnTimeUp();
        }

        protected void Finish(bool success)
        {
            if (_finished) return;
            _finished = true;
            Running = false;
            StartCoroutine(Outro(success));
        }

        IEnumerator Outro(bool success)
        {
            var banner = UIKit.Panel(Window, "Result", success ? Palette.Success : Palette.Danger, 30).rectTransform;
            UIKit.Place(banner, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(620, 170));
            var label = UIKit.Label(banner, success ? "CONSEGUIU!" : "FALHOU!", 72, Palette.White, TextAlignmentOptions.Center, FontStyles.Bold);
            UIKit.Stretch(label.rectTransform);
            UIKit.Pop(banner, 0.25f, 0.35f);
            Sfx.Play(success ? "fanfare" : "buzz", 0.45f);
            yield return new WaitForSeconds(1.5f);
            float t = 0f;
            while (t < 0.25f)
            {
                t += Time.deltaTime;
                _group.alpha = 1f - t / 0.25f;
                yield return null;
            }
            var done = _done;
            Destroy(gameObject);
            done?.Invoke(success);
        }

        // Shared helper: a big key-cap style button (works with mouse and touch).
        protected Button KeyButton(Transform parent, string label, Vector2 pos, Vector2 size, UnityEngine.Events.UnityAction onClick)
        {
            var b = UIKit.Button(parent, label, Palette.Ink, Palette.Paper, 54, onClick, 22);
            UIKit.Place((RectTransform)b.transform, new Vector2(0.5f, 0f), pos, size, new Vector2(0.5f, 0f));
            return b;
        }
    }
}
