using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace ElGato
{
    // Title screen. Angular neon buttons with icons, real save progress on "Continuar", achievements and extras,
    // a floating and blinking BIP, animated LEDs and monitors, and a room that changes with the player's progress.
    // Mouse, keyboard (arrows/WASD + Enter/E/Space, Esc) and gamepad (D-pad/stick + A, B) all work.
    public partial class MainMenuDirector : MonoBehaviour
    {
        [SerializeField] Material spriteMaterial;
        [SerializeField] Sprite backgroundArt, coverArt, catArt, bipArt;
        [Tooltip("MIAU.EXE key art: cat and BIP on the right, free space on the left.")]
        [SerializeField] Sprite menuArt;
        [SerializeField] Sprite logoArt;
        [Header("Menu 2.0")]
        [Tooltip("Key art with BIP removed (BIP is drawn separately so it can float)")]
        [SerializeField] Sprite menuNoBipArt;
        [SerializeField] Sprite menuBipArt, studioArt;
        [SerializeField] Sprite iconPlay, iconGamepad, iconLayers, iconTrophy, iconPuzzle, iconGear, iconPower, iconBack, iconLock;

        enum Theme { Room, Gamer, Danger, Studio }

        // Neon palette (matches PeixeOS).
        static readonly Color Cyan = new Color(0.34f, 0.89f, 0.92f), Purple = new Color(0.55f, 0.36f, 0.96f),
            Ink = new Color(0.04f, 0.06f, 0.13f, 0.8f), Text = new Color(0.95f, 0.96f, 0.98f), Soft = new Color(0.66f, 0.71f, 0.78f);

        class Item
        {
            public RectTransform rt;
            public CanvasGroup group;
            public NeonPanel panel;
            public TextMeshProUGUI label, sub;
            public Image icon;
            public Action action, left, right, focus;
            public bool primary, enabled = true;
            public Vector2 home;
            public float glow, appear;
        }

        Canvas _canvas;
        RectTransform _root, _list, _content, _artOpen;
        readonly List<Item> _items = new List<Item>();
        int _sel;
        Action _back;
        bool _busy;
        float _stickRepeat, _y;
        Camera _cam;
        float _roomW = 16.35f;
        const float CamY = 0.6f, RoomH = 9.2f;
        Theme _theme;
        Transform _bip;
        Vector3 _bipHome;
        readonly List<SpriteRenderer> _blink = new List<SpriteRenderer>();
        float _nextBlink = 2f, _blinkUntil, _nextGlitch = 3f;
        readonly List<(SpriteRenderer sr, float speed, float a, float phase)> _lights = new List<(SpriteRenderer, float, float, float)>();

        void Awake()
        {
            SpriteFactory.SpriteMaterial = spriteMaterial;
            Time.timeScale = 1f;
            GameSave.ClearModes();
            _cam = Camera.main;
            if (_cam == null) _cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            _cam.orthographic = true;
            _cam.transform.position = new Vector3(0f, CamY, -10f);
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = Palette.Ink;
            if (FindAnyObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem)).AddComponent<InputSystemUIInputModule>().AssignDefaultActions();

            _theme = PickTheme();
            BuildWorld();
            BuildUi();
            Debug.Log($"[Menu] Theme {_theme}, chapter {GameSave.CurrentChapter}, unlocked {GameSave.Unlocked}");
        }

        // The room reflects how far the player got.
        static Theme PickTheme()
        {
            if ((GameSave.EndingsSeen & GameSave.Ending.FinalKind) != 0) return Theme.Studio;
            int ch = GameSave.HasSave ? GameSave.CurrentChapter : 1;
            return ch >= 5 ? Theme.Danger : ch >= 3 ? Theme.Gamer : Theme.Room;
        }

        Vector2 Img(float px, float py) => new Vector2((px / 1672f - 0.5f) * _roomW, CamY + (0.5f - py / 941f) * RoomH);

        // ---------------- World: background, BIP, lights ----------------

        void BuildWorld()
        {
            var art = _theme == Theme.Studio && studioArt != null ? studioArt : menuNoBipArt != null ? menuNoBipArt : menuArt != null ? menuArt : backgroundArt;
            if (art == null) return;
            var bg = SpriteFactory.Make("Background", null, art, new Vector3(0f, CamY, 0f), 0);
            float s = RoomH / art.bounds.size.y;
            bg.transform.localScale = new Vector3(s, s, 1f);
            _roomW = art.bounds.size.x * s;
            if (_theme == Theme.Danger) bg.color = new Color(1f, 0.74f, 0.78f);

            // BIP floats on its own (cut from the key art).
            if (menuBipArt != null && menuNoBipArt != null)
            {
                var pos = _theme == Theme.Studio ? Img(1180, 330) : Img(875, 373.5f);
                _bip = new GameObject("BIP").transform;
                _bip.position = _bipHome = new Vector3(pos.x, pos.y, 0f);
                _bip.localScale = new Vector3(s, s, 1f);
                var body = SpriteFactory.Make("Art", _bip, menuBipArt, Vector3.zero, 12);
                if (_theme == Theme.Danger) body.color = new Color(1f, 0.45f, 0.48f);
                // Eyelids for blinking (sprite space, 100 px per unit): the eyes sit 17 and 55 px right of center.
                foreach (var ex in new[] { 0.175f, 0.55f })
                {
                    var lid = SpriteFactory.ShapeAt("Lid", _bip, 0.26f, 0.5f, 0.1f, new Color(0.09f, 0.1f, 0.2f), new Vector2(ex, 0.165f), 13, 0f, new Color(0.09f, 0.1f, 0.2f), 0f);
                    lid.enabled = false;
                    _blink.Add(lid);
                }
                var glowC = _theme == Theme.Danger ? Palette.WithAlpha(Palette.Live, 0.35f) : Palette.WithAlpha(Cyan, 0.22f);
                Light(_bip.position + new Vector3(0.15f, 0f, 0f), 2.2f, glowC, 2.5f, 11);
            }

            // LEDs, monitors and lamp (each pulses at its own pace).
            Color mon = _theme == Theme.Danger ? Palette.Live : Cyan;
            if (_theme == Theme.Studio)
            {
                Light(Img(1150, 470), 2.4f, Palette.WithAlpha(mon, 0.16f), 1.3f);
                Light(Img(1330, 450), 2.4f, Palette.WithAlpha(mon, 0.16f), 1.7f);
                Light(Img(1440, 660), 1.6f, Palette.WithAlpha(Purple, 0.3f), 2.8f);
                Light(Img(1060, 70), 3.2f, Palette.WithAlpha(Palette.Warn, 0.12f), 0.6f);
                return;
            }
            Light(Img(1361, 459), 2.4f, Palette.WithAlpha(mon, 0.18f), 1.3f);
            Light(Img(1504, 444), 2.4f, Palette.WithAlpha(mon, 0.18f), 1.8f);
            Light(Img(1400, 690), 0.9f, Palette.WithAlpha(mon, 0.45f), 3.1f);
            Light(Img(1400, 750), 0.9f, Palette.WithAlpha(mon, 0.45f), 2.7f);
            Light(Img(1272, 300), 2.6f, Palette.WithAlpha(Palette.Warn, _theme == Theme.Danger ? 0.08f : 0.14f), 0.7f);
            if (_theme == Theme.Gamer)
            {
                // The upgraded setup: purple LED strip along the ceiling and under the desk.
                for (int i = 0; i < 9; i++) Light(Img(760 + i * 110, 30), 1.6f, Palette.WithAlpha(Purple, 0.32f), 1.5f, 3, i * 0.6f);
                for (int i = 0; i < 4; i++) Light(Img(1280 + i * 110, 610), 1.1f, Palette.WithAlpha(Purple, 0.35f), 2f, 3, i * 0.9f);
            }
            if (_theme == Theme.Danger)
            {
                // Alarm light: the machines remember.
                Light(Img(1500, 150), 4.5f, Palette.WithAlpha(Palette.Live, 0.22f), 1.1f);
                Light(Img(900, 700), 5f, Palette.WithAlpha(Palette.Live, 0.12f), 0.8f);
            }
        }

        void Light(Vector3 pos, float size, Color c, float speed, int order = 2, float phase = 0f)
        {
            var g = SpriteFactory.GlowAt("Light", null, pos, size, c, order);
            _lights.Add((g, speed, c.a, phase + UnityEngine.Random.Range(0f, 3f)));
        }

        // ---------------- UI ----------------

        void BuildUi()
        {
            _canvas = UIKit.CreateCanvas("Menu", 10);
            _canvas.GetComponent<CanvasScaler>().matchWidthOrHeight = 1f; // tall column on the left: scale by height
            _root = (RectTransform)_canvas.transform;

            // Dark gradient behind the column so text always reads (strongest on the bright studio art).
            var shade = UIKit.Node("Shade", _root).gameObject.AddComponent<Image>();
            shade.sprite = Gradient();
            shade.raycastTarget = false;
            shade.color = new Color(1f, 1f, 1f, _theme == Theme.Studio ? 0.95f : 0.6f);
            shade.rectTransform.anchorMin = Vector2.zero;
            shade.rectTransform.anchorMax = new Vector2(0f, 1f);
            shade.rectTransform.pivot = new Vector2(0f, 0.5f);
            shade.rectTransform.sizeDelta = new Vector2(1000f, 0f);

            if (logoArt != null)
            {
                var logo = UIKit.Node("Logo", _root).gameObject.AddComponent<Image>();
                logo.sprite = logoArt;
                logo.preserveAspect = true;
                logo.raycastTarget = false;
                UIKit.Place(logo.rectTransform, new Vector2(0f, 1f), new Vector2(84, -22), new Vector2(600, 311), new Vector2(0f, 1f));
                UIKit.Pop(logo.rectTransform, 0.06f, 0.6f);
            }

            _list = UIKit.Node("List", _root);
            _list.anchorMin = _list.anchorMax = new Vector2(0f, 1f);
            _list.pivot = new Vector2(0f, 1f);
            _list.anchoredPosition = new Vector2(70, -346);
            _list.sizeDelta = new Vector2(640, 700);

            _content = UIKit.Node("Content", _root);
            _content.anchorMin = Vector2.zero;
            _content.anchorMax = Vector2.one;
            _content.offsetMin = new Vector2(740, 70);
            _content.offsetMax = new Vector2(-60, -60);

            // Version footer (the real build version).
            var ver = UIKit.Label(_root, $"v{Application.version}", 22, Soft, TextAlignmentOptions.Left);
            UIKit.Place(ver.rectTransform, new Vector2(0f, 0f), new Vector2(46, 22), new Vector2(200, 30), new Vector2(0f, 0f));
            var line = UIKit.Node("VerLine", _root).gameObject.AddComponent<Image>();
            line.color = Palette.WithAlpha(Purple, 0.7f);
            line.raycastTarget = false;
            UIKit.Place(line.rectTransform, new Vector2(0f, 0f), new Vector2(150, 36), new Vector2(380, 3), new Vector2(0f, 0f));

            ShowMain();
        }

        static Sprite _grad;
        static Sprite Gradient()
        {
            if (_grad != null) return _grad;
            var t = new Texture2D(256, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int x = 0; x < 256; x++) t.SetPixel(x, 0, new Color(0.03f, 0.03f, 0.08f, Mathf.Lerp(0.85f, 0f, Mathf.SmoothStep(0f, 1f, x / 255f))));
            t.Apply();
            return _grad = Sprite.Create(t, new Rect(0, 0, 256, 1), new Vector2(0.5f, 0.5f));
        }

        void Clear()
        {
            if (!_keepCloset) LeaveCloset();
            foreach (var it in _items) if (it.rt != null) Destroy(it.rt.gameObject);
            _items.Clear();
            ClearContent();
            _sel = 0;
            _y = 0f;
        }

        void ClearContent()
        {
            for (int i = _content.childCount - 1; i >= 0; i--) Destroy(_content.GetChild(i).gameObject);
        }

        Item Add(Sprite icon, string label, Action action, string sub = null, bool primary = false, bool enabled = true)
        {
            float h = primary ? 118f : 70f;
            var rt = UIKit.Node("Item_" + label, _list);
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(primary ? 610f : 560f, h);
            var it = new Item { rt = rt, action = action, primary = primary, enabled = enabled, home = new Vector2(primary ? 0f : 10f, -_y) };
            it.group = rt.gameObject.AddComponent<CanvasGroup>();
            it.group.alpha = 0f;
            rt.anchoredPosition = it.home + new Vector2(-60f, 0f);
            _y += h + 12f;

            it.panel = rt.gameObject.AddComponent<NeonPanel>();
            it.panel.skew = primary ? 30f : 22f;
            it.panel.borderWidth = primary ? 3f : 2f;
            it.panel.Set(Ink, Palette.WithAlpha(enabled ? Cyan : Soft, primary ? 0.95f : 0.55f), Palette.WithAlpha(Cyan, 0f));

            float iconX = primary ? 62f : 50f, iconSize = primary ? 56f : 38f;
            if (icon != null)
            {
                it.icon = UIKit.Node("Icon", rt).gameObject.AddComponent<Image>();
                it.icon.sprite = icon;
                it.icon.preserveAspect = true;
                it.icon.raycastTarget = false;
                UIKit.Place(it.icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(iconX, 0), new Vector2(iconSize, iconSize), new Vector2(0.5f, 0.5f));
            }
            var sep = UIKit.Node("Sep", rt).gameObject.AddComponent<Image>();
            sep.color = Palette.WithAlpha(Purple, 0.9f);
            sep.raycastTarget = false;
            UIKit.Place(sep.rectTransform, new Vector2(0f, 0.5f), new Vector2(iconX + iconSize * 0.5f + 22f, 0), new Vector2(3, h * 0.55f), new Vector2(0.5f, 0.5f));

            float tx = iconX + iconSize * 0.5f + 44f;
            it.label = UIKit.Label(rt, label, primary ? 46f : 31f, enabled ? Text : Soft, TextAlignmentOptions.Left, FontStyles.Bold);
            it.label.enableAutoSizing = true;
            it.label.fontSizeMin = 18f;
            it.label.fontSizeMax = primary ? 46f : 31f;
            var lrt = it.label.rectTransform;
            lrt.anchorMin = new Vector2(0f, sub != null ? 0.42f : 0f);
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = new Vector2(tx, 0f);
            lrt.offsetMax = new Vector2(-46f, sub != null ? -6f : 0f);
            if (sub != null)
            {
                it.sub = UIKit.Label(rt, sub, primary ? 26f : 20f, Soft, TextAlignmentOptions.TopLeft, FontStyles.Italic);
                it.sub.enableAutoSizing = true;
                it.sub.fontSizeMin = 14f;
                it.sub.fontSizeMax = primary ? 26f : 20f;
                var srt = it.sub.rectTransform;
                srt.anchorMin = Vector2.zero;
                srt.anchorMax = new Vector2(1f, 0.42f);
                srt.offsetMin = new Vector2(tx, 4f);
                srt.offsetMax = new Vector2(-46f, 0f);
            }

            int index = _items.Count;
            var trigger = rt.gameObject.AddComponent<EventTrigger>();
            var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enter.callback.AddListener(_ => Select(index, true));
            trigger.triggers.Add(enter);
            var click = new EventTrigger.Entry { eventID = EventTriggerType.PointerClick };
            click.callback.AddListener(_ => { Select(index, false); Confirm(); });
            trigger.triggers.Add(click);
            it.appear = -index * 0.25f; // staggered slide-in
            _items.Add(it);
            return it;
        }

        void Select(int i, bool sound)
        {
            if (i < 0 || i >= _items.Count || i == _sel) return;
            _sel = i;
            if (sound) Sfx.Play("tap", 0.25f);
            _items[i].focus?.Invoke();
        }

        void Confirm()
        {
            if (_busy || _items.Count == 0) return;
            var it = _items[_sel];
            if (!it.enabled || it.action == null) { Sfx.Play("buzz", 0.25f); return; }
            Sfx.Play("open", 0.45f);
            StartCoroutine(Glitch(it));
        }

        // Short glitch on the chosen button, then its action.
        IEnumerator Glitch(Item it)
        {
            _busy = true;
            var basePos = it.rt.anchoredPosition;
            var baseColor = it.label.color;
            float t = 0f;
            while (t < 0.18f)
            {
                t += Time.unscaledDeltaTime;
                if (it.rt == null) break;
                it.rt.anchoredPosition = basePos + new Vector2(UnityEngine.Random.Range(-6f, 6f), UnityEngine.Random.Range(-2f, 2f));
                it.label.color = (int)(t * 40f) % 2 == 0 ? Cyan : new Color(1f, 0.35f, 0.75f);
                yield return null;
            }
            if (it.rt != null)
            {
                it.rt.anchoredPosition = basePos;
                it.label.color = baseColor;
            }
            _busy = false;
            it.action();
        }

        // ---------------- Screens ----------------

        void ShowMain()
        {
            Clear();
            _back = null;
            if (GameSave.HasSave)
            {
                int ch = Mathf.Clamp(GameSave.CurrentChapter, 1, GameSave.ChapterCount);
                var cp = GameSave.PeekCheckpoint();
                string where = cp != null ? $"Cap. {ch} • {cp.label}" : $"Cap. {ch} • {GameSave.ChapterNames[ch - 1]}";
                Add(iconPlay, "Continuar", GameSave.Continue, where, primary: true);
            }
            Add(iconGamepad, "Novo jogo", () =>
            {
                if (!GameSave.HasSave) { GameSave.NewGame(); return; }
                global::ElGato.Confirm.Show(_canvas.transform, "Começar um novo jogo?",
                    $"Seu progresso atual (Capítulo {GameSave.CurrentChapter}) e a escolha do BIP serão apagados. Capítulos liberados, conquistas e finais vistos continuam.",
                    "Apagar e começar", "Cancelar", GameSave.NewGame);
            });
            Add(iconLayers, "Escolher capítulo", ShowChapters, $"{GameSave.Unlocked}/{GameSave.ChapterCount} liberados");
            Add(iconTrophy, "Conquistas", ShowAchievements, $"{Achievements.UnlockedCount()}/{Achievements.All.Length} desbloqueadas");
            Add(iconPuzzle, "Extras", ShowExtras, "guarda-roupa, modos extras e finais");
            Add(iconGear, "Opções", ShowOptions);
            if (!Application.isMobilePlatform && Application.platform != RuntimePlatform.WebGLPlayer) // no "quit" on phones or in the browser
                Add(iconPower, "Sair", () =>
                {
#if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying = false;
#else
                    Application.Quit();
#endif
                });
        }

        void BackItem(Action back)
        {
            _y += 10f;
            Add(iconBack, "Voltar", back);
            _back = back;
        }

        void ShowChapters()
        {
            Clear();
            for (int i = 1; i <= GameSave.ChapterCount; i++)
            {
                int n = i;
                bool open = n <= GameSave.Unlocked;
                Add(open ? iconLayers : iconLock, open ? $"{n}. {GameSave.ChapterNames[n - 1]}" : $"{n}. ???", () => GameSave.LoadChapter(n), open ? null : "bloqueado", enabled: open);
            }
            BackItem(ShowMain);
            _sel = Mathf.Clamp(GameSave.Unlocked - 1, 0, _items.Count - 1);
        }

        static string DifficultyHint() => "◂ ▸ muda  ·  " + (GameSave.Difficulty switch
        {
            Difficulty.Easy => "mais vidas e mais tempo",
            Difficulty.Normal => "o jogo como foi pensado",
            Difficulty.Hard => "menos vidas, robôs mais atentos",
            _ => "robôs rápidos, terminais com tempo",
        }) + (GameSave.SeniorUnlocked || GameSave.IsSenior ? "" : "  ·  Sênior: termine o jogo");

        void ShowOptions()
        {
            Clear();
            Item diff = null, sfx = null, mus = null, txt = null, fx = null;
            void Refresh()
            {
                diff.label.text = $"Dificuldade: {GameSave.DifficultyName}";
                diff.sub.text = DifficultyHint();
                sfx.label.text = $"Efeitos: {Mathf.RoundToInt(GameSave.SfxVolume * 10f)}/10";
                mus.label.text = $"Música: {Mathf.RoundToInt(GameSave.MusicVolume * 10f)}/10";
                txt.label.text = $"Texto: {GameSave.TextSizeName}";
                fx.label.text = $"Tremer/piscar: {(GameSave.ReduceEffects ? "Reduzido" : "Normal")}";
            }
            diff = Add(iconGamepad, "", null, "◂ ▸ muda  ·  Fácil: mais vidas e mais tempo");
            sfx = Add(iconGear, "", null, "◂ ▸ muda o volume");
            mus = Add(iconGear, "", null, "◂ ▸ muda o volume");
            txt = Add(iconLayers, "", null, "tamanho dos diálogos e balões");
            fx = Add(iconPower, "", null, "menos tremor de tela e piscadas");
            void Wire(Item it, Action minus, Action plus)
            {
                it.left = () => { minus(); Refresh(); Sfx.Play("tap", 0.4f); };
                it.right = () => { plus(); Refresh(); Sfx.Play("tap", 0.4f); };
                it.action = it.right; // click / Enter steps forward
            }
            Wire(diff, () => GameSave.CycleDifficulty(-1),
                       () => GameSave.CycleDifficulty(1));
            Wire(sfx, () => GameSave.SfxVolume -= 0.1f, () => GameSave.SfxVolume = GameSave.SfxVolume >= 0.99f ? 0f : GameSave.SfxVolume + 0.1f);
            Wire(mus, () => GameSave.MusicVolume -= 0.1f, () => GameSave.MusicVolume = GameSave.MusicVolume >= 0.99f ? 0f : GameSave.MusicVolume + 0.1f);
            Wire(txt, () => GameSave.TextSize -= 1, () => GameSave.TextSize += 1);
            Wire(fx, () => GameSave.ReduceEffects = !GameSave.ReduceEffects, () => GameSave.ReduceEffects = !GameSave.ReduceEffects);
            Refresh();
            BackItem(ShowMain);
        }

        void ShowAchievements()
        {
            Clear();
            BackItem(ShowMain);
            var panel = BigPanel($"CONQUISTAS  ·  {Achievements.UnlockedCount()}/{Achievements.All.Length}");
            var grid = UIKit.Node("Grid", panel);
            UIKit.Stretch(grid, 40, 40, 86, 30);
            int cols = 2, n = Achievements.All.Length, rows = Mathf.CeilToInt(n / (float)cols);
            for (int i = 0; i < n; i++)
            {
                var a = Achievements.All[i];
                bool on = a.Unlocked();
                var cell = UIKit.Node("Ach", grid);
                cell.anchorMin = new Vector2((i % cols) / (float)cols, 1f - (i / cols + 1) / (float)rows);
                cell.anchorMax = new Vector2((i % cols + 1) / (float)cols, 1f - (i / cols) / (float)rows);
                cell.offsetMin = new Vector2(6, 4);
                cell.offsetMax = new Vector2(-6, -4);
                var bg = cell.gameObject.AddComponent<NeonPanel>();
                bg.skew = 10f;
                bg.accents = false;
                bg.glow = 0f;
                bg.Set(new Color(0.05f, 0.07f, 0.14f, on ? 0.9f : 0.6f), Palette.WithAlpha(on ? Palette.Success : Soft, on ? 0.8f : 0.3f), Palette.Clear);
                var ic = UIKit.Node("Icon", cell).gameObject.AddComponent<Image>();
                ic.sprite = on ? iconTrophy : iconLock;
                ic.color = on ? Palette.Warn : Palette.WithAlpha(Soft, 0.6f);
                ic.preserveAspect = true;
                ic.raycastTarget = false;
                UIKit.Place(ic.rectTransform, new Vector2(0f, 0.5f), new Vector2(42, 0), new Vector2(34, 34), new Vector2(0.5f, 0.5f));
                var t = UIKit.Label(cell, $"<b>{a.Title}</b>\n<size=78%><color=#A8B5C8>{a.Description}</color></size>", 23, on ? Text : Soft, TextAlignmentOptions.Left);
                t.enableAutoSizing = true;
                t.fontSizeMin = 14;
                t.fontSizeMax = 23;
                UIKit.Stretch(t.rectTransform, 76, 18, 2, 2);
            }
        }

        void ShowExtras()
        {
            Clear();
            Wardrobe.Refresh();
            Add(Icon("Shirt", iconLayers), "Guarda-roupa", () => ShowWardrobe(Wardrobe.Slot.Head), $"{Wardrobe.OwnedCount}/{Wardrobe.All.Length} acessórios");
            Add(iconGamepad, "Modos extras", ShowModes, "corrida, carreira, torre e arena");
            Add(Icon("Ranking", iconTrophy), "Recordes", ExtrasRecords);
            Add(iconTrophy, "Finais", ExtrasEndings);
            Add(iconLayers, "Galeria", ExtrasGallery);
            Add(iconPuzzle, "Créditos", ExtrasCredits);
            BackItem(ShowMain);
            ExtrasEndings();
        }

        void ShowModes()
        {
            Clear();
            var d = Daily.TodayChallenge;
            Add(Icon("Calendar", iconPlay), "Desafio diário", Daily.Start,
                !Daily.Unlocked ? "termine o jogo para liberar" : Daily.DoneToday ? $"feito hoje! sequência: {Daily.Streak}" : d.Goal,
                enabled: Daily.Unlocked).focus = DailyPanel;
            Add(iconPlay, "Corrida infinita", Chapter5Director.StartEndless,
                Chapter5Director.EndlessUnlocked ? $"recorde: {Chapter5Director.BestDistance} m" : "termine o Capítulo 5 para liberar",
                enabled: Chapter5Director.EndlessUnlocked);
            Add(iconPuzzle, "Carreira freelancer", () => FreelanceCareer.Start(!FreelanceCareer.HasCareer),
                !FreelanceCareer.Unlocked ? "termine o jogo para liberar" : FreelanceCareer.HasCareer ? FreelanceCareer.Summary() : "freelas sem fim, suba de cargo",
                enabled: FreelanceCareer.Unlocked);
            if (FreelanceCareer.Unlocked && FreelanceCareer.HasCareer)
                Add(iconGamepad, "Nova carreira", () => global::ElGato.Confirm.Show(_canvas.transform, "Começar outra carreira?",
                    $"A carreira atual ({FreelanceCareer.Summary()}) volta do zero. Seus recordes e a campanha continuam.",
                    "Recomeçar", "Cancelar", () => FreelanceCareer.Start(true)), "recomeça do Dia 1");
            Add(Icon("Live", iconPlay), "Live sem fim", Chapter4Director.StartEndless,
                GameSave.GameFinished ? $"recorde: {Chapter4Director.LiveBestSubs} inscritos" : "termine o jogo para liberar", enabled: GameSave.GameFinished);
            Add(Icon("Tower", iconLayers), "Torre infinita", () => Chapter6Director.StartMode(Chapter6Director.Mode.Tower),
                GameSave.GameFinished ? $"recorde: {Chapter6Director.TowerBest} andares" : "termine o jogo para liberar", enabled: GameSave.GameFinished);
            Add(Icon("Boss", iconTrophy), "Arena do chefão", () => Chapter6Director.StartMode(Chapter6Director.Mode.Arena),
                !GameSave.GameFinished ? "termine o jogo para liberar" : Chapter6Director.ArenaBestTime > 0f ? $"melhor tempo: {Chapter6Director.Clock(Chapter6Director.ArenaBestTime)}" : "só a luta final, contra o relógio",
                enabled: GameSave.GameFinished);
            BackItem(ShowExtras);
            DailyPanel();
        }

        void DailyPanel()
        {
            var p = BigPanel("DESAFIO DIÁRIO");
            var art = Resources.Load<Sprite>("Modes/Open_Daily");
            if (art != null)
            {
                var img = UIKit.Node("Art", p).gameObject.AddComponent<Image>();
                img.sprite = art;
                img.preserveAspect = true;
                img.raycastTarget = false;
                img.rectTransform.anchorMin = new Vector2(0f, 0.38f);
                img.rectTransform.anchorMax = new Vector2(1f, 1f);
                img.rectTransform.offsetMin = new Vector2(40f, 0f);
                img.rectTransform.offsetMax = new Vector2(-40f, -80f);
            }
            var d = Daily.TodayChallenge;
            string status = !Daily.Unlocked ? "<color=#A8B5C8>Termine o jogo para liberar.</color>"
                : Daily.DoneToday ? "<color=#6EE7A3><b>Feito hoje!</b> Volte amanhã para um desafio novo.</color>"
                : "<color=#F2B134>Valendo hoje!</color>";
            var t = UIKit.Label(p, $"<b>{d.Title}</b>: {d.Goal}\n{status}\n<size=80%><color=#A8B5C8>Sequência: {Daily.Streak} {(Daily.Streak == 1 ? "dia" : "dias")}  ·  melhor: {Daily.BestStreak}  ·  cumpridos: {Daily.Count}</color></size>",
                28, Text, TextAlignmentOptions.TopLeft);
            t.rectTransform.anchorMin = new Vector2(0f, 0f);
            t.rectTransform.anchorMax = new Vector2(1f, 0.38f);
            t.rectTransform.offsetMin = new Vector2(48f, 30f);
            t.rectTransform.offsetMax = new Vector2(-40f, -10f);
        }

        static Sprite Icon(string name, Sprite fallback)
        {
            var s = Resources.Load<Sprite>("Icons/Icon_" + name);
            return s != null ? s : fallback;
        }

        void ExtrasRecords()
        {
            var p = BigPanel("RECORDES");
            string R(int v, string unit) => v > 0 ? $"{v} {unit}" : "—";
            (string mode, string value)[] rows =
            {
                ("Corrida infinita", Chapter5Director.BestDistance > 0 ? $"{Chapter5Director.BestDistance} m  ·  {Chapter5Director.BestScore} pontos" : "—"),
                ("Carreira freelancer", FreelanceCareer.BestRank >= 0 ? $"{FreelanceCareer.Ranks[FreelanceCareer.BestRank]}  ·  R$ {FreelanceCareer.BestEarned}  ·  {FreelanceCareer.BestDay} dias" : "—"),
                ("Live sem fim", Chapter4Director.LiveBestSubs > 0 ? $"{Chapter4Director.LiveBestSubs} inscritos  ·  {Chapter4Director.LiveBestLives} lives seguidas" : "—"),
                ("Torre infinita", R(Chapter6Director.TowerBest, "andares")),
                ("Arena do chefão", Chapter6Director.ArenaWins > 0 ? $"{Chapter6Director.Clock(Chapter6Director.ArenaBestTime)}  ·  {Chapter6Director.ArenaWins} vitórias" : "—"),
                ("Desafio diário", Daily.Count > 0 ? $"melhor sequência: {Daily.BestStreak} dias  ·  {Daily.Count} cumpridos" : "—"),
                ("Coleção", $"peixinhos dourados {Collectibles.FishFound}/{Collectibles.FishTotal}  ·  contratos secretos {Collectibles.BugsFound}/{Collectibles.BugTotal}"),
                ("Guarda-roupa", $"{Wardrobe.OwnedCount}/{Wardrobe.All.Length} acessórios"),
                ("Conquistas", $"{Achievements.UnlockedCount()}/{Achievements.All.Length}"),
            };
            for (int i = 0; i < rows.Length; i++)
            {
                var row = UIKit.Label(p, $"<b>{rows[i].mode}</b>\n<color=#A8B5C8><size=80%>{rows[i].value}</size></color>", 30, Text, TextAlignmentOptions.Left);
                UIKit.TopStretch(row.rectTransform, 74, 96 + i * 80, 56, 40);
            }
        }

        RectTransform BigPanel(string title)
        {
            ClearContent();
            var p = UIKit.Node("Panel", _content);
            UIKit.Stretch(p);
            var bg = p.gameObject.AddComponent<NeonPanel>();
            bg.skew = 26f;
            bg.Set(new Color(0.04f, 0.05f, 0.11f, 0.9f), Palette.WithAlpha(Cyan, 0.7f), Palette.WithAlpha(Cyan, 0.12f));
            var t = UIKit.Label(p, title, 34, Cyan, TextAlignmentOptions.Left, FontStyles.Bold);
            UIKit.TopStretch(t.rectTransform, 50, 24, 56, 40);
            UIKit.Pop(p, 0.03f, 0.2f);
            return p;
        }

        void ExtrasEndings()
        {
            var p = BigPanel("FINAIS");
            var seen = GameSave.EndingsSeen;
            (GameSave.Ending e, string name, string how)[] endings =
            {
                (GameSave.Ending.Ch4Kind, "Cap. 4: o BIP do seu lado", "Explique melhor em vez de gritar com a IA."),
                (GameSave.Ending.Ch4Evil, "Cap. 4: as máquinas acordaram", "Grite com a IA. (Não recomendamos.)"),
                (GameSave.Ending.FinalKind, "Final: \"Menos gritos, mais por favor\"", "Termine o jogo com o BIP do seu lado."),
                (GameSave.Ending.FinalEvil, "Final: \"Do jeito difícil\"", "Termine o jogo com as máquinas contra você."),
                (GameSave.Ending.FinalSecret, "Final secreto: \"O café do chefe\"", "Na live, não grite nem explique: só peça de novo."),
            };
            for (int i = 0; i < endings.Length; i++)
            {
                bool on = (seen & endings[i].e) != 0;
                var t = UIKit.Label(p, on ? $"<color=#6EE7A3>✓</color>  <b>{endings[i].name}</b>\n<size=78%><color=#A8B5C8>Visto!</color></size>"
                                          : $"<color=#A8B5C8>?</color>  <b>???</b>\n<size=78%><color=#A8B5C8>Dica: {endings[i].how}</color></size>",
                    28, on ? Text : Soft, TextAlignmentOptions.TopLeft);
                UIKit.TopStretch(t.rectTransform, 80, 96 + i * 88, 56, 40);
            }
        }

        void ExtrasGallery()
        {
            var p = BigPanel("GALERIA");
            var grid = UIKit.Node("Grid", p);
            UIKit.Stretch(grid, 46, 40, 90, 30);
            int unlocked = GameSave.Unlocked;
            bool anyFinal = (GameSave.EndingsSeen & (GameSave.Ending.FinalKind | GameSave.Ending.FinalEvil)) != 0;
            var arts = new List<(Sprite s, string name, bool open)>();
            for (int n = 1; n <= GameSave.ChapterCount; n++)
            {
                arts.Add((ChapterCard.OpeningArt(n), $"Cap. {n} · abertura", n <= unlocked));
                arts.Add((ChapterCard.EndingArt(n), $"Cap. {n} · encerramento", n < unlocked || (n == 6 && anyFinal)));
            }
            int cols = 4, rows = 3;
            for (int i = 0; i < arts.Count; i++)
            {
                var (s, name, open) = arts[i];
                var cell = UIKit.Node("Art", grid);
                cell.anchorMin = new Vector2((i % cols) / (float)cols, 1f - (i / cols + 1) / (float)rows);
                cell.anchorMax = new Vector2((i % cols + 1) / (float)cols, 1f - (i / cols) / (float)rows);
                cell.offsetMin = new Vector2(6, 26);
                cell.offsetMax = new Vector2(-6, -4);
                var img = cell.gameObject.AddComponent<Image>();
                img.sprite = open ? s : null;
                img.color = open ? Color.white : new Color(0.1f, 0.12f, 0.2f, 0.9f);
                img.preserveAspect = true;
                if (open && s != null)
                {
                    var b = cell.gameObject.AddComponent<Button>();
                    b.onClick.AddListener(() => ShowArt(s, name));
                }
                else
                {
                    var l = UIKit.Node("Lock", cell).gameObject.AddComponent<Image>();
                    l.sprite = iconLock;
                    l.color = Palette.WithAlpha(Soft, 0.5f);
                    l.preserveAspect = true;
                    UIKit.Place(l.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(40, 40));
                }
                var cap = UIKit.Label(cell, open ? name : "???", 17, Soft, TextAlignmentOptions.Center);
                cap.rectTransform.anchorMin = Vector2.zero;
                cap.rectTransform.anchorMax = new Vector2(1f, 0f);
                cap.rectTransform.pivot = new Vector2(0.5f, 1f);
                cap.rectTransform.sizeDelta = new Vector2(0f, 24f);
                cap.rectTransform.anchoredPosition = Vector2.zero;
            }
        }

        void ShowArt(Sprite s, string name)
        {
            var root = UIKit.Stretch(UIKit.Node("ArtView", _root));
            root.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.92f);
            var img = UIKit.Node("Art", root).gameObject.AddComponent<Image>();
            img.sprite = s;
            img.preserveAspect = true;
            img.raycastTarget = false;
            UIKit.Stretch(img.rectTransform, 60, 60, 60, 90);
            var cap = UIKit.Label(root, name + "   ·   clique, Esc ou B para fechar", 26, Soft, TextAlignmentOptions.Center);
            UIKit.Place(cap.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 30), new Vector2(1200, 40), new Vector2(0.5f, 0f));
            var b = root.gameObject.AddComponent<Button>();
            b.onClick.AddListener(CloseArt);
            _artOpen = root;
            Sfx.Play("open", 0.4f);
        }

        void CloseArt()
        {
            if (_artOpen != null) Destroy(_artOpen.gameObject);
            _artOpen = null;
        }

        void ExtrasCredits()
        {
            var p = BigPanel("CRÉDITOS");
            var t = UIKit.Label(p,
                "<b>MIAU.EXE — A Vida de um Dev</b>\n\n" +
                "<color=#56E2EA>Ideia, história e direção</color>\nO criador do jogo\n\n" +
                "<color=#56E2EA>Arte</color>\nGerada com ChatGPT e Gemini\n\n" +
                "<color=#56E2EA>Código</color>\nEscrito com Claude, na Unity 6\n\n" +
                "<color=#56E2EA>Fonte de código</color>\nDejaVu Sans Mono (licença livre)\n\n" +
                "<color=#56E2EA>Elenco</color>\nEl Gato · BIP · Chefe Buldogue · Renata · Polvo · Nestor · Pip · Rafa · Capivara · Rato · Dona Marta · Dona Tartaruga · Papagaio",
                26, Text, TextAlignmentOptions.TopLeft);
            t.enableAutoSizing = true;
            t.fontSizeMin = 16;
            t.fontSizeMax = 26;
            UIKit.Stretch(t.rectTransform, 56, 50, 96, 30);
        }

        // ---------------- Per frame ----------------

        void Update()
        {
            _cam.orthographicSize = Mathf.Min(RoomH / 2f, _roomW / 2f / Mathf.Max(0.1f, _cam.aspect));
            AnimateWorld();
            AnimateItems();
            HandleInput();
        }

        void AnimateWorld()
        {
            float t = Time.time;
            foreach (var l in _lights)
            {
                if (l.sr == null) continue;
                var c = l.sr.color;
                float flicker = _theme == Theme.Danger && Mathf.PerlinNoise(t * 3f, l.phase) > 0.8f ? 0.4f : 1f;
                c.a = l.a * (0.7f + 0.3f * Mathf.Sin(t * l.speed + l.phase)) * flicker;
                l.sr.color = c;
            }
            if (_bip == null) return;
            var pos = _bipHome + new Vector3(Mathf.Sin(t * 0.9f) * 0.06f, Mathf.Sin(t * 1.8f) * 0.14f, 0f);
            if (_theme == Theme.Danger && t > _nextGlitch)
            {
                // The corrupted BIP glitches now and then.
                if (t > _nextGlitch + 0.18f) _nextGlitch = t + UnityEngine.Random.Range(1.5f, 4f);
                else pos += new Vector3(UnityEngine.Random.Range(-0.12f, 0.12f), 0f, 0f);
            }
            _bip.position = pos;
            _bip.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.1f) * 3f);
            if (t > _nextBlink) { _blinkUntil = t + 0.13f; _nextBlink = t + UnityEngine.Random.Range(2.2f, 4.8f); }
            bool closed = t < _blinkUntil;
            foreach (var lid in _blink) lid.enabled = closed;
        }

        void AnimateItems()
        {
            float pulse = 0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * 4f);
            for (int i = 0; i < _items.Count; i++)
            {
                var it = _items[i];
                bool on = i == _sel;
                it.appear = Mathf.MoveTowards(it.appear, 1f, Time.unscaledDeltaTime * 4f);
                float a = Tween.OutCubic(Mathf.Clamp01(it.appear));
                it.glow = Mathf.MoveTowards(it.glow, on ? 1f : 0f, Time.unscaledDeltaTime * 6f);
                if (!_busy || !on) it.rt.anchoredPosition = it.home + new Vector2(Mathf.Lerp(-60f, 0f, a) + it.glow * 14f, 0f);
                it.group.alpha = a * (it.enabled ? 1f : 0.55f);
                Color border = Color.Lerp(Palette.WithAlpha(it.enabled ? Cyan : Soft, it.primary ? 0.9f : 0.5f), Cyan, it.glow);
                Color glow = Palette.WithAlpha(Cyan, (it.primary ? 0.35f : 0f) + it.glow * 0.45f * pulse);
                Color fill = Color.Lerp(Ink, new Color(0.08f, 0.17f, 0.26f, 0.88f), it.glow);
                it.panel.Set(fill, border, glow);
                if (it.icon != null) it.icon.color = Color.Lerp(it.primary ? Cyan : Text, Cyan, it.glow);
            }
        }

        // ---------------- Secret: the classic cheat code ----------------

        static readonly Key[] Konami = { Key.UpArrow, Key.UpArrow, Key.DownArrow, Key.DownArrow, Key.LeftArrow, Key.RightArrow, Key.LeftArrow, Key.RightArrow, Key.B, Key.A };
        int _konami;
        public const string DevModeKey = "ElGato.DevMode";

        void CheckSecret(Keyboard k)
        {
            if (k == null || !k.anyKey.wasPressedThisFrame) return;
            if (k[Konami[_konami]].wasPressedThisFrame) _konami++;
            else _konami = k[Konami[0]].wasPressedThisFrame ? 1 : 0;
            if (_konami < Konami.Length) return;
            _konami = 0;
            PlayerPrefs.SetInt(DevModeKey, 1);
            PlayerPrefs.Save();
            Sfx.Play("fanfare", 0.5f);
            var box = UIKit.Panel(_root, "DevMode", new Color(0.04f, 0.06f, 0.13f, 0.95f), 20).rectTransform;
            UIKit.Place(box, new Vector2(0.5f, 0f), new Vector2(0, 80), new Vector2(980, 120), new Vector2(0.5f, 0f));
            var t = UIKit.Label(box, "<color=#6EE7A3>$ sudo miau --modo-dev</color>\nBIP: \"Permissão concedida. Mas lembra: com grandes poderes vêm grandes bugs.\"",
                26, Text, TextAlignmentOptions.Center);
            UIKit.Stretch(t.rectTransform, 20, 20, 10, 10);
            UIKit.Pop(box, 0.1f, 0.3f);
            var go = box.gameObject;
            Tween.Delay(5f, () => { if (go != null) Destroy(go); });
            Debug.Log("[Menu] Dev mode secret found");
        }

        void HandleInput()
        {
            CheckSecret(Keyboard.current);
            var k = Keyboard.current;
            var g = Gamepad.current;
            var confirmBox = _canvas.transform.Find("Confirm");
            if (confirmBox != null) { ConfirmInput(confirmBox, k, g); return; }
            _confirmFocus = 1;
            if (_artOpen != null)
            {
                if ((k != null && (k.escapeKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame)) ||
                    (g != null && (g.buttonEast.wasPressedThisFrame || g.buttonSouth.wasPressedThisFrame))) CloseArt();
                return;
            }
            int move = 0, side = 0;
            if (k != null)
            {
                if (k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame) move = 1;
                if (k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame) move = -1;
                if (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame) side = -1;
                if (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame) side = 1;
                if (k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame) Confirm();
                if (k.escapeKey.wasPressedThisFrame || k.backspaceKey.wasPressedThisFrame) Back();
            }
            if (g != null)
            {
                if (g.dpad.down.wasPressedThisFrame) move = 1;
                if (g.dpad.up.wasPressedThisFrame) move = -1;
                if (g.dpad.left.wasPressedThisFrame) side = -1;
                if (g.dpad.right.wasPressedThisFrame) side = 1;
                var st = g.leftStick.ReadValue();
                _stickRepeat -= Time.unscaledDeltaTime;
                if (Mathf.Abs(st.y) > 0.6f && _stickRepeat <= 0f) { move = st.y < 0f ? 1 : -1; _stickRepeat = 0.25f; }
                else if (Mathf.Abs(st.x) > 0.6f && _stickRepeat <= 0f) { side = st.x < 0f ? -1 : 1; _stickRepeat = 0.25f; }
                else if (st.magnitude < 0.3f) _stickRepeat = 0f;
                if (g.buttonSouth.wasPressedThisFrame || g.startButton.wasPressedThisFrame) Confirm();
                if (g.buttonEast.wasPressedThisFrame) Back();
            }
            if (move != 0 && _items.Count > 0)
            {
                int n = _sel;
                for (int s = 0; s < _items.Count; s++)
                {
                    n = (n + move + _items.Count) % _items.Count;
                    if (_items[n].enabled) break;
                }
                Select(n, true);
            }
            if (side != 0 && _items.Count > 0) { var it = _items[_sel]; if (side < 0) it.left?.Invoke(); else it.right?.Invoke(); }
        }

        int _confirmFocus = 1; // 0 = yes, 1 = no (safe default: "Cancelar")

        // The "new game?" box with keys or a gamepad: left/right picks, Enter/A confirms, Esc/B cancels.
        void ConfirmInput(Transform box, Keyboard k, Gamepad g)
        {
            var buttons = box.GetComponentsInChildren<Button>();
            if (buttons.Length < 2) return;
            bool left = (k != null && (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame)) || (g != null && g.dpad.left.wasPressedThisFrame);
            bool right = (k != null && (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame)) || (g != null && g.dpad.right.wasPressedThisFrame);
            if (left) { _confirmFocus = 0; Sfx.Play("tap", 0.3f); }
            if (right) { _confirmFocus = 1; Sfx.Play("tap", 0.3f); }
            for (int i = 0; i < 2; i++)
                buttons[i].transform.localScale = Vector3.one * (i == _confirmFocus ? 1.08f : 0.94f);
            bool ok = (k != null && (k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame)) || (g != null && g.buttonSouth.wasPressedThisFrame);
            bool cancel = (k != null && k.escapeKey.wasPressedThisFrame) || (g != null && g.buttonEast.wasPressedThisFrame);
            if (cancel) buttons[1].onClick.Invoke();
            else if (ok) buttons[_confirmFocus].onClick.Invoke();
        }

        void Back()
        {
            if (_back == null || _busy) return;
            Sfx.Play("close", 0.4f);
            _back();
        }
    }
}
