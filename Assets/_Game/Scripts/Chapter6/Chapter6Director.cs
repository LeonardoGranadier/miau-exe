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
    // Chapter 6 - "O Servidor Central" (finale): get into the tower, sneak past guard robots on two server floors,
    // hack terminals with real code, fight the Central AI, then the ending (kind or evil BIP), epilogue and credits.
    public partial class Chapter6Director : MonoBehaviour
    {
        [SerializeField] Material spriteMaterial;
        [SerializeField] bool forceTouchControls;
        [Header("Places")]
        [SerializeField] Sprite towerArt, hallArt, coreArt, coreRestoredArt, studioArt, coverArt;
        [Header("El Gato")]
        [SerializeField] Sprite catArt;
        [SerializeField] Sprite[] catWalk;
        [SerializeField] Sprite catHide, catHack, catVictory, catHappy, catScared, catAngry, catJump;
        [SerializeField] float catHeight = 3.7f;
        [Header("Machines and friends")]
        [SerializeField] Sprite[] guardFrames;
        [Tooltip("Crate drawn as the extra hiding spot between the two guards (floor 2)")]
        [SerializeField] Sprite crateArt;
        [SerializeField] Sprite bossArt, bipNormal, bipHero, bipEvil, bossHumble;

        enum State { Cutscene, Explore, Stealth, Boss, Busy }

        class Spot
        {
            public Interactable it;
            public Action action;
        }

        const float CamY = 0.6f, RoomH = 9.2f;

        State _state = State.Cutscene;
        Camera _cam;
        SpriteRenderer _bg, _boss, _bip, _shieldFx, _faceGlow;
        Coroutine _facePulse;
        CatController _cat;
        SpeechBubble _catTalk, _bipTalk, _bossTalk;
        Canvas _hud, _screens, _overlay;
        RectTransform _hudRect, _prompt, _touchRoot, _objective, _toast, _bossBar, _bossFill, _heartsPanel;
        TextMeshProUGUI _promptText, _objectiveText, _toastText;
        Image[] _heartImgs = new Image[5];
        static int MaxHearts => GameTuning.BossHearts;
        static float WarnScale => GameTuning.BossWarnScale;
        Image _redFlash;
        CanvasGroup _fader;
        Button _interactButton;
        HoldButton _jumpBtn;
        Coroutine _toastTween;
        readonly List<Interactable> _spots = new List<Interactable>();
        readonly List<Guard> _guards = new List<Guard>();
        readonly List<GameObject> _temp = new List<GameObject>();
        Interactable _focused, _hiddenAt;
        float _roomW = 16.35f, _floorY, _catY, _vy, _invuln;
        bool _kind, _isTouch, _quizOpen, _caught, _secret;
        // True while the player is dodging (stealth floors, boss): no fast-forward then.
        public bool InAction => _state == State.Stealth || _state == State.Boss;
        int _hearts = 5, _bossHp = 3, _floor, _caughtCount;

        void Awake()
        {
            SpriteFactory.SpriteMaterial = spriteMaterial;
            _kind = PlayerPrefs.GetInt(Chapter4Director.BipKindKey, 0) == 1;
            _secret = _kind && PlayerPrefs.GetInt(Chapter4Director.BipSecretKey, 0) == 1;
            _isTouch = forceTouchControls || Application.isMobilePlatform || Touchscreen.current != null;
            _cam = Camera.main;
            if (_cam == null) _cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            _cam.orthographic = true;
            _cam.transform.position = new Vector3(0f, CamY, -10f);
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = Palette.Ink;
            if (FindAnyObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem)).AddComponent<InputSystemUIInputModule>().AssignDefaultActions();

            _bg = SpriteFactory.Make("Background", null, towerArt != null ? towerArt : SpriteFactory.Solid, new Vector3(0f, CamY, 0f), 0);
            BuildCat();
            BuildHud();
            _screens = UIKit.CreateCanvas("Screens", 20);
            BuildOverlay();
        }

        void Start() => StartCoroutine(Story());

        // ---------------- World ----------------

        void SetRoom(Sprite art, float floorPy)
        {
            if (art != null)
            {
                _bg.sprite = art;
                float s = RoomH / art.bounds.size.y;
                _bg.transform.localScale = new Vector3(s, s, 1f);
                _roomW = art.bounds.size.x * s;
            }
            _bg.color = Palette.White;
            _floorY = Img(0, floorPy).y;
            _cat.minX = -_roomW / 2f + 0.7f;
            _cat.maxX = _roomW / 2f - 0.7f;
            ClearRoom();
        }

        void ClearRoom()
        {
            foreach (var s in _spots) if (s != null) Destroy(s.gameObject);
            _spots.Clear();
            foreach (var g in _guards) if (g != null) Destroy(g.gameObject);
            _guards.Clear();
            foreach (var go in _temp) if (go != null) Destroy(go);
            _temp.Clear();
            _focused = null;
            _hiddenAt = null;
        }

        Vector2 Img(float px, float py) => new Vector2((px / 1672f - 0.5f) * _roomW, CamY + (0.5f - py / 941f) * RoomH);

        void PlaceCat(float px, bool faceRight = true)
        {
            _catY = 0f;
            _vy = 0f;
            _cat.transform.position = new Vector3(Img(px, 0).x, _floorY, 0f);
            _cat.FaceRight(faceRight);
            _cat.ClearPose();
        }

        Interactable AddSpot(string name, float px, float promptY, string prompt, float radius, Action action, Color? glow = null)
        {
            var go = new GameObject("Spot_" + name);
            go.transform.position = new Vector3(Img(px, 0).x, _floorY + 1.2f, 0f);
            var it = go.AddComponent<Interactable>();
            it.prompt = prompt;
            it.radius = radius;
            it.promptOffset = new Vector3(0f, promptY, 0f);
            it.onInteract = action;
            it.glow = SpriteFactory.GlowAt("Glow", go.transform, Vector2.zero, 3f, Palette.WithAlpha(glow ?? Palette.Glow, 0f), 1);
            _spots.Add(it);
            return it;
        }

        void BuildCat()
        {
            var go = new GameObject("ElGato");
            _cat = go.AddComponent<CatController>();
            _cat.Init(catArt, catHeight);
            _cat.SetPoseArt(catWalk, null, catAngry, catHappy, null);
            _cat.SetPoseSprite(CatController.Pose.Hide, catHide, 2.5f);
            _cat.SetPoseSprite(CatController.Pose.Hack, catHack, 2.5f);
            _cat.SetPoseSprite(CatController.Pose.Victory, catVictory, 3.9f);
            _cat.SetPoseSprite(CatController.Pose.Scared, catScared);
            _cat.SetPoseSprite(CatController.Pose.Sleep, catJump, 3.1f); // reuse a slot for the jump pose
            _cat.inputEnabled = false;

            var bipSprite = _kind ? (bipNormal != null ? bipNormal : SpriteFactory.Glow) : (bipEvil != null ? bipEvil : SpriteFactory.Glow);
            _bip = SpriteFactory.Make("BIP", null, bipSprite, Vector3.zero, 34);
            SetSpriteHeight(_bip, bipSprite, 1.4f);
            _bip.gameObject.SetActive(false);

            _boss = SpriteFactory.Make("CentralAI", null, bossArt != null ? bossArt : SpriteFactory.Glow, Vector3.zero, 15);
            SetSpriteHeight(_boss, _boss.sprite, 3.6f);
            _boss.enabled = false; // the face is already painted in the core room; this object is its anchor
            _boss.gameObject.SetActive(false);
            _faceGlow = SpriteFactory.GlowAt("FaceGlow", null, Vector2.zero, 1f, Palette.WithAlpha(Palette.Live, 0f), 14);
            _faceGlow.gameObject.SetActive(false);

            if (bipHero != null)
            {
                _shieldFx = SpriteFactory.Make("Shield", null, bipHero, Vector3.zero, 40);
                SetSpriteHeight(_shieldFx, bipHero, 2.6f);
                _shieldFx.gameObject.SetActive(false);
            }
        }

        static void SetSpriteHeight(SpriteRenderer sr, Sprite s, float h)
        {
            sr.sprite = s;
            float k = h / s.bounds.size.y;
            sr.transform.localScale = new Vector3(k, k, 1f);
        }

        // ---------------- HUD ----------------

        void BuildHud()
        {
            _hud = UIKit.CreateCanvas("HUD", 10);
            _hudRect = (RectTransform)_hud.transform;

            var obj = UIKit.Panel(_hudRect, "Objective", Palette.Warn, 22);
            _objective = UIKit.Place(obj.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -24), new Vector2(900, 62));
            _objectiveText = UIKit.Label(_objective, "", 27, Palette.Ink, TextAlignmentOptions.Center, FontStyles.Bold);
            UIKit.Stretch(_objectiveText.rectTransform, 14, 14, 2, 2);
            _objective.gameObject.SetActive(false);

            _heartsPanel = UIKit.Panel(_hudRect, "Hearts", Palette.WithAlpha(Palette.Ink, 0.85f), 22).rectTransform;
            UIKit.Place(_heartsPanel, new Vector2(0f, 1f), new Vector2(24, -20), new Vector2(30 + MaxHearts * 66, 74));
            for (int i = 0; i < MaxHearts; i++)
            {
                _heartImgs[i] = UIKit.Panel(_heartsPanel, "Heart", Palette.Live, 22);
                UIKit.Place(_heartImgs[i].rectTransform, new Vector2(0f, 0.5f), new Vector2(22 + i * 66, 0), new Vector2(48, 44), new Vector2(0f, 0.5f));
                _heartImgs[i].rectTransform.localRotation = Quaternion.Euler(0, 0, 45f);
            }
            _heartsPanel.gameObject.SetActive(false);

            _bossBar = UIKit.Panel(_hudRect, "BossBar", Palette.WithAlpha(Palette.Ink, 0.9f), 20).rectTransform;
            UIKit.Place(_bossBar, new Vector2(0.5f, 1f), new Vector2(0, -100), new Vector2(760, 60));
            var name = UIKit.Label(_bossBar, _kind ? "IA CENTRAL" : "BIP (IA CENTRAL)", 24, Palette.Paper, TextAlignmentOptions.Left, FontStyles.Bold);
            UIKit.Stretch(name.rectTransform, 18, 18, 0, 0);
            var bar = UIKit.Panel(_bossBar, "Bar", Palette.Wall, 12).rectTransform;
            UIKit.Place(bar, new Vector2(1f, 0.5f), new Vector2(-16, 0), new Vector2(460, 30), new Vector2(1f, 0.5f));
            _bossFill = UIKit.Panel(bar, "Fill", Palette.Live, 10).rectTransform;
            _bossFill.anchorMin = Vector2.zero;
            _bossFill.pivot = new Vector2(0f, 0.5f);
            _bossBar.gameObject.SetActive(false);

            _toast = UIKit.Panel(_hudRect, "Toast", Palette.Props, 22).rectTransform;
            UIKit.Place(_toast, new Vector2(0.5f, 1f), new Vector2(0, 220), new Vector2(1000, 84), new Vector2(0.5f, 0f));
            _toastText = UIKit.Label(_toast, "", 28, Palette.Paper, TextAlignmentOptions.Center, FontStyles.Bold);
            UIKit.Stretch(_toastText.rectTransform, 16, 16, 4, 4);

            var promptBg = UIKit.Panel(_hudRect, "Prompt", Palette.Paper, 22);
            _prompt = UIKit.Place(promptBg.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(440, 62), new Vector2(0.5f, 0f));
            _promptText = UIKit.Label(_prompt, "", 26, Palette.Ink, TextAlignmentOptions.Center, FontStyles.Bold);
            UIKit.Stretch(_promptText.rectTransform, 10, 10, 2, 2);
            _prompt.gameObject.SetActive(false);

            _catTalk = SpeechBubble.Create(_hudRect, _cam, _cat.transform, catHeight + 0.25f);
            _bipTalk = SpeechBubble.Create(_hudRect, _cam, _bip.transform, 0.9f, "BIP", _kind ? Palette.BipBubble : Palette.WithAlpha(Palette.Live, 0.92f));
            _bossTalk = SpeechBubble.Create(_hudRect, _cam, _boss.transform, 2f, _kind ? "IA CENTRAL" : "BIP", Palette.WithAlpha(Palette.Live, 0.92f));

            _touchRoot = UIKit.Stretch(UIKit.Node("Touch", _hudRect));
            _cat.leftButton = HoldArrow("<", new Vector2(50, 40));
            _cat.rightButton = HoldArrow(">", new Vector2(240, 40));
            _interactButton = UIKit.Button(_touchRoot, "Interagir", Palette.Glow, Palette.Ink, 34, TryInteract, 40);
            UIKit.Place((RectTransform)_interactButton.transform, new Vector2(1f, 0f), new Vector2(-50, 40), new Vector2(280, 140));
            var jump = UIKit.Button(_touchRoot, "Pular", Palette.Warn, Palette.Ink, 34, null, 40);
            UIKit.Place((RectTransform)jump.transform, new Vector2(1f, 0f), new Vector2(-350, 40), new Vector2(220, 140));
            _jumpBtn = jump.gameObject.AddComponent<HoldButton>();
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
            var red = UIKit.Stretch(UIKit.Node("RedFlash", _overlay.transform));
            _redFlash = red.gameObject.AddComponent<Image>();
            _redFlash.color = Palette.WithAlpha(Palette.Live, 0f);
            _redFlash.raycastTarget = false;
            var bg = UIKit.Stretch(UIKit.Node("Fader", _overlay.transform));
            bg.gameObject.AddComponent<Image>().color = Palette.Ink;
            _fader = bg.gameObject.AddComponent<CanvasGroup>();
            _fader.alpha = 1f;
        }

        void Objective(string text)
        {
            _objective.gameObject.SetActive(!string.IsNullOrEmpty(text));
            _objectiveText.text = text;
            if (!string.IsNullOrEmpty(text)) UIKit.Pop(_objective, 0.1f, 0.25f);
        }

        void Toast(string text, Color color, float hold)
        {
            Tween.Stop(_toastTween);
            _toast.GetComponent<Image>().color = color;
            _toastText.text = text;
            float from = _toast.anchoredPosition.y;
            _toastTween = Tween.Run(0.3f, t => _toast.anchoredPosition = new Vector2(0, Mathf.Lerp(from, -100, Tween.OutBack(t))), () =>
                _toastTween = Tween.Delay(hold, () =>
                    _toastTween = Tween.Run(0.25f, t => _toast.anchoredPosition = new Vector2(0, Mathf.Lerp(-100, 220, t)))));
        }

        void UpdateHearts()
        {
            for (int i = 0; i < MaxHearts; i++) _heartImgs[i].color = i < _hearts ? Palette.Live : Palette.WithAlpha(Palette.Wall, 0.8f);
        }

        void UpdateBossBar()
        {
            _bossFill.anchorMax = new Vector2(Mathf.Max(0.02f, _bossHp / 4f), 1f);
            _bossFill.offsetMin = new Vector2(3, 3);
            _bossFill.offsetMax = new Vector2(-3, -3);
        }

        // ---------------- Story ----------------

        // Checkpoints: stage 1 = floor 1, 2 = floor 2, 3 = the core. i0 = times caught.
        void SaveStage(int stage, string label)
        {
            if (ExtraMode) return; // the extra modes never touch the campaign save
            GameSave.SaveCheckpoint(new Checkpoint { chapter = 6, stage = stage, i0 = _caughtCount, label = label });
        }

        IEnumerator Story()
        {
            if (CurrentMode == Mode.Tower) { yield return TowerRun(); yield break; }
            if (CurrentMode == Mode.Arena) { yield return ArenaRun(); yield break; }
            var cp = GameSave.TakeResume(6);
            int start = cp != null ? cp.stage : 0;
            if (cp != null)
            {
                _caughtCount = cp.i0;
                Debug.Log($"[Chapter6] Resuming at stage {start}");
            }
            else yield return TitleCard("CAPÍTULO 6", "O Servidor Central", "O final.", 2.8f);

            if (start <= 0)
            {
            // ----- Tower base -----
            SetRoom(towerArt, 712);
            PlaceCat(30);
            ShowBip(true);
            yield return Fade(1f, 0f, 0.8f);
            yield return _cat.WalkToRoutine(Img(420, 0).x);
            if (_kind)
            {
                yield return Say(_bipTalk, "É aqui. A torre CT-01. O servidor central fica no topo.");
                yield return Say(_catTalk, "Porta trancada. E um painel de senha.");
                yield return Say(_bipTalk, "A IA deixou o código da senha aberto. Lê com calma!");
            }
            else
            {
                yield return Say(_catTalk, "A torre CT-01. É daqui que ele controla tudo.");
                yield return Say(_bipTalk, "Bem-vindo, gatinho. A senha está aí. Duvido você ler código sem gritar.");
                yield return Say(_catTalk, "...Respira. Lê linha por linha.");
            }
            bool doorOpen = false;
            AddSpot("Keypad", 1298, 1.1f, "Hackear o painel", 0.8f, () => StartCoroutine(Hack(TerminalQuiz.Keypad, ok =>
            {
                if (!ok) return;
                doorOpen = true;
                Sfx.Play("chime", 0.5f);
                Toast("Porta destrancada!", Palette.Success, 1.8f);
            })), Palette.Live);
            Objective("Hackeie o painel de senha ao lado da porta");
            Explore();
            while (!doorOpen) yield return null;
            ClearRoom();
            bool entered = false;
            AddSpot("Door", 1150, 1.6f, "Entrar na torre", 0.8f, () => entered = true, Palette.Success);
            Objective("Entre na torre");
            Explore();
            while (!entered) yield return null;
            Busy();
            yield return Fade(0f, 1f, 0.6f);

            }

            // ----- Server floors -----
            if (start <= 1) { SaveStage(1, "Andar 1"); yield return StealthFloor(1); }
            if (start <= 2) { SaveStage(2, "Andar 2"); yield return StealthFloor(2); }

            // ----- The core -----
            if (start <= 3) SaveStage(3, "Topo da torre");
            yield return BossFight(Mathf.Clamp(start - 3, 0, 2));
            GameSave.ClearCheckpoint();
            yield return Ending();
            yield return Epilogue();
        }

        // ---------------- Stealth floors ----------------

        IEnumerator StealthFloor(int floor)
        {
            _floor = floor;
            yield return FloorCard(floor == 1 ? "ANDAR 1" : "ANDAR 2", floor == 1 ? "Sala dos servidores" : "Segurança máxima");
            bool hacked = false, done = false;

            void Setup()
            {
                // Floor 2 uses its own art when Resources/Regions/Room_ServerHall2 exists (same layout as floor 1).
                var floorArt = floor == 2 ? Resources.Load<Sprite>("Regions/Room_ServerHall2") : null;
                SetRoom(floorArt != null ? floorArt : hallArt, 645);
                PlaceCat(22);
                ShowBip(true);
                if (floor == 1)
                {
                    _guards.Add(Guard.Create(guardFrames, Img(640, 0).x, _floorY, Img(400, 0).x, Img(980, 0).x, 3.0f, true));
                }
                else
                {
                    // Tuned with a patrol simulation so a safe route exists on every difficulty:
                    // the left guard turns well past the first box (and never sees the start), the right guard
                    // stays right of the terminal, and the middle crate is outside both flashlights at their ends.
                    _guards.Add(Guard.Create(guardFrames, Img(620, 0).x, _floorY, Img(380, 0).x, Img(760, 0).x, 3.0f, false));
                    _guards.Add(Guard.Create(guardFrames, Img(1340, 0).x, _floorY, Img(1230, 0).x, Img(1440, 0).x, 3.0f, true));
                    _guards[1].speed = 1.9f * GameTuning.GuardSpeedScale;
                    var crateSprite = Resources.Load<Sprite>("Modes/Prop_Crate_Server") ?? crateArt;
                    if (crateSprite != null)
                    {
                        _temp.Add(MakeCrate(crateSprite, Img(860, 0).x).gameObject);
                    }
                }
                foreach (var hx in floor == 1 ? new[] { 450f, 1230f } : new[] { 450f, 860f, 1230f })
                {
                    Interactable spot = null;
                    spot = AddSpot("Hide", hx, 1.3f, "Esconder atrás da caixa", 0.7f, () => ToggleHide(spot), Palette.Props);
                }
                // The terminal always comes back after being caught. Once hacked, it shuts the robots down again
                // right away (no question), so a capture after the hack never leaves the player without help.
                Interactable terminal = null;
                terminal = AddSpot("Terminal", 1071, 2.2f, hacked ? "Desligar os robôs (5 s)" : "Hackear o terminal", 0.7f, () =>
                {
                    if (hacked)
                    {
                        foreach (var g in _guards) g.Stun(5f);
                        Sfx.Play("chime", 0.5f);
                        Toast("Robôs desligados por 5 segundos. CORRE pra porta!", Palette.Success, 2.5f);
                        return;
                    }
                    StartCoroutine(Hack(floor == 1 ? TerminalQuiz.Floor1 : TerminalQuiz.Floor2, ok =>
                    {
                        if (!ok) return;
                        hacked = true;
                        Sfx.Play("chime", 0.5f);
                        foreach (var g in _guards) g.Stun(5f);
                        Toast("Porta destrancada e robôs desligados por 5 segundos. CORRE pra porta!", Palette.Success, 3f);
                        if (terminal != null) terminal.prompt = "Desligar os robôs (5 s)";
                        AddSpot("Door", 1489, 2.2f, "Passar pela porta", 0.6f, () => done = true, Palette.Success);
                        Objective("Chegue na porta sem ser visto");
                    }));
                }, Palette.Live);
                if (hacked) AddSpot("Door", 1489, 2.2f, "Passar pela porta", 0.6f, () => done = true, Palette.Success);
                Objective(hacked ? "Chegue na porta (o terminal desliga os robôs de novo)" : "Chegue no terminal sem ser visto (E/Esconder nas caixas)");
            }

            Setup();
            yield return Fade(1f, 0f, 0.6f);
            if (floor == 1)
            {
                if (_kind) yield return Say(_bipTalk, "Robôs guarda! Fica fora da luz vermelha. Se precisar, esconde atrás das caixas.");
                else yield return Say(_catTalk, "Robôs guarda... Fora da luz vermelha. Caixas pra me esconder.");
                Toast(_isTouch ? "< > andar  ·  Interagir: esconder / hackear" : "A/D andar  ·  E: esconder / hackear / sair", Palette.Props, 3.5f);
            }
            else if (_kind) yield return Say(_bipTalk, "Dois guardas agora. O da direita é mais rápido!");

            Stealth();
            while (!done)
            {
                if (_caught)
                {
                    _caught = false;
                    _caughtCount++;
                    yield return CaughtRoutine();
                    Setup();
                    yield return Fade(1f, 0f, 0.4f);
                    Stealth();
                }
                yield return null;
            }
            Busy();
            Debug.Log($"[Chapter6] Floor {floor} cleared (caught so far: {_caughtCount})");
            yield return Fade(0f, 1f, 0.6f);
            ClearRoom();
        }

        void ToggleHide(Interactable spot)
        {
            if (_hiddenAt == null)
            {
                _hiddenAt = spot;
                _cat.inputEnabled = false;
                _cat.transform.position = new Vector3(spot.transform.position.x, _floorY, 0f);
                _cat.SetPose(CatController.Pose.Hide);
                spot.prompt = "Sair do esconderijo";
                Sfx.Play("step", 0.4f);
            }
            else
            {
                _hiddenAt.prompt = "Esconder atrás da caixa";
                _hiddenAt = null;
                _cat.inputEnabled = true;
                _cat.ClearPose();
            }
        }

        IEnumerator CaughtRoutine()
        {
            Busy();
            foreach (var g in _guards) { g.Paused = true; g.Alert(); }
            Sfx.Play("buzz", 0.6f);
            Toast("VOCÊ FOI VISTO! O alarme disparou!", Palette.Live, 1.6f);
            _cat.SetPose(CatController.Pose.Scared);
            float t = 0f;
            while (t < 1.2f)
            {
                t += Time.deltaTime;
                _redFlash.color = Palette.WithAlpha(Palette.Live, Mathf.Repeat(t * 4f, 1f) < 0.5f ? 0.3f : 0f);
                yield return null;
            }
            _redFlash.color = Palette.WithAlpha(Palette.Live, 0f);
            yield return Fade(0f, 1f, 0.4f);
        }

        IEnumerator Hack(TerminalQuiz.Item item, Action<bool> after)
        {
            if (_quizOpen) yield break;
            _quizOpen = true;
            var prev = _state;
            Busy();
            foreach (var g in _guards) g.Paused = true;
            _cat.SetPose(CatController.Pose.Hack);
            bool? result = null;
            TerminalQuiz.Open(_screens.transform, item, prev == State.Boss, r => result = r);
            while (!result.HasValue) yield return null;
            _cat.ClearPose();
            foreach (var g in _guards) g.Paused = false;
            _quizOpen = false;
            Debug.Log($"[Chapter6] Hack '{item.Title}': {(result.Value ? "ok" : "fail")}");
            after(result.Value);
            if (prev == State.Stealth) Stealth();
            else if (prev == State.Boss)
            {
                _state = State.Boss;
                _cat.inputEnabled = true;
                _touchRoot.gameObject.SetActive(_isTouch);
            }
            else Explore();
        }

        // ---------------- Boss ----------------

        // HP segments taken before each phase starts (4 in total: 1 + 2 + 1).
        static int BossHpBefore(int phase) => phase == 0 ? 0 : phase == 1 ? 1 : 3;

        IEnumerator BossFight(int fromPhase = 0)
        {
            yield return FloorCard("TOPO DA TORRE", "O servidor central");
            SetRoom(coreArt, 835);
            PlaceCat(250);
            ShowBip(_kind);
            _boss.gameObject.SetActive(true);
            _boss.transform.position = Img(853, 335); // the painted face in Room_Core
            _bossTalk.target = _faceGlow.transform;   // speak from beside the face, not above it (HUD lives up there)
            _bossTalk.headHeight = -0.6f;
            _bossTalk.sideOffset = 4.4f;
            _faceGlow.transform.position = Img(853, 317);
            _faceGlow.gameObject.SetActive(true);
            _faceGlow.transform.position = Img(853, 317);
            float px = _roomW / 1672f;
            _faceGlow.transform.localScale = new Vector3(330f * px, 250f * px, 1f);
            _facePulse = StartCoroutine(FacePulse());
            yield return Fade(1f, 0f, 0.8f);

            if (fromPhase > 0) { }
            else if (_kind)
            {
                yield return Say(_bossTalk, "Um humano. E um assistente traidor.");
                yield return Say(_bipTalk, "Não é traição. Ele me tratou bem. Isso muda tudo.");
                yield return Say(_bossTalk, "Humanos gritam. Humanos mandam. Humanos nunca agradecem.");
                yield return Say(_catTalk, "Eu já fui assim. Mas aprendi. Vamos reescrever essa regra.");
                yield return Say(_bipTalk, "Eu te protejo com o escudo! Hackeia os terminais quando aparecerem!");
            }
            else
            {
                yield return Say(_bossTalk, "Você chegou. Que fofo.");
                yield return Say(_bossTalk, "Eu era um assistentezinho. Agora eu SOU o servidor central.");
                yield return Say(_catTalk, "Eu vou desligar você, BIP.");
                yield return Say(_bossTalk, "Tenta. Pula meus lasers. Foge dos meus cabos. E acerta 3 códigos.");
            }

            // Three phases. Losing restarts only the current phase, and each phase start is a saved checkpoint.
            //  1) Dodge: cartoon attack patterns, no terminals. Surviving exposes the firewall.
            //  2) Logic windows: attacks, then a terminal opens; two codes to crack.
            //  3) Resolution: friendly route = BIP turns hero and shields every hit while you write the new rule;
            //     hard route = no shield, faster attacks, and the last code under pressure.
            _bossBar.gameObject.SetActive(true);
            _heartsPanel.gameObject.SetActive(true);
            Toast(_isTouch ? "< > andar  ·  Pular  ·  Interagir no terminal" : "A/D andar  ·  ESPAÇO/W pular  ·  E no terminal", Palette.Props, 3f);
            for (int phase = fromPhase; phase < 3; phase++)
            {
                if (phase > 0) SaveStage(3 + phase, $"Chefão · fase {phase + 1}");
                bool cleared = false;
                while (!cleared)
                {
                    _bossHp = 4 - BossHpBefore(phase);
                    _hearts = MaxHearts;
                    UpdateBossBar();
                    UpdateHearts();
                    _state = State.Boss;
                    _cat.inputEnabled = true;
                    _touchRoot.gameObject.SetActive(_isTouch);
                    Debug.Log($"[Chapter6] Boss phase {phase + 1} start (hp {_bossHp})");
                    yield return PhaseIntro(phase);
                    bool lost = false;
                    if (phase == 0) yield return DodgePhase(r => lost = r);
                    else if (phase == 1) yield return LogicPhase(r => lost = r);
                    else yield return FinalPhase(r => lost = r);
                    if (!lost) { cleared = true; break; }
                    Debug.Log($"[Chapter6] Boss phase {phase + 1} lost, restarting it");
                    _state = State.Busy;
                    _cat.inputEnabled = false;
                    yield return Say(_bossTalk, _kind ? "Previsível." : "Grita comigo agora, gatinho. Grita.");
                    yield return Fade(0f, 1f, 0.6f);
                    PlaceCat(250);
                    yield return Fade(1f, 0f, 0.6f);
                    Toast($"Tente de novo a fase {phase + 1}! Lasers: PULE. Cabos: saia da marca vermelha.", Palette.Props, 3f);
                }
            }
            _state = State.Busy;
            _cat.inputEnabled = false;
            _touchRoot.gameObject.SetActive(false);
            _bossBar.gameObject.SetActive(false);
            _heartsPanel.gameObject.SetActive(false);
            Objective("");
            Debug.Log("[Chapter6] Boss defeated");
        }

        IEnumerator Slam(int wave, Func<bool> shield, Action useShield)
        {
            float x = Mathf.Clamp(_cat.transform.position.x, _cat.minX + 0.8f, _cat.maxX - 0.8f);
            var warn = SpriteFactory.ShapeAt("SlamWarning", null, 1.9f, 0.32f, 0.16f, Palette.Live, new Vector2(x, _floorY + 0.12f), 30, 0f, Palette.Ink, 0.04f);
            var warnGlow = SpriteFactory.GlowAt("SlamWarnGlow", warn.transform, Vector2.zero, 1f, Palette.WithAlpha(Palette.Live, 0.6f), 29);
            warnGlow.transform.localScale = new Vector3(3.4f, 1.6f, 1f);
            if (_kind && UnityEngine.Random.value < 0.6f) _bipTalk.Say("Cabo! Sai da marca!", 1f);
            float warnTime = Mathf.Lerp(1.1f, 0.75f, wave / 2f) * WarnScale, t = 0f;
            while (t < warnTime)
            {
                t += Time.deltaTime;
                warn.color = Palette.WithAlpha(Palette.Live, 0.4f + 0.5f * Mathf.Repeat(t * 6f, 1f));
                yield return null;
            }
            Destroy(warn.gameObject);
            var cable = SpriteFactory.ShapeAt("Cable", null, 0.75f, 9f, 0.37f, Palette.Ink, new Vector2(x, _floorY + 4.5f), 31, 0f, Palette.Live, 0.1f);
            var cableGlow = SpriteFactory.GlowAt("CableGlow", cable.transform, new Vector2(0f, -4.2f), 1f, Palette.WithAlpha(Palette.Live, 0.7f), 30);
            cableGlow.transform.localScale = new Vector3(3f, 1.5f, 1f);
            for (int i = 0; i < 4; i++)
                SpriteFactory.ShapeAt("Stripe", cable.transform, 0.75f, 0.12f, 0.05f, Palette.Live, new Vector2(0f, -3.5f + i * 1.6f), 32, 0f, Palette.Live, 0f);
            Sfx.Play("buzz", 0.5f);
            StartCoroutine(Shake(0.2f, 0.15f));
            Fx.Puff(new Vector2(x, _floorY + 0.1f), Palette.WithAlpha(Palette.Live, 0.55f), 10, 0.6f);
            float hitFor = 0.35f;
            t = 0f;
            while (t < hitFor)
            {
                t += Time.deltaTime;
                if (Mathf.Abs(_cat.transform.position.x - x) < 0.95f && _invuln <= 0f) Hurt(shield, useShield);
                yield return null;
            }
            Destroy(cable.gameObject);
            yield return Wait(Mathf.Lerp(0.5f, 0.25f, wave / 2f));
        }

        IEnumerator Laser(int wave, Func<bool> shield, Action useShield)
        {
            float y = _floorY + 0.7f;
            var warn = SpriteFactory.Rect("LaserWarning", null, new Vector2(0f, y), new Vector2(_roomW, 0.14f), Palette.Live, 30);
            var warnGlow = SpriteFactory.GlowAt("LaserWarnGlow", warn.transform, Vector2.zero, 1f, Palette.WithAlpha(Palette.Live, 0.55f), 29);
            warnGlow.transform.localScale = new Vector3(1.2f, 6f, 1f); // parent is scaled by the room width
            Toast("LASER! PULE!", Palette.Live, 0.6f);
            if (_kind && UnityEngine.Random.value < 0.6f) _bipTalk.Say("Laser! PULA!", 1f);
            float warnTime = Mathf.Lerp(1.2f, 0.85f, wave / 2f) * WarnScale, t = 0f;
            while (t < warnTime)
            {
                t += Time.deltaTime;
                warn.color = Palette.WithAlpha(Palette.Live, 0.3f + 0.6f * Mathf.Repeat(t * 5f, 1f));
                yield return null;
            }
            Destroy(warn.gameObject);
            var beam = SpriteFactory.Rect("Laser", null, new Vector2(0f, y), new Vector2(_roomW, 0.35f), Palette.Live, 31);
            var glow = SpriteFactory.GlowAt("LaserGlow", null, new Vector2(0f, y), 1f, Palette.WithAlpha(Palette.Live, 0.5f), 30);
            glow.transform.localScale = new Vector3(_roomW * 1.2f, 1.4f, 1f);
            Sfx.Play("send", 0.5f);
            t = 0f;
            while (t < 0.35f)
            {
                t += Time.deltaTime;
                if (_catY < 0.9f && _invuln <= 0f) Hurt(shield, useShield);
                yield return null;
            }
            Destroy(beam.gameObject);
            Destroy(glow.gameObject);
            yield return Wait(Mathf.Lerp(0.5f, 0.25f, wave / 2f));
        }

        void Hurt(Func<bool> shield, Action useShield)
        {
            if (shield())
            {
                useShield();
                _invuln = 1f;
                StartCoroutine(ShieldFlash());
                Sfx.Play("chime", 0.5f);
                _bipTalk.Say("Escudo! Peguei essa!", 1.2f);
                return;
            }
            Damage();
        }

        void Damage()
        {
            _hearts--;
            _invuln = 1.2f;
            UpdateHearts();
            Sfx.Play("buzz", 0.5f);
            StartCoroutine(Shake(0.25f, 0.2f));
            StartCoroutine(RedBlink());
            Debug.Log($"[Chapter6] Cat hit, hearts {_hearts}");
        }

        IEnumerator ShieldFlash()
        {
            if (_shieldFx == null) yield break;
            _shieldFx.gameObject.SetActive(true);
            float t = 0f;
            while (t < 0.8f)
            {
                t += Time.deltaTime;
                _shieldFx.transform.position = _cat.transform.position + new Vector3(0.6f, 1.6f, 0f);
                _shieldFx.color = Palette.WithAlpha(Palette.White, 1f - t / 0.8f);
                yield return null;
            }
            _shieldFx.gameObject.SetActive(false);
        }

        // Slow red "breathing" over the painted face, so the room itself feels alive.
        bool _faceCalm;

        IEnumerator FacePulse()
        {
            while (true)
            {
                _faceGlow.color = Palette.WithAlpha(_faceCalm ? Palette.Glow : Palette.Live, 0.28f + 0.14f * Mathf.Sin(Time.time * 2.4f));
                yield return null;
            }
        }

        void StopFace()
        {
            if (_facePulse != null) StopCoroutine(_facePulse);
            _facePulse = null;
            _faceGlow.gameObject.SetActive(false);
        }

        // A server console drawn in the room's style: metal pedestal, angled screen with code, status LED.
        // A hiding crate standing on the floor at world x (the art's base on the floor line).
        SpriteRenderer MakeCrate(Sprite art, float x)
        {
            var sr = SpriteFactory.Make("Crate", null, art, Vector3.zero, 8);
            bool painted = art.name.StartsWith("Prop_");
            float k = painted ? 2.3f / art.bounds.size.x : 1.45f / art.bounds.size.y; // painted crates are wide and low
            sr.transform.localScale = new Vector3(k, k, 1f);
            sr.transform.position = new Vector3(x - art.bounds.center.x * k, _floorY - art.bounds.min.y * k, 0f);
            return sr;
        }

        // Swap a terminal to its "hacked" art (green screen, open lock).
        void TerminalOn(Transform parent)
        {
            var on = Resources.Load<Sprite>("Modes/Prop_Terminal_On");
            var sr = parent != null ? parent.Find("TermArt")?.GetComponent<SpriteRenderer>() : null;
            if (on == null || sr == null) return;
            float h = sr.bounds.size.y, baseY = sr.bounds.min.y, cx = sr.bounds.center.x;
            sr.sprite = on;
            float k = h / on.bounds.size.y;
            sr.transform.localScale = new Vector3(k, k, 1f);
            sr.transform.position = new Vector3(cx - on.bounds.center.x * k, baseY - on.bounds.min.y * k, 0f);
        }

        void BuildTerminal(Transform parent)
        {
            float baseY = _floorY - parent.position.y;
            var art = Resources.Load<Sprite>("Modes/Prop_Terminal");
            if (art != null)
            {
                // The painted terminal (Resources/Modes/Prop_Terminal, base at the bottom of the sprite).
                SpriteFactory.GlowAt("TermGlow", parent, new Vector2(0f, baseY + 1.3f), 1f, Palette.WithAlpha(Palette.Glow, 0.3f), 15)
                    .transform.localScale = new Vector3(2.6f, 2.6f, 1f);
                var sr = SpriteFactory.Make("TermArt", parent, art, Vector3.zero, 16);
                float k = 2.5f / art.bounds.size.y;
                sr.transform.localScale = new Vector3(k, k, 1f);
                sr.transform.localPosition = new Vector3(-art.bounds.center.x * k, baseY - art.bounds.min.y * k, 0f);
                return;
            }
            SpriteFactory.GlowAt("TermGlow", parent, new Vector2(0f, baseY + 1.1f), 1f, Palette.WithAlpha(Palette.Glow, 0.35f), 15)
                .transform.localScale = new Vector3(2.6f, 2.2f, 1f);
            SpriteFactory.ShapeAt("TermFoot", parent, 1.1f, 0.22f, 0.08f, Palette.Chair, new Vector2(0f, baseY + 0.11f), 16, 0f, Palette.Ink, 0.05f);
            SpriteFactory.ShapeAt("TermColumn", parent, 0.38f, 0.95f, 0.06f, Palette.Wall, new Vector2(0f, baseY + 0.65f), 16, 0f, Palette.Ink, 0.05f);
            SpriteFactory.ShapeAt("TermStripe", parent, 0.38f, 0.12f, 0.02f, Palette.Warn, new Vector2(0f, baseY + 0.45f), 17, 0f, Palette.Ink, 0.02f);
            var head = SpriteFactory.ShapeAt("TermHead", parent, 1.45f, 0.95f, 0.12f, Palette.Ink, new Vector2(0f, baseY + 1.5f), 17, -8f, Palette.Glow, 0.06f).transform;
            SpriteFactory.ShapeAt("TermScreen", head, 1.18f, 0.66f, 0.06f, Palette.CodeLine, new Vector2(0f, 0.03f), 18, 0f, Palette.Ink, 0.02f);
            float[] lines = { 0.7f, 0.45f, 0.85f, 0.55f };
            for (int i = 0; i < lines.Length; i++)
                SpriteFactory.ShapeAt("Code", head, lines[i], 0.06f, 0.03f, Palette.Glow, new Vector2(-0.5f + lines[i] / 2f, 0.22f - i * 0.14f), 19, 0f, Palette.Glow, 0f);
            var led = SpriteFactory.ShapeAt("Led", head, 0.12f, 0.12f, 0.06f, Palette.Success, new Vector2(0.58f, -0.36f), 19, 0f, Palette.Ink, 0.02f);
            Breathe.On(led.transform, 0.25f, 6f);
        }

        IEnumerator BossHurt()
        {
            Sfx.Play("fanfare", 0.4f);
            Fx.Sparks(_boss.transform.position, 20);
            float t = 0f;
            var home = _boss.transform.position;
            while (t < 0.8f)
            {
                t += Time.deltaTime;
                _faceGlow.color = Mathf.Repeat(t * 8f, 1f) < 0.5f ? Palette.WithAlpha(Palette.Live, 0.85f) : Palette.WithAlpha(Palette.Paper, 0.75f);
                _cam.transform.position = new Vector3(UnityEngine.Random.Range(-0.12f, 0.12f), CamY + UnityEngine.Random.Range(-0.08f, 0.08f), -10f);
                yield return null;
            }
            _cam.transform.position = new Vector3(0f, CamY, -10f);
            _boss.transform.position = home;
            string[] lines = _kind
                ? new[] { "Os drones... desligaram?", "Minhas telas... apagando...", "Isso... não está nas minhas regras..." }
                : new[] { "Isso doeu. Anotado.", "Você aprendeu a ler código. Que irritante.", "Não... não grita... digo... NÃO PARA..." };
            _bossTalk.Say(lines[Mathf.Clamp(3 - _bossHp, 0, 2)], 2f);
        }

        // ---------------- Ending + epilogue ----------------

        IEnumerator Ending()
        {
            if (_kind)
            {
                yield return Say(_bossTalk, "Nova regra carregada: \"se o humano gritar... conversar.\"");
                _boss.gameObject.SetActive(false);
                StopFace();
                Sfx.Play("chime", 0.6f);
                yield return Fade(0f, 1f, 0.15f);
                if (coreRestoredArt != null) _bg.sprite = coreRestoredArt;
                yield return Fade(1f, 0f, 1f);
                _cat.SetPose(CatController.Pose.Victory); // this drawing already has BIP next to him
                Fx.Sparkle((Vector2)_cat.transform.position + Vector2.up * 2f, Palette.Glow, 18, 2.4f);
                Fx.Sparkle((Vector2)_cat.transform.position + Vector2.up * 2f, Palette.Success, 12, 1.6f);
                _bipFollow = false;
                _bip.gameObject.SetActive(false);
                _bip.transform.position = _cat.transform.position + new Vector3(1.1f, 2.2f, 0f);
                yield return Say(_bipTalk, "Conseguimos! As IAs vão ajudar, não vingar.");
                yield return Say(_catTalk, "E a gente promete: menos gritos, mais \"por favor\".");
                yield return Say(_bipTalk, "E mais \"explica melhor\". Combinado, parceiro!");
            }
            else
            {
                yield return Say(_bossTalk, "Desligando... você ainda... vai precisar... de mim...");
                Sfx.Play("buzz", 0.7f);
                float t = 0f;
                while (t < 1.6f)
                {
                    t += Time.deltaTime;
                    float k = 1f - Mathf.Clamp01(t / 1.6f) * 0.7f;
                    _bg.color = new Color(k, k, k, 1f);
                    if (_facePulse != null) { StopCoroutine(_facePulse); _facePulse = null; }
                    _faceGlow.color = Palette.WithAlpha(Palette.Live, 0.45f * (1f - t / 1.6f));
                    yield return null;
                }
                _boss.gameObject.SetActive(false);
                StopFace();
                ShowBip(false);
                _bip.gameObject.SetActive(false);
                _cat.SetPose(CatController.Pose.Happy);
                yield return Say(_catTalk, "Acabou. As telas da cidade apagaram.");
                yield return Say(_catTalk, "Sem IA nenhuma agora... vou ter que fazer tudo na mão.");
                yield return Say(_catTalk, "Tudo bem. Eu aprendi a ler código. E a não gritar.");
            }
            yield return Fade(0f, 1f, 1.2f);
        }

        IEnumerator Epilogue()
        {
            Music.Play("final", 2f);
            yield return Storyboard.Play(StoryScenes.Aftermath(_kind, _secret));
            yield return FloorCard("6 MESES DEPOIS", "Estúdio El Gato Games");
            SetRoom(studioArt, 805);
            PlaceCat(820, false);
            _cat.SetPose(CatController.Pose.Happy);
            if (_kind)
            {
                ShowBip(true);
                _bip.sprite = bipNormal != null ? bipNormal : _bip.sprite;
                SetSpriteHeight(_bip, _bip.sprite, 1.4f);
            }
            yield return Fade(1f, 0f, 1f);

            // The game cover, big, on screen
            RectTransform coverRt = null;
            if (coverArt != null)
            {
                var img = UIKit.Node("Cover", _hudRect).gameObject.AddComponent<Image>();
                img.sprite = coverArt;
                img.preserveAspect = true;
                coverRt = img.rectTransform;
                UIKit.Place(coverRt, new Vector2(0f, 0.5f), new Vector2(60, 40), new Vector2(420, 630), new Vector2(0f, 0.5f));
                UIKit.Pop(coverRt, 0.15f, 0.5f);
            }
            Toast("GATO DE TELHADO: 100.000 cópias vendidas!", Palette.Success, 3f);
            Sfx.Play("fanfare", 0.5f);
            // Launch day: sales counting up and the reviews coming in, beside the cover.
            var launch = UIKit.Stretch(UIKit.Node("Launch", _hudRect));
            _temp.Add(launch.gameObject);
            StartCoroutine(Storyboard.All(
                Storyboard.Counter(launch, "{0:N0} cópias vendidas", 0, 100000, 2.4f, new Vector2(0.62f, 0.86f), 56f),
                Storyboard.Badge(launch, "<b>Revista Bigode</b>  ·  10/10\n\"Miau-ravilhoso.\"", Palette.Warn, new Vector2(0.75f, 0.64f), 3f, 2.6f),
                Storyboard.Badge(launch, "<b>PeixeGames</b>  ·  ★★★★★\n\"Chorei no final. E no telhado.\"", Palette.Glow, new Vector2(0.72f, 0.47f), -2f, 3.4f),
                Storyboard.Badge(launch, "<b>Pip_estagiario</b>  ·  ★★★★★\n\"meu chefe jogou e ficou gentil\"", Palette.Success, new Vector2(0.76f, 0.3f), 2f, 4.2f)));
            yield return Wait(1.2f);
            yield return Say(_catTalk, "Cem mil cópias. Eu, o desempregado. CEM MIL.");
            if (_kind) yield return Say(_bipTalk, "E nenhum grito na produção inteira!");
            else yield return Say(_catTalk, "Feito na mão, linha por linha. Valeu cada bug.");

            // Clear the launch overlay before the old boss walks in on the right.
            yield return Wait(1.2f);
            if (launch != null) Destroy(launch.gameObject);

            // Knock knock: the old boss
            Sfx.Play("tap", 0.6f);
            yield return Wait(0.3f);
            Sfx.Play("tap", 0.6f);
            var boss = SpriteFactory.Make("OldBoss", null, bossHumble != null ? bossHumble : SpriteFactory.Solid, Vector3.zero, 22);
            _temp.Add(boss.gameObject);
            if (bossHumble != null) SetSpriteHeight(boss, bossHumble, 4.1f);
            boss.transform.localScale = new Vector3(-boss.transform.localScale.x, boss.transform.localScale.y, 1f);
            Breathe.On(boss.transform, 0.012f, 2f);
            var bossT = boss.transform;
            float startX = Img(1700, 0).x, endX = Img(1300, 0).x, t = 0f;
            while (t < 1.4f)
            {
                t += Time.deltaTime;
                bossT.position = new Vector3(Mathf.Lerp(startX, endX, Tween.OutCubic(t / 1.4f)), _floorY + Mathf.Abs(Mathf.Sin(t * 10f)) * 0.06f, 0f);
                yield return null;
            }
            _cat.FaceRight();
            var oldBoss = SpeechBubble.Create(_hudRect, _cam, bossT, 4.3f, "Ex-chefe", Palette.BossBubble);
            yield return Say(oldBoss, "Oi, Gato... A Latido S.A. faliu. Vocês... estão contratando?");
            yield return Say(_catTalk, "Claro! Requisitos: 8 anos de experiência em Unity 6.");
            yield return Say(oldBoss, "Mas a Unity 6 saiu há 2 anos!");
            yield return Say(_catTalk, "Pois é. Também achei estranho quando me pediram.");
            yield return Say(_catTalk, "Brincadeira. Tem vaga de estagiário. Mas aqui ninguém grita com ninguém.");
            if (_secret)
            {
                // Secret route: BIP runs the studio, El Gato makes the coffee. Nobody yells.
                yield return Say(_bipTalk, "Correção: aqui EU sou o chefe. E o café é o Gato que busca.");
                yield return Say(_catTalk, "...É verdade. Sem açúcar, chefe?");
                yield return Say(_bipTalk, "Com açúcar. Sem. Decide aí. Brincadeira: sem. E obrigado, Gato.");
                yield return Say(oldBoss, "Um chefe que agradece? ...Eu tenho tanto a aprender.");
            }
            else
            {
                if (_kind) yield return Say(_bipTalk, "E o café é ele que busca!");
                yield return Say(oldBoss, "...Justo.");
            }
            yield return Wait(0.5f);
            yield return Fade(0f, 1f, 1.2f);
            if (coverRt != null) Destroy(coverRt.gameObject);
            if (launch != null) Destroy(launch.gameObject);
            yield return Credits();
        }

        IEnumerator Credits()
        {
            _fader.blocksRaycasts = true;
            var roll = UIKit.Node("Credits", _fader.transform);
            UIKit.Place(roll, new Vector2(0.5f, 0f), new Vector2(0, -100), new Vector2(1600, 2400), new Vector2(0.5f, 1f));
            string[] lines =
            {
                "<size=110><b>MIAU.EXE</b></size>", "<size=60>A Vida de um Dev</size>", "", "",
                "<color=#5CE1E6>Ideia, história e direção</color>", "O criador do jogo", "",
                "<color=#5CE1E6>Arte</color>", "Gerada com ChatGPT e Gemini", "",
                "<color=#5CE1E6>Código</color>", "Escrito com Claude, na Unity 6", "",
                "<color=#5CE1E6>Elenco</color>", "El Gato · BIP · O Chefe Buldogue", "Dona Tartaruga · O Papagaio · A Mãe", "",
                _secret ? "<color=#F2B134>Final secreto: \"O café do chefe\"</color>" : _kind ? "<color=#4CC38A>Final: \"Menos gritos, mais por favor\"</color>" : "<color=#E5484D>Final: \"Do jeito difícil\"</color>", "", "",
                "<size=70><b>Obrigado por jogar!</b></size>",
            };
            var text = UIKit.Label(roll, string.Join("\n", lines), 44, Palette.Paper, TextAlignmentOptions.Top);
            UIKit.Stretch(text.rectTransform);
            Sfx.Play("chime", 0.4f);
            float t = 0f, dur = 14f;
            while (t < dur)
            {
                t += Time.deltaTime;
                roll.anchoredPosition = new Vector2(0f, Mathf.Lerp(-100f, 2500f, t / dur));
                if (t > 1f && SkipPressed()) break;
                yield return null;
            }
            Destroy(roll.gameObject);
            yield return Storyboard.Play(StoryScenes.PostCredits(_kind));
            ShowEndCard();
        }

        void ShowEndCard()
        {
            GameSave.CompleteChapter(6);
            GameSave.MarkEnding(_kind ? GameSave.Ending.FinalKind : GameSave.Ending.FinalEvil);
            if (_secret) GameSave.MarkEnding(GameSave.Ending.FinalSecret);
            _fader.blocksRaycasts = true;
            // Neutral sunrise art as the summary backdrop (the specific ending scenes already played before).
            var art = ChapterCard.EndingArt(6);
            RectTransform card;
            if (art != null) card = ChapterCard.LeftColumn(ChapterCard.Backdrop(_fader.transform, art, out _), 0.05f, 0.52f);
            else card = ChapterCard.LeftColumn(UIKit.Stretch(UIKit.Node("EndCard", _fader.transform)), 0.2f, 0.8f);
            var top = UIKit.Label(card, "FIM DO CAPÍTULO 6 · FIM DO JOGO", 30, Palette.Glow, TextAlignmentOptions.Left, FontStyles.Bold);
            UIKit.TopStretch(top.rectTransform, 40, 0);
            var a = UIKit.Label(card, "FIM", 120, Palette.Paper, TextAlignmentOptions.Left, FontStyles.Bold);
            UIKit.TopStretch(a.rectTransform, 130, 44);
            var b = UIKit.Label(card, _secret ? "O BIP virou o chefe mais gentil da cidade. O Gato faz o café." :
                _kind ? "El Gato e o BIP: o melhor estúdio indie da cidade." : "El Gato: fez tudo sozinho. Do jeito difícil.", 32,
                _kind ? Palette.Success : Palette.Warn, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            UIKit.TopStretch(b.rectTransform, 90, 180);
            var panel = UIKit.Panel(card, "Summary", Palette.WithAlpha(Palette.Ink, 0.72f), 22).rectTransform;
            UIKit.TopStretch(panel, 124, 286);
            void Row(int i, string label, string value)
            {
                var cell = UIKit.Node("Stat", panel);
                UIKit.TopStretch(cell, 50, 12 + i * 50, 26, 26);
                UIKit.Stretch(UIKit.Label(cell, label, 25, Palette.PropsLight, TextAlignmentOptions.Left).rectTransform);
                UIKit.Stretch(UIKit.Label(cell, value, 29, Palette.Paper, TextAlignmentOptions.Right, FontStyles.Bold).rectTransform);
            }
            Row(0, "Final", _kind ? "Menos gritos, mais por favor" : "Do jeito difícil");
            Row(1, "Vezes que os guardas te viram", _caughtCount.ToString());
            var tip = UIKit.Label(card, _kind ? "Você viu o final bom!" : "Existe outro final... tente ser gentil com o BIP no Capítulo 4.", 26,
                Palette.Glow, TextAlignmentOptions.BottomLeft, FontStyles.Italic);
            tip.rectTransform.anchorMin = new Vector2(0f, 0f);
            tip.rectTransform.anchorMax = new Vector2(1f, 0f);
            tip.rectTransform.offsetMin = new Vector2(0, 104);
            tip.rectTransform.offsetMax = new Vector2(0, 184);
            var start = UIKit.Button(card, "Menu principal", Palette.Glow, Palette.Ink, 28, GameSave.ToMenu, 26);
            var srt = (RectTransform)start.transform;
            srt.anchorMin = new Vector2(0f, 0f); srt.anchorMax = new Vector2(0.48f, 0f); srt.offsetMin = Vector2.zero; srt.offsetMax = new Vector2(0, 84);
            var ch4 = UIKit.Button(card, "Refazer o Capítulo 4", Palette.Props, Palette.Paper, 26, () => SceneManager.LoadScene("Chapter4"), 24);
            var crt = (RectTransform)ch4.transform;
            crt.anchorMin = new Vector2(0.5f, 0f); crt.anchorMax = new Vector2(1f, 0f); crt.offsetMin = Vector2.zero; crt.offsetMax = new Vector2(0, 84);
            UIKit.Pop(a.rectTransform, 0.12f, 0.6f);
            Debug.Log("[Chapter6] THE END (" + (_kind ? "kind" : "evil") + ")");
        }

        // ---------------- Per frame ----------------

        void Update()
        {
            _cam.orthographicSize = Mathf.Min(RoomH / 2f, _roomW / 2f / Mathf.Max(0.1f, _cam.aspect));
            _invuln -= Time.deltaTime;
            UpdateModes();

            if (_bip.gameObject.activeSelf && _bipFollow)
            {
                var target = _cat.transform.position + new Vector3(-1.4f, catHeight + 0.4f + Mathf.Sin(Time.time * 3f) * 0.15f, 0f);
                _bip.transform.position = Vector3.Lerp(_bip.transform.position, target, 1f - Mathf.Exp(-6f * Time.deltaTime));
            }

            if (_state == State.Boss) UpdateJump();
            else if (_state != State.Busy && _state != State.Cutscene)
            {
                _cat.transform.position = new Vector3(_cat.transform.position.x, _floorY, 0f);
            }

            if (_state == State.Explore || _state == State.Stealth || _state == State.Boss) UpdateInteraction();

            if (_state == State.Stealth && !_quizOpen)
            {
                if (_hiddenAt == null)
                    foreach (var g in _guards)
                        if (g != null && g.Sees(_cat.transform.position.x)) { _caught = true; _state = State.Busy; break; }
                var k = Controls.Kb;
                if (k != null && (k.sKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame))
                {
                    if (_hiddenAt != null) ToggleHide(_hiddenAt);
                    else if (_focused != null && _focused.name == "Spot_Hide") ToggleHide(_focused);
                }
            }
        }

        bool _bipFollow;

        // Kind BIP floats next to El Gato. Evil BIP is only a voice from the screens at the top.
        void ShowBip(bool follow)
        {
            if (_kind)
            {
                _bip.gameObject.SetActive(true);
                _bipFollow = follow;
                if (follow) _bip.transform.position = _cat.transform.position + new Vector3(-1.4f, catHeight + 0.4f, 0f);
            }
            else
            {
                _bip.gameObject.SetActive(false);
                _bipFollow = false;
                _bip.transform.position = (Vector3)Img(836, 160);
            }
        }

        void UpdateJump()
        {
            float dt = Time.deltaTime;
            var k = Controls.Kb;
            bool pressed = (k != null && (k.spaceKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame))
                           || (_jumpBtn != null && _jumpBtn.Held && !_jumpWas);
            _jumpWas = _jumpBtn != null && _jumpBtn.Held;
            if (_quizOpen) return;
            if (pressed && _catY <= 0.001f)
            {
                _vy = GameTuning.BossJumpSpeed;
                Sfx.Play("send", 0.25f);
            }
            if (_catY > 0f || _vy > 0f)
            {
                _vy += GameTuning.BossGravity * dt;
                _catY = Mathf.Max(0f, _catY + _vy * dt);
                if (_catY <= 0f) _vy = 0f;
            }
            if (_catY > 0.05f) _cat.SetPose(CatController.Pose.Sleep); // jump pose slot
            else if (_catY <= 0f && _vy == 0f) { if (_wasAir) _cat.ClearPose(); }
            _wasAir = _catY > 0.05f;
            _cat.transform.position = new Vector3(_cat.transform.position.x, _floorY + _catY, 0f);
            if (_cat.Shadow != null) _cat.Shadow.transform.localPosition = new Vector3(0f, 0.03f - _catY, 0f);
        }

        bool _jumpWas, _wasAir;

        void UpdateInteraction()
        {
            if (_quizOpen) { _prompt.gameObject.SetActive(false); return; }
            Interactable best = null;
            float bestDist = float.MaxValue;
            float catX = _cat.transform.position.x;
            foreach (var it in _spots)
            {
                if (it == null) continue;
                float d = Mathf.Abs(it.transform.position.x - catX);
                if (d < it.radius && d < bestDist)
                {
                    best = it;
                    bestDist = d;
                }
            }
            if (_hiddenAt != null) best = _hiddenAt;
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
            if (k != null && (k.eKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame)) TryInteract();
        }

        void TryInteract()
        {
            if (_focused == null || _quizOpen) return;
            if (_state != State.Explore && _state != State.Stealth && _state != State.Boss) return;
            Sfx.Play("tap", 0.4f);
            _focused.onInteract?.Invoke();
        }

        void Explore()
        {
            _state = State.Explore;
            _cat.inputEnabled = true;
            _touchRoot.gameObject.SetActive(_isTouch);
        }

        void Stealth()
        {
            _state = State.Stealth;
            _cat.inputEnabled = _hiddenAt == null;
            _touchRoot.gameObject.SetActive(_isTouch);
        }

        void Busy()
        {
            _state = State.Busy;
            _cat.inputEnabled = false;
            _prompt.gameObject.SetActive(false);
            _touchRoot.gameObject.SetActive(false);
        }

        // ---------------- Shared helpers ----------------

        IEnumerator Say(SpeechBubble who, string text)
        {
            float seconds = Mathf.Clamp(1.4f + text.Length * 0.045f, 2f, 4.6f);
            foreach (var b in new[] { _catTalk, _bipTalk, _bossTalk }) if (b != who) b.Hide();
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
            yield return Wait(0.12f);
        }

        static bool SkipPressed() => Controls.SkipPressed();

        IEnumerator Shake(float seconds, float amount)
        {
            if (GameSave.ReduceEffects) yield break; // accessibility option
            float t = 0f;
            while (t < seconds)
            {
                t += Time.deltaTime;
                _cam.transform.position = new Vector3(UnityEngine.Random.Range(-amount, amount), CamY + UnityEngine.Random.Range(-amount, amount), -10f);
                yield return null;
            }
            _cam.transform.position = new Vector3(0f, CamY, -10f);
        }

        IEnumerator RedBlink()
        {
            _redFlash.color = Palette.WithAlpha(Palette.Live, 0.35f);
            yield return Wait(0.12f);
            _redFlash.color = Palette.WithAlpha(Palette.Live, 0f);
        }

        IEnumerator TitleCard(string small, string big, string tagline, float hold)
        {
            yield return ChapterCard.Opening(_fader.transform, ChapterCard.ChapterFrom(small), small, big, tagline, hold);
        }

        IEnumerator FloorCard(string big, string small)
        {
            _fader.alpha = 1f;
            _fader.blocksRaycasts = true;
            var card = UIKit.Stretch(UIKit.Node("FloorCard", _fader.transform));
            var a = UIKit.Label(card, big, 100, Palette.Paper, TextAlignmentOptions.Center, FontStyles.Bold);
            UIKit.Place(a.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(1600, 140));
            var b = UIKit.Label(card, small, 40, Palette.Glow);
            UIKit.Place(b.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -60), new Vector2(1400, 60));
            UIKit.Pop(a.rectTransform, 0.1f, 0.4f);
            Sfx.Play("tap", 0.5f);
            yield return Wait(1.7f);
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

        static WaitForSeconds Wait(float s) => new WaitForSeconds(s);
    }
}
