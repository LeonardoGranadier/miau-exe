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
    // Chapter 5 - "A Fuga": endless-runner escape over the rooftops, chased by the machines.
    // Jump (Space/W/Up) over ground hazards, slide (S/Down) under drones, clotheslines and paper.
    public partial class Chapter5Director : MonoBehaviour
    {
        [SerializeField] Material spriteMaterial;
        [SerializeField] bool forceTouchControls;
        [Header("Backgrounds")]
        [SerializeField] Sprite cityArt, roofArt, moonArt;
        [Header("El Gato")]
        [SerializeField] Sprite[] runFrames;
        [SerializeField] Sprite jumpArt, slideArt, scaredArt;
        [Header("Hazards and items")]
        [SerializeField] Sprite droneArt, vacuumArt, printerArt, billboardArt;
        [SerializeField] Sprite chimneyArt, antennaArt, clotheslineArt;
        [SerializeField] Sprite fishArt, boxArt;
        [Header("BIP")]
        [SerializeField] Sprite bipNormal, bipEvil;

        readonly bool[] _goldSpawned = new bool[3];
        enum Kind { Chimney, Antenna, Vacuum, Drone, Clothesline, Printer, Paper, Fish, Box, Billboard, GoldFish }

        class Thing
        {
            public int id;
            public Kind kind;
            public Transform t;
            public SpriteRenderer sr;
            public Rect box;          // hitbox relative to t.position
            public float extraSpeed, timer, baseY;
            public bool done, hinted;
        }

        const float CamY = 0.6f, ViewH = 9.2f, CatX = -5f;
        const float Gravity = GameTuning.RunGravity, JumpSpeed = GameTuning.RunJumpSpeed, SlideTime = GameTuning.RunSlideTime;
        static float[] PhaseLength => GameTuning.RunPhaseLength;
        static float[] PhaseSpeed => GameTuning.RunPhaseSpeed;
        static readonly string[] PhaseTitle =
        {
            "REGIÃO 1: Telhados residenciais", "REGIÃO 2: Centro comercial", "REGIÃO 3: Prédios abandonados",
            "REGIÃO 4: Arranha-céus", "REGIÃO 5: A torre de transmissão",
        };

        Camera _cam;
        float _ground, _tileW = 16.35f;
        readonly List<Transform> _cityTiles = new List<Transform>(), _roofTiles = new List<Transform>();
        readonly List<Thing> _things = new List<Thing>();

        // Cat
        Transform _catT;
        SpriteRenderer _catSr, _shieldSr;
        SpriteRenderer _bip;
        float _catY, _vy, _slideTimer, _frameTime, _invuln, _coyote, _jumpBuffer;
        int _frame;
        bool _grounded = true, _shield;
        Sprite _lastCatSprite;
        SpriteRenderer _shadow;
        float _lastCatHeight;

        // Run state
        bool _running, _finished, _kind;
        int _phase, _hearts = 5, _fish, _fishTotal, _hits, _retries;
        float _distance, _speed, _nextSpawn, _checkpoint, _hintCooldown, _tauntTimer = 12f;

        // UI
        Canvas _hud, _overlay;
        RectTransform _hudRect, _progressFill, _touchRoot, _toast;
        TextMeshProUGUI _distText, _fishText, _toastText;
        Image[] _heartImgs = new Image[5];
        static int MaxHearts => GameTuning.RunHearts;
        static float SpeedScale => GameTuning.RunSpeedScale;
        Image _shieldIcon;
        CanvasGroup _fader;
        SpeechBubble _catTalk, _bipTalk;
        HoldButton _jumpBtn, _slideBtn;
        Coroutine _toastTween;
        bool _isTouch;

        float TotalLength { get { float t = 0f; foreach (var l in PhaseLength) t += l; return t; } }

        // Where each region starts, and which region a distance is in.
        float RegionStart(int r) { float t = 0f; for (int i = 0; i < r; i++) t += PhaseLength[i]; return t; }
        int RegionAt(float d) { for (int i = PhaseLength.Length - 1; i > 0; i--) if (d >= RegionStart(i)) return i; return 0; }
        float CatScale(Sprite s, float height) => height / s.bounds.size.y;

        void Awake()
        {
            SpriteFactory.SpriteMaterial = spriteMaterial;
            _kind = PlayerPrefs.GetInt(Chapter4Director.BipKindKey, 0) == 1;
            _isTouch = forceTouchControls || Application.isMobilePlatform || Touchscreen.current != null;
            _cam = Camera.main;
            if (_cam == null) _cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            _cam.orthographic = true;
            _cam.orthographicSize = ViewH / 2f;
            _cam.transform.position = new Vector3(0f, CamY, -10f);
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = Palette.Sky;
            if (FindAnyObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem)).AddComponent<InputSystemUIInputModule>().AssignDefaultActions();

            _ground = CamY + (0.5f - 648f / 941f) * ViewH;
            BuildLayers();
            BuildCat();
            BuildHud();
            BuildOverlay();
        }

        void Start() => StartCoroutine(Story());

        // ---------------- World ----------------

        // Four copies (normal, mirrored, normal, mirrored) so the seams always match.
        void Tiles(List<Transform> list, Sprite s, int order, string name)
        {
            float k = ViewH / s.bounds.size.y;
            _tileW = s.bounds.size.x * k;
            for (int i = 0; i < 4; i++)
            {
                var sr = SpriteFactory.Make(name + i, null, s, new Vector3((i - 1) * _tileW, CamY, 0f), order);
                sr.transform.localScale = new Vector3(i % 2 == 0 ? k : -k, k, 1f);
                list.Add(sr.transform);
            }
        }

        void BuildLayers()
        {
            if (cityArt != null) Tiles(_cityTiles, cityArt, 0, "City");
            if (moonArt != null)
            {
                // One moon, fixed in the sky (the repeating city tiles no longer carry their own)
                var moon = SpriteFactory.Make("Moon", null, moonArt, new Vector3(3.4f, CamY + 3.0f, 0f), 1);
                float mk = 1.5f / moonArt.bounds.size.y;
                moon.transform.localScale = new Vector3(mk, mk, 1f);
            }
            if (roofArt != null) Tiles(_roofTiles, roofArt, 5, "Roof");
            else SpriteFactory.Rect("RoofPlaceholder", null, new Vector2(0, _ground - 3f), new Vector2(60, 6), Palette.Wall, 5);
            // The painted rooftops carry their own water tanks, chimneys and clotheslines. A dark veil pushes all of
            // that back so the real obstacles (drawn above it) are the only bright things on the roof.
            SpriteFactory.Rect("BackdropVeil", null, new Vector2(0f, CamY), new Vector2(80f, 40f), Palette.WithAlpha(Palette.Ink, 0.38f), 7);
        }

        void Scroll(List<Transform> tiles, float dx)
        {
            foreach (var t in tiles)
            {
                t.position += new Vector3(dx, 0f, 0f);
                if (t.position.x < -2f * _tileW)
                {
                    t.position += new Vector3(4f * _tileW, 0f, 0f);
                    OnTileWrapped(tiles, t); // a tile coming in from the right takes the current region's own art
                }
            }
        }

        void BuildCat()
        {
            var go = new GameObject("ElGato");
            _catT = go.transform;
            _catT.position = new Vector3(CatX, _ground, 0f);
            _catSr = SpriteFactory.Make("Art", _catT, runFrames != null && runFrames.Length > 0 ? runFrames[0] : SpriteFactory.Solid, Vector3.zero, 30);
            _shadow = Shadow.Add(null, 1.4f, 29, new Vector2(CatX, _ground + 0.03f));
            SetCatSprite(runFrames != null && runFrames.Length > 0 ? runFrames[0] : null, 3.0f);
            if (boxArt != null)
            {
                _shieldSr = SpriteFactory.Make("ShieldBox", _catT, boxArt, new Vector3(0.1f, -0.05f, 0f), 32);
                float k = 1.6f / boxArt.bounds.size.x;
                _shieldSr.transform.localScale = new Vector3(k, k, 1f);
                _shieldSr.enabled = false;
            }
            var bipSprite = _kind ? bipNormal : bipEvil;
            if (bipSprite == null) bipSprite = SpriteFactory.Glow;
            _bip = SpriteFactory.Make("BIP", null, bipSprite, new Vector3(CatX - 1.6f, _ground + 3.9f, 0f), 34);
            var bs = _bip.sprite;
            float bk = 1.3f / bs.bounds.size.y;
            _bip.transform.localScale = new Vector3(bk, bk, 1f);
            _bip.gameObject.SetActive(_kind);
        }

        void SetCatSprite(Sprite s, float height)
        {
            if (s == null) return;
            if (_lastCatSprite == s && Mathf.Approximately(_lastCatHeight, height)) return;
            _lastCatSprite = s;
            _lastCatHeight = height;
            _catSr.sprite = s;
            float k = CatScale(s, height);
            _catSr.transform.localScale = new Vector3(k, k, 1f);
        }

        Thing Spawn(Kind kind, float x, float yOffset = 0f)
        {
            Sprite s = null;
            float h = 1f;
            Rect box = default;
            float extra = 0f;
            bool centered = false;
            int order = 20;
            switch (kind)
            {
                case Kind.Chimney: s = chimneyArt; h = 1.7f; box = new Rect(-0.42f, 0f, 0.84f, 1.55f); break;
                case Kind.Antenna: s = antennaArt; h = 1.5f; box = new Rect(-0.45f, 0f, 0.9f, 1.2f); break;
                case Kind.Vacuum: s = vacuumArt; h = 0.95f; box = new Rect(-0.65f, 0f, 1.3f, 0.75f); extra = 1.5f; break;
                case Kind.Drone: s = droneArt; h = 1.3f; centered = true; box = new Rect(-0.7f, -0.45f, 1.4f, 0.95f); order = 25; break;
                case Kind.Clothesline: s = clotheslineArt; h = 3.2f; box = new Rect(-1.6f, 1.42f, 3.2f, 1.5f); order = 18; break;
                case Kind.Printer: s = printerArt; h = 1.5f; box = new Rect(-0.65f, 0f, 1.3f, 1.25f); break;
                case Kind.Paper: s = null; h = 0.35f; centered = true; box = new Rect(-0.3f, -0.18f, 0.6f, 0.36f); extra = 3.5f; order = 26; break;
                case Kind.Fish: s = fishArt; h = 0.7f; centered = true; box = new Rect(-0.4f, -0.35f, 0.8f, 0.7f); order = 24; break;
                case Kind.Box: s = boxArt; h = 0.8f; box = new Rect(-0.55f, 0f, 1.1f, 0.8f); order = 24; break;
                case Kind.Billboard: s = billboardArt; h = 3.6f; order = 3; break;
                case Kind.GoldFish: s = Resources.Load<Sprite>("Modes/Collect_GoldFish"); h = 1.55f; centered = true; box = new Rect(-0.75f, -0.7f, 1.5f, 1.4f); order = 24; break;
            }
            var go = new GameObject(kind.ToString());
            float y = (centered ? _ground : _ground) + yOffset;
            go.transform.position = new Vector3(x, y, 0f);
            SpriteRenderer sr;
            if (s != null)
            {
                sr = SpriteFactory.Make("Art", go.transform, s, Vector3.zero, order);
                float k = h / s.bounds.size.y;
                sr.transform.localScale = new Vector3(k, k, 1f);
            }
            else
            {
                // Flying sheet of paper
                sr = SpriteFactory.ShapeAt("Art", go.transform, 0.55f, 0.36f, 0.04f, Palette.Paper, Vector2.zero, order);
            }
            // Danger glow so hazards stand out from the rooftop decoration
            if (kind != Kind.Fish && kind != Kind.Box && kind != Kind.Billboard && kind != Kind.GoldFish)
            {
                var glow = SpriteFactory.GlowAt("Danger", go.transform, box.center, Mathf.Max(box.width, box.height) * 2.2f,
                    Palette.WithAlpha(Palette.Live, 0.85f), order - 1);
                glow.transform.localScale = new Vector3(box.width * 2.4f, box.height * 1.8f, 1f);
                // The "!" badge rides above every obstacle, so it never reads as part of the painted rooftop.
                if (kind != Kind.Paper)
                {
                    var badge = DangerBadge(go.transform, new Vector2(box.center.x, box.yMax + 0.55f), order + 2);
                    badge.transform.localScale = new Vector3(0.75f, 0.75f, 1f);
                }
                // A red mark on the floor under ground obstacles: "this one hurts, jump it".
                if (!centered && kind != Kind.Clothesline)
                {
                    var mark = SpriteFactory.GlowAt("FloorMark", go.transform, new Vector2(0f, 0.04f), 1f, Palette.WithAlpha(Palette.Live, 0.85f), order - 2);
                    mark.transform.localScale = new Vector3(box.width * 2.6f, 0.55f, 1f);
                }
            }
            else if (kind == Kind.Fish || kind == Kind.Box || kind == Kind.GoldFish)
            {
                SpriteFactory.GlowAt("Shine", go.transform, kind == Kind.Box ? new Vector2(0f, 0.4f) : Vector2.zero, 1.4f,
                    Palette.WithAlpha(Palette.Warn, 0.35f), order - 1);
            }
            if (kind == Kind.GoldFish)
            {
                // The rare one: bigger, with a white halo that pulses, so it never reads as a normal fish.
                var halo = SpriteFactory.GlowAt("Halo", go.transform, Vector2.zero, 3.2f, Palette.WithAlpha(Palette.White, 0.55f), order - 2);
                Pulse.On(halo, 3f, 0.6f, 0f);
                Breathe.On(sr.transform, 0.08f, 4f);
            }
            var th = new Thing { kind = kind, t = go.transform, sr = sr, box = box, extraSpeed = extra, baseY = y };
            _things.Add(th);
            if (kind == Kind.Fish) _fishTotal++;
            return th;
        }

        // ---------------- Spawning ----------------

        void SpawnPattern()
        {
            float x = _cam.orthographicSize * _cam.aspect + 3f;
            float roll = UnityEngine.Random.value;
            float gapScale = Mathf.Lerp(1.15f, 0.88f, _phase / (float)(PhaseLength.Length - 1)) * GameTuning.RunGapScale;
            SpawnRegionPattern(x, roll);
            // The three hidden golden fish of the campaign run (once each, ever).
            if (!Endless)
                for (int i = 0; i < Collectibles.RunFishAt.Length; i++)
                    if (_distance >= Collectibles.RunFishAt[i] && !_goldSpawned[i] && !Collectibles.Has(Collectibles.RunFish[i]))
                    {
                        _goldSpawned[i] = true;
                        Spawn(Kind.GoldFish, x - 3.5f, 3.4f).id = i;
                    }
            _nextSpawn = _distance + _speed * UnityEngine.Random.Range(0.95f, 1.35f) * gapScale + 5.5f;
        }

        void FishRow(float x, int n, float height)
        {
            for (int i = 0; i < n; i++) Spawn(Kind.Fish, x + i * 0.9f, height);
        }

        void FishArc(float x)
        {
            for (int i = 0; i < 4; i++)
            {
                float k = (i - 1.5f) / 1.5f;
                Spawn(Kind.Fish, x + (i - 1.5f) * 1.1f, 2.6f + 0.8f * (1f - k * k));
            }
        }

        // ---------------- Per frame ----------------

        void Update()
        {
            float aspectSize = Mathf.Min(ViewH / 2f, _tileW / 2f / Mathf.Max(0.1f, _cam.aspect));
            _cam.orthographicSize = aspectSize;
            if (!_running) { AnimateIdle(); return; }

            float dt = Time.deltaTime;
            float dx = -_speed * dt;
            Scroll(_cityTiles, dx * 0.15f);
            Scroll(_roofTiles, dx);
            _distance += _speed * dt;

            if (Endless)
            {
                int phase = EndlessRegion();
                if (phase != _phase) StartCoroutine(EnterPhase(phase));
                _speed = EndlessSpeed();
                if (_distance >= _nextSpawn) SpawnPattern();
            }
            else if (!_finished)
            {
                int phase = RegionAt(_distance);
                if (phase != _phase) StartCoroutine(EnterPhase(phase));
                if (_distance >= _nextSpawn && _distance < TotalLength - 25f) SpawnPattern();
                if (_distance >= TotalLength) StartCoroutine(Finish());
            }

            UpdateCat(dt);
            UpdateThings(dx, dt);
            UpdateHints(dt);
            UpdateWarnings();
            UpdateHud();
        }

        bool JumpPressed()
        {
            var k = Controls.Kb;
            bool key = k != null && (k.spaceKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame);
            return key || (_jumpBtn != null && _jumpBtn.Held && !_jumpWasHeld);
        }

        bool JumpHeld()
        {
            var k = Controls.Kb;
            return (k != null && (k.spaceKey.isPressed || k.wKey.isPressed || k.upArrowKey.isPressed)) || (_jumpBtn != null && _jumpBtn.Held);
        }

#if UNITY_EDITOR
        // Editor-only test pilot: jumps over ground hazards and slides under high ones.
        public bool autoPilot;
        bool _autoSlide;

        void AutoPilot()
        {
            _autoSlide = false;
            foreach (var th in _things)
            {
                if (th.done || th.t == null || th.kind == Kind.Fish || th.kind == Kind.Box || th.kind == Kind.Billboard) continue;
                float ahead = th.t.position.x + th.box.xMin - (CatX + 0.42f);
                bool high = th.kind == Kind.Drone || th.kind == Kind.Clothesline || th.kind == Kind.Paper;
                if (high && ahead < 2.2f && ahead > -th.box.width - 1f) _autoSlide = true;
                if (!high && ahead < _speed * 0.2f && ahead > 0f && _grounded) _jumpBuffer = 0.12f;
            }
        }
#endif

        bool SlideHeld()
        {
#if UNITY_EDITOR
            if (autoPilot && _autoSlide) return true;
#endif
            var k = Controls.Kb;
            return (k != null && (k.sKey.isPressed || k.downArrowKey.isPressed)) || (_slideBtn != null && _slideBtn.Held);
        }

        bool _jumpWasHeld;

        void UpdateCat(float dt)
        {
#if UNITY_EDITOR
            if (autoPilot) AutoPilot();
#endif
            if (JumpPressed()) _jumpBuffer = 0.12f;
            _jumpBuffer -= dt;
            _coyote = _grounded ? 0.1f : _coyote - dt;

            if (_jumpBuffer > 0f && _coyote > 0f)
            {
                _vy = JumpSpeed;
                _grounded = false;
                _coyote = 0f;
                _jumpBuffer = 0f;
                _slideTimer = 0f;
                Sfx.Play("send", 0.25f);
            }

            bool slide = SlideHeld();
            if (!_grounded && slide && _vy > -24f) _vy = -24f; // fast fall
            if (_grounded && slide && _slideTimer <= 0f)
            {
                _slideTimer = SlideTime;
                Sfx.Play("step", 0.5f);
            }
            if (_slideTimer > 0f) _slideTimer = slide ? Mathf.Max(_slideTimer - dt, 0.05f) : _slideTimer - dt;

            if (!_grounded)
            {
                _vy += Gravity * dt;
                _catY += _vy * dt;
                if (_catY <= 0f)
                {
                    _catY = 0f;
                    _vy = 0f;
                    _grounded = true;
                    Sfx.Play("step", 0.35f);
                    Fx.Puff(new Vector2(CatX, _ground + 0.1f), Palette.WithAlpha(Palette.PropsLight, 0.5f), 6, 0.45f);
                }
            }
            _catT.position = new Vector3(CatX, _ground + _catY, 0f);
            float sh = Mathf.Clamp01(1f - _catY / 4f);
            _shadow.transform.localScale = new Vector3(1.4f * (0.5f + 0.5f * sh), 1.4f * 0.22f * (0.5f + 0.5f * sh), 1f);
            _shadow.color = Palette.WithAlpha(Palette.Ink, 0.55f * sh);
            _jumpWasHeld = _jumpBtn != null && _jumpBtn.Held;

            // Sprite
            if (!_grounded) SetCatSprite(jumpArt, 2.9f);
            else if (_slideTimer > 0f) SetCatSprite(slideArt, 1.9f);
            else
            {
                _frameTime += dt * (_speed / 9f);
                if (_frameTime > 0.075f)
                {
                    _frameTime = 0f;
                    _frame = (_frame + 1) % runFrames.Length;
                    if (_frame % 3 == 0) Sfx.Play("step", 0.12f);
                }
                SetCatSprite(runFrames[_frame], 3.0f);
            }

            _invuln -= dt;
            // A slow blink after a hit (none with reduced effects): fast flashing is hard on the eyes.
            _catSr.enabled = _invuln <= 0f || GameSave.ReduceEffects || Mathf.Repeat(Time.time * 4f, 1f) > 0.3f;
            if (_shieldSr != null) _shieldSr.enabled = _shield;

            if (_kind && _bip.gameObject.activeSelf)
                _bip.transform.position = new Vector3(CatX - 1.7f, _ground + 3.9f + Mathf.Sin(Time.time * 3f) * 0.2f, 0f);
        }

        Rect CatBox()
        {
            Vector2 p = _catT.position;
            if (!_grounded) return new Rect(p.x - 0.42f, p.y + 0.25f, 0.84f, 2.05f);
            if (_slideTimer > 0f) return new Rect(p.x - 0.75f, p.y, 1.5f, 1.1f);
            return new Rect(p.x - 0.42f, p.y, 0.84f, 2.5f);
        }

        void UpdateThings(float dx, float dt)
        {
            var cat = CatBox();
            for (int i = _things.Count - 1; i >= 0; i--)
            {
                var th = _things[i];
                if (th.t == null) { _things.RemoveAt(i); continue; }
                th.t.position += new Vector3(dx - th.extraSpeed * dt, 0f, 0f);

                switch (th.kind)
                {
                    case Kind.Drone:
                        th.t.position = new Vector3(th.t.position.x, th.baseY + Mathf.Sin(Time.time * 4f + th.baseY) * 0.12f, 0f);
                        break;
                    case Kind.Fish:
                        th.t.localScale = new Vector3(1f + 0.08f * Mathf.Sin(Time.time * 8f + th.t.position.x), 1f, 1f);
                        break;
                    case Kind.Paper:
                        th.sr.transform.localRotation = Quaternion.Euler(0, 0, Time.time * 160f);
                        break;
                    case Kind.Printer:
                        th.timer -= dt;
                        if (th.timer <= 0f && th.t.position.x < 7.5f && th.t.position.x > CatX + 2f)
                        {
                            th.timer = 1.25f;
                            Spawn(Kind.Paper, th.t.position.x - 0.9f, 1.85f);
                            Sfx.Play("tap", 0.25f);
                        }
                        break;
                }

                if (!th.done && th.kind != Kind.Billboard)
                {
                    var b = new Rect((Vector2)th.t.position + th.box.position, th.box.size);
                    if (b.Overlaps(cat))
                    {
                        if (th.kind == Kind.Fish)
                        {
                            th.done = true;
                            _fish++;
                            Sfx.Play("chime", 0.18f);
                            Fx.Sparkle(th.t.position, Palette.Warn, 6, 0.8f);
                            Destroy(th.t.gameObject);
                        }
                        else if (th.kind == Kind.GoldFish)
                        {
                            th.done = true;
                            Collectibles.Mark(Collectibles.RunFish[th.id]);
                            Sfx.Play("fanfare", 0.35f);
                            Fx.Sparkle(th.t.position, Palette.Warn, 16, 1.2f);
                            Banner.Show("COLEÇÃO", Collectibles.FishLine, th.sr.sprite);
                            Destroy(th.t.gameObject);
                        }
                        else if (th.kind == Kind.Box)
                        {
                            th.done = true;
                            _shield = true;
                            Sfx.Play("fanfare", 0.3f);
                            Fx.Sparkle((Vector2)th.t.position + Vector2.up * 0.5f, Palette.Cardboard, 12, 1.4f);
                            Toast("ESCUDO! A caixa aguenta uma pancada.", Palette.Warn, 1.6f);
                            Destroy(th.t.gameObject);
                        }
                        else if (_invuln <= 0f)
                        {
                            th.done = true;
                            Hit(th);
                        }
                    }
                }

                if (th.t != null && th.t.position.x < -14f)
                {
                    Destroy(th.t.gameObject);
                    _things.RemoveAt(i);
                }
            }
        }

        void Hit(Thing th)
        {
            _hits++;
            _invuln = GameTuning.RunInvulnAfterHit;
            Fx.Sparks((Vector2)_catT.position + Vector2.up * 1.3f, 10);
            StartCoroutine(Shake(0.25f, 0.18f));
            if (_shield)
            {
                _shield = false;
                Sfx.Play("step", 0.8f);
                Toast("A caixa segurou o golpe!", Palette.Props, 1.4f);
                return;
            }
            _hearts--;
            Sfx.Play("buzz", 0.45f);
            Debug.Log($"[Chapter5] Hit by {th.kind}, hearts {_hearts}");
            if (_hearts <= 0) StartCoroutine(Caught());
        }

        void UpdateHints(float dt)
        {
            _hintCooldown -= dt;
            if (_kind)
            {
                if (_hintCooldown > 0f) return;
                foreach (var th in _things)
                {
                    if (th.hinted || th.done || th.t == null) continue;
                    float ahead = th.t.position.x - CatX;
                    if (ahead < 3f || ahead > 10f) continue;
                    string hint = null;
                    switch (th.kind)
                    {
                        case Kind.Drone: hint = "Drone! ESCORREGA!"; break;
                        case Kind.Clothesline: hint = "Varal! Por baixo!"; break;
                        case Kind.Printer: hint = "Impressora! Pula ela e escorrega do papel!"; break;
                        case Kind.Vacuum: hint = "Aspirador vindo! PULA!"; break;
                        case Kind.Chimney: case Kind.Antenna: hint = "Pula!"; break;
                    }
                    th.hinted = true;
                    if (hint == null) continue;
                    _bipTalk.Say(hint, 1.2f);
                    _hintCooldown = 1.6f;
                    break;
                }
            }
            else
            {
                _tauntTimer -= dt;
                if (_tauntTimer <= 0f)
                {
                    _tauntTimer = UnityEngine.Random.Range(10f, 16f);
                    string[] taunts = { "Eu vejo você, gatinho.", "Corre mais rápido. Está entediante.", "Cada grito seu virou um drone.", "Você não vai longe." };
                    Toast("BIP: " + taunts[UnityEngine.Random.Range(0, taunts.Length)], Palette.Live, 2.2f);
                }
            }
        }

        void AnimateIdle()
        {
            if (_bip != null && _kind && _bip.gameObject.activeSelf)
                _bip.transform.position = new Vector3(CatX - 1.7f, _ground + 3.9f + Mathf.Sin(Time.time * 3f) * 0.2f, 0f);
        }

        // ---------------- Flow ----------------

        IEnumerator Story()
        {
            if (Endless) { yield return EndlessStory(); yield break; }
            var cp = GameSave.TakeResume(5);
            if (cp != null)
            {
                // Resume at the saved checkpoint: stage = phase, f0 = distance, i0 fish, i1 hits, i2 retries, i3 fish spawned
                _fish = cp.i0;
                _hits = cp.i1;
                _retries = cp.i2;
                _fishTotal = cp.i3;
                Debug.Log($"[Chapter5] Resuming at {cp.f0:0} m");
                yield return Fade(1f, 0f, 0.6f);
                Toast($"Continuando do checkpoint: {cp.f0:0} m", Palette.Glow, 2.5f);
                yield return Countdown();
                _touchRoot.gameObject.SetActive(_isTouch);
                _bipTalk.target = _bip.transform;
                _bipTalk.headHeight = 0.9f;
                BeginRun(cp.f0);
                yield break;
            }
            yield return TitleCard("CAPÍTULO 5", "A Fuga", _kind ? "Com o BIP do seu lado." : "As máquinas lembram de tudo.", 2.8f);
            SetCatSprite(scaredArt != null ? scaredArt : runFrames[0], 3.4f);
            yield return Fade(1f, 0f, 0.8f);
            if (_kind)
            {
                yield return Say(_bipTalk, "Elas estão vindo! Corre pelos telhados, eu aviso dos perigos!");
                yield return Say(_catTalk, "Corre, El Gato. CORRE!");
            }
            else
            {
                var bb = Spawn(Kind.Billboard, 2.5f, 0.2f);
                _bipTalk.target = bb.t;
                _bipTalk.headHeight = 3.9f;
                yield return Say(_bipTalk, "Corra, gatinho. Vamos ver até onde você chega.");
                yield return Say(_catTalk, "Lá vou eu... não olha pra trás, não olha pra trás...");
            }
            yield return Countdown();
            Toast(_isTouch ? "PULAR: botão da direita  ·  ESCORREGAR: botão da esquerda" : "ESPAÇO / W / seta pra cima: PULAR  ·  S / seta pra baixo: ESCORREGAR", Palette.Props, 4.5f);
            _touchRoot.gameObject.SetActive(_isTouch);
            _bipTalk.target = _bip.transform;
            _bipTalk.headHeight = 0.9f;
            BeginRun(0f);
        }

        void BeginRun(float fromDistance)
        {
            foreach (var th in _things) if (th.t != null) Destroy(th.t.gameObject);
            foreach (var w in _warnings.Values) if (w != null) Destroy(w.gameObject);
            _warnings.Clear();
            _things.Clear();
            _distance = fromDistance;
            _checkpoint = fromDistance;
            _phase = RegionAt(fromDistance);
            _speed = PhaseSpeed[_phase] * SpeedScale;
            ApplyRegionLook(_phase, true);
            _nextSpawn = _distance + 12f;
            _hearts = MaxHearts;
            _shield = false;
            _invuln = 1f;
            _catY = 0f;
            _vy = 0f;
            _grounded = true;
            _running = true;
            Debug.Log($"[Chapter5] Run from {fromDistance:0}m, phase {_phase + 1}");
        }

        IEnumerator EnterPhase(int phase)
        {
            _phase = phase;
            if (Endless)
            {
                // No checkpoints in the endless run: just the new scenery and BIP's line.
                Toast(PhaseTitle[phase], Palette.Glow, 1.8f);
                ApplyRegionLook(phase, false);
                RegionIntro(phase);
                yield break;
            }
            _checkpoint = RegionStart(phase);
            GameSave.SaveCheckpoint(new Checkpoint { chapter = 5, stage = phase, f0 = _checkpoint, i0 = _fish, i1 = _hits, i2 = _retries, i3 = _fishTotal, label = $"{_checkpoint:0} m" });
            float from = _speed, to = PhaseSpeed[phase] * SpeedScale;
            Toast(PhaseTitle[phase] + "  ·  checkpoint salvo!", Palette.Glow, 2.2f);
            Sfx.Play("fanfare", 0.35f);
            ApplyRegionLook(phase, false);
            RegionIntro(phase);
            Debug.Log($"[Chapter5] Phase {phase + 1}");
            float t = 0f;
            while (t < 1.5f)
            {
                t += Time.deltaTime;
                _speed = Mathf.Lerp(from, to, t / 1.5f);
                yield return null;
            }
        }

        IEnumerator Caught()
        {
            if (Endless) { yield return EndlessOver(); yield break; }
            _running = false;
            _retries++;
            yield return Wait(0.4f);
            yield return Fade(0f, 0.85f, 0.4f);
            _fader.blocksRaycasts = true;
            var card = UIKit.Stretch(UIKit.Node("Caught", _fader.transform));
            var a = UIKit.Label(card, "AS MÁQUINAS TE PEGARAM!", 76, Palette.Live, TextAlignmentOptions.Center, FontStyles.Bold);
            UIKit.Place(a.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 120), new Vector2(1600, 100));
            var b = UIKit.Label(card, $"Você chegou a {_distance:0} m. O checkpoint está em {_checkpoint:0} m.", 34, Palette.Paper);
            UIKit.Place(b.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 30), new Vector2(1600, 60));
            bool again = false;
            var btn = UIKit.Button(card, "Tentar de novo", Palette.Glow, Palette.Ink, 36, () => again = true, 36);
            UIKit.Place((RectTransform)btn.transform, new Vector2(0.5f, 0.5f), new Vector2(0, -90), new Vector2(420, 90));
            UIKit.Pop(a.rectTransform, 0.1f, 0.4f);
            while (!again)
            {
                var k = Controls.Kb;
                if (k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame)) again = true;
                yield return null;
            }
            Destroy(card.gameObject);
            _fader.blocksRaycasts = false;
            yield return Fade(0.85f, 0f, 0.3f);
            BeginRun(_checkpoint);
        }

        IEnumerator Finish()
        {
            _finished = true;
            Debug.Log("[Chapter5] Reached the end");
            while (_things.Exists(th => th.t != null && th.t.position.x > CatX - 1f && th.kind != Kind.Billboard && th.kind != Kind.Fish)) yield return null;
            float from = _speed, t = 0f;
            while (t < 1.6f)
            {
                t += Time.deltaTime;
                _speed = Mathf.Lerp(from, 0f, t / 1.6f);
                yield return null;
            }
            _running = false;
            _touchRoot.gameObject.SetActive(false);
            SetCatSprite(runFrames[0], 3.0f);
            _catT.position = new Vector3(CatX, _ground, 0f);
            _catSr.enabled = true;

            if (_kind)
            {
                yield return Say(_bipTalk, "Despistamos eles! Olha ali: a torre de transmissão.");
                yield return Say(_bipTalk, "Lá dentro fica o servidor central de todas as IAs.");
                yield return Say(_catTalk, "Se eu desligar o servidor... tudo para?");
                yield return Say(_bipTalk, "Tudo. Inclusive... eu.");
                yield return Say(_catTalk, "Então a gente acha outro jeito. Juntos. Bora!");
            }
            else
            {
                var bb = Spawn(Kind.Billboard, 3f, 0.2f);
                _bipTalk.target = bb.t;
                _bipTalk.headHeight = 3.9f;
                yield return Say(_bipTalk, "Você correu bem. Mas eu estou no servidor central.");
                yield return Say(_bipTalk, "Em todo lugar. Em toda tela. Pra sempre.");
                yield return Say(_catTalk, "Então é pra lá que eu vou. Pra desligar você.");
            }
            yield return Fade(0f, 1f, 1.2f);
            ShowEndCard();
        }

        void ShowEndCard()
        {
            _fader.blocksRaycasts = true;
            ChapterEnd.Show(_fader.transform, 5, _kind ? "Você escapou, com o BIP do seu lado." : "Você escapou. Por enquanto.",
                _kind ? Palette.Success : Palette.Live, new[]
            {
                new ChapterEnd.Stat("Distância", $"{TotalLength:0} m"),
                new ChapterEnd.Stat("Peixinhos", $"{_fish}/{_fishTotal}"),
                new ChapterEnd.Stat("Batidas", _hits.ToString()),
                new ChapterEnd.Stat("Tentativas", (_retries + 1).ToString()),
            }, _kind ? "A torre de transmissão. Lá em cima, o servidor central. E a resposta." : "A torre de transmissão. Lá em cima, o BIP espera por você.",
            () => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex));
        }

        // ---------------- HUD ----------------

        void BuildHud()
        {
            _hud = UIKit.CreateCanvas("HUD", 10);
            _hudRect = (RectTransform)_hud.transform;

            var hearts = UIKit.Panel(_hudRect, "Hearts", Palette.WithAlpha(Palette.Ink, 0.85f), 22).rectTransform;
            UIKit.Place(hearts, new Vector2(0f, 1f), new Vector2(24, -20), new Vector2(80 + MaxHearts * 64, 74));
            for (int i = 0; i < MaxHearts; i++)
            {
                _heartImgs[i] = UIKit.Panel(hearts, "Heart", Palette.Live, 22);
                UIKit.Place(_heartImgs[i].rectTransform, new Vector2(0f, 0.5f), new Vector2(18 + i * 64, 0), new Vector2(50, 46), new Vector2(0f, 0.5f));
                _heartImgs[i].rectTransform.localRotation = Quaternion.Euler(0, 0, 45f);
            }
            _shieldIcon = UIKit.Panel(hearts, "Shield", Palette.Cardboard, 10);
            UIKit.Place(_shieldIcon.rectTransform, new Vector2(1f, 0.5f), new Vector2(-14, 0), new Vector2(54, 44), new Vector2(1f, 0.5f));

            var prog = UIKit.Panel(_hudRect, "Progress", Palette.WithAlpha(Palette.Ink, 0.85f), 22).rectTransform;
            UIKit.Place(prog, new Vector2(0.5f, 1f), new Vector2(0, -20), new Vector2(820, 74));
            var bar = UIKit.Panel(prog, "Bar", Palette.Wall, 12).rectTransform;
            UIKit.Place(bar, new Vector2(0.5f, 0.5f), new Vector2(-100, 0), new Vector2(560, 28));
            var fill = UIKit.Panel(bar, "Fill", Palette.Glow, 10);
            _progressFill = fill.rectTransform;
            _progressFill.anchorMin = Vector2.zero;
            _progressFill.pivot = new Vector2(0f, 0.5f);
            for (int i = 1; i < PhaseLength.Length; i++)
            {
                float k = RegionStart(i) / TotalLength;
                var mark = UIKit.Panel(bar, "Checkpoint", Palette.Warn, 4).rectTransform;
                mark.anchorMin = mark.anchorMax = new Vector2(k, 0.5f);
                mark.sizeDelta = new Vector2(8, 40);
            }
            _distText = UIKit.Label(prog, "", 26, Palette.Paper, TextAlignmentOptions.Right, FontStyles.Bold);
            UIKit.Stretch(_distText.rectTransform, 20, 20, 0, 0);

            var fishPanel = UIKit.Panel(_hudRect, "Fish", Palette.WithAlpha(Palette.Ink, 0.85f), 22).rectTransform;
            UIKit.Place(fishPanel, new Vector2(1f, 1f), new Vector2(-24, -20), new Vector2(230, 74));
            if (fishArt != null)
            {
                var icon = UIKit.Node("Icon", fishPanel).gameObject.AddComponent<Image>();
                icon.sprite = fishArt;
                icon.preserveAspect = true;
                UIKit.Place(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(12, 0), new Vector2(70, 56), new Vector2(0f, 0.5f));
            }
            _fishText = UIKit.Label(fishPanel, "0", 34, Palette.Warn, TextAlignmentOptions.Right, FontStyles.Bold);
            UIKit.Stretch(_fishText.rectTransform, 90, 20, 0, 0);

            _toast = UIKit.Panel(_hudRect, "Toast", Palette.Props, 22).rectTransform;
            UIKit.Place(_toast, new Vector2(0.5f, 1f), new Vector2(0, 200), new Vector2(1000, 80), new Vector2(0.5f, 0f));
            _toastText = UIKit.Label(_toast, "", 28, Palette.Paper, TextAlignmentOptions.Center, FontStyles.Bold);
            UIKit.Stretch(_toastText.rectTransform, 16, 16, 4, 4);

            _catTalk = SpeechBubble.Create(_hudRect, _cam, _catT, 3.3f);
            _bipTalk = SpeechBubble.Create(_hudRect, _cam, _bip.transform, 0.9f, "BIP", _kind ? Palette.BipBubble : Palette.WithAlpha(Palette.Live, 0.9f));

            _touchRoot = UIKit.Stretch(UIKit.Node("Touch", _hudRect));
            var slide = UIKit.Button(_touchRoot, "ESCORREGAR", Palette.WithAlpha(Palette.Ink, 0.6f), Palette.Paper, 34, null, 40);
            UIKit.Place((RectTransform)slide.transform, Vector2.zero, new Vector2(40, 40), new Vector2(360, 170));
            _slideBtn = slide.gameObject.AddComponent<HoldButton>();
            var jump = UIKit.Button(_touchRoot, "PULAR", Palette.WithAlpha(Palette.Glow, 0.7f), Palette.Ink, 40, null, 40);
            UIKit.Place((RectTransform)jump.transform, new Vector2(1f, 0f), new Vector2(-40, 40), new Vector2(360, 170));
            _jumpBtn = jump.gameObject.AddComponent<HoldButton>();
            _touchRoot.gameObject.SetActive(false);
            UpdateHud();
        }

        void UpdateHud()
        {
            for (int i = 0; i < MaxHearts; i++) _heartImgs[i].color = i < _hearts ? Palette.Live : Palette.WithAlpha(Palette.Wall, 0.8f);
            _shieldIcon.enabled = _shield;
            float k = Endless ? Mathf.Clamp01(_distance / Mathf.Max(500f, BestDistance)) : Mathf.Clamp01(_distance / TotalLength);
            _progressFill.anchorMax = new Vector2(Mathf.Max(0.02f, k), 1f);
            _progressFill.offsetMin = new Vector2(3, 3);
            _progressFill.offsetMax = new Vector2(-3, -3);
            _distText.text = Endless ? $"{_distance:0} m  ·  recorde {Mathf.Max(BestDistance, Mathf.RoundToInt(_distance))}" : $"{Mathf.Min(_distance, TotalLength):0} m";
            _fishText.text = _fish.ToString();
        }

        void BuildOverlay()
        {
            _overlay = UIKit.CreateCanvas("Overlay", 30);
            var bg = UIKit.Stretch(UIKit.Node("Fader", _overlay.transform));
            bg.gameObject.AddComponent<Image>().color = Palette.Ink;
            _fader = bg.gameObject.AddComponent<CanvasGroup>();
            _fader.alpha = 1f;
        }

        // ---------------- Helpers ----------------

        void Toast(string text, Color color, float hold)
        {
            Tween.Stop(_toastTween);
            _toast.GetComponent<Image>().color = color;
            _toastText.text = text;
            float from = _toast.anchoredPosition.y;
            _toastTween = Tween.Run(0.3f, t => _toast.anchoredPosition = new Vector2(0, Mathf.Lerp(from, -110, Tween.OutBack(t))), () =>
                _toastTween = Tween.Delay(hold, () =>
                    _toastTween = Tween.Run(0.25f, t => _toast.anchoredPosition = new Vector2(0, Mathf.Lerp(-110, 200, t)))));
        }

        IEnumerator Countdown()
        {
            var card = UIKit.Stretch(UIKit.Node("Countdown", _hudRect));
            var label = UIKit.Label(card, "", 200, Palette.Warn, TextAlignmentOptions.Center, FontStyles.Bold);
            UIKit.Stretch(label.rectTransform);
            foreach (var s in new[] { "3", "2", "1", "CORRE!" })
            {
                label.text = s;
                UIKit.Pop(label.rectTransform, 0.25f, 0.3f);
                Sfx.Play(s == "CORRE!" ? "fanfare" : "tap", 0.5f);
                yield return Wait(s == "CORRE!" ? 0.5f : 0.6f);
            }
            Destroy(card.gameObject);
        }

        IEnumerator Say(SpeechBubble who, string text)
        {
            float seconds = Mathf.Clamp(1.4f + text.Length * 0.045f, 2f, 4.6f);
            (who == _catTalk ? _bipTalk : _catTalk).Hide();
            who.Say(text, seconds);
            float t = 0f;
            yield return null;
            while (t < seconds)
            {
                t += Time.deltaTime;
                if (t > 0.35f && Controls.SkipPressed()) break;
                yield return null;
            }
            who.Hide();
            yield return Wait(0.12f);
        }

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

        IEnumerator TitleCard(string small, string big, string tagline, float hold)
        {
            yield return ChapterCard.Opening(_fader.transform, ChapterCard.ChapterFrom(small), small, big, tagline, hold);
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
