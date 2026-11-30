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
    // Chapter 2 - "O Emprego dos Sonhos (só que não)": three days at Latido S.A. with the bulldog boss.
    public partial class Chapter2Director : MonoBehaviour
    {
        [SerializeField] Material spriteMaterial;
        [SerializeField] bool forceTouchControls;
        [Header("Art (leave empty to use code-drawn placeholders)")]
        [SerializeField] Sprite catArt;
        [SerializeField] Sprite[] catWalk;
        [SerializeField] Sprite catPhone, catAngry, catHappy, catTyping;
        [SerializeField] Sprite bossArt;
        [SerializeField] float catHeight = 3.7f, bossHeight = 4.1f;
        [SerializeField] Sprite officeArt, meetingArt;
        [SerializeField] Sprite[] bossWalk;
        [SerializeField] Sprite bossPoint, bossPresent;
        [SerializeField] Sprite catBox, catSleep, catShocked, catTray;

        enum State { Cutscene, Explore, Minigame }

        const float CamY = 0.6f, RoomH = 9.2f;
        // Floor and stations along the office, left to right (moved onto the painting when art is set)
        float FloorY = -2.6f;
        float ElevatorX = -7.0f, DeskX = -3.7f, CoffeeX = -0.5f, MeetingX = 2.8f, BossDoorX = 6.3f;
        float _roomW, _meetingFloorY, _meetCatX, _meetBossX;
        SpriteRenderer _officeBg, _meetingBg;

        State _state = State.Cutscene;
        Camera _cam;
        CatController _cat, _boss;
        SpeechBubble _catTalk, _bossTalk;
        Canvas _hud, _gameCanvas, _overlay;
        RectTransform _hudRect, _prompt, _hint, _touchRoot, _objective;
        TextMeshProUGUI _promptText, _hintText, _objectiveText, _dayText;
        Image _frustrationFill;
        CanvasGroup _fader;
        Button _interactButton;
        readonly List<Interactable> _interactables = new List<Interactable>();
        readonly Dictionary<string, Interactable> _byId = new Dictionary<string, Interactable>();
        Interactable _focused;
        string _taskId, _usedId;
        float _frustration;
        bool _isTouch;
        int _wins, _losses;
        Coroutine _frustrationTween;
        SpriteRenderer _box;
        int _day = 1;

        void Awake()
        {
            SpriteFactory.SpriteMaterial = spriteMaterial;
            _isTouch = forceTouchControls || Application.isMobilePlatform || Touchscreen.current != null;
            SetupCamera();
            EnsureEventSystem();
            if (officeArt != null) BuildArtOffice();
            else BuildOffice();
            BuildCharacters();
            BuildOfficePeople();
            BuildHud();
            _gameCanvas = UIKit.CreateCanvas("MinigameCanvas", 20);
            BuildOverlay();
        }

        void Start() => StartCoroutine(Story());

        // ---------------- Setup ----------------

        void SetupCamera()
        {
            _cam = Camera.main;
            if (_cam == null) _cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            _cam.orthographic = true;
            _cam.transform.position = new Vector3(0f, CamY, -10f);
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = Palette.OfficeWallDark;
            FitCamera();
        }

        void FitCamera()
        {
            float aspect = Mathf.Max(0.1f, _cam.aspect);
            _cam.orthographicSize = officeArt != null && _roomW > 0f
                ? Mathf.Min(RoomH / 2f, _roomW / 2f / aspect) // never show past the painting
                : Mathf.Max(4.6f, 8.2f / aspect);
        }

        // Pixel in the 1672x941 backgrounds -> world position.
        Vector2 Img(float px, float py) => new Vector2((px / 1672f - 0.5f) * _roomW, CamY + (0.5f - py / 941f) * RoomH);

        void BuildArtOffice()
        {
            var room = new GameObject("Office").transform;
            _officeBg = SpriteFactory.Make("OfficeBackground", room, officeArt, new Vector3(0f, CamY, 0f), 0);
            float scale = RoomH / officeArt.bounds.size.y;
            _officeBg.transform.localScale = new Vector3(scale, scale, 1f);
            _roomW = officeArt.bounds.size.x * scale;
            if (meetingArt != null)
            {
                _meetingBg = SpriteFactory.Make("MeetingBackground", room, meetingArt, new Vector3(0f, CamY, 0f), 0);
                float ms = RoomH / meetingArt.bounds.size.y;
                _meetingBg.transform.localScale = new Vector3(ms, ms, 1f);
                _meetingBg.enabled = false;
            }

            FloorY = Img(0, 768).y;
            ElevatorX = Img(165, 0).x;
            DeskX = Img(470, 0).x;
            CoffeeX = Img(785, 0).x;
            MeetingX = Img(1265, 0).x;
            BossDoorX = Img(1545, 0).x;
            _meetingFloorY = Img(0, 860).y;
            _meetCatX = Img(430, 0).x;
            _meetBossX = Img(1250, 0).x;

            Pulse.On(SpriteFactory.GlowAt("MonitorGlow", room, Img(505, 555), 2.6f, Palette.WithAlpha(Palette.Glow, 0.16f), 1), 1.4f, 0.45f, 0.04f);
            Pulse.On(SpriteFactory.GlowAt("MeetingScreen", room, Img(1305, 420), 2.4f, Palette.WithAlpha(Palette.Glow, 0.14f), 1), 0.9f, 0.35f);
            for (int i = 0; i < 3; i++) // ceiling lights hum
                Pulse.On(SpriteFactory.GlowAt("CeilingLight", room, Img(360 + i * 470, 130), 3f, Palette.WithAlpha(Palette.Paper, 0.08f), 1), 0.5f, 0.15f, i == 1 ? 0.03f : 0f);

            Add("desk", Img(505, 560), "Usar o PC", 0.8f, 1.3f, 3f, "Meu PC corporativo. Tem 4GB de RAM e muita tristeza.");
            Add("coffee", Img(785, 540), "Máquina de café", 0.7f, 1.4f, 2.6f, "Café de máquina. Gosto de... arrependimento.");
            Add("plant", Img(960, 560), "Ver a planta", 0.5f, 1.8f, 2.6f, "Até a planta tem mais espaço que a minha baia.");
            Add("meeting", Img(1265, 560), "Sala de reunião", 0.8f, 2.0f, 3.4f, "Ninguém lá dentro. Ainda.");
            Add("boss", Img(1545, 560), "Sala do chefe", 0.7f, 2.0f, 3.4f, "Melhor não bater. Ele morde.");
            Add("elevator", Img(165, 560), "Elevador", 0.8f, 2.1f, 3.4f, "Ir embora? Não posso. Preciso desse emprego.");
        }

        // Swap to the conference room painting (returns false when there is no art for it).
        bool EnterMeetingRoom(bool inside)
        {
            if (_officeBg == null || _meetingBg == null) return false;
            ShowRoom(inside ? "meeting" : "office");
            return true;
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

        static void Sign(Transform parent, string text, Vector2 pos, float size, Color color, int order)
        {
            var go = new GameObject("Sign_" + text);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var t = go.AddComponent<TextMeshPro>();
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = TextAlignmentOptions.Center;
            t.fontStyle = FontStyles.Bold;
            t.rectTransform.sizeDelta = new Vector2(4f, 1f);
            t.GetComponent<MeshRenderer>().sortingOrder = order;
        }

        // Placeholder office drawn in code (swap for a painted background later).
        void BuildOffice()
        {
            var room = new GameObject("Office").transform;
            float F = FloorY;

            R("Wall", room, new Vector2(0f, 2.0f), new Vector2(44f, 9.2f), Palette.OfficeWall, 0);
            for (float x = -22f; x <= 22f; x += 2.2f)
                R("Panel", room, new Vector2(x, 2.0f), new Vector2(0.06f, 9.2f), Palette.OfficeWallDark, 1);
            R("Carpet", room, new Vector2(0f, F - 2f), new Vector2(44f, 4f), Palette.Carpet, 2);
            for (int i = 0; i < 3; i++)
                R("CarpetLine", room, new Vector2(0f, F - 0.35f - i * 0.4f), new Vector2(44f, 0.04f), Palette.CarpetLine, 3);
            R("Baseboard", room, new Vector2(0f, F + 0.1f), new Vector2(44f, 0.22f), Palette.OfficeWallDark, 4);

            // Fluorescent ceiling lights
            for (float x = -6f; x <= 6f; x += 4f)
            {
                S("Light", room, 2.2f, 0.18f, 0.06f, Palette.Fluorescent, new Vector2(x, 4.9f), 5, 0f, Palette.CubicleDark, 0.03f);
                SpriteFactory.GlowAt("LightGlow", room, new Vector2(x, 4.4f), 3.6f, Palette.WithAlpha(Palette.Fluorescent, 0.12f), 3);
            }

            // Big windows with the daytime city
            foreach (float wx in new[] { -1.8f, 4.4f })
            {
                S("WindowFrame", room, 2.8f, 2.1f, 0.08f, Palette.CubicleDark, new Vector2(wx, 2.3f), 5);
                S("WindowGlass", room, 2.5f, 1.8f, 0.04f, Palette.DaySky, new Vector2(wx, 2.3f), 6, 0f, Palette.Ink, 0.02f);
                for (int i = 0; i < 4; i++)
                    R("Tower", room, new Vector2(wx - 0.9f + i * 0.6f, 1.75f + (i % 2) * 0.15f), new Vector2(0.45f, 0.75f + (i % 2) * 0.3f), Palette.DayCity, 7);
                R("Mullion", room, new Vector2(wx, 2.3f), new Vector2(0.07f, 1.8f), Palette.CubicleDark, 8);
            }

            // Elevator
            S("ElevatorFrame", room, 1.9f, 3.0f, 0.06f, Palette.CubicleDark, new Vector2(ElevatorX, F + 1.5f), 5);
            R("ElevatorDoorL", room, new Vector2(ElevatorX - 0.43f, F + 1.4f), new Vector2(0.82f, 2.7f), Palette.PropsLight, 6);
            R("ElevatorDoorR", room, new Vector2(ElevatorX + 0.43f, F + 1.4f), new Vector2(0.82f, 2.7f), Palette.PropsLight, 6);
            R("ElevatorGap", room, new Vector2(ElevatorX, F + 1.4f), new Vector2(0.04f, 2.7f), Palette.Ink, 7);
            S("ElevatorLight", room, 0.5f, 0.2f, 0.06f, Palette.Warn, new Vector2(ElevatorX, F + 3.25f), 7);

            // El Gato's cubicle
            S("CubicleWall", room, 3.2f, 2.0f, 0.06f, Palette.Cubicle, new Vector2(DeskX, F + 1.0f), 9);
            S("Desk", room, 2.6f, 0.18f, 0.05f, Palette.Wood, new Vector2(DeskX, F + 1.25f), 11);
            S("DeskLeg", room, 0.14f, 1.2f, 0.04f, Palette.CubicleDark, new Vector2(DeskX - 1.1f, F + 0.6f), 10);
            S("DeskLeg", room, 0.14f, 1.2f, 0.04f, Palette.CubicleDark, new Vector2(DeskX + 1.1f, F + 0.6f), 10);
            S("Monitor", room, 1.2f, 0.8f, 0.06f, Palette.Ink, new Vector2(DeskX + 0.3f, F + 1.85f), 12);
            S("Screen", room, 1.06f, 0.66f, 0.04f, Palette.Glow, new Vector2(DeskX + 0.3f, F + 1.85f), 13, 0f, Palette.Ink, 0.02f);
            S("Stand", room, 0.1f, 0.3f, 0.03f, Palette.Ink, new Vector2(DeskX + 0.3f, F + 1.4f), 12);
            S("Mug", room, 0.2f, 0.24f, 0.05f, Palette.Paper, new Vector2(DeskX - 0.8f, F + 1.46f), 12);
            S("Postit", room, 0.3f, 0.3f, 0.02f, Palette.Warn, new Vector2(DeskX - 1.2f, F + 1.75f), 10, 6f);
            S("Postit", room, 0.3f, 0.3f, 0.02f, Palette.Glow, new Vector2(DeskX - 0.8f, F + 1.65f), 10, -4f);

            // Coffee machine
            S("CoffeeMachine", room, 0.9f, 1.5f, 0.1f, Palette.Ink, new Vector2(CoffeeX, F + 1.55f), 10);
            S("CoffeePanel", room, 0.6f, 0.35f, 0.05f, Palette.Danger, new Vector2(CoffeeX, F + 1.95f), 11);
            S("CoffeeCup", room, 0.22f, 0.25f, 0.04f, Palette.Paper, new Vector2(CoffeeX, F + 1.08f), 11);
            S("CoffeeTable", room, 1.3f, 0.8f, 0.06f, Palette.Wood, new Vector2(CoffeeX, F + 0.4f), 9);
            S("Plant", room, 0.8f, 1.1f, 0.4f, Palette.Plant, new Vector2(CoffeeX + 1.3f, F + 0.95f), 9);
            S("Pot", room, 0.55f, 0.5f, 0.08f, Palette.Wood, new Vector2(CoffeeX + 1.3f, F + 0.25f), 10);

            // Meeting room door (glass)
            S("MeetingFrame", room, 1.6f, 3.0f, 0.06f, Palette.CubicleDark, new Vector2(MeetingX, F + 1.5f), 5);
            S("MeetingGlass", room, 1.36f, 2.7f, 0.04f, Palette.WithAlpha(Palette.DaySky, 0.6f), new Vector2(MeetingX, F + 1.4f), 6, 0f, Palette.Ink, 0.02f);
            Sign(room, "REUNIÃO", new Vector2(MeetingX, F + 3.3f), 3f, Palette.Paper, 8);

            // Motivational poster
            S("Poster", room, 1.4f, 1.0f, 0.04f, Palette.Paper, new Vector2(MeetingX + 1.7f, 0.2f), 5);
            Sign(room, "SINERGIA", new Vector2(MeetingX + 1.7f, 0.35f), 2.4f, Palette.Props, 6);
            Sign(room, "trabalhe mais", new Vector2(MeetingX + 1.7f, 0f), 1.6f, Palette.InkSoft, 6);

            // Boss's office door
            S("BossDoor", room, 1.6f, 3.0f, 0.06f, Palette.Wood, new Vector2(BossDoorX, F + 1.5f), 5);
            S("BossKnob", room, 0.14f, 0.14f, 0.07f, Palette.Warn, new Vector2(BossDoorX + 0.55f, F + 1.4f), 6);
            S("BossPlate", room, 1.1f, 0.34f, 0.06f, Palette.Warn, new Vector2(BossDoorX, F + 2.4f), 6);
            Sign(room, "CHEFE", new Vector2(BossDoorX, F + 2.4f), 2.4f, Palette.Ink, 7);

            // Things to use (task stations and flavor)
            Add("desk", new Vector2(DeskX + 0.3f, F + 1.85f), "Usar o PC", 0.9f, 1.0f, 3f, "Meu PC corporativo. Tem 4GB de RAM e muita tristeza.");
            Add("coffee", new Vector2(CoffeeX, F + 1.55f), "Máquina de café", 0.8f, 1.2f, 2.6f, "Café de máquina. Gosto de... arrependimento.");
            Add("meeting", new Vector2(MeetingX, F + 1.6f), "Sala de reunião", 0.7f, 1.8f, 3f, "Ninguém lá dentro. Ainda.");
            Add("boss", new Vector2(BossDoorX, F + 1.6f), "Sala do chefe", 0.8f, 1.8f, 3f, "Melhor não bater. Ele morde.");
            Add("elevator", new Vector2(ElevatorX, F + 1.6f), "Elevador", 0.8f, 1.9f, 3f, "Ir embora? Não posso. Preciso desse emprego.");
            Add("plant", new Vector2(CoffeeX + 1.3f, F + 0.9f), "Ver a planta", 0.5f, 1.0f, 2f, "Até a planta tem mais espaço que a minha baia.");
        }

        void Add(string id, Vector2 pos, string prompt, float radius, float promptY, float glowSize, string flavor)
        {
            var go = new GameObject("Interact_" + id);
            go.transform.position = pos;
            var it = go.AddComponent<Interactable>();
            it.prompt = prompt;
            it.radius = radius;
            it.promptOffset = new Vector3(0f, promptY, 0f);
            it.glow = SpriteFactory.GlowAt("Highlight", go.transform, Vector2.zero, glowSize, Palette.WithAlpha(Palette.Glow, 0f), 4);
            it.onInteract = () =>
            {
                if (id == _taskId) _usedId = id;
                else _catTalk.Say(flavor, 2.8f);
            };
            _interactables.Add(it);
            _byId[id] = it;
        }

        void BuildCharacters()
        {
            var catGo = new GameObject("ElGato");
            catGo.transform.position = new Vector3(ElevatorX, FloorY, 0f);
            _cat = catGo.AddComponent<CatController>();
            _cat.Init(catArt, catHeight);
            _cat.SetPoseArt(catWalk, catPhone, catAngry, catHappy, catTyping);
            _cat.SetPoseSprite(CatController.Pose.Box, catBox);
            _cat.SetPoseSprite(CatController.Pose.Sleep, catSleep);
            _cat.SetPoseSprite(CatController.Pose.Shocked, catShocked);
            _cat.SetPoseSprite(CatController.Pose.Tray, catTray);
            _cat.minX = -7.4f;
            _cat.maxX = 7.4f;
            _cat.inputEnabled = false;

            var bossGo = new GameObject("Chefe");
            bossGo.transform.position = new Vector3(-2.2f, FloorY, 0f);
            _boss = bossGo.AddComponent<CatController>();
            _boss.artOrder = 21; // behind El Gato
            _boss.inputEnabled = false;
            _boss.speed = 3f;
            if (bossArt != null)
            {
                _boss.Init(bossArt, bossHeight);
                _boss.SetPoseArt(bossWalk, null, null, null, null);
                _boss.SetPoseSprite(CatController.Pose.Point, bossPoint);
                _boss.SetPoseSprite(CatController.Pose.Present, bossPresent);
            }
            else
            {
                // Placeholder boss: a big brown block with a tie
                _boss.Init(null, bossHeight);
                foreach (var sr in bossGo.GetComponentsInChildren<SpriteRenderer>()) sr.color = Palette.Wood;
            }
            _boss.FaceRight(false);
        }

        void BuildHud()
        {
            _hud = UIKit.CreateCanvas("HUD", 10);
            _hudRect = (RectTransform)_hud.transform;

            var meter = UIKit.Panel(_hudRect, "Frustration", Palette.WithAlpha(Palette.Ink, 0.85f), 24).rectTransform;
            UIKit.Place(meter, new Vector2(0f, 1f), new Vector2(32, -28), new Vector2(460, 110));
            var label = UIKit.Label(meter, "FRUSTRAÇÃO", 24, Palette.Paper, TextAlignmentOptions.Left, FontStyles.Bold);
            UIKit.TopStretch(label.rectTransform, 34, 14, 22, 22);
            var barBg = UIKit.Panel(meter, "BarBg", Palette.Wall, 16).rectTransform;
            UIKit.TopStretch(barBg, 36, 56, 22, 22);
            _frustrationFill = UIKit.Panel(barBg, "Fill", Palette.Warn, 14);
            _frustrationFill.rectTransform.anchorMin = Vector2.zero;
            _frustrationFill.rectTransform.pivot = new Vector2(0f, 0.5f);
            SetFrustrationBar(0.05f);

            _dayText = UIKit.Label(_hudRect, "Capítulo 2 - O Emprego dos Sonhos", 26, Palette.Paper, TextAlignmentOptions.Right, FontStyles.Bold);
            UIKit.Place(_dayText.rectTransform, new Vector2(1f, 1f), new Vector2(-32, -30), new Vector2(800, 40));

            // Objective
            var obj = UIKit.Panel(_hudRect, "Objective", Palette.Warn, 24);
            _objective = UIKit.Place(obj.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -28), new Vector2(760, 66));
            _objectiveText = UIKit.Label(_objective, "", 28, Palette.Ink, TextAlignmentOptions.Center, FontStyles.Bold);
            UIKit.Stretch(_objectiveText.rectTransform, 16, 16, 4, 4);
            _objective.gameObject.SetActive(false);

            var hintBg = UIKit.Panel(_hudRect, "Hint", Palette.WithAlpha(Palette.Ink, 0.75f), 26);
            _hint = UIKit.Place(hintBg.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -110), new Vector2(980, 60));
            _hintText = UIKit.Label(_hint, _isTouch ? "Use < e > para andar  ·  Interagir para usar" : "A/D ou setas para andar  ·  E para interagir  ·  E/Espaço pula falas", 26, Palette.Paper);
            UIKit.Stretch(_hintText.rectTransform, 16, 16, 4, 4);
            _hint.gameObject.SetActive(false);

            var promptBg = UIKit.Panel(_hudRect, "Prompt", Palette.Paper, 22);
            _prompt = UIKit.Place(promptBg.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(380, 62), new Vector2(0.5f, 0f));
            _promptText = UIKit.Label(_prompt, "", 26, Palette.Ink, TextAlignmentOptions.Center, FontStyles.Bold);
            UIKit.Stretch(_promptText.rectTransform, 10, 10, 2, 2);
            _prompt.gameObject.SetActive(false);

            _catTalk = SpeechBubble.Create(_hudRect, _cam, _cat.transform, catHeight + 0.25f);
            _bossTalk = SpeechBubble.Create(_hudRect, _cam, _boss.transform, bossHeight + 0.2f, "Chefe", Palette.BossBubble);

            _touchRoot = UIKit.Stretch(UIKit.Node("TouchControls", _hudRect));
            _cat.leftButton = HoldArrow("<", new Vector2(50, 40));
            _cat.rightButton = HoldArrow(">", new Vector2(240, 40));
            _interactButton = UIKit.Button(_touchRoot, "Interagir", Palette.Glow, Palette.Ink, 36, TryInteract, 40);
            UIKit.Place((RectTransform)_interactButton.transform, new Vector2(1f, 0f), new Vector2(-50, 40), new Vector2(300, 150));
            _touchRoot.gameObject.SetActive(false);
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

        void BuildOverlay()
        {
            _overlay = UIKit.CreateCanvas("Overlay", 30);
            var bg = UIKit.Stretch(UIKit.Node("Fader", _overlay.transform));
            bg.gameObject.AddComponent<Image>().color = Palette.Ink;
            _fader = bg.gameObject.AddComponent<CanvasGroup>();
            _fader.alpha = 1f;
        }

        // ---------------- The story ----------------

        // Checkpoint at the start of each day: stage = day, i0/i1 = wins/losses, f0 = frustration.
        void SaveDay(int day)
        {
            GameSave.SaveCheckpoint(new Checkpoint { chapter = 2, stage = day, i0 = _wins, i1 = _losses, f0 = _frustration, label = "Dia " + day });
        }

        IEnumerator Story()
        {
            var cp = GameSave.TakeResume(2);
            int startDay = cp != null ? cp.stage : 1;
            if (cp != null)
            {
                _wins = cp.i0;
                _losses = cp.i1;
                AddFrustration(cp.f0);
                Debug.Log($"[Chapter2] Resuming at day {startDay}");
            }
            else yield return TitleCard("CAPÍTULO 2", "O Emprego dos Sonhos", "(só que não)", 2.8f);

            if (startDay <= 1)
            {
            // ---- Day 1 ----
            _day = 1;
            yield return DayCard("Dia 1", "Segunda-feira, 8h02");
            _boss.transform.position = new Vector3(DeskX + 1.6f, FloorY, 0f);
            _boss.FaceRight(false);
            yield return Fade(1f, 0f, 0.8f);
            yield return _cat.WalkToRoutine(DeskX - 0.6f);
            yield return Boss("Você é o novato? Chegou 2 minutos atrasado.");
            yield return Cat("O elevador demorou...");
            yield return BossP(CatController.Pose.Point, "Desculpas não pagam boletos. Termine o código no seu PC até o almoço.");
            _boss.WalkTo(BossDoorX);
            ShowHint();
            yield return Task("desk", "Termine o código no seu PC", null);
            bool codeOk = _lastResult;
            yield return Cat(codeOk ? "Pronto! Código terminado. Até que foi fácil." : "Deu tempo não... o compilador me odeia.");
            yield return PipCommit();

            yield return _boss.WalkToRoutine(DeskX + 1.6f);
            _boss.FaceRight(false);
            yield return Boss(codeOk ? "Fez o mínimo. Parabéns pelo mínimo." : "Lento. Muito lento. Meu avô digita mais rápido.");
            AddFrustration(codeOk ? 0.08f : 0.16f);
            yield return Boss("Agora, café. Sem açúcar. Com açúcar. Sem. Decide aí.");
            _boss.WalkTo(BossDoorX);
            yield return Task("coffee", "Leve um café para o chefe", null);
            bool coffeeOk = _lastResult;
            _cat.transform.position = new Vector3(BossDoorX - 2.2f, FloorY, 0f);
            _boss.transform.position = new Vector3(BossDoorX - 0.6f, FloorY, 0f);
            _boss.FaceRight(false);
            _cat.FaceRight();
            if (coffeeOk)
            {
                _cat.SetPose(CatController.Pose.Tray); // holds the tray during the exchange
                yield return Boss("Tá frio. Eu queria quente. Ou frio. Sei lá.");
                yield return Cat("(respira, El Gato... respira)");
                _cat.ClearPose();
            }
            else
            {
                yield return BossP(CatController.Pose.Point, "MINHA CAMISA! Isso vai sair do seu salário!");
                _cat.SetPose(CatController.Pose.Angry, 2f);
                yield return Cat("Que salário?!");
            }
            AddFrustration(coffeeOk ? 0.1f : 0.18f);
            yield return Fade(0f, 1f, 0.8f);
            SaveDay(2);
            }

            if (startDay <= 2)
            {
            // ---- Day 2 ----
            _day = 2;
            yield return DayCard("Dia 2", "Terça-feira, 8h00 (em ponto!)");
            _cat.transform.position = new Vector3(DeskX - 0.6f, FloorY, 0f);
            _cat.FaceRight();
            _boss.transform.position = new Vector3(DeskX + 1.6f, FloorY, 0f);
            _boss.FaceRight(false);
            yield return Fade(1f, 0f, 0.8f);
            yield return BossP(CatController.Pose.Point, "O sistema está cheio de bugs. Acho que a culpa é sua.");
            yield return Cat("Eu entrei ontem!");
            yield return Boss("Exatamente. Antes de você não tinha bug nenhum.");
            _boss.WalkTo(MeetingX + 0.9f);
            yield return Task("desk", "Esmague os bugs no seu PC", null);
            bool bugsOk = _lastResult;
            yield return Cat(bugsOk ? "Sistema limpo! Eu sou bom nisso!" : "Eles se multiplicam... como boletos.");
            AddFrustration(bugsOk ? 0.05f : 0.12f);

            yield return _boss.WalkToRoutine(DeskX + 1.6f);
            _boss.FaceRight(false);
            yield return Boss("Reunião. Agora. Vai ser rapidinho. 5 minutos.");
            _boss.WalkTo(MeetingX + 0.9f);
            yield return RafaSprint();
            yield return Task("meeting", "Vá para a reunião (e não durma)", null);
            bool meetingOk = _lastResult;

            // The credit theft, inside the meeting room
            if (EnterMeetingRoom(true))
            {
                _cat.transform.position = new Vector3(_meetCatX, _meetingFloorY, 0f);
                _boss.transform.position = new Vector3(_meetBossX, _meetingFloorY, 0f);
            }
            else
            {
                _cat.transform.position = new Vector3(MeetingX - 0.9f, FloorY, 0f);
                _boss.transform.position = new Vector3(MeetingX + 0.9f, FloorY, 0f);
            }
            _cat.FaceRight();
            _boss.FaceRight(false);
            if (!meetingOk)
            {
                _cat.SetPose(CatController.Pose.Sleep, 3.5f);
                yield return Cat("Zzzz... mais cinco minutinhos, mãe...");
                yield return BossP(CatController.Pose.Point, "Dormindo na MINHA reunião?! Anotado.");
                _cat.ClearPose();
            }
            yield return BossP(CatController.Pose.Present, "Diretoria, tenho orgulho de anunciar: EU, sozinho, consertei todos os bugs.");
            yield return BossP(CatController.Pose.Present, "E terminei o código. E fiz um café excelente.");
            _cat.SetPose(_cat.HasPose(CatController.Pose.Yell) ? CatController.Pose.Yell : CatController.Pose.Angry, 3f);
            yield return Cat("MAS FOI EU QUE FIZ TUDO ISSO!");
            yield return BossP(CatController.Pose.Point, "Shhh. Os adultos estão falando.");
            AddFrustration(0.25f);
            yield return Fade(0f, 1f, 0.8f);
            EnterMeetingRoom(false);
            yield return Overtime();
            SaveDay(3);
            }

            // ---- Day 3 ----
            _day = 3;
            yield return DayCard("Dia 3", "Quarta-feira, 7h45 (chegou mais cedo!)");
            _cat.transform.position = new Vector3(ElevatorX, FloorY, 0f);
            _cat.FaceRight();
            _boss.transform.position = new Vector3(BossDoorX - 0.7f, FloorY, 0f);
            _boss.FaceRight(false);
            yield return Fade(1f, 0f, 0.8f);
            yield return _cat.WalkToRoutine(DeskX - 0.6f);
            yield return Cat("Hoje eu vou mostrar meu valor. Cheguei até mais cedo!");
            yield return BossP(CatController.Pose.Point, "Já que chegou cedo: a minha caixa de e-mails tá um caos. Resolve.");
            _boss.WalkTo(BossDoorX - 0.7f);
            _forceGame = "email";
            yield return Task("desk", "Organize os e-mails do chefe no seu PC", null);
            bool emailOk = _lastResult;
            yield return Cat(emailOk ? "Apaguei 4 golpes! Um até fingia ser o chefe pedindo gift card..." : "Respondi um golpe... Tomara que ninguém perceba.");
            AddFrustration(emailOk ? 0.04f : 0.1f);
            yield return BossP(CatController.Pose.Point, "Gato. Na minha sala. Agora.");
            _boss.WalkTo(BossDoorX + 0.3f);
            yield return Task("boss", "Vá até a sala do chefe", null, minigame: false);

            bool bossRoom = _bossOfficeBg != null;
            if (bossRoom)
            {
                // The private talk happens in the boss's office.
                yield return Fade(0f, 1f, 0.4f);
                ShowRoom("boss");
                _cat.transform.position = new Vector3(Img(640, 0).x, Img(0, 840).y, 0f);
                _boss.transform.position = new Vector3(Img(1280, 0).x, Img(0, 815).y, 0f);
                _cat.FaceRight();
                _boss.FaceRight(false);
                yield return Fade(1f, 0f, 0.4f);
            }
            else
            {
                _cat.transform.position = new Vector3(BossDoorX - 2.2f, FloorY, 0f);
                _boss.transform.position = new Vector3(BossDoorX - 0.6f, FloorY, 0f);
                _cat.FaceRight();
                _boss.FaceRight(false);
            }
            yield return Boss("Gato, a empresa está passando por uma... reestruturação.");
            yield return Cat("Reestruturação? Tipo... promoção?");
            yield return BossP(CatController.Pose.Point, "Tipo você está demitido. Pode levar a caixa.");
            Sfx.Play("buzz", 0.5f);
            AddFrustration(1f);
            _cat.SetPose(_cat.HasPose(CatController.Pose.Shocked) ? CatController.Pose.Shocked : CatController.Pose.Angry, 3f);
            yield return Cat("DEMITIDO?! Em TRÊS DIAS?!");
            yield return Boss("Recorde da empresa, inclusive. Parabéns pelo recorde.");
            if (bossRoom)
            {
                // HR comes in through the director's door for the formal part.
                GameObject renata = null;
                if (renataArt != null)
                {
                    renata = new GameObject("RenataBoss");
                    renata.transform.position = new Vector3(Img(1470, 0).x, Img(0, 805).y, 0f);
                    var sr = SpriteFactory.Make("Art", renata.transform, renataArt, Vector3.zero, 22);
                    float rs = 3.7f / renataArt.bounds.size.y;
                    sr.transform.localScale = new Vector3(-rs, rs, 1f);
                    Shadow.Add(renata.transform, 1.3f, 21);
                    Sfx.Play("step", 0.4f);
                }
                yield return Farewell();
                yield return Fade(0f, 1f, 0.5f);
                if (renata != null) Destroy(renata);
                ShowRoom("office");
                _cat.transform.position = new Vector3(BossDoorX - 1.2f, FloorY, 0f);
                _boss.transform.position = new Vector3(BossDoorX - 0.2f, FloorY, 0f);
                _cat.FaceRight(false);
                yield return Fade(1f, 0f, 0.5f);
            }

            // Walk of shame, holding the box (friends say goodbye first)
            GiveBox();
            yield return Goodbyes();
            _cat.autoSpeedScale = 0.55f;
            yield return Cat("...", 1.2f);
            _cat.WalkTo(ElevatorX);
            yield return Wait(1.2f);
            _catTalk.Say("Ninguém dá oportunidade pra quem tá começando...", 3.5f);
            while (_cat.IsAutoWalking) yield return null;
            yield return Cat("Quer saber? Se ninguém me contrata...", 3f);
            _cat.FaceRight();
            _cat.SetPose(CatController.Pose.Angry, 3.6f); // drops the box: fists up
            Sfx.Play("step", 0.6f);
            yield return Cat("EU VOU FAZER MEU PRÓPRIO JOGO! E VOU FICAR RICO!", 3.2f);
            Sfx.Play("fanfare", 0.5f);
            yield return Wait(0.6f);
            yield return Fade(0f, 1f, 1.2f);
            ShowEndCard();
        }

        bool _lastResult;
        string _forceGame;

        // Show an objective, wait for the player to use that station, then run its minigame.
        IEnumerator Task(string id, string objective, Action<bool> _, bool minigame = true)
        {
            _taskId = id;
            _usedId = null;
            _objectiveText.text = objective;
            _objective.gameObject.SetActive(true);
            UIKit.Pop(_objective, 0.12f, 0.3f);
            Sfx.Play("chime", 0.3f);
            _byId[id].glowAlpha = 0.6f;
            SetExplore(true);
            while (_usedId != id) yield return null;
            SetExplore(false);
            _objective.gameObject.SetActive(false);
            _taskId = null;

            if (!minigame)
            {
                _lastResult = true;
                yield break;
            }

            _state = State.Minigame;
            bool? result = null;
            if (_forceGame == "email")
            {
                _forceGame = null;
                Minigame.Open<EmailGame>(_gameCanvas.transform, r => result = r);
            }
            else if (id == "desk" && _wins + _losses == 0) Minigame.Open<TypingGame>(_gameCanvas.transform, r => result = r);
            else if (id == "desk") Minigame.Open<BugGame>(_gameCanvas.transform, r => result = r);
            else if (id == "coffee") Minigame.Open<CoffeeGame>(_gameCanvas.transform, r => result = r);
            else if (id == "meeting") Minigame.Open<MeetingGame>(_gameCanvas.transform, r => result = r);
            else result = true;
            while (!result.HasValue) yield return null;
            _cat.ClearPose();
            _lastResult = result.Value;
            if (_lastResult) _wins++;
            else _losses++;
            Debug.Log($"[Chapter2] Task {id}: {(_lastResult ? "success" : "fail")} (wins {_wins}, losses {_losses})");
            _state = State.Cutscene;
        }

        void SetExplore(bool on)
        {
            _state = on ? State.Explore : State.Cutscene;
            _cat.inputEnabled = on;
            _touchRoot.gameObject.SetActive(on && _isTouch);
            if (!on)
            {
                _prompt.gameObject.SetActive(false);
                if (_focused != null) _focused.SetFocused(false);
                _focused = null;
            }
        }

        void ShowHint()
        {
            _hint.gameObject.SetActive(true);
            Tween.Delay(9f, () => { if (_hint != null) _hint.gameObject.SetActive(false); });
        }

        void GiveBox()
        {
            if (_cat.HasPose(CatController.Pose.Box))
            {
                _cat.SetPose(CatController.Pose.Box); // held until changed
                return;
            }
            _box = SpriteFactory.ShapeAt("Box", _cat.Visual, 1.1f, 0.8f, 0.06f, Palette.Cardboard, new Vector2(0.45f, 1.3f), 30);
            SpriteFactory.ShapeAt("BoxFlap", _box.transform, 1.1f, 0.14f, 0.04f, Palette.Wood, new Vector2(0f, 0.38f), 31);
            SpriteFactory.ShapeAt("BoxPlant", _box.transform, 0.3f, 0.5f, 0.15f, Palette.Plant, new Vector2(-0.25f, 0.55f), 29);
            SpriteFactory.ShapeAt("BoxMug", _box.transform, 0.22f, 0.26f, 0.05f, Palette.Paper, new Vector2(0.25f, 0.5f), 29);
        }

        // ---------------- Dialogue helpers ----------------

        IEnumerator Boss(string text, float seconds = 0f) => Line(_bossTalk, text, seconds);
        IEnumerator BossP(CatController.Pose pose, string text) => Line(_bossTalk, text, 0f, pose);
        IEnumerator Cat(string text, float seconds = 0f) => Line(_catTalk, text, seconds);

        IEnumerator Line(SpeechBubble who, string text, float seconds, CatController.Pose pose = CatController.Pose.Idle)
        {
            if (seconds <= 0f) seconds = Mathf.Clamp(1.4f + text.Length * 0.045f, 2f, 4.6f);
            var speaker = who == _catTalk ? _cat : _boss;
            if (pose != CatController.Pose.Idle && speaker.HasPose(pose)) speaker.SetPose(pose);
            (who == _catTalk ? _bossTalk : _catTalk).Hide();
            who.Say(text, seconds);
            float t = 0f;
            yield return null;
            while (t < seconds)
            {
                t += Time.deltaTime;
                if (t > 0.35f && SkipPressed()) break;
                yield return null;
            }
            who.Hide();
            if (pose != CatController.Pose.Idle) speaker.ClearPose();
            yield return Wait(0.12f);
        }

        static bool SkipPressed() => Controls.SkipPressed();

        // ---------------- Cards ----------------

        IEnumerator TitleCard(string small, string big, string tagline, float hold)
        {
            yield return ChapterCard.Opening(_fader.transform, ChapterCard.ChapterFrom(small), small, big, tagline, hold);
        }

        IEnumerator DayCard(string day, string when)
        {
            _fader.alpha = 1f;
            _fader.blocksRaycasts = true;
            _dayText.text = $"{day} · {when}";
            var card = UIKit.Stretch(UIKit.Node("DayCard", _fader.transform));
            var a = UIKit.Label(card, day.ToUpper(), 110, Palette.Paper, TextAlignmentOptions.Center, FontStyles.Bold);
            UIKit.Place(a.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(1400, 140));
            var b = UIKit.Label(card, when, 40, Palette.Glow);
            UIKit.Place(b.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -60), new Vector2(1400, 60));
            UIKit.Pop(a.rectTransform, 0.1f, 0.4f);
            Sfx.Play("tap", 0.5f);
            yield return Wait(1.8f);
            Destroy(card.gameObject);
            _fader.blocksRaycasts = false;
        }

        void ShowEndCard()
        {
            _fader.blocksRaycasts = true;
            ChapterEnd.Show(_fader.transform, 2, "Demitido em 3 dias. Novo recorde da Latido S.A.", Palette.Live, new[]
            {
                new ChapterEnd.Stat("Tarefas cumpridas", $"{_wins} de {_wins + _losses}"),
                new ChapterEnd.Stat("Créditos recebidos", "0"),
                new ChapterEnd.Stat("Frustração final", $"{Mathf.RoundToInt(_frustration * 100)}%"),
                new ChapterEnd.Stat("Dias de emprego", "3"),
            }, "Sem emprego, sem chefe, sem plano. Só um PC batata e uma ideia.",
            () => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex));
        }

        // ---------------- Per frame ----------------

        void Update()
        {
            FitCamera();
            if (_state == State.Explore) UpdateInteraction();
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
                bool isTask = _byId.TryGetValue(_taskId ?? "", out var task) && task == _focused;
                string text = (isTask ? "! " : "") + _focused.prompt;
                _promptText.text = _isTouch ? text : "[E] " + text;
                _prompt.GetComponent<Image>().color = isTask ? Palette.Warn : Palette.Paper;
                var screen = _cam.WorldToScreenPoint(_focused.transform.position + _focused.promptOffset);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(_hudRect, screen, null, out var local);
                _prompt.anchoredPosition = UIKit.KeepBelowHud(_hudRect, _prompt, local);
            }
            _interactButton.interactable = _focused != null;

            var k = Controls.Kb;
            if (k != null && (k.eKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame))
                TryInteract();
        }

        void TryInteract()
        {
            if (_state != State.Explore || _focused == null) return;
            Sfx.Play("tap", 0.4f);
            _focused.onInteract?.Invoke();
        }

        // ---------------- Helpers ----------------

        void AddFrustration(float amount)
        {
            float target = Mathf.Clamp01(_frustration + amount);
            _cat.SetFrustration(target);
            Tween.Stop(_frustrationTween);
            float from = _frustration;
            _frustrationTween = Tween.Run(0.6f, t => SetFrustrationBar(Mathf.Lerp(from, target, Tween.OutCubic(t))));
            _frustration = target;
        }

        void SetFrustrationBar(float v)
        {
            var fr = _frustrationFill.rectTransform;
            fr.anchorMax = new Vector2(Mathf.Clamp(v, 0.05f, 1f), 1f);
            fr.offsetMin = new Vector2(4f, 4f);
            fr.offsetMax = new Vector2(-4f, -4f);
            _frustrationFill.color = Color.Lerp(Palette.Warn, Palette.Danger, v);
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
