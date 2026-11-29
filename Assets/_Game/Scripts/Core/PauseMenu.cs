using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ElGato
{
    // Pause menu available in every chapter: ESC / P or the corner button.
    public class PauseMenu : MonoBehaviour
    {
        public static bool IsPaused { get; private set; }

        RectTransform _panel;
        GameObject _root;
        float _savedTimeScale = 1f;

        public static void Ensure()
        {
            if (FindAnyObjectByType<PauseMenu>() != null) return;
            var canvas = UIKit.CreateCanvas("PauseCanvas", 60);
            canvas.gameObject.AddComponent<PauseMenu>().Build(canvas.transform);
        }

        void Build(Transform canvas)
        {
            IsPaused = false;
            var btn = UIKit.Button(canvas, "II", Palette.WithAlpha(Palette.Ink, 0.75f), Palette.Paper, 30, Toggle, 18);
            UIKit.Place((RectTransform)btn.transform, new Vector2(1f, 1f), new Vector2(-8, -8), new Vector2(58, 58));
            // On PC: ESC / P. The corner button is for touch screens only.
            btn.gameObject.SetActive(Application.isMobilePlatform || UnityEngine.InputSystem.Touchscreen.current != null);

            _root = UIKit.Stretch(UIKit.Node("Pause", canvas)).gameObject;
            _root.AddComponent<Image>().color = Palette.WithAlpha(Palette.Ink, 0.85f);
            _panel = UIKit.Panel(_root.transform, "Panel", Palette.Paper, 36).rectTransform;
            UIKit.Place(_panel, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760, 820));
            var title = UIKit.Label(_panel, "PAUSADO", 64, Palette.Ink, TextAlignmentOptions.Center, FontStyles.Bold);
            UIKit.TopStretch(title.rectTransform, 90, 30);

            float y = 150;
            AddButton("Continuar", Palette.Glow, Palette.Ink, ref y, Toggle);
            Settings.AddRows(_panel, ref y);
            AddButton("Menu principal", Palette.Props, Palette.Paper, ref y, () => { Resume(); GameSave.ToMenu(); });
            if (!Application.isMobilePlatform && Application.platform != RuntimePlatform.WebGLPlayer) // no "quit" on phones or in the browser
                AddButton("Sair do jogo", Palette.Live, Palette.White, ref y, () =>
                {
#if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying = false;
#else
                    Application.Quit();
#endif
                });
            _root.SetActive(false);
        }

        void AddButton(string label, Color bg, Color fg, ref float y, UnityEngine.Events.UnityAction action)
        {
            var b = UIKit.Button(_panel, label, bg, fg, 34, action, 24);
            UIKit.TopStretch((RectTransform)b.transform, 76, y, 80, 80);
            y += 92;
        }

        void Update()
        {
            var k = Keyboard.current;
            if (k == null) return;
            bool esc = k.escapeKey.wasPressedThisFrame;
            // ESC closes the phone in Chapter 1 when it is open; P always pauses.
            if (esc && !IsPaused)
            {
                var phone = FindAnyObjectByType<PhoneApp>();
                if (phone != null && phone.IsOpen) esc = false;
            }
            if (esc || k.pKey.wasPressedThisFrame) Toggle();
        }

        void Toggle()
        {
            if (IsPaused) Resume();
            else
            {
                IsPaused = true;
                _savedTimeScale = Time.timeScale;
                Time.timeScale = 0f;
                _root.SetActive(true);
                Sfx.Play("open", 0.4f);
            }
        }

        void Resume()
        {
            if (!IsPaused) return;
            IsPaused = false;
            Time.timeScale = _savedTimeScale <= 0f ? 1f : _savedTimeScale;
            _root.SetActive(false);
            Sfx.Play("close", 0.4f);
        }

        void OnDestroy()
        {
            if (IsPaused) Time.timeScale = 1f;
            IsPaused = false;
        }
    }

    // Shared settings rows (difficulty, sound effects, music) for the pause and main menus.
    public static class Settings
    {
        public static void AddRows(RectTransform parent, ref float y)
        {
            Row(parent, ref y, "Dificuldade", () => GameSave.DifficultyName,
                () => GameSave.Difficulty = (Difficulty)(((int)GameSave.Difficulty + 2) % 3),
                () => GameSave.Difficulty = (Difficulty)(((int)GameSave.Difficulty + 1) % 3));
            Row(parent, ref y, "Efeitos", () => Mathf.RoundToInt(GameSave.SfxVolume * 10f) + "/10",
                () => GameSave.SfxVolume -= 0.1f, () => { GameSave.SfxVolume += 0.1f; Sfx.Play("tap", 0.5f); });
            Row(parent, ref y, "Música", () => Mathf.RoundToInt(GameSave.MusicVolume * 10f) + "/10",
                () => GameSave.MusicVolume -= 0.1f, () => GameSave.MusicVolume += 0.1f);
        }

        static void Row(RectTransform parent, ref float y, string label, Func<string> value, Action minus, Action plus)
        {
            var row = UIKit.Panel(parent, "Row_" + label, Palette.ScreenBg, 20).rectTransform;
            UIKit.TopStretch(row, 76, y, 80, 80);
            var l = UIKit.Label(row, label, 30, Palette.Ink, TextAlignmentOptions.Left, FontStyles.Bold);
            UIKit.Stretch(l.rectTransform, 24, 300, 0, 0);
            var v = UIKit.Label(row, value(), 30, Palette.Props, TextAlignmentOptions.Center, FontStyles.Bold);
            UIKit.Place(v.rectTransform, new Vector2(1f, 0.5f), new Vector2(-82, 0), new Vector2(150, 60), new Vector2(1f, 0.5f));
            var m = UIKit.Button(row, "<", Palette.Props, Palette.Paper, 32, () => { minus(); v.text = value(); }, 16);
            UIKit.Place((RectTransform)m.transform, new Vector2(1f, 0.5f), new Vector2(-238, 0), new Vector2(60, 56), new Vector2(1f, 0.5f));
            var p = UIKit.Button(row, ">", Palette.Props, Palette.Paper, 32, () => { plus(); v.text = value(); }, 16);
            UIKit.Place((RectTransform)p.transform, new Vector2(1f, 0.5f), new Vector2(-12, 0), new Vector2(60, 56), new Vector2(1f, 0.5f));
            y += 90;
        }
    }
}
