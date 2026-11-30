using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ElGato
{
    // Chapter 1 - "Procura-se Vaga": El Gato's bedroom, the job app and the first (fake) victory.
    public class Chapter1Director : MonoBehaviour
    {
        [SerializeField] Material spriteMaterial;
        [SerializeField] bool forceTouchControls;
        [Header("Art (leave empty to use the code-drawn placeholders)")]
        [SerializeField] Sprite roomArt;
        [SerializeField] Sprite catArt;
        [SerializeField] float catHeight = 3.7f;
        [SerializeField] Sprite[] catWalk;
        [SerializeField] Sprite catPhone, catAngry, catHappy, catTyping;
        [Tooltip("Armrest cut from the room art, drawn in front of El Gato while he sits")]
        [SerializeField] Sprite chairArm;
        [Tooltip("Where El Gato sits to type: x in world units, y = drop below the floor line")]
        [SerializeField] Vector2 seatPos = new Vector2(2.6f, -0.445f);
        [Header("Interview (3b)")]
        [SerializeField] Sprite interviewArt;
        [SerializeField] Sprite catInterviewSit, renataArt, polvoArt, martaArt;

        enum State { Intro, Explore, Phone, Ending }

        const float RoomH = 9.2f, CamY = 0.6f;
        float _floorY = -2.6f, _roomW;

        State _state = State.Intro;
        Camera _cam;
        CatController _cat;
        PhoneApp _phone;
        Canvas _hud, _overlay;
        RectTransform _hudRect, _bubble, _prompt, _hint, _touchRoot;
        TextMeshProUGUI _bubbleText, _promptText, _hintText;
        Image _frustrationFill;
        CanvasGroup _bubbleGroup, _fader;
        Button _interactButton;
        readonly List<Interactable> _interactables = new List<Interactable>();
        Interactable _focused;
        float _bubbleUntil, _visibleChars, _frustration;
        bool _isTouch, _hintDismissed, _approved;
        Coroutine _frustrationTween;
        SpriteRenderer _chairArm;
        Transform _roomRoot;
        Dialogue _dialogue;
        Canvas _talkCanvas;
        int _logicRight, _logicTries, _logicCount;
        bool _honest;

        void Awake()
        {
            SpriteFactory.SpriteMaterial = spriteMaterial;
            _isTouch = forceTouchControls || Application.isMobilePlatform || Touchscreen.current != null;
            SetupCamera();
            EnsureEventSystem();
            if (roomArt != null) BuildArtRoom();
            else BuildRoom();
            BuildCat();
            BuildHud();
            BuildPhone();
            BuildOverlay();
            _talkCanvas = UIKit.CreateCanvas("Dialogue", 25);
            _dialogue = Dialogue.Create(_talkCanvas.transform);
        }

        void Start() => StartCoroutine(IntroRoutine());

        // ---------------- Setup ----------------

        void SetupCamera()
        {
            _cam = Camera.main;
            if (_cam == null) _cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            _cam.orthographic = true;
            _cam.transform.position = new Vector3(0f, 0.6f, -10f);
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = Palette.Sky;
            FitCamera();
        }

        void FitCamera()
        {
            // Keep at least ~16 units of room visible on narrow screens.
            if (roomArt != null && _roomW <= 0f) return; // room not built yet
            float aspect = Mathf.Max(0.1f, _cam.aspect);
            _cam.orthographicSize = roomArt != null
                ? Mathf.Min(RoomH / 2f, _roomW / 2f / aspect) // never show past the background image
                : Mathf.Max(4.6f, 8.2f / aspect);
        }

        void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem", typeof(EventSystem));
            es.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        static SpriteRenderer S(string name, Transform p, float w, float h, float r, Color fill, Vector2 pos, int order,
            float rot = 0f, Color? outline = null, float ow = 0.05f)
            => SpriteFactory.ShapeAt(name, p, w, h, r, fill, pos, order, rot, outline, ow);

        static SpriteRenderer R(string name, Transform p, Vector2 pos, Vector2 size, Color c, int order)
            => SpriteFactory.Rect(name, p, pos, size, c, order);

        void BuildRoom()
        {
            var room = new GameObject("Room").transform;
            float F = _floorY;

            // Walls and floor
            R("Wall", room, new Vector2(0f, 2.0f), new Vector2(44f, 9.2f), Palette.Wall, 0);
            for (float x = -22f; x <= 22f; x += 1.3f)
                R("Stripe", room, new Vector2(x, 2.0f), new Vector2(0.38f, 9.2f), Palette.WallStripe, 1);
            R("Floor", room, new Vector2(0f, F - 2f), new Vector2(44f, 4f), Palette.Floor, 2);
            for (int i = 0; i < 3; i++)
                R("Plank", room, new Vector2(0f, F - 0.4f - i * 0.45f), new Vector2(44f, 0.04f), Palette.FloorLine, 3);
            R("Baseboard", room, new Vector2(0f, F + 0.1f), new Vector2(44f, 0.24f), Palette.WallTrim, 4);
            S("Rug", room, 4.4f, 0.32f, 0.16f, Palette.Rug, new Vector2(0.3f, F - 0.3f), 4);

            // Window with the sleeping city
            float wx = -1.6f, wy = 1.5f;
            SpriteFactory.GlowAt("MoonGlow", room, new Vector2(wx, wy), 4.6f, Palette.WithAlpha(Palette.Moon, 0.14f), 3);
            S("WindowFrame", room, 2.7f, 2.3f, 0.14f, Palette.Props, new Vector2(wx, wy), 5);
            S("Glass", room, 2.36f, 1.96f, 0.06f, Palette.Sky, new Vector2(wx, wy), 6, 0f, Palette.Ink, 0.03f);
            S("Moon", room, 0.46f, 0.46f, 0.23f, Palette.Moon, new Vector2(wx - 0.6f, wy + 0.5f), 7, 0f, Palette.Moon, 0f);
            float gb = wy - 0.98f;
            float[] bx = { -0.85f, -0.32f, 0.22f, 0.72f }, bw = { 0.5f, 0.55f, 0.5f, 0.55f }, bh = { 0.8f, 1.25f, 0.65f, 1.05f };
            for (int i = 0; i < bx.Length; i++)
            {
                R("Building", room, new Vector2(wx + bx[i], gb + bh[i] / 2f), new Vector2(bw[i], bh[i]), Palette.City, 7);
                for (int j = 0; j < 3; j++)
                    if ((i + j) % 2 == 0)
                        R("LitWindow", room, new Vector2(wx + bx[i] - 0.1f + (j % 2) * 0.2f, gb + bh[i] - 0.2f - j * 0.2f),
                            new Vector2(0.1f, 0.12f), Palette.Warn, 8);
            }
            R("BarV", room, new Vector2(wx, wy), new Vector2(0.1f, 1.96f), Palette.Props, 9);
            R("BarH", room, new Vector2(wx, wy), new Vector2(2.36f, 0.1f), Palette.Props, 9);
            S("Sill", room, 3.0f, 0.22f, 0.08f, Palette.PropsLight, new Vector2(wx, wy - 1.2f), 10);

            // Poster of the dream game
            float px = 1.0f, py = 2.1f;
            S("Poster", room, 1.3f, 1.8f, 0.06f, Palette.Warn, new Vector2(px, py), 5);
            S("PosterHero", room, 0.7f, 0.66f, 0.3f, Palette.Hoodie, new Vector2(px, py + 0.25f), 6);
            S("PosterEarL", room, 0.2f, 0.3f, 0.06f, Palette.Hoodie, new Vector2(px - 0.22f, py + 0.6f), 5, 15f);
            S("PosterEarR", room, 0.2f, 0.3f, 0.06f, Palette.Hoodie, new Vector2(px + 0.22f, py + 0.6f), 5, -15f);
            R("PosterLine", room, new Vector2(px, py - 0.4f), new Vector2(0.9f, 0.09f), Palette.Ink, 6);
            R("PosterLine", room, new Vector2(px, py - 0.6f), new Vector2(0.6f, 0.07f), Palette.Ink, 6);

            // Bed
            float bedX = -6.4f;
            S("Headboard", room, 0.36f, 1.9f, 0.14f, Palette.Props, new Vector2(bedX - 1.75f, F + 0.95f), 10);
            S("BedFrame", room, 3.5f, 0.55f, 0.12f, Palette.Props, new Vector2(bedX, F + 0.45f), 11);
            S("Mattress", room, 3.3f, 0.42f, 0.16f, Palette.Paper, new Vector2(bedX, F + 0.88f), 12);
            S("Pillow", room, 0.95f, 0.45f, 0.2f, Palette.Paper, new Vector2(bedX - 1.15f, F + 1.2f), 13, 8f);
            S("Blanket", room, 2.3f, 0.5f, 0.22f, Palette.PropsLight, new Vector2(bedX + 0.4f, F + 1.05f), 14, -3f);
            S("Sock", room, 0.32f, 0.16f, 0.08f, Palette.Hoodie, new Vector2(bedX + 2.0f, F + 0.08f), 15, 10f);

            // Nightstand, lamp and THE phone
            float nx = -3.9f, top = F + 1.05f;
            S("Nightstand", room, 1.0f, 1.05f, 0.1f, Palette.Props, new Vector2(nx, F + 0.52f), 11);
            R("Drawer", room, new Vector2(nx, F + 0.55f), new Vector2(0.75f, 0.04f), Palette.Ink, 12);
            S("Knob", room, 0.1f, 0.1f, 0.05f, Palette.Warn, new Vector2(nx, F + 0.38f), 12);
            SpriteFactory.GlowAt("LampGlow", room, new Vector2(nx - 0.25f, top + 0.9f), 3.4f, Palette.WithAlpha(Palette.Warn, 0.2f), 3);
            S("LampBase", room, 0.14f, 0.55f, 0.07f, Palette.Ink, new Vector2(nx - 0.25f, top + 0.27f), 12);
            S("LampShade", room, 0.62f, 0.42f, 0.1f, Palette.Warn, new Vector2(nx - 0.25f, top + 0.68f), 13);
            var phonePos = new Vector2(nx + 0.25f, top + 0.21f);
            S("Phone", room, 0.26f, 0.42f, 0.06f, Palette.Ink, phonePos, 13, 15f);
            S("PhoneScreen", room, 0.18f, 0.3f, 0.04f, Palette.Glow, phonePos, 14, 15f, Palette.Glow, 0f);

            // Miojo and energy drinks on the floor
            float mx = 2.4f;
            Cup(room, new Vector2(mx - 0.25f, F + 0.21f));
            Cup(room, new Vector2(mx + 0.2f, F + 0.21f));
            Cup(room, new Vector2(mx - 0.02f, F + 0.63f));
            S("CupDown", room, 0.38f, 0.42f, 0.06f, Palette.Paper, new Vector2(mx + 0.72f, F + 0.17f), 15, 86f);
            S("Can", room, 0.17f, 0.34f, 0.06f, Palette.Glow, new Vector2(mx + 1.15f, F + 0.17f), 15);
            S("Can", room, 0.17f, 0.34f, 0.06f, Palette.Danger, new Vector2(mx + 1.45f, F + 0.09f), 15, 90f);

            // Desk with the dream-game PC
            float dx = 5.2f, deskTop = F + 1.25f;
            SpriteFactory.GlowAt("MonitorGlow", room, new Vector2(dx, deskTop + 0.9f), 5.4f, Palette.WithAlpha(Palette.Glow, 0.22f), 3);
            S("Shelf", room, 2.8f, 0.14f, 0.06f, Palette.PropsLight, new Vector2(dx, 1.6f), 5);
            float[] bookH = { 0.55f, 0.45f, 0.6f, 0.4f };
            Color[] bookC = { Palette.Hoodie, Palette.Glow, Palette.Warn, Palette.Props };
            for (int i = 0; i < bookH.Length; i++)
                S("Book", room, 0.16f, bookH[i], 0.04f, bookC[i], new Vector2(dx - 1.1f + i * 0.2f, 1.67f + bookH[i] / 2f), 6, 0f, null, 0.03f);
            S("Gamepad", room, 0.52f, 0.26f, 0.13f, Palette.Ink, new Vector2(dx + 0.3f, 1.8f), 6);
            S("Trophy", room, 0.22f, 0.32f, 0.08f, Palette.Warn, new Vector2(dx + 0.95f, 1.83f), 6);

            S("DeskLegL", room, 0.16f, 1.25f, 0.06f, Palette.Props, new Vector2(dx - 1.5f, F + 0.62f), 10);
            S("Drawers", room, 0.9f, 1.05f, 0.08f, Palette.Props, new Vector2(dx + 1.05f, F + 0.53f), 10);
            S("DeskTop", room, 3.5f, 0.2f, 0.06f, Palette.PropsLight, new Vector2(dx, deskTop), 11);
            Monitor(room, dx - 0.75f, deskTop, 1.4f, 0.92f);
            Monitor(room, dx + 0.78f, deskTop, 1.2f, 0.84f);
            S("Keyboard", room, 1.1f, 0.1f, 0.04f, Palette.Ink, new Vector2(dx - 0.6f, deskTop + 0.15f), 15);
            S("Mug", room, 0.24f, 0.28f, 0.06f, Palette.Hoodie, new Vector2(dx + 1.5f, deskTop + 0.24f), 15);

            // Old gamer chair, pushed aside
            S("ChairBack", room, 0.95f, 1.5f, 0.3f, Palette.Chair, new Vector2(dx + 2.25f, F + 1.35f), 12, 6f);
            S("ChairSeat", room, 1.1f, 0.24f, 0.1f, Palette.Chair, new Vector2(dx + 1.95f, F + 0.75f), 13);
            S("ChairPole", room, 0.12f, 0.6f, 0.05f, Palette.Ink, new Vector2(dx + 1.95f, F + 0.38f), 12);
            S("ChairBase", room, 0.9f, 0.1f, 0.05f, Palette.Ink, new Vector2(dx + 1.95f, F + 0.07f), 12);

            // Things El Gato can use
            Add("Bed", new Vector2(bedX, F + 1.0f), "Deitar na cama", 1.3f, 1.0f, 3f, 9, Lines(
                "Dormir agora? Não. Preciso de um emprego.",
                "Tá, talvez só 5 minutinhos... NÃO! Foco!"));
            Add("Phone", phonePos, "Pegar o celular", 0.95f, 0.75f, 1.3f, 9, OpenPhone);
            Add("Window", new Vector2(wx, wy), "Olhar a janela", 1.0f, 1.45f, 3f, 4, Lines(
                "A cidade toda trabalhando... menos eu.",
                "Até aquele pombo tem mais carteira assinada que eu."));
            Add("Poster", new Vector2(px, py), "Ver o pôster", 0.8f, 1.2f, 2.2f, 4, Lines(
                "\"Faça o que você ama\", eles disseram.",
                "Ninguém falou que ia pagar."));
            Add("Miojo", new Vector2(mx + 0.3f, F + 0.4f), "Ver o miojo", 0.8f, 0.85f, 2.2f, 9, Lines(
                "Miojo. Terceiro do dia.",
                "Miojo de novo. É o que dá pra pagar.",
                "Eu SOU o miojo agora."));
            Add("PC", new Vector2(dx - 0.4f, deskTop + 0.8f), "Mexer no PC", 1.1f, 0.95f, 3.2f, 9, Lines(
                "Meu jogo dos sonhos... um dia eu termino.",
                "Pasta 'jogo_final_v2_AGORA_VAI'. Faz 3 anos.",
                "Nem o PC acredita mais em mim."));
        }

        // ---------------- Drawn room (Room_Bedroom.png) ----------------

        // Pixel position in the 1672x941 bedroom image -> world position.
        Vector2 Img(float px, float py) =>
            new Vector2((px / 1672f - 0.5f) * _roomW, CamY + (0.5f - py / 941f) * RoomH);

        void BuildArtRoom()
        {
            var room = new GameObject("Room").transform;
            _roomRoot = room;
            var bg = SpriteFactory.Make("Background", room, roomArt, new Vector3(0f, CamY, 0f), 0);
            float scale = RoomH / roomArt.bounds.size.y;
            bg.transform.localScale = new Vector3(scale, scale, 1f);
            _roomW = roomArt.bounds.size.x * scale;
            _floorY = Img(0, 805).y;

            // Chair armrest overlay (cut at image px 1032,600), only visible while seated.
            if (chairArm != null)
            {
                _chairArm = SpriteFactory.Make("ChairArm", room, chairArm, Img(1032, 600), 40);
                _chairArm.transform.localScale = new Vector3(scale, scale, 1f);
                _chairArm.enabled = false;
            }

            // A little life on top of the painting: monitor and lamp glow.
            Pulse.On(SpriteFactory.GlowAt("MonitorGlow", room, Img(1220, 450), 5f, Palette.WithAlpha(Palette.Glow, 0.14f), 1), 1.3f, 0.4f, 0.04f);
            Pulse.On(SpriteFactory.GlowAt("LampGlow", room, Img(855, 85), 4f, Palette.WithAlpha(Palette.Warn, 0.09f), 1), 0.6f, 0.2f);
            Pulse.On(SpriteFactory.GlowAt("PcLed", room, Img(1370, 640), 1.2f, Palette.WithAlpha(Palette.Glow, 0.35f), 2), 3f, 0.5f);

            // THE phone, on the nightstand
            var phonePos = Img(148, 548);
            S("Phone", room, 0.24f, 0.4f, 0.05f, Palette.Ink, phonePos, 13, 14f);
            S("PhoneScreen", room, 0.16f, 0.28f, 0.03f, Palette.Glow, phonePos, 14, 14f, Palette.Glow, 0f);

            Add("Phone", phonePos, "Pegar o celular", 0.5f, 0.7f, 1.4f, 1, OpenPhone);
            Add("Window", Img(230, 330), "Olhar a janela", 0.5f, 1.9f, 3f, 1, Lines(
                "A cidade toda trabalhando... menos eu.",
                "Até aquele pombo tem mais carteira assinada que eu."));
            Add("Bed", Img(420, 610), "Deitar na cama", 0.8f, 1.1f, 3f, 1, Lines(
                "Dormir agora? Não. Preciso de um emprego.",
                "Tá, talvez só 5 minutinhos... NÃO! Foco!"));
            Add("Posters", Img(560, 300), "Ver os pôsteres", 0.7f, 1.6f, 3.4f, 1, Lines(
                "Meus jogos favoritos. Um dia o MEU vai estar aqui.",
                "\"Faça o que você ama\", eles disseram. Ninguém falou que ia pagar."));
            Add("Miojo", Img(810, 545), "Ver o miojo", 0.7f, 0.9f, 2.4f, 1, Lines(
                "Miojo. Terceiro do dia.",
                "Miojo de novo. É o que dá pra pagar.",
                "Eu SOU o miojo agora."));
            Add("Chair", Img(1030, 620), "Sentar na cadeira", 0.7f, 1.4f, 3f, 1, Lines(
                "Cadeira gamer. Mais fita do que cadeira.",
                "Ela range quando eu choro. Ou seja, sempre."));
            var pcLines = Lines(
                "Meu jogo dos sonhos... um dia eu termino.",
                "Pasta 'jogo_final_v2_AGORA_VAI'. Faz 3 anos.",
                "Nem o PC acredita mais em mim.");
            int pcIndex = 0;
            Add("PC", Img(1220, 450), "Mexer no PC", 0.8f, 1.1f, 3.4f, 1,
                () => UsePc(pcLines[Mathf.Min(pcIndex++, pcLines.Length - 1)]));
            Add("Trash", Img(1490, 720), "Olhar a lixeira", 0.6f, 0.9f, 2f, 1, Lines(
                "Currículos impressos. A lixeira é minha maior fã.",
                "Até a lixeira tá cheia. Eu não."));
            Add("Door", Img(1590, 480), "Sair do quarto", 0.6f, 1.9f, 3f, 1, Lines(
                "Sair? Lá fora tem gente. Não, obrigado.",
                "Primeiro o emprego. Depois a vida social. Talvez."));
        }

        void Cup(Transform room, Vector2 pos)
        {
            S("Cup", room, 0.38f, 0.42f, 0.06f, Palette.Paper, pos, 15);
            R("CupBand", room, pos + new Vector2(0f, 0.06f), new Vector2(0.33f, 0.08f), Palette.Danger, 16);
        }

        void Monitor(Transform room, float x, float deskTop, float w, float h)
        {
            float cy = deskTop + 0.35f + h / 2f;
            S("MonitorStand", room, 0.12f, 0.4f, 0.05f, Palette.Ink, new Vector2(x, deskTop + 0.22f), 12);
            S("MonitorFrame", room, w, h, 0.08f, Palette.Ink, new Vector2(x, cy), 13);
            S("MonitorScreen", room, w - 0.14f, h - 0.14f, 0.05f, Palette.Glow, new Vector2(x, cy), 14, 0f, Palette.Ink, 0.02f);
            float left = x - (w - 0.14f) / 2f + 0.1f;
            float[] widths = { 0.5f, 0.75f, 0.35f, 0.6f };
            for (int i = 0; i < widths.Length; i++)
            {
                float lw = Mathf.Min(widths[i], w - 0.4f);
                R("Code", room, new Vector2(left + lw / 2f + (i % 2) * 0.12f, cy + h / 2f - 0.2f - i * 0.15f), new Vector2(lw, 0.05f), Palette.CodeLine, 15);
            }
        }

        static string[] Lines(params string[] lines) => lines;

        void Add(string name, Vector2 pos, string prompt, float radius, float promptY, float glowSize, int glowOrder, Action action)
        {
            var go = new GameObject("Interact_" + name);
            go.transform.position = pos;
            var it = go.AddComponent<Interactable>();
            it.prompt = prompt;
            it.radius = radius;
            it.promptOffset = new Vector3(0f, promptY, 0f);
            it.onInteract = action;
            it.glow = SpriteFactory.GlowAt("Highlight", go.transform, Vector2.zero, glowSize, Palette.WithAlpha(Palette.Glow, 0f), glowOrder);
            _interactables.Add(it);
        }

        void Add(string name, Vector2 pos, string prompt, float radius, float promptY, float glowSize, int glowOrder, string[] lines)
        {
            int i = 0;
            Add(name, pos, prompt, radius, promptY, glowSize, glowOrder, () => Say(lines[Mathf.Min(i++, lines.Length - 1)], 3f));
        }

        void BuildCat()
        {
            var go = new GameObject("ElGato");
            go.transform.position = new Vector3(roomArt != null ? -2.0f : -2.2f, _floorY, 0f);
            _cat = go.AddComponent<CatController>();
            _cat.Init(catArt, catHeight);
            _cat.SetPoseArt(catWalk, catPhone, catAngry, catHappy, catTyping);
            if (roomArt != null)
            {
                _cat.minX = -_roomW / 2f + 0.9f;
                _cat.maxX = _roomW / 2f - 0.8f;
            }
        }

        void BuildHud()
        {
            _hud = UIKit.CreateCanvas("HUD", 10);
            _hudRect = (RectTransform)_hud.transform;

            // Frustration meter
            var meter = UIKit.Panel(_hudRect, "Frustration", Palette.WithAlpha(Palette.Ink, 0.85f), 24).rectTransform;
            UIKit.Place(meter, new Vector2(0f, 1f), new Vector2(32, -28), new Vector2(460, 110));
            var label = UIKit.Label(meter, "FRUSTRAÇÃO", 24, Palette.Paper, TextAlignmentOptions.Left, FontStyles.Bold);
            UIKit.TopStretch(label.rectTransform, 34, 14, 22, 22);
            var barBg = UIKit.Panel(meter, "BarBg", Palette.Wall, 16).rectTransform;
            UIKit.TopStretch(barBg, 36, 56, 22, 22);
            _frustrationFill = UIKit.Panel(barBg, "Fill", Palette.Warn, 14);
            var fr = _frustrationFill.rectTransform;
            fr.anchorMin = Vector2.zero;
            fr.pivot = new Vector2(0f, 0.5f);
            SetFrustrationBar(0.1f);

            var chapter = UIKit.Label(_hudRect, "Capítulo 1 - Procura-se Vaga", 26, Palette.Paper, TextAlignmentOptions.Right, FontStyles.Bold);
            UIKit.Place(chapter.rectTransform, new Vector2(1f, 1f), new Vector2(-32, -30), new Vector2(700, 40));

            // Controls hint
            var hintBg = UIKit.Panel(_hudRect, "Hint", Palette.WithAlpha(Palette.Ink, 0.75f), 26);
            _hint = UIKit.Place(hintBg.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -110), new Vector2(980, 64));
            _hintText = UIKit.Label(_hint, "", 28, Palette.Paper);
            UIKit.Stretch(_hintText.rectTransform, 16, 16, 4, 4);
            _hint.gameObject.SetActive(false);

            // Interaction prompt (follows the focused object)
            var promptBg = UIKit.Panel(_hudRect, "Prompt", Palette.Paper, 22);
            _prompt = UIKit.Place(promptBg.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(360, 62), new Vector2(0.5f, 0f));
            _promptText = UIKit.Label(_prompt, "", 26, Palette.Ink, TextAlignmentOptions.Center, FontStyles.Bold);
            UIKit.Stretch(_promptText.rectTransform, 10, 10, 2, 2);
            _prompt.gameObject.SetActive(false);

            // Speech bubble (follows El Gato's head)
            var bubbleBg = UIKit.Panel(_hudRect, "Bubble", Palette.Paper, 30);
            _bubble = UIKit.Place(bubbleBg.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(540, 100), new Vector2(0.5f, 0f));
            var tail = UIKit.Panel(_bubble, "Tail", Palette.Paper, 6).rectTransform;
            UIKit.Place(tail, new Vector2(0.5f, 0f), new Vector2(0, 2), new Vector2(34, 34), new Vector2(0.5f, 0.5f));
            tail.localRotation = Quaternion.Euler(0, 0, 45f);
            tail.SetAsFirstSibling();
            _bubbleText = UIKit.Label(_bubble, "", 30, Palette.Ink);
            UIKit.Stretch(_bubbleText.rectTransform, 24, 24, 14, 14);
            _bubbleGroup = _bubble.gameObject.AddComponent<CanvasGroup>();
            _bubbleGroup.alpha = 0f;

            // Touch controls
            _touchRoot = UIKit.Stretch(UIKit.Node("TouchControls", _hudRect));
            _cat.leftButton = HoldArrow("<", new Vector2(50, 40));
            _cat.rightButton = HoldArrow(">", new Vector2(240, 40));
            _interactButton = UIKit.Button(_touchRoot, "Interagir", Palette.Glow, Palette.Ink, 36, TryInteract, 40);
            UIKit.Place((RectTransform)_interactButton.transform, new Vector2(1f, 0f), new Vector2(-50, 40), new Vector2(300, 150));
            _touchRoot.gameObject.SetActive(_isTouch);
        }

        HoldButton HoldArrow(string label, Vector2 pos)
        {
            var bg = UIKit.Panel(_touchRoot, "Arrow" + label, Palette.WithAlpha(Palette.Ink, 0.6f), 75);
            UIKit.Place(bg.rectTransform, Vector2.zero, pos, new Vector2(170, 150));
            var t = UIKit.Label(bg.transform, label, 80, Palette.Paper, TextAlignmentOptions.Center, FontStyles.Bold);
            UIKit.Stretch(t.rectTransform);
            bg.gameObject.AddComponent<ButtonFeel>();
            return bg.gameObject.AddComponent<HoldButton>();
        }

        void BuildPhone()
        {
            var canvas = UIKit.CreateCanvas("PhoneCanvas", 20);
            _phone = PhoneApp.Create(canvas.transform);
            _phone.rejectionsToApproval = GameTuning.RejectionsBeforeOffer;
            _phone.SetPortraits(catPhone, catAngry, catHappy);
            _phone.Rejected += OnRejected;
            _phone.Approved += OnApproved;
            _phone.Closed += OnPhoneClosed;
        }

        void BuildOverlay()
        {
            _overlay = UIKit.CreateCanvas("Overlay", 30);
            var bg = UIKit.Node("Fader", _overlay.transform);
            UIKit.Stretch(bg);
            bg.gameObject.AddComponent<Image>().color = Palette.Ink;
            _fader = bg.gameObject.AddComponent<CanvasGroup>();
            _fader.alpha = 1f;
        }

        // ---------------- Flow ----------------

        IEnumerator IntroRoutine()
        {
            _cat.inputEnabled = false;
            yield return Storyboard.Play(StoryScenes.Prologue());
            yield return ChapterCard.Opening(_fader.transform, 1, "CAPÍTULO 1", "Procura-se Vaga", "Um gato. Um sonho. Zero vagas.", 2.8f);
            yield return Fade(1f, 0f, 1f);
            _fader.blocksRaycasts = false;
            if (_state != State.Intro) yield break; // something (a phone call) already took over

            _state = State.Explore;
            Say("Mais um dia sem emprego...", 2.6f);
            yield return Wait(2.8f);
            Say("Bora ver se apareceu alguma vaga no celular.", 3f);
            _cat.inputEnabled = true;
            _hintText.text = _isTouch
                ? "Use < e > para andar  ·  Interagir para usar as coisas"
                : "A/D ou setas para andar  ·  E para interagir";
            _hint.gameObject.SetActive(!_hintDismissed);
        }

        void OpenPhone()
        {
            _state = State.Phone;
            _cat.inputEnabled = false;
            _touchRoot.gameObject.SetActive(false);
            _prompt.gameObject.SetActive(false);
            _bubbleUntil = 0f;
            _cat.SetPose(CatController.Pose.Phone);
            Tween.Delay(catPhone != null ? 0.7f : 0f, () => _phone.Open());
        }

        // Sit at the desk and type for a while.
        void UsePc(string line)
        {
            if (catTyping == null)
            {
                Say(line, 3f);
                return;
            }
            StartCoroutine(TypingRoutine(line));
        }

        IEnumerator TypingRoutine(string line)
        {
            _state = State.Ending; // blocks interaction while seated
            _cat.inputEnabled = false;
            _prompt.gameObject.SetActive(false);
            var back = _cat.transform.position;
            _cat.transform.position = new Vector3(seatPos.x, _floorY - seatPos.y, 0f);
            _cat.FaceRight();
            _cat.SetPose(CatController.Pose.Typing);
            _cat.ShowShadow(false);
            if (_chairArm != null) _chairArm.enabled = true;
            Say(line, 3.2f);
            for (int i = 0; i < 12; i++)
            {
                Sfx.Play("tap", 0.25f);
                yield return Wait(0.27f);
            }
            _cat.ClearPose();
            _cat.ShowShadow(true);
            if (_chairArm != null) _chairArm.enabled = false;
            _cat.transform.position = new Vector3(seatPos.x + 0.6f, back.y, 0f);
            _cat.inputEnabled = true;
            _state = State.Explore;
        }

        void OnRejected(int count)
        {
            float v = count / (float)_phone.rejectionsToApproval;
            SetFrustration(0.1f + 0.9f * Mathf.Clamp01(v));
            _cat.SetFrustration(Mathf.Clamp01(v));
            Debug.Log($"[Chapter1] Rejection #{count}, frustration {v:0.00}");
        }

        void OnApproved()
        {
            _approved = true;
            Debug.Log("[Chapter1] Interview call! Starting interview.");
            StartCoroutine(interviewArt != null ? InterviewRoutine() : EndingRoutine());
        }

        void OnPhoneClosed()
        {
            if (_approved) return;
            _state = State.Explore;
            _cat.inputEnabled = true;
            _touchRoot.gameObject.SetActive(_isTouch);
            if (_phone.Sent >= 2 && MissionLog.IsOpen("mae_primeira_ligacao") && martaArt != null)
            {
                StartCoroutine(MomCallRoutine());
                return;
            }
            if (_phone.Sent >= 4)
            {
                _cat.SetPose(CatController.Pose.Angry, 2.6f);
                Say("AAAAH! Por que NINGUÉM me contrata?!", 2.6f);
                Sfx.Play("buzz", 0.3f);
            }
            else
            {
                _cat.SetPose(CatController.Pose.Phone, 1.8f);
                Say(_phone.Sent == 0 ? "Depois eu olho..." : "Preciso de uma pausa. Mas eu volto.", 2.6f);
            }
        }

        IEnumerator EndingRoutine(bool fromInterview = false)
        {
            if (!fromInterview)
            {
                yield return Wait(2.6f);
                _phone.Close();
            }
            _state = State.Ending;
            _cat.inputEnabled = false;
            yield return Wait(0.5f);
            _cat.SetHappy();
            SetFrustration(0f);
            _cat.Celebrate();
            Sfx.Play("fanfare", 0.5f);
            Confetti();
            Say("EU CONSEGUI!!! EU TENHO UM EMPREGO!!!", 3f);
            yield return Wait(3.3f);
            Say("Segunda, 8h. Vai ser o emprego dos sonhos!", 2.8f);
            yield return Wait(3.2f);
            _fader.blocksRaycasts = true;
            yield return Fade(0f, 1f, 1.2f);
            ShowEndCard();
        }

        // ---------------- Side mission: mom's first call (mae_primeira_ligacao) ----------------

        IEnumerator MomCallRoutine()
        {
            _state = State.Ending; // blocks interaction
            _cat.inputEnabled = false;
            _touchRoot.gameObject.SetActive(false);
            if (_focused != null) { _focused.SetFocused(false); _focused = null; }
            _prompt.gameObject.SetActive(false);
            _cat.SetPose(CatController.Pose.Phone);
            Sfx.Play("chime", 0.5f);
            Say("O celular tá tocando... é a mãe.", 2.4f);
            yield return Wait(1.6f);
            var m = MissionLog.Get("mae_primeira_ligacao");
            MissionLog.Unlock(m.Id);
            bool? answer = null;
            Dialogue.Offer(_talkCanvas.transform, m, () => answer = true, () => answer = false);
            while (answer == null) yield return null;
            if (answer == true)
            {
                MissionLog.Start(m.Id);
                var mom = new Speaker("Dona Marta (mãe)", martaArt, Palette.Warn);
                var me = new Speaker("El Gato", catPhone != null ? catPhone : catArt, Palette.Glow);
                yield return _dialogue.Say(mom, "Filho, você já almoçou?");
                yield return _dialogue.Say(me, "Tô ocupado procurando emprego.");
                yield return _dialogue.Say(mom, "Então procura depois de comer. Nenhum código compila de barriga vazia.");
                int pick = 0;
                yield return _dialogue.Ask(mom, "Tá tudo bem mesmo, meu filho?", new[]
                {
                    "Tá bom, mãe. Vou fazer uma pausa e comer.",
                    "Na real... tenho medo de nunca conseguir um emprego.",
                    "Mãe, agora não dá. Te ligo depois.",
                }, i => pick = i);
                string choice;
                if (pick == 0)
                {
                    choice = "pausa";
                    yield return _dialogue.Say(mom, "Isso! Esquenta aquela sopa que eu deixei. E não é miojo, viu?");
                    yield return _dialogue.Say(me, "...Era miojo. Mas tudo bem. Obrigado, mãe.");
                    SetFrustration(Mathf.Max(0.05f, _frustration - 0.25f));
                    _cat.SetFrustration(Mathf.Max(0f, _frustration - 0.25f));
                }
                else if (pick == 1)
                {
                    choice = "medo";
                    yield return _dialogue.Say(mom, "Medo é normal. Seu pai mandou 40 cartas antes de virar carteiro. E ele era o carteiro.");
                    yield return _dialogue.Say(mom, "Você é bom no que faz. Só falta alguém perceber. Eu já percebi.");
                    yield return _dialogue.Say(me, "...Valeu, mãe. De verdade.");
                    SetFrustration(Mathf.Max(0.05f, _frustration - 0.15f));
                }
                else
                {
                    choice = "encerrar";
                    yield return _dialogue.Say(mom, "Tá bom, tá bom. Te amo, filho. Come alguma coisa!");
                }
                _dialogue.Close();
                MissionLog.AddFriendship(MissionLog.Marta, pick == 2 ? 0 : 1);
                if (MissionLog.Complete(m.Id, choice)) Dialogue.Banner(_talkCanvas.transform, "Missão concluída", m, Palette.Success);
                Say(pick == 2 ? "Depois eu ligo de volta. Prometo." : "Bora. Com a barriga cheia agora.", 2.6f);
            }
            else
            {
                MissionLog.Dismiss(m.Id);
                Say("Depois eu ligo de volta. Prometo.", 2.6f);
            }
            _cat.ClearPose();
            _state = State.Explore;
            _cat.inputEnabled = true;
            _touchRoot.gameObject.SetActive(_isTouch);
        }

        // ---------------- Interview (rh_curriculo) ----------------

        SpriteRenderer Person(string name, Transform root, Sprite art, Vector2 feet, float height, bool faceLeft, int order)
        {
            var sr = SpriteFactory.Make(name, root, art, feet, order);
            float s = height / art.bounds.size.y;
            sr.transform.localScale = new Vector3(faceLeft ? -s : s, s, 1f);
            return sr;
        }

        Transform BuildInterviewSet()
        {
            var set = new GameObject("InterviewRoom").transform;
            var bg = SpriteFactory.Make("Background", set, interviewArt, new Vector3(0f, CamY, 0f), 0);
            float scale = RoomH / interviewArt.bounds.size.y;
            bg.transform.localScale = new Vector3(scale, scale, 1f);

            // Renata stands behind the desk; the front of the desk (cut from the painting) is drawn over her legs.
            if (renataArt != null) Person("Renata", set, renataArt, Img(878, 772), catHeight * 0.98f, true, 20);
            // The texture may be imported smaller than the 1672x941 painting (e.g. the web build), so the cut and the
            // pixels-per-unit follow the real texture size.
            var tex = interviewArt.texture;
            float f = tex.width / 1672f;
            var deskRect = new Rect(742 * f, (941 - 796) * f, (1012 - 742) * f, (796 - 611) * f); // painting px 742..1012 x 611..796
            var desk = SpriteFactory.Make("DeskFront", set, Sprite.Create(tex, deskRect, new Vector2(0.5f, 0.5f), 100f * f), Img(877, 703.5f), 30);
            desk.transform.localScale = new Vector3(scale, scale, 1f);
            // The octopus from IT stands by the cabinet, El Gato sits in the left chair facing them.
            if (polvoArt != null) Person("Polvo", set, polvoArt, Img(1290, 838), catHeight * 1.0f, true, 22);
            if (catInterviewSit != null) Person("ElGatoSeated", set, catInterviewSit, Img(650, 818), catHeight * 0.84f, false, 25);
            var polvoFeet = new GameObject("PolvoShadow").transform;
            polvoFeet.SetParent(set, false);
            polvoFeet.position = Img(1290, 838);
            Shadow.Add(polvoFeet, 1.7f, 21);
            return set;
        }

        IEnumerator InterviewRoutine()
        {
            yield return Wait(2.6f);
            _phone.Close();
            _state = State.Ending;
            _cat.inputEnabled = false;
            _touchRoot.gameObject.SetActive(false);
            yield return Wait(0.4f);
            _cat.SetHappy();
            if (_focused != null) { _focused.SetFocused(false); _focused = null; }
            _prompt.gameObject.SetActive(false);
            SetFrustration(Mathf.Max(0.05f, _frustration - 0.3f));
            Say("UMA ENTREVISTA! Camisa... gravata... cadê a gravata?!", 2.8f);
            yield return Wait(3f);
            _fader.blocksRaycasts = true;
            yield return Fade(0f, 1f, 0.9f);

            var set = BuildInterviewSet();
            if (_roomRoot != null) _roomRoot.gameObject.SetActive(false);
            _cat.gameObject.SetActive(false);
            _hint.gameObject.SetActive(false);
            Music.Play("escritorio");
            yield return Wait(0.3f);
            yield return Fade(1f, 0f, 0.9f);
            _fader.blocksRaycasts = false;

            var m = MissionLog.Get("rh_curriculo");
            MissionLog.Start(m.Id);
            Dialogue.Banner(_talkCanvas.transform, "Nova missão", m, Palette.Warn);
            yield return Wait(1.2f);

            var renata = new Speaker("Renata (RH)", renataArt, Palette.Warn);
            var polvo = new Speaker("Polvo (TI)", polvoArt, Palette.Purple);
            var me = new Speaker("El Gato", catInterviewSit, Palette.Glow);

            yield return _dialogue.Say(renata, "Boa tarde! Eu sou a Renata, do RH. E este é o Polvo, da TI.");
            yield return _dialogue.Say(polvo, "Oi. Eu resolvo oito chamados ao mesmo tempo. Por motivos óbvios.");
            yield return _dialogue.Say(renata, "Sua experiência é interessante. Só faltam oito anos de experiência para a nossa vaga júnior.");
            yield return _dialogue.Say(me, "Mas... júnior?");
            yield return _dialogue.Say(renata, "É o que está escrito na planilha.");

            // 1) Three real skills
            _dialogue.SetSteps(new[] { "Perfil", "Portfólio", "Sinceridade", "Lógica" }, 0);
            List<int> skills = null;
            string[] skillNames =
            {
                "Lógica de programação", "Python (projetos pessoais)", "Git: commit, push e pânico",
                "Um jogo em Unity (inacabado)", "Inglês técnico", "Esquentar miojo em 2 minutos",
            };
            yield return _dialogue.Pick(renata, "Vamos montar seu perfil. Escolha as 3 habilidades que você mais domina de verdade.", skillNames, 3, l => skills = l);
            bool miojo = skills.Contains(5);
            yield return _dialogue.Say(renata, miojo
                ? "Miojo em 2 minutos. Vou anotar como \"gestão de tempo\"."
                : "Ótimo. Habilidade de verdade vale mais que palavra bonita.");

            // 2) Portfolio: what goes first
            _dialogue.SetSteps(new[] { "Perfil", "Portfólio", "Sinceridade", "Lógica" }, 1);
            int portfolio = 0;
            yield return _dialogue.Ask(renata, "E no portfólio? O que você mostra primeiro?", new[]
            {
                "Meu jogo: \"Gato de Telhado\" (protótipo)",
                "O site que eu fiz pra loja da minha mãe",
                "Uma calculadora de quantos miojos cabem no salário",
            }, i => portfolio = i);
            yield return _dialogue.Say(portfolio == 0 ? polvo : renata, portfolio switch
            {
                0 => "Um jogo! Ainda é um quadrado cinza, mas é um quadrado cinza com física. Gostei.",
                1 => "Um cliente real, mesmo que seja a sua mãe. Isso conta!",
                _ => "...Resultado: 4,7 miojos. Muito preocupante. E muito bem programado.",
            });

            // 3) Honest or exaggerated
            _dialogue.SetSteps(new[] { "Perfil", "Portfólio", "Sinceridade", "Lógica" }, 2);
            int honestPick = 0;
            yield return _dialogue.Ask(renata, "Então... você tem os oito anos de experiência?", new[]
            {
                "Não. Tenho projetos pessoais e muita vontade de aprender.",
                "Claro! Oito anos. De... experiência de vida. Conta, né?",
            }, i => honestPick = i);
            _honest = honestPick == 0;
            if (_honest)
            {
                MissionLog.AddFriendship(MissionLog.Renata, 1);
                yield return _dialogue.Say(renata, "Obrigada pela sinceridade. Sério. Metade dos candidatos diz que inventou a internet.");
            }
            else
            {
                yield return _dialogue.Say(renata, "Hmm. Vou anotar aqui: \"oito anos (de vida)\".");
                yield return _dialogue.Say(polvo, "Com oito anos de experiência, então, vai ter uma pergunta a mais. Pra conferir.");
            }

            // 4) Logic questions (fictional, no real code). Wrong answers get a hint and another try.
            _dialogue.SetSteps(new[] { "Perfil", "Portfólio", "Sinceridade", "Lógica" }, 3);
            yield return _dialogue.Say(polvo, "Minha vez. Três perguntinhas de lógica. Sem pressa: errar aqui não elimina ninguém.");
            _logicRight = 0;
            yield return LogicQuestion(polvo, "Um laço conta de 1 até 5 e soma cada número no total. Qual é o total no final?",
                new[] { "10", "15", "5" }, 1, "Dica: 1 + 2 + 3 + 4 + 5. Uma soma de cada vez.");
            yield return LogicQuestion(polvo, "Regra: SE chove, ENTÃO a rua fica molhada. Hoje a rua está seca. O que dá para concluir?",
                new[] { "Choveu, mas secou rápido", "Não dá para saber nada", "Não choveu" }, 2,
                "Dica: se tivesse chovido, a rua estaria molhada. Ela está?");
            yield return LogicQuestion(polvo, "A lista é [gato, peixe, novelo]. Contando as posições a partir do 0, qual item está na posição 1?",
                new[] { "peixe", "gato", "novelo" }, 0, "Dica: gato é a posição 0. Quem vem depois?");
            if (!_honest)
                yield return LogicQuestion(polvo, "A pergunta dos oito anos: qual é o próximo número em 2, 4, 8, 16, ...?",
                    new[] { "24", "32", "18" }, 1, "Dica: cada número é o dobro do anterior.");

            yield return _dialogue.Say(polvo, _logicRight >= 3 ? "Tudo certo de primeira. Gostei de você." : "Passou. Errar e corrigir também é o trabalho.");
            _dialogue.SetSteps(new[] { "Perfil", "Portfólio", "Sinceridade", "Lógica" }, 4);
            yield return _dialogue.Say(renata, "Parabéns! A vaga é sua. Você começa segunda-feira, 8h em ponto.");
            yield return _dialogue.Say(renata, "Ah, e o seu chefe vai ser o Sr. Buldogue. Ele é... intenso. Boa sorte!");
            _dialogue.Close();
            string choice = (_honest ? "honesto" : "exagerou") + "|" + string.Join(",", skills) + "|p" + portfolio;
            if (MissionLog.Complete(m.Id, choice)) Dialogue.Banner(_talkCanvas.transform, "Missão concluída", m, Palette.Success);
            Debug.Log($"[Chapter1] Interview done: {choice}, logic {_logicRight}/{_logicCount} first try, tries {_logicTries}");
            yield return Wait(2.2f);

            // Back home for the celebration (the original ending).
            _fader.blocksRaycasts = true;
            yield return Fade(0f, 1f, 0.8f);
            Destroy(set.gameObject);
            if (_roomRoot != null) _roomRoot.gameObject.SetActive(true);
            _cat.gameObject.SetActive(true);
            _cat.transform.position = new Vector3(-1f, _floorY, 0f);
            Music.Play("quarto");
            yield return Fade(1f, 0f, 0.8f);
            _fader.blocksRaycasts = false;
            yield return EndingRoutine(true);
        }

        IEnumerator LogicQuestion(Speaker who, string question, string[] options, int correct, string hint)
        {
            bool first = true;
            while (true)
            {
                int pick = -1;
                yield return _dialogue.Ask(who, question, options, i => pick = i);
                _logicTries++;
                if (pick == correct)
                {
                    _logicCount++;
                    if (first) _logicRight++;
                    Sfx.Play("chime", 0.4f);
                    yield return _dialogue.Say(who, first ? "Certo!" : "Isso! Agora sim.");
                    yield break;
                }
                first = false;
                Sfx.Play("buzz", 0.3f);
                yield return _dialogue.Say(who, "Quase. " + hint);
            }
        }

        void ShowEndCard()
        {
            ChapterEnd.Show(_fader.transform, 1, "El Gato conseguiu um emprego. O que poderia dar errado?", Palette.Glow, new[]
            {
                new ChapterEnd.Stat("Currículos enviados", _phone.Sent.ToString()),
                new ChapterEnd.Stat("Rejeições", Mathf.Max(0, _phone.Sent - 1).ToString()),
                new ChapterEnd.Stat("Entrevista", interviewArt == null ? null : (_honest ? "Sincero" : "Exagerou")),
                new ChapterEnd.Stat("Lógica de primeira", interviewArt == null || _logicCount == 0 ? null : $"{_logicRight}/{_logicCount}"),
                new ChapterEnd.Stat("Vaga", "Dev Júnior"),
            }, "Segunda-feira, 8h. O chefe é um buldogue. E ele já não gostou de você.",
            () => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex));
            _fader.blocksRaycasts = true;
        }

        // ---------------- Per frame ----------------

        void Update()
        {
            FitCamera();
            if (_state == State.Explore) UpdateInteraction();
            else if (_state == State.Phone)
            {
                var k = Controls.Kb;
                if (k != null && k.escapeKey.wasPressedThisFrame) _phone.Close();
            }
            if (!_hintDismissed && _cat.IsMoving && _hint.gameObject.activeSelf && Time.time > 9f) DismissHint();
        }

        void LateUpdate()
        {
            // Bubble follows the head, with a typewriter reveal.
            bool show = Time.time < _bubbleUntil && _state != State.Phone;
            _bubbleGroup.alpha = Mathf.MoveTowards(_bubbleGroup.alpha, show ? 1f : 0f, Time.deltaTime * 6f);
            if (_bubbleGroup.alpha > 0f)
            {
                var pos = WorldToHud(_cat.transform.position + new Vector3(0.1f, catArt != null ? catHeight + 0.25f : 2.85f, 0f));
                float half = _hudRect.rect.width / 2f - _bubble.sizeDelta.x / 2f - 20f;
                pos.x = Mathf.Clamp(pos.x, -half, half);
                // Never sit on top of the interaction prompt: stack above it.
                if (_prompt.gameObject.activeSelf && Mathf.Abs(_prompt.anchoredPosition.x - pos.x) < (_bubble.sizeDelta.x + _prompt.sizeDelta.x) / 2f)
                    pos.y = Mathf.Max(pos.y, _prompt.anchoredPosition.y + _prompt.sizeDelta.y + 26f);
                _bubble.anchoredPosition = pos;
                _visibleChars += Time.deltaTime * 50f;
                _bubbleText.maxVisibleCharacters = (int)_visibleChars;
            }
        }

        void UpdateInteraction()
        {
            Interactable best = null;
            float bestDist = float.MaxValue;
            float catX = _cat.transform.position.x;
            foreach (var it in _interactables)
            {
                float d = Mathf.Abs(it.transform.position.x - catX);
                if (d < it.radius && d < bestDist)
                {
                    best = it;
                    bestDist = d;
                }
            }

            if (best != _focused)
            {
                if (_focused != null) _focused.SetFocused(false);
                _focused = best;
                if (_focused != null)
                {
                    _focused.SetFocused(true);
                    UIKit.Pop(_prompt, 0.12f, 0.2f);
                }
            }

            _prompt.gameObject.SetActive(_focused != null);
            if (_focused != null)
            {
                _promptText.text = _isTouch ? _focused.prompt : "[E] " + _focused.prompt;
                _prompt.anchoredPosition = UIKit.KeepBelowHud(_hudRect, _prompt, WorldToHud(_focused.transform.position + _focused.promptOffset));
            }
            _interactButton.interactable = _focused != null;

            var k = Controls.Kb;
            if (k != null && (k.eKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame))
                TryInteract();
        }

        void TryInteract()
        {
            if (_state != State.Explore || _focused == null) return;
            DismissHint();
            Sfx.Play("tap", 0.4f);
            _focused.onInteract?.Invoke();
        }

        void DismissHint()
        {
            _hintDismissed = true;
            if (_hint != null) _hint.gameObject.SetActive(false);
        }

        // ---------------- Helpers ----------------

        void Say(string text, float seconds)
        {
            float k = GameSave.TextScale; // accessibility: text size option
            _bubbleText.fontSize = 30f * k;
            _bubble.sizeDelta = new Vector2(540f * Mathf.Min(k, 1.25f), _bubble.sizeDelta.y);
            _bubbleText.text = text;
            float h = _bubbleText.GetPreferredValues(text, _bubble.sizeDelta.x - 48f, 0f).y + 30f;
            _bubble.sizeDelta = new Vector2(_bubble.sizeDelta.x, Mathf.Max(70f, h));
            _visibleChars = 0f;
            _bubbleText.maxVisibleCharacters = 0;
            _bubbleUntil = Time.time + seconds;
            UIKit.Pop(_bubble, 0.1f, 0.25f);
            Sfx.Play("talk", 0.3f);
        }

        Vector2 WorldToHud(Vector3 world)
        {
            var screen = _cam.WorldToScreenPoint(world);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_hudRect, screen, null, out var local);
            return local;
        }

        void SetFrustration(float target)
        {
            Tween.Stop(_frustrationTween);
            float from = _frustration;
            _frustrationTween = Tween.Run(0.6f, t => SetFrustrationBar(Mathf.Lerp(from, target, Tween.OutCubic(t))));
        }

        void SetFrustrationBar(float v)
        {
            _frustration = v;
            var fr = _frustrationFill.rectTransform;
            fr.anchorMax = new Vector2(Mathf.Clamp(v, 0.05f, 1f), 1f);
            fr.offsetMin = new Vector2(4f, 4f);
            fr.offsetMax = new Vector2(-4f, -4f);
            _frustrationFill.color = Color.Lerp(Palette.Warn, Palette.Danger, v);
        }

        void Confetti()
        {
            var root = new GameObject("Confetti").transform;
            for (int i = 0; i < 70; i++)
            {
                var color = Palette.Confetti[i % Palette.Confetti.Length];
                var start = new Vector2(UnityEngine.Random.Range(-9f, 9f), UnityEngine.Random.Range(5.5f, 8f));
                var piece = SpriteFactory.Rect("Piece", root, start, new Vector2(0.14f, 0.22f), color, 40);
                float speed = UnityEngine.Random.Range(2.5f, 4.5f), spin = UnityEngine.Random.Range(-400f, 400f);
                float sway = UnityEngine.Random.Range(0.5f, 1.5f), delay = UnityEngine.Random.Range(0f, 0.8f);
                var tr = piece.transform;
                Tween.Run(4f + delay, t =>
                {
                    if (tr == null) return;
                    float time = Mathf.Max(0f, t * (4f + delay) - delay);
                    tr.position = new Vector3(start.x + Mathf.Sin(time * 3f) * sway, start.y - time * speed, 0f);
                    tr.rotation = Quaternion.Euler(0, 0, time * spin);
                });
            }
            Destroy(root.gameObject, 5.5f);
        }

        IEnumerator Fade(float from, float to, float seconds)
        {
            float t = 0f;
            while (t < seconds)
            {
                t += Time.deltaTime;
                _fader.alpha = Mathf.Lerp(from, to, Tween.InOutSine(Mathf.Clamp01(t / seconds)));
                yield return null;
            }
            _fader.alpha = to;
            // An invisible fader must never swallow taps meant for the touch buttons underneath.
            _fader.blocksRaycasts = to > 0.01f;
        }

        static WaitForSeconds Wait(float s) => new WaitForSeconds(s);
    }
}
