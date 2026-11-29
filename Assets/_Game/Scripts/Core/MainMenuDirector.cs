using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace ElGato
{
    // Title screen: Novo jogo, Continuar, Escolher capítulo, Opções.
    public class MainMenuDirector : MonoBehaviour
    {
        [SerializeField] Material spriteMaterial;
        [SerializeField] Sprite backgroundArt, coverArt, catArt, bipArt;
        [Tooltip("MIAU.EXE key art: cat and BIP on the right, free space on the left. Replaces background, cat, BIP and cover.")]
        [SerializeField] Sprite menuArt;
        [SerializeField] Sprite logoArt;

        Canvas _canvas;
        RectTransform _main, _chapters, _options;
        SpriteRenderer _cat, _bip;
        Camera _cam;
        float _roomW = 16.35f;
        Vector3 _catScale;
        const float CamY = 0.6f, RoomH = 9.2f;

        void Awake()
        {
            SpriteFactory.SpriteMaterial = spriteMaterial;
            Time.timeScale = 1f;
            _cam = Camera.main;
            if (_cam == null) _cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            _cam.orthographic = true;
            _cam.transform.position = new Vector3(0f, CamY, -10f);
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = Palette.Ink;
            if (FindAnyObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem)).AddComponent<InputSystemUIInputModule>().AssignDefaultActions();

            var art = menuArt != null ? menuArt : backgroundArt;
            if (art != null)
            {
                var bg = SpriteFactory.Make("Background", null, art, new Vector3(0f, CamY, 0f), 0);
                float s = RoomH / art.bounds.size.y;
                bg.transform.localScale = new Vector3(s, s, 1f);
                bg.color = menuArt != null ? Color.white : Palette.Gray(0.55f);
                _roomW = art.bounds.size.x * s;
            }
            if (menuArt != null) { catArt = bipArt = coverArt = null; } // already painted in the key art
            if (catArt != null)
            {
                _cat = SpriteFactory.Make("Cat", null, catArt, new Vector3(_roomW * 0.27f, CamY - 3.95f, 0f), 10);
                float s = 4.4f / catArt.bounds.size.y;
                _cat.transform.localScale = _catScale = new Vector3(-s, s, 1f);
            }
            if (bipArt != null)
            {
                _bip = SpriteFactory.Make("Bip", null, bipArt, new Vector3(_roomW * 0.4f, CamY + 1.6f, 0f), 11);
                float s = 1.5f / bipArt.bounds.size.y;
                _bip.transform.localScale = new Vector3(s, s, 1f);
            }
            BuildUi();
        }

        void Update()
        {
            _cam.orthographicSize = Mathf.Min(RoomH / 2f, _roomW / 2f / Mathf.Max(0.1f, _cam.aspect));
            if (_bip != null) _bip.transform.position = new Vector3(_roomW * 0.4f, CamY + 1.6f + Mathf.Sin(Time.time * 2f) * 0.15f, 0f);
            if (_cat != null) _cat.transform.localScale = new Vector3(_catScale.x, _catScale.y * (1f + Mathf.Sin(Time.time * 3f) * 0.012f), 1f);
        }

        void BuildUi()
        {
            _canvas = UIKit.CreateCanvas("Menu", 10);
            // The menu is one tall column on the left: scale it by height so wide phones (20:9) never squash it.
            _canvas.GetComponent<CanvasScaler>().matchWidthOrHeight = 1f;
            var root = (RectTransform)_canvas.transform;

            if (logoArt != null)
            {
                var logo = UIKit.Node("Logo", root).gameObject.AddComponent<Image>();
                logo.sprite = logoArt;
                logo.preserveAspect = true;
                logo.raycastTarget = false;
                UIKit.Place(logo.rectTransform, new Vector2(0f, 1f), new Vector2(70, -36), new Vector2(660, 342), new Vector2(0f, 1f));
                UIKit.Pop(logo.rectTransform, 0.08f, 0.6f);
            }
            else
            {
                var title = UIKit.Label(root, "MIAU.EXE", 150, Palette.Paper, TextAlignmentOptions.Left, FontStyles.Bold);
                UIKit.Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(90, -70), new Vector2(1000, 170));
                var sub = UIKit.Label(root, "A Vida de um Dev", 56, Palette.Glow, TextAlignmentOptions.Left, FontStyles.Bold);
                UIKit.Place(sub.rectTransform, new Vector2(0f, 1f), new Vector2(98, -225), new Vector2(800, 70));
                UIKit.Pop(title.rectTransform, 0.08f, 0.6f);
            }

            _main = UIKit.Node("Main", root);
            UIKit.Place(_main, new Vector2(0f, 0f), new Vector2(90, 90), new Vector2(560, 560), new Vector2(0f, 0f));
            float y = 0;
            if (GameSave.HasSave)
            {
                var cp = GameSave.PeekCheckpoint();
                string where = cp != null ? $"Cap. {GameSave.CurrentChapter} · {cp.label}" : $"Cap. {GameSave.CurrentChapter}";
                MenuButton(_main, $"Continuar  <size=24>({where})</size>", Palette.Glow, Palette.Ink, ref y, GameSave.Continue);
            }
            MenuButton(_main, "Novo jogo", GameSave.HasSave ? Palette.Props : Palette.Glow, GameSave.HasSave ? Palette.Paper : Palette.Ink, ref y, () =>
            {
                if (!GameSave.HasSave) { GameSave.NewGame(); return; }
                Confirm.Show(_canvas.transform, "Começar um novo jogo?",
                    $"Seu progresso atual (Capítulo {GameSave.CurrentChapter}) e a escolha do BIP serão apagados. Capítulos desbloqueados continuam liberados.",
                    "Apagar e começar", "Cancelar", GameSave.NewGame);
            });
            MenuButton(_main, "Escolher capítulo", Palette.Props, Palette.Paper, ref y, () => Show(_chapters));
            MenuButton(_main, "Opções", Palette.Props, Palette.Paper, ref y, () => Show(_options));
            if (!Application.isMobilePlatform && Application.platform != RuntimePlatform.WebGLPlayer) // no "quit" on phones or in the browser
                MenuButton(_main, "Sair", Palette.WithAlpha(Palette.Live, 0.9f), Palette.White, ref y, () =>
                {
#if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying = false;
#else
                    Application.Quit();
#endif
                });

            // Chapter select
            _chapters = UIKit.Panel(root, "Chapters", Palette.WithAlpha(Palette.Ink, 0.92f), 30).rectTransform;
            UIKit.Place(_chapters, new Vector2(0f, 0f), new Vector2(70, 50), new Vector2(820, 680), new Vector2(0f, 0f));
            var ct = UIKit.Label(_chapters, "Escolher capítulo", 44, Palette.Paper, TextAlignmentOptions.Center, FontStyles.Bold);
            UIKit.TopStretch(ct.rectTransform, 70, 20);
            for (int i = 1; i <= GameSave.ChapterCount; i++)
            {
                int n = i;
                bool open = n <= GameSave.Unlocked;
                var b = UIKit.Button(_chapters, open ? $"{n}. {GameSave.ChapterNames[n - 1]}" : $"{n}. ???  (bloqueado)",
                    open ? Palette.Paper : Palette.Wall, open ? Palette.Ink : Palette.PropsLight, 30, () => GameSave.LoadChapter(n), 20);
                b.interactable = open;
                UIKit.TopStretch((RectTransform)b.transform, 70, 96 + (n - 1) * 80, 40, 40);
            }
            var back1 = UIKit.Button(_chapters, "Voltar", Palette.Props, Palette.Paper, 28, () => Show(_main), 20);
            UIKit.Place((RectTransform)back1.transform, new Vector2(0.5f, 0f), new Vector2(0, 24), new Vector2(240, 64), new Vector2(0.5f, 0f));

            // Options
            _options = UIKit.Panel(root, "Options", Palette.Paper, 30).rectTransform;
            UIKit.Place(_options, new Vector2(0f, 0f), new Vector2(70, 60), new Vector2(760, 520), new Vector2(0f, 0f));
            var ot = UIKit.Label(_options, "Opções", 44, Palette.Ink, TextAlignmentOptions.Center, FontStyles.Bold);
            UIKit.TopStretch(ot.rectTransform, 70, 20);
            float oy = 110;
            Settings.AddRows(_options, ref oy);
            var hint = UIKit.Label(_options, "Fácil: mais vidas e mais tempo · Difícil: menos vidas, tudo mais rápido", 22, Palette.InkSoft);
            UIKit.TopStretch(hint.rectTransform, 40, oy, 30, 30);
            var back2 = UIKit.Button(_options, "Voltar", Palette.Props, Palette.Paper, 28, () => Show(_main), 20);
            UIKit.Place((RectTransform)back2.transform, new Vector2(0.5f, 0f), new Vector2(0, 24), new Vector2(240, 64), new Vector2(0.5f, 0f));

            if (coverArt != null)
            {
                var cover = UIKit.Node("Cover", root).gameObject.AddComponent<Image>();
                cover.sprite = coverArt;
                cover.preserveAspect = true;
                cover.raycastTarget = false;
                UIKit.Place(cover.rectTransform, new Vector2(1f, 1f), new Vector2(-70, -60), new Vector2(300, 450));
                cover.rectTransform.localRotation = Quaternion.Euler(0, 0, -4f);
            }
            Show(_main);
        }

        void MenuButton(RectTransform parent, string label, Color bg, Color fg, ref float y, UnityEngine.Events.UnityAction action)
        {
            var b = UIKit.Button(parent, label, bg, fg, 36, action, 26);
            var rt = (RectTransform)b.transform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(0, -y - 84);
            rt.offsetMax = new Vector2(0, -y);
            y += 100;
        }

        void Show(RectTransform panel)
        {
            _main.gameObject.SetActive(panel == _main);
            _chapters.gameObject.SetActive(panel == _chapters);
            _options.gameObject.SetActive(panel == _options);
            UIKit.Pop(panel, 0.04f, 0.2f);
        }
    }
}
