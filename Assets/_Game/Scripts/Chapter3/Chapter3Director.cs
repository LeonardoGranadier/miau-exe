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
    // Chapter 3 - "Por Conta Própria": free days at home, on the street and in the shops.
    // Earn money with real bug-fixing freelas, study to unlock better jobs, buy parts, build the new PC.
    public partial class Chapter3Director : MonoBehaviour
    {
        [SerializeField] Material spriteMaterial;
        [SerializeField] bool forceTouchControls;
        [Header("El Gato")]
        [SerializeField] Sprite catArt;
        [SerializeField] Sprite[] catWalk;
        [SerializeField] Sprite catPhone, catAngry, catHappy, catTyping;
        [SerializeField] float catHeight = 3.7f;
        [Header("Places (leave empty for code-drawn placeholders)")]
        [SerializeField] Sprite bedroomArt;
        [SerializeField] Sprite streetArt, storeArt, marketArt;
        [SerializeField] Sprite parrotArt, turtleArt;
        [SerializeField] Sprite storeCounterArt, marketCounterArt;
        [SerializeField] Sprite catMoney, catSleepBed;
        [Tooltip("The bedroom once all streamer gear is bought (same layout as the bedroom)")]
        [SerializeField] Sprite streamerRoomArt;
        [Header("PC build (minigame)")]
        [SerializeField] Sprite pcInsideArt;
        [SerializeField] Sprite[] partArt; // same order as GameData.Parts: cooler, ram, ssd, fonte, gpu

        enum Loc { Home, Street, Store, Market }
        enum State { Cutscene, Explore, Busy }

        const float CamY = 0.6f, RoomH = 9.2f, Floor = -2.6f;

        State _state = State.Cutscene;
        Loc _loc = Loc.Home;
        Camera _cam;
        CatController _cat;
        SpeechBubble _catTalk, _clerkTalk;
        Transform _clerkTarget;
        ComputerUI _computer;
        ShopUI _shop;
        Canvas _hud, _overlay, _gameCanvas;
        RectTransform _hudRect, _prompt, _touchRoot, _toast, _goals;
        TextMeshProUGUI _promptText, _statusText, _goalText, _toastText, _objectiveText, _pcLine;
        Image _energyFill;
        CanvasGroup _fader;
        Button _interactButton;
        Coroutine _toastTween;
        readonly Dictionary<Loc, Transform> _roots = new Dictionary<Loc, Transform>();
        readonly Dictionary<Loc, List<Interactable>> _things = new Dictionary<Loc, List<Interactable>>();
        Interactable _focused;
        float _roomW = 16.35f;
        bool _isTouch, _assembling;
        int _earned;
        SpriteRenderer _sleepingCat;

        void Awake()
        {
            SpriteFactory.SpriteMaterial = spriteMaterial;
            _isTouch = forceTouchControls || Application.isMobilePlatform || Touchscreen.current != null;
            Progress.Load();
            SetupCamera();
            EnsureEventSystem();
            BuildHome();
            BuildStreet();
            BuildStore();
            BuildMarket();
            BuildCat();
            BuildHud();
            _gameCanvas = UIKit.CreateCanvas("Screens", 20);
            _computer = ComputerUI.Create(_gameCanvas.transform);
            _computer.Closed += () =>
            {
                if (_state != State.Busy || _assembling) return;
                SetExplore();
                if (_earned > 0)
                {
                    _cat.SetPose(CatController.Pose.Money, 2.8f);
                    _catTalk.Say($"+R$ {_earned} hoje! Rumo ao PC novo!", 2.8f);
                    Sfx.Play("chime", 0.4f);
                    _earned = 0;
                }
            };
            _computer.AssembleRequested += () => StartCoroutine(Assemble());
            _computer.JobDone += (p, pay) =>
            {
                _earned += pay;
                Debug.Log($"[Chapter3] Freela {p.Id} done, +R$ {pay}");
                if (FreelanceCareer.Active && FreelanceCareer.AddEarned(pay)) StartCoroutine(RankUp());
            };
            _computer.LessonDone += (l, up) => Debug.Log($"[Chapter3] Lesson '{l.Title}' done, tier up: {up}");
            _shop = ShopUI.Create(_gameCanvas.transform);
            _shop.Icon = item =>
            {
                int i = Array.FindIndex(GameData.Parts, p => p.Id == item.Id);
                return i >= 0 && partArt != null && i < partArt.Length ? partArt[i] : null;
            };
            _shop.Closed += () => { if (_state == State.Busy) SetExplore(); };
            BuildOverlay();
            ShowLocation(Loc.Home);
            RefreshHomeArt();
            Progress.Changed += RefreshHud;
            RefreshHud();
        }

        void OnDestroy() => Progress.Changed -= RefreshHud;

        void Start() => StartCoroutine(Opening());

        // ---------------- Setup ----------------

        void SetupCamera()
        {
            _cam = Camera.main;
            if (_cam == null) _cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            _cam.orthographic = true;
            _cam.transform.position = new Vector3(0f, CamY, -10f);
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = Palette.Ink;
        }

        void FitCamera()
        {
            float aspect = Mathf.Max(0.1f, _cam.aspect);
            _cam.orthographicSize = Mathf.Min(RoomH / 2f, _roomW / 2f / aspect);
        }

        void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem", typeof(EventSystem));
            es.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        // Pixel in a 1672x941 painting -> world position.
        Vector2 Img(float px, float py) => new Vector2((px / 1672f - 0.5f) * _roomW, CamY + (0.5f - py / 941f) * RoomH);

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
            t.rectTransform.sizeDelta = new Vector2(5f, 1f);
            t.GetComponent<MeshRenderer>().sortingOrder = order;
        }

        Transform Root(Loc loc)
        {
            var t = new GameObject("Place_" + loc).transform;
            _roots[loc] = t;
            _things[loc] = new List<Interactable>();
            return t;
        }

        // Painted background, or false when there is no art for it.
        bool Backdrop(Transform root, Sprite art)
        {
            if (art == null) return false;
            var bg = SpriteFactory.Make("Background", root, art, new Vector3(0f, CamY, 0f), 0);
            float s = RoomH / art.bounds.size.y;
            bg.transform.localScale = new Vector3(s, s, 1f);
            _roomW = art.bounds.size.x * s;
            return true;
        }

        void Add(Loc loc, string name, Vector2 pos, string prompt, float radius, float promptY, float glow, Action action)
        {
            var go = new GameObject("Interact_" + name);
            go.transform.SetParent(_roots[loc], false);
            go.transform.position = pos;
            var it = go.AddComponent<Interactable>();
            it.prompt = prompt;
            it.radius = radius;
            it.promptOffset = new Vector3(0f, promptY, 0f);
            it.onInteract = action;
            it.glow = SpriteFactory.GlowAt("Highlight", go.transform, Vector2.zero, glow, Palette.WithAlpha(Palette.Glow, 0f), 1);
            _things[loc].Add(it);
        }

        Action Line(params string[] lines)
        {
            int i = 0;
            return () => _catTalk.Say(lines[Mathf.Min(i++, lines.Length - 1)], 3f);
        }

        // ---------------- Places ----------------

        void BuildHome()
        {
            var root = Root(Loc.Home);
            if (!Backdrop(root, bedroomArt))
            {
                R("Wall", root, new Vector2(0, 2), new Vector2(40, 9.2f), Palette.Wall, 0);
                R("Floor", root, new Vector2(0, Floor - 2), new Vector2(40, 4), Palette.Floor, 1);
                S("Bed", root, 3.4f, 1f, 0.12f, Palette.Props, new Vector2(-5.4f, Floor + 0.5f), 2);
                S("Desk", root, 3.2f, 1.4f, 0.08f, Palette.PropsLight, new Vector2(3.8f, Floor + 0.7f), 2);
                S("Door", root, 1.4f, 3f, 0.06f, Palette.Wood, new Vector2(7.2f, Floor + 1.5f), 2);
            }
            bool art = bedroomArt != null;
            if (art)
            {
                Pulse.On(SpriteFactory.GlowAt("MonitorGlow", root, Img(1220, 450), 5f, Palette.WithAlpha(Palette.Glow, 0.12f), 1), 1.3f, 0.4f, 0.05f);
                Pulse.On(SpriteFactory.GlowAt("LampGlow", root, Img(855, 85), 4f, Palette.WithAlpha(Palette.Warn, 0.08f), 1), 0.6f, 0.2f);
            }
            Add(Loc.Home, "PC", art ? Img(1220, 450) : new Vector2(3.8f, -0.8f), "Usar o computador", 0.8f, 1.1f, 3.4f, OpenComputer);
            Add(Loc.Home, "Bed", art ? Img(420, 610) : new Vector2(-5.4f, -1.5f), "Dormir (próximo dia)", 0.8f, 1.1f, 3f, () => StartCoroutine(Sleep()));
            Add(Loc.Home, "Door", art ? Img(1590, 480) : new Vector2(7.2f, -1f), "Sair de casa", 0.6f, 1.9f, 3f, () => StartCoroutine(Go(Loc.Street, StreetHomeX + 0.8f)));
            Add(Loc.Home, "Window", art ? Img(230, 330) : new Vector2(-1.5f, 1.5f), "Olhar a janela", 0.5f, 1.9f, 3f, Line(
                "Lá fora tem a PeçaCerta. Lá dentro tem eu, sem peça nenhuma.",
                "Um dia eu vou ter dinheiro pra comprar o PC E a janela."));
            Add(Loc.Home, "Trash", art ? Img(1490, 720) : new Vector2(6f, -2.2f), "Olhar a lixeira", 0.5f, 0.9f, 2f, Line(
                "O crachá da Latido S.A. Descanse em paz.",
                "Até a lixeira tem emprego fixo."));
        }

        float StreetHomeX = -6.2f, StreetMarketX = -2.4f, StreetBusX = 1.4f, StreetStoreX = 5.3f;

        void BuildStreet()
        {
            var root = Root(Loc.Street);
            if (streetArt != null)
            {
                Backdrop(root, streetArt);
                StreetHomeX = Img(240, 0).x;
                StreetMarketX = Img(560, 0).x;
                StreetBusX = Img(1040, 0).x;
                StreetStoreX = Img(1600, 0).x;
            }
            else
            {
                R("Sky", root, new Vector2(0, 3.4f), new Vector2(40, 6.4f), Palette.DuskSky, 0);
                R("SkyLow", root, new Vector2(0, 0.6f), new Vector2(40, 1.2f), Palette.DuskSkyLow, 0);
                R("Sidewalk", root, new Vector2(0, Floor - 0.3f), new Vector2(40, 0.6f), Palette.Sidewalk, 2);
                R("Asphalt", root, new Vector2(0, Floor - 2.3f), new Vector2(40, 3.4f), Palette.Asphalt, 2);
                for (float x = -9f; x < 9f; x += 2.4f) R("Stripe", root, new Vector2(x, Floor - 2f), new Vector2(1.1f, 0.1f), Palette.Warn, 3);

                // Home
                S("House", root, 3f, 3.6f, 0.08f, Palette.HouseA, new Vector2(StreetHomeX, Floor + 1.8f), 4);
                S("Roof", root, 3.4f, 0.5f, 0.1f, Palette.HoodieDark, new Vector2(StreetHomeX, Floor + 3.7f), 5);
                S("Gate", root, 1.2f, 2.2f, 0.06f, Palette.Ink, new Vector2(StreetHomeX, Floor + 1.1f), 5);
                S("LitWindow", root, 0.8f, 0.7f, 0.06f, Palette.Warn, new Vector2(StreetHomeX + 0.9f, Floor + 2.7f), 5);
                Sign(root, "CASA", new Vector2(StreetHomeX, Floor + 2.5f), 2.6f, Palette.Paper, 6);
                // Market
                S("Market", root, 3.2f, 3.2f, 0.06f, Palette.HouseB, new Vector2(StreetMarketX, Floor + 1.6f), 4);
                S("Awning", root, 3.5f, 0.5f, 0.1f, Palette.Danger, new Vector2(StreetMarketX, Floor + 2.6f), 5);
                S("MarketDoor", root, 1.1f, 1.9f, 0.05f, Palette.Glow, new Vector2(StreetMarketX, Floor + 0.95f), 5);
                Sign(root, "MERCADINHO", new Vector2(StreetMarketX, Floor + 3.4f), 3f, Palette.Paper, 6);
                // Bus stop
                S("BusPole", root, 0.12f, 3f, 0.05f, Palette.Ink, new Vector2(StreetBusX + 1f, Floor + 1.5f), 5);
                S("BusSign", root, 0.8f, 0.6f, 0.08f, Palette.Glow, new Vector2(StreetBusX + 1f, Floor + 3f), 6);
                S("Bench", root, 1.6f, 0.2f, 0.06f, Palette.Wood, new Vector2(StreetBusX, Floor + 0.6f), 5);
                Sign(root, "ÔNIBUS", new Vector2(StreetBusX + 1f, Floor + 3f), 1.6f, Palette.Ink, 7);
                // Computer store
                S("Store", root, 3.6f, 3.8f, 0.06f, Palette.ShopWall, new Vector2(StreetStoreX, Floor + 1.9f), 4);
                S("Vitrine", root, 2.2f, 1.4f, 0.06f, Palette.WithAlpha(Palette.Glow, 0.5f), new Vector2(StreetStoreX - 0.5f, Floor + 1.7f), 5);
                S("GpuBox", root, 0.6f, 0.45f, 0.04f, Palette.Danger, new Vector2(StreetStoreX - 0.9f, Floor + 1.4f), 6);
                S("GpuBox", root, 0.6f, 0.45f, 0.04f, Palette.Ink, new Vector2(StreetStoreX - 0.2f, Floor + 1.4f), 6);
                S("StoreDoor", root, 1f, 2f, 0.05f, Palette.Ink, new Vector2(StreetStoreX + 1.1f, Floor + 1f), 5);
                Sign(root, "PeçaCerta", new Vector2(StreetStoreX, Floor + 3.4f), 3.4f, Palette.Glow, 6);
                Pulse.On(SpriteFactory.GlowAt("Neon", root, new Vector2(StreetStoreX, Floor + 3.4f), 4f, Palette.WithAlpha(Palette.Glow, 0.22f), 3), 2f, 0.4f, 0.06f);
            }
            Add(Loc.Street, "Home", new Vector2(StreetHomeX, Floor + 1.2f), "Entrar em casa", 0.8f, 2.2f, 3f, () => StartCoroutine(Go(Loc.Home, Img(1480, 0).x)));
            Add(Loc.Street, "Market", new Vector2(StreetMarketX, Floor + 1.2f), "Entrar no mercadinho", 0.8f, 2.6f, 3f, () => StartCoroutine(Go(Loc.Market, marketArt != null ? Img(220, 0).x : -5.5f)));
            Add(Loc.Street, "Bus", new Vector2(StreetBusX, Floor + 1.2f), "Ponto de ônibus", 0.7f, 2.4f, 2.6f, Line(
                "O ônibus pro centro passa de hora em hora. Ou de dia em dia.",
                "Um dia eu volto pra cidade... como dono de estúdio!"));
            Add(Loc.Street, "Store", new Vector2(StreetStoreX, Floor + 1.2f), "Entrar na PeçaCerta", 0.9f, 2.8f, 3.4f, () => StartCoroutine(Go(Loc.Store, storeArt != null ? Img(1500, 0).x : -5.5f)));
        }

        void BuildShopInterior(Loc loc, Transform root, Sprite art, Sprite clerkArt, float clerkHeight, bool store)
        {
            if (!Backdrop(root, art))
            {
                R("Wall", root, new Vector2(0, 2), new Vector2(40, 9.2f), store ? Palette.ShopWall : Palette.HouseB, 0);
                R("Floor", root, new Vector2(0, Floor - 2), new Vector2(40, 4), store ? Palette.Carpet : Palette.Floor, 1);
                for (int shelf = 0; shelf < 3; shelf++)
                {
                    float y = Floor + 1f + shelf * 1.2f;
                    S("Shelf", root, 5.5f, 0.14f, 0.04f, Palette.Wood, new Vector2(-2.2f, y), 2);
                    for (int i = 0; i < 6; i++)
                    {
                        var c = store ? (i % 3 == 0 ? Palette.Danger : i % 3 == 1 ? Palette.Ink : Palette.Glow)
                                      : (i % 2 == 0 ? Palette.Warn : Palette.Danger);
                        S("Box", root, 0.6f, 0.7f, 0.04f, c, new Vector2(-4.4f + i * 0.85f, y + 0.42f), 3);
                    }
                }
                if (store)
                {
                    Sign(root, "PeçaCerta", new Vector2(2.8f, 3.2f), 5f, Palette.Glow, 4);
                    Pulse.On(SpriteFactory.GlowAt("Neon", root, new Vector2(2.8f, 3.2f), 5f, Palette.WithAlpha(Palette.Glow, 0.22f), 1), 2f, 0.4f, 0.06f);
                }
                else
                {
                    S("Fridge", root, 1.6f, 3f, 0.08f, Palette.Paper, new Vector2(5.8f, Floor + 1.5f), 2);
                    for (int i = 0; i < 6; i++) S("Can", root, 0.22f, 0.4f, 0.04f, Palette.Glow, new Vector2(5.35f + (i % 3) * 0.45f, Floor + 1.2f + (i / 3) * 0.9f), 3);
                    Sign(root, "MERCADINHO", new Vector2(2.6f, 3.4f), 4f, Palette.Paper, 4);
                }
                S("Door", root, 1.4f, 3f, 0.06f, Palette.Wood, new Vector2(-7f, Floor + 1.5f), 2);
            }

            // Clerk behind the counter
            bool painted = art != null;
            var clerk = new GameObject(store ? "Papagaio" : "Tartaruga").transform;
            clerk.SetParent(root, false);
            clerk.position = new Vector3(3.6f, Floor + 0.6f, 0f);
            if (clerkArt != null)
            {
                var sr = SpriteFactory.Make("Art", clerk, clerkArt, Vector3.zero, 10);
                float s = clerkHeight / clerkArt.bounds.size.y;
                sr.transform.localScale = new Vector3(-s, s, 1f); // face the customer
                Breathe.On(sr.transform, 0.014f, store ? 2.6f : 1.6f);
                clerk.position = painted
                    ? (Vector3)(store ? Img(1100, 770) : Img(1400, 760))
                    : new Vector3(3.6f, Floor + 0.2f, 0f);
            }
            else if (store)
            {
                S("Body", clerk, 1.1f, 1.8f, 0.5f, Palette.Glow, new Vector2(0, 0.9f), 10);
                S("Head", clerk, 0.9f, 0.9f, 0.45f, Palette.Parrot, new Vector2(0, 2.1f), 11);
                S("Beak", clerk, 0.4f, 0.3f, 0.12f, Palette.Warn, new Vector2(-0.45f, 2.05f), 12);
                S("Eye", clerk, 0.16f, 0.16f, 0.08f, Palette.Paper, new Vector2(-0.15f, 2.25f), 12);
                S("Crest", clerk, 0.3f, 0.5f, 0.15f, Palette.Danger, new Vector2(0.1f, 2.65f), 10, -15f);
            }
            else
            {
                S("Shell", clerk, 1.6f, 1.3f, 0.6f, Palette.Shell, new Vector2(0.2f, 1.2f), 10);
                S("Apron", clerk, 1f, 1.1f, 0.2f, Palette.Paper, new Vector2(-0.2f, 0.9f), 11);
                S("Head", clerk, 0.7f, 0.6f, 0.3f, Palette.Plant, new Vector2(-0.6f, 2f), 11);
                S("Glasses", clerk, 0.3f, 0.14f, 0.06f, Palette.Ink, new Vector2(-0.75f, 2.05f), 12);
            }
            var counterArt = store ? storeCounterArt : marketCounterArt;
            if (painted && counterArt != null)
            {
                // The counter front, cut from the painting, drawn over the clerk's legs
                var c = SpriteFactory.Make("CounterFront", root, counterArt, store ? Img(645, 593) : Img(1125, 597), 13);
                float s = RoomH / art.bounds.size.y;
                c.transform.localScale = new Vector3(s, s, 1f);
            }
            else if (!painted)
            {
                S("Counter", root, 3.6f, 1.5f, 0.08f, store ? Palette.Ink : Palette.Wood, new Vector2(2.9f, Floor + 0.75f), 13);
                S("Register", root, 0.7f, 0.5f, 0.06f, Palette.PropsLight, new Vector2(2.2f, Floor + 1.75f), 14);
            }
            _clerkTarget = clerk;

            Vector2 exitPos = painted ? (store ? Img(1610, 600) : Img(110, 600)) : new Vector2(-7f, Floor + 1.2f);
            Vector2 counterPos = painted ? (store ? Img(860, 600) : Img(1240, 600)) : new Vector2(2.2f, Floor + 1.2f);
            Add(loc, "Exit", exitPos, "Voltar pra rua", 0.7f, 2.2f, 3f,
                () => StartCoroutine(Go(Loc.Street, loc == Loc.Store ? StreetStoreX : StreetMarketX)));
            Add(loc, "Counter", counterPos, store ? "Falar com o vendedor" : "Falar com a Dona Tartaruga", 1.0f, 2.4f, 3.6f,
                () => OpenShop(store, clerk));
            if (painted && store)
            {
                Add(loc, "Shelves", Img(470, 600), "Setup de streamer", 0.8f, 2.4f, 3.4f, OpenSetupShop);
            }
            else if (painted)
            {
                Add(loc, "Shelves", Img(600, 600), "Ver as prateleiras", 0.8f, 2.4f, 3.4f, Line(
                    "Miojo de 6 sabores. Todos com gosto de miojo.",
                    "Arroz, feijão... comida de gente rica."));
                Add(loc, "Fridge", Img(1010, 600), "Ver a geladeira", 0.5f, 2.6f, 3f, Line(
                    "Geladeira de energéticos. Brilha mais que o meu futuro.",
                    "Um energético por dia. Ordens da Dona Tartaruga."));
            }
        }

        void BuildStore() => BuildShopInterior(Loc.Store, Root(Loc.Store), storeArt, parrotArt, 4.4f, true);
        void BuildMarket() => BuildShopInterior(Loc.Market, Root(Loc.Market), marketArt, turtleArt, 3.9f, false);

        void BuildCat()
        {
            var go = new GameObject("ElGato");
            go.transform.position = new Vector3(bedroomArt != null ? Img(800, 0).x : 0f, HomeFloor, 0f);
            _cat = go.AddComponent<CatController>();
            _cat.Init(catArt, catHeight);
            _cat.SetPoseArt(catWalk, catPhone, catAngry, catHappy, catTyping);
            _cat.SetPoseSprite(CatController.Pose.Money, catMoney);
            _cat.inputEnabled = false;
        }

        float HomeFloor => bedroomArt != null ? Img(0, 805).y : Floor;

        float FloorOf(Loc loc)
        {
            switch (loc)
            {
                case Loc.Home: return HomeFloor;
                case Loc.Street: return streetArt != null ? Img(0, 800).y : Floor;
                case Loc.Store: return storeArt != null ? Img(0, 848).y : Floor;
                default: return marketArt != null ? Img(0, 835).y : Floor;
            }
        }

        void ShowLocation(Loc loc)
        {
            _loc = loc;
            foreach (var kv in _roots) kv.Value.gameObject.SetActive(kv.Key == loc);
            var art = loc == Loc.Home ? bedroomArt : loc == Loc.Street ? streetArt : loc == Loc.Store ? storeArt : marketArt;
            _roomW = art != null ? art.bounds.size.x * (RoomH / art.bounds.size.y) : 16.35f;
            _cat.minX = -_roomW / 2f + 0.9f;
            _cat.maxX = _roomW / 2f - 0.8f;
            float y = FloorOf(loc);
            _cat.transform.position = new Vector3(_cat.transform.position.x, y, 0f);
            // Full checklist only at home; elsewhere it would cover shop signs (the status panel has the summary).
            if (_goals != null) _goals.gameObject.SetActive(loc == Loc.Home);
            _clerkTalk.target = loc == Loc.Store || loc == Loc.Market ? _roots[loc].Find(loc == Loc.Store ? "Papagaio" : "Tartaruga") : null;
            UpdateObjective();
        }

        // ---------------- HUD ----------------

        void BuildHud()
        {
            _hud = UIKit.CreateCanvas("HUD", 10);
            _hudRect = (RectTransform)_hud.transform;

            var panel = UIKit.Panel(_hudRect, "Status", Palette.WithAlpha(Palette.Ink, 0.85f), 24).rectTransform;
            UIKit.Place(panel, new Vector2(0f, 1f), new Vector2(32, -28), new Vector2(620, 160));
            _statusText = UIKit.Label(panel, "", 26, Palette.Paper, TextAlignmentOptions.Left, FontStyles.Bold);
            UIKit.TopStretch(_statusText.rectTransform, 40, 12, 22, 22);
            var eLabel = UIKit.Label(panel, "ENERGIA", 20, Palette.Paper, TextAlignmentOptions.Left, FontStyles.Bold);
            UIKit.TopStretch(eLabel.rectTransform, 30, 62, 22, 22);
            var barBg = UIKit.Panel(panel, "EnergyBg", Palette.Wall, 14).rectTransform;
            UIKit.Place(barBg, new Vector2(0f, 1f), new Vector2(130, -62), new Vector2(470, 34));
            _energyFill = UIKit.Panel(barBg, "EnergyFill", Palette.Glow, 12);
            _energyFill.rectTransform.anchorMin = Vector2.zero;
            _energyFill.rectTransform.pivot = new Vector2(0f, 0.5f);
            _pcLine = UIKit.Label(panel, "", 22, Palette.Warn, TextAlignmentOptions.Left, FontStyles.Bold);
            UIKit.TopStretch(_pcLine.rectTransform, 32, 112, 22, 22);

            var goals = UIKit.Panel(_hudRect, "Goals", Palette.WithAlpha(Palette.Ink, 0.85f), 24);
            _goals = UIKit.Place(goals.rectTransform, new Vector2(1f, 1f), new Vector2(-32, -28), new Vector2(440, 250));
            _goalText = UIKit.Label(_goals, "", 24, Palette.Paper, TextAlignmentOptions.TopLeft);
            UIKit.Stretch(_goalText.rectTransform, 22, 22, 16, 16);

            var obj = UIKit.Panel(_hudRect, "Objective", Palette.Warn, 22);
            UIKit.Place(obj.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -28), new Vector2(760, 60));
            _objectiveText = UIKit.Label(obj.rectTransform, "", 26, Palette.Ink, TextAlignmentOptions.Center, FontStyles.Bold);
            UIKit.Stretch(_objectiveText.rectTransform, 14, 14, 2, 2);

            _toast = UIKit.Panel(_hudRect, "Toast", Palette.Props, 24).rectTransform;
            UIKit.Place(_toast, new Vector2(0.5f, 1f), new Vector2(0, 200), new Vector2(900, 110), new Vector2(0.5f, 0f));
            _toastText = UIKit.Label(_toast, "", 28, Palette.Paper);
            UIKit.Stretch(_toastText.rectTransform, 24, 24, 8, 8);

            var promptBg = UIKit.Panel(_hudRect, "Prompt", Palette.Paper, 22);
            _prompt = UIKit.Place(promptBg.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(420, 62), new Vector2(0.5f, 0f));
            _promptText = UIKit.Label(_prompt, "", 26, Palette.Ink, TextAlignmentOptions.Center, FontStyles.Bold);
            UIKit.Stretch(_promptText.rectTransform, 10, 10, 2, 2);
            _prompt.gameObject.SetActive(false);

            _catTalk = SpeechBubble.Create(_hudRect, _cam, _cat.transform, catHeight + 0.25f);
            _clerkTalk = SpeechBubble.Create(_hudRect, _cam, null, 4.6f, null, Palette.BossBubble);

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

        void RefreshHud()
        {
            var d = Progress.D;
            _statusText.text = FreelanceCareer.Active
                ? $"Dia {d.day}  ·  R$ {d.money}  ·  {FreelanceCareer.RankName}  ·  Rep. {d.reputation:0.#}"
                : $"Dia {d.day}  ·  R$ {d.money}  ·  {GameData.TierNames[Progress.Tier]}  ·  Rep. {d.reputation:0.#}";
            float e = d.energy / (float)Progress.MaxEnergy;
            var fr = _energyFill.rectTransform;
            fr.anchorMax = new Vector2(Mathf.Max(0.04f, e), 1f);
            fr.offsetMin = new Vector2(3f, 3f);
            fr.offsetMax = new Vector2(-3f, -3f);
            _energyFill.color = e > 0.3f ? Palette.Glow : Palette.Danger;

            if (FreelanceCareer.Active) { RefreshCareerHud(); UpdateObjective(); return; }
            var sb = new System.Text.StringBuilder("<b>PC NOVO</b>\n");
            int missing = 0;
            foreach (var p in GameData.Parts)
            {
                bool has = d.parts.Contains(p.Id);
                if (!has) missing += Progress.PartPrice(p);
                sb.Append(has ? "<color=#4CC38A>[ok]</color> " : "[  ] ").Append(p.Name).Append(has ? "" : $"  <size=20>R$ {Progress.PartPrice(p)}</size>").Append('\n');
            }
            sb.Append(missing > 0 ? $"<size=22>Falta juntar: R$ {Mathf.Max(0, missing - d.money)}</size>" : "<size=22><color=#F2B134>Tudo comprado! Monte em casa.</color></size>");
            _goalText.text = sb.ToString();
            _pcLine.text = missing > 0
                ? $"PC novo: {d.parts.Count}/{GameData.Parts.Length} peças  ·  falta juntar R$ {Mathf.Max(0, missing - d.money)}"
                : "PC novo: todas as peças! Monte em casa.";
            UpdateObjective();
        }

        void UpdateObjective()
        {
            if (_objectiveText == null) return;
            string text;
            if (FreelanceCareer.Active) text = CareerObjective();
            else if (Progress.HasAllParts) text = _loc == Loc.Home ? "Monte o PC novo no computador!" : "Volte pra casa e monte o PC!";
            else if (Progress.D.energy < 15) text = "Sem energia: durma ou compre café no mercadinho";
            else if (_loc == Loc.Home) text = "Faça freelas no PC (ou estude) e junte dinheiro";
            else if (_loc == Loc.Street) text = "PeçaCerta: peças · Mercadinho: energia";
            else text = "Compre o que precisa no balcão";
            _objectiveText.text = text;
        }

        public void Toast(string text, Color color, float hold = 3.2f)
        {
            Tween.Stop(_toastTween);
            _toast.GetComponent<Image>().color = color;
            _toastText.text = text;
            float from = _toast.anchoredPosition.y;
            Sfx.Play("chime", 0.3f);
            _toastTween = Tween.Run(0.35f, t => _toast.anchoredPosition = new Vector2(0, Mathf.Lerp(from, -210, Tween.OutBack(t))), () =>
                _toastTween = Tween.Delay(hold, () =>
                    _toastTween = Tween.Run(0.3f, t => _toast.anchoredPosition = new Vector2(0, Mathf.Lerp(-210, 200, t)))));
        }

        // ---------------- Story & days ----------------

        IEnumerator Opening()
        {
            var d = Progress.D;
            if (FreelanceCareer.Active) { yield return CareerOpening(); yield break; }
            if (!d.introSeen)
            {
                yield return TitleCard("CAPÍTULO 3", "Por Conta Própria", "Sem chefe. Sem salário. Sem plano.", 2.8f);
            }
            yield return DayCard();
            yield return Fade(1f, 0f, 0.8f);
            if (!d.introSeen)
            {
                yield return Cat("Demitido... Ok. Respira, El Gato.");
                _cat.SetPose(CatController.Pose.Angry, 2.6f);
                yield return Cat("Plano: fazer MEU jogo. E ficar rico.");
                yield return Cat("Mas nesse PC batata não abre nem o editor.");
                yield return Cat("Preciso de peças: cooler, RAM, SSD, fonte e placa de vídeo.");
                yield return Cat("Freela no computador paga as contas. E estudar libera freela melhor.");
                d.introSeen = true;
                Progress.Save();
                Toast("Dica: cada freela e cada aula gastam ENERGIA. Dormir recupera tudo.", Palette.Props, 4.5f);
                // Side missions from the office carry over (applied once per run of this chapter).
                if (MissionLog.IsDone("rafa_sprint"))
                {
                    Progress.AddReputation(0.5f);
                    yield return Cat("Mensagem do Rafa: \"Passei teu contato pra uns clientes. Boa sorte!\" (+0,5 de reputação)");
                }
                if (MissionLog.IsDone("mentor_primeiro_bug"))
                    yield return Cat("E o Nestor prometeu dicas nos freelas. Vou cobrar.");
            }
            else WakeMessage();
            SetExplore();
        }

        void WakeMessage()
        {
            var d = Progress.D;
            if (FreelanceCareer.Active) { CareerWake(); return; }
            switch (d.day)
            {
                case 1: break;
                case 2: Toast("Mensagem da Mãe: \"Soube da demissão, filho. Come direito, viu?\"", Palette.Props, 4f); break;
                case 3:
                    int bill = Mathf.Min(GameTuning.LightBill, d.money);
                    Progress.Spend(bill);
                    Toast($"Conta de luz chegou: -R$ {bill}. O PC batata gasta mais que geladeira.", Palette.Danger, 4f);
                    break;
                case 4: Toast("Ex-chefe: \"Você esqueceu o grampeador. Vou ficar com ele.\"", Palette.Props, 4f); break;
                case 5: Toast("Amigo: \"Cuidado com cliente que paga em 'exposição'.\"", Palette.Props, 4f); break;
                default: Toast($"Mãe: \"Dia {d.day}. Tô orgulhosa de você, viu?\"", Palette.Props, 4f); break;
            }
        }

        IEnumerator Sleep()
        {
            _state = State.Busy;
            _cat.inputEnabled = false;
            HidePrompt();
            yield return Cat(Progress.D.energy > 60 ? "Já? Tá cedo... mas tá bom." : "Boa noite, mundo cruel.", 1.8f);
            if (catSleepBed != null && bedroomArt != null)
            {
                if (_sleepingCat == null)
                {
                    _sleepingCat = SpriteFactory.Make("SleepingCat", _roots[Loc.Home], catSleepBed, Vector3.zero, 12);
                    float w = Img(715, 0).x - Img(165, 0).x;
                    float s = w / catSleepBed.bounds.size.x;
                    _sleepingCat.transform.localScale = new Vector3(s, s, 1f);
                    _sleepingCat.transform.position = new Vector3(Img(440, 0).x, HomeFloor + catSleepBed.bounds.size.y * s / 2f, 0f);
                }
                _sleepingCat.gameObject.SetActive(true);
                _cat.Visual.gameObject.SetActive(false);
                _cat.ShowShadow(false);
                _cat.transform.position = new Vector3(Img(520, 0).x, HomeFloor - 1.2f, 0f);
                _catTalk.Say("Zzz... compila... compila...", 2f);
                yield return new WaitForSeconds(1.8f);
            }
            yield return Fade(0f, 1f, 0.8f);
            if (_sleepingCat != null)
            {
                _sleepingCat.gameObject.SetActive(false);
                _cat.Visual.gameObject.SetActive(true);
                _cat.ShowShadow(true);
                _cat.transform.position = new Vector3(Img(700, 0).x, HomeFloor, 0f);
            }
            Progress.NextDay();
            Debug.Log($"[Chapter3] Slept. Day {Progress.D.day}");
            yield return DayCard();
            yield return Fade(1f, 0f, 0.8f);
            WakeMessage();
            SetExplore();
        }

        IEnumerator Go(Loc to, float catX)
        {
            _state = State.Busy;
            _cat.inputEnabled = false;
            HidePrompt();
            Sfx.Play("step", 0.5f);
            yield return Fade(0f, 1f, 0.3f);
            _cat.transform.position = new Vector3(catX, 0f, 0f);
            ShowLocation(to);
            if (to == Loc.Store && !Progress.D.parts.Contains("visited_store"))
            {
                yield return Fade(1f, 0f, 0.3f);
                _clerkTalk.Say("Bem-vindo à PeçaCerta! Tudo em 12x... com juros de 12%!", 3.2f);
                SetExplore();
                yield break;
            }
            yield return Fade(1f, 0f, 0.3f);
            SetExplore();
        }

        void OpenComputer()
        {
            _state = State.Busy;
            _cat.inputEnabled = false;
            HidePrompt();
            _computer.Open();
        }

        static readonly string[] ParrotLines =
        {
            "Leva com RGB! Tudo com RGB fica 30% mais rápido!",
            "Essa placa roda tudo no ultra! Inclusive o seu cartão de crédito!",
            "Peça boa é peça cara. Peça cara é peça boa. Lógica.",
            "Garantia? Claro! Garantia de que você vai voltar aqui.",
        };

        int _askedDay = -1;
        readonly HashSet<string> _askedToday = new HashSet<string>();

        // A vendor may ask for a favor first (once a day, until it is done).
        void OpenShop(bool store, Transform clerk)
        {
            _state = State.Busy;
            _cat.inputEnabled = false;
            HidePrompt();
            if (_askedDay != Progress.D.day) { _askedDay = Progress.D.day; _askedToday.Clear(); }
            var m = System.Array.Find(GameData.Missions, x => x.Id == (store ? "papagaio" : "tartaruga"));
            if (m != null && !Progress.D.missions.Contains(m.Id) && Progress.Tier >= m.MinTier && _askedToday.Add(m.Id))
            {
                Confirm.Show(_gameCanvas.transform, "Pedido de ajuda",
                    $"{m.Npc}: \"{m.Pitch}\"\n\nRecompensa: {m.RewardText}  ·  -{m.Puzzle.Energy} energia",
                    "Ajudar", "Agora não", () => StartMission(m), () => OpenShopList(store));
                return;
            }
            OpenShopList(store);
        }

        void StartMission(Mission m)
        {
            _computer.OpenMission(m, pay =>
            {
                Progress.Mark(Progress.D.missions, m.Id);
                if (m.Id == "tartaruga") Progress.D.freeCoffee = true;
                if (m.Id == "papagaio") Progress.D.partsDiscount = true;
                Progress.AddReputation(0.5f);
                Progress.Save();
                Toast($"{m.Npc}: \"{m.Thanks}\"", Palette.Success, 4.5f);
                Debug.Log($"[Chapter3] Mission {m.Id} done");
            });
        }

        static ShopItem[] Priced(ShopItem[] items, System.Func<ShopItem, ShopItem> change)
        {
            var list = new ShopItem[items.Length];
            for (int i = 0; i < items.Length; i++) list[i] = change(items[i]);
            return list;
        }

        void OpenSetupShop()
        {
            _state = State.Busy;
            _cat.inputEnabled = false;
            HidePrompt();
            _shop.TryBuy = item =>
            {
                if (Progress.D.setup.Contains(item.Id)) return "Já tem! Quer outro? Brincadeira. (Não é.)";
                if (!Progress.Spend(item.Price)) return $"Falta grana! Volta com R$ {item.Price}.";
                Progress.Mark(Progress.D.setup, item.Id);
                bool all = Progress.D.setup.Count >= GameData.Setup.Length;
                _shop.Say(all ? "Setup COMPLETO! Seu quarto agora é um estúdio de streamer!" : "Isso! Cada peça dessas traz seguidor pra sua live.");
                if (all) RefreshHomeArt();
                Debug.Log($"[Chapter3] Bought setup {item.Id}");
                return null;
            };
            _shop.Open("PeçaCerta · Setup de streamer (opcional)", "Papagaio: \"Vai fazer live? Com essa câmera de batata, não vai!\"",
                GameData.Setup, item => Progress.D.setup.Contains(item.Id));
        }

        // With every piece of streamer gear, the bedroom becomes the streamer room.
        void RefreshHomeArt()
        {
            if (streamerRoomArt == null || Progress.D.setup.Count < GameData.Setup.Length) return;
            var bg = _roots[Loc.Home].Find("Background");
            if (bg != null) bg.GetComponent<SpriteRenderer>().sprite = streamerRoomArt;
        }

        void OpenShopList(bool store)
        {
            if (store)
            {
                _shop.TryBuy = item =>
                {
                    if (Progress.D.parts.Contains(item.Id)) return "Você já tem essa! Quer duas? Brincadeira... ou não.";
                    if (!Progress.Spend(item.Price)) return $"Sem dinheiro? Aceito rim. Brincadeira! Volta com R$ {item.Price}.";
                    Progress.Mark(Progress.D.parts, item.Id);
                    _shop.Say(Progress.HasAllParts ? "Levou TUDO! Vou até fechar mais cedo hoje!" : ParrotLines[UnityEngine.Random.Range(0, ParrotLines.Length)]);
                    Debug.Log($"[Chapter3] Bought part {item.Id}");
                    return null;
                };
                if (FreelanceCareer.Active)
                {
                    var buy = _shop.TryBuy;
                    _shop.TryBuy = item =>
                    {
                        var why = buy(item);
                        if (why == null) _shop.Say($"Upgrade instalado! Agora seus freelas pagam x{FreelanceCareer.PayMultiplier():0.0#}.");
                        return why;
                    };
                }
                var parts = FreelanceCareer.Active
                    ? Priced(GameData.Parts, p => new ShopItem { Id = p.Id, Name = p.Name, Description = $"Upgrade: +{FreelanceCareer.PayPerPart * 100:0}% no pagamento dos freelas", Price = Progress.PartPrice(p), IsPart = p.IsPart })
                    : Progress.D.partsDiscount
                    ? Priced(GameData.Parts, p => new ShopItem { Id = p.Id, Name = p.Name, Description = p.Description + "  (-10% de amigo)", Price = Progress.PartPrice(p), IsPart = p.IsPart })
                    : GameData.Parts;
                _shop.Open("PeçaCerta · Peças de PC", "Papagaio: \"" + ParrotLines[UnityEngine.Random.Range(0, ParrotLines.Length)] + "\"",
                    parts, item => Progress.D.parts.Contains(item.Id));
            }
            else
            {
                _shop.TryBuy = item =>
                {
                    if (item.Id == "pato")
                    {
                        if (Progress.D.duck) return "Dona Tartaruga: \"Você já tem um pato, filho. Dois patos é muita conversa.\"";
                        if (!Progress.Spend(item.Price)) return "Dona Tartaruga: \"Fiado só amanhã. E amanhã nunca chega.\"";
                        Progress.D.duck = true;
                        Progress.Save();
                        _shop.Say("Dona Tartaruga: \"Um patinho? Pra conversar sobre código? ...Tá bom, quem sou eu pra julgar.\" (botão Pato no PeixeCode)");
                        return null;
                    }
                    if (item.Id == "energetico" && Progress.D.energyDrinkToday) return "Dona Tartaruga: \"Outro energético? Seu coração não aguenta, filho.\"";
                    if (Progress.D.energy >= Progress.MaxEnergy) return "Dona Tartaruga: \"Você tá cheio de energia! Vai trabalhar, menino.\"";
                    if (!Progress.Spend(item.Price)) return "Dona Tartaruga: \"Fiado só amanhã. E amanhã nunca chega.\"";
                    if (item.Id == "energetico") Progress.D.energyDrinkToday = true;
                    Progress.GainEnergy(item.Energy);
                    _shop.Say($"Dona Tartaruga: \"Toma, +{item.Energy} de energia. Mas dorme direito, hein?\"");
                    return null;
                };
                var groceries = Progress.D.freeCoffee
                    ? Priced(GameData.Groceries, g => g.Id == "cafe" ? new ShopItem { Id = g.Id, Name = g.Name, Description = "Por conta da casa!", Price = 0, Energy = g.Energy } : g)
                    : GameData.Groceries;
                _shop.Open("Mercadinho da Dona Tartaruga", "Dona Tartaruga: \"Oi, meu filho! Tá magrinho, hein. Come alguma coisa.\"",
                    groceries, item => (item.Id == "energetico" && Progress.D.energyDrinkToday) || (item.Id == "pato" && Progress.D.duck));
            }
        }

        IEnumerator Assemble()
        {
            _assembling = true;
            _state = State.Busy;
            _cat.inputEnabled = false;
            HidePrompt();
            yield return Cat("Hora da verdade. Não pode errar nenhum pino.", 2.4f);
            bool? result = null;
            AssemblyGame.BoardArt = pcInsideArt;
            AssemblyGame.PartArt.Clear();
            if (partArt != null)
                for (int i = 0; i < GameData.Parts.Length && i < partArt.Length; i++)
                    if (partArt[i] != null) AssemblyGame.PartArt[GameData.Parts[i].Id] = partArt[i];
            Minigame.Open<AssemblyGame>(_gameCanvas.transform, r => result = r);
            while (!result.HasValue) yield return null;
            if (!result.Value)
            {
                yield return Cat("Tenta de novo... com calma.", 2.2f);
                _assembling = false;
                SetExplore();
                yield break;
            }

            Debug.Log("[Chapter3] PC assembled!");
            _cat.SetHappy();
            _cat.Celebrate();
            Sfx.Play("fanfare", 0.5f);
            yield return Cat("ELE LIGOU!!! O PC LIGOU!!!", 2.6f);
            yield return Cat("Unity abriu em 3 segundos. Isso é... lindo.", 2.8f);
            _cat.SetPose(CatController.Pose.Angry, 3f);
            yield return Cat("Agora eu vou fazer meu jogo. E vou mostrar pro MUNDO.", 3f);
            yield return Cat("Vou fazer LIVE!", 2.2f);
            yield return Fade(0f, 1f, 1.2f);
            ShowEndCard();
        }

        void ShowEndCard()
        {
            var d = Progress.D;
            _fader.blocksRaycasts = true;
            ChapterEnd.Show(_fader.transform, 3, "PC novo montado. Agora não tem mais desculpa.", Palette.Glow, new[]
            {
                new ChapterEnd.Stat("Dias", d.day.ToString()),
                new ChapterEnd.Stat("Nível", GameData.TierNames[Progress.Tier]),
                new ChapterEnd.Stat("Freelas feitos", $"{d.puzzles.Count}/{GameData.Puzzles.Length}"),
                new ChapterEnd.Stat("Aulas", $"{d.lessons.Count}/{GameData.Lessons.Length}"),
                new ChapterEnd.Stat("Dinheiro que sobrou", $"R$ {d.money}"),
                new ChapterEnd.Stat("Peças compradas", $"{d.parts.Count}/{GameData.Parts.Length}"),
            }, "Hora de mostrar o jogo pro mundo. Ao vivo. Com uma IA ajudando. O que pode dar errado?",
            () =>
            {
                Confirm.Show(_fader.transform, "Jogar o Capítulo 3 de novo?", "Dinheiro, aulas, freelas e peças voltam do zero.", "Recomeçar", "Cancelar", () =>
                {
                    Progress.ResetAll();
                    SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
                });
            });
        }

        // ---------------- Helpers ----------------

        void SetExplore()
        {
            _state = State.Explore;
            _cat.inputEnabled = true;
            _touchRoot.gameObject.SetActive(_isTouch);
            UpdateObjective();
        }

        void HidePrompt()
        {
            _prompt.gameObject.SetActive(false);
            _touchRoot.gameObject.SetActive(false);
            if (_focused != null) _focused.SetFocused(false);
            _focused = null;
        }

        IEnumerator Cat(string text, float seconds = 0f)
        {
            if (seconds <= 0f) seconds = Mathf.Clamp(1.4f + text.Length * 0.045f, 2f, 4.6f);
            _catTalk.Say(text, seconds);
            float t = 0f;
            yield return null;
            while (t < seconds)
            {
                t += Time.deltaTime;
                if (t > 0.35f && SkipPressed()) break;
                yield return null;
            }
            _catTalk.Hide();
            yield return new WaitForSeconds(0.12f);
        }

        static bool SkipPressed() => Controls.SkipPressed();

        IEnumerator TitleCard(string small, string big, string tagline, float hold)
        {
            yield return ChapterCard.Opening(_fader.transform, ChapterCard.ChapterFrom(small), small, big, tagline, hold);
        }

        IEnumerator DayCard()
        {
            _fader.alpha = 1f;
            _fader.blocksRaycasts = true;
            var card = UIKit.Stretch(UIKit.Node("DayCard", _fader.transform));
            var a = UIKit.Label(card, $"DIA {Progress.D.day}", 110, Palette.Paper, TextAlignmentOptions.Center, FontStyles.Bold);
            UIKit.Place(a.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(1400, 140));
            var b = UIKit.Label(card, FreelanceCareer.Active ? $"R$ {Progress.D.money} na conta  ·  cargo {FreelanceCareer.RankName}" : $"R$ {Progress.D.money} na conta  ·  {Progress.D.parts.Count}/{GameData.Parts.Length} peças", 40, Palette.Glow);
            UIKit.Place(b.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -60), new Vector2(1400, 60));
            UIKit.Pop(a.rectTransform, 0.1f, 0.4f);
            Sfx.Play("tap", 0.5f);
            yield return new WaitForSeconds(1.6f);
            Destroy(card.gameObject);
            _fader.blocksRaycasts = false;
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
            foreach (var it in _things[_loc])
            {
                float dd = Mathf.Abs(it.transform.position.x - catX);
                if (dd < it.radius && dd < bestDist)
                {
                    best = it;
                    bestDist = dd;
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
    }
}
