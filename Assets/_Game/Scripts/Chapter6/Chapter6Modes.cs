using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ElGato
{
    // Extra modes in the tower scene, both outside the campaign (no checkpoint, no "Continuar" change):
    //  - Torre infinita: stealth floors one after another (the two proven layouts, mirrored at random, five room arts,
    //    robots a bit faster each floor), 3 lives, record of floors.
    //  - Arena do chefão: only the boss fight, against the clock; best time and wins are saved.
    public partial class Chapter6Director
    {
        public enum Mode { Campaign, Tower, Arena }
        public static Mode CurrentMode;
        public static bool ExtraMode => CurrentMode != Mode.Campaign;

        public const string TowerBestKey = "ElGato.TowerBest", ArenaBestKey = "ElGato.ArenaBestTime", ArenaWinsKey = "ElGato.ArenaWins";
        public static int TowerBest => PlayerPrefs.GetInt(TowerBestKey, 0);
        public static float ArenaBestTime => PlayerPrefs.GetFloat(ArenaBestKey, 0f);
        public static int ArenaWins => PlayerPrefs.GetInt(ArenaWinsKey, 0);

        public static void StartMode(Mode mode)
        {
            bool daily = Daily.Active; // "again" after a daily run stays a daily run
            GameSave.ClearModes();
            Daily.Active = daily;
            CurrentMode = mode;
            SceneManager.LoadScene("Chapter6");
        }

        bool _mirror;
        int _lives;
        float _arenaTime;
        bool _arenaClock;
        TextMeshProUGUI _modeText;
        Transform _termArt;

        // Painting x, mirrored when the floor is flipped.
        float Mx(float px) => _mirror ? 1672f - px : px;

        static readonly string[] TowerArts = { null, "Regions/Room_ServerHall2", "Modes/Room_Tower_A", "Modes/Room_Tower_B", "Modes/Room_Tower_C",
            "Modes/Room_Tower_D", "Modes/Room_Tower_E", "Modes/Room_Tower_F" };
        static readonly string[] TowerNames = { "Sala dos servidores", "Segurança máxima", "Arquivo de dados", "Refrigeração", "Laboratório da IA",
            "Fábrica de robôs", "Cofre de senhas", "Jardim suspenso da IA" };
        // Per room: hiding crate and robot look (null robot = the classic guard with its walk cycle).
        static readonly string[] TowerCrates = { "Server", "Server", "Server", "Ice", "Lab", "Server", "Server", "Lab" };
        static readonly string[] TowerRobots = { null, "Gold", null, "Ice", "Lab", "Gold", "Gold", "Lab" };

        Sprite[] RobotFor(int art)
        {
            var name = TowerRobots[art];
            var s = name != null ? Resources.Load<Sprite>("Modes/Prop_Robot_" + name) : null;
            return s != null ? new[] { s } : guardFrames;
        }

        TextMeshProUGUI ModeLabel()
        {
            if (_modeText != null) return _modeText;
            _modeText = UIKit.Label(_hudRect, "", 30, Palette.Paper, TextAlignmentOptions.TopRight, FontStyles.Bold);
            UIKit.Place(_modeText.rectTransform, new Vector2(1f, 1f), new Vector2(-40, -110), new Vector2(700, 90), new Vector2(1f, 1f));
            return _modeText;
        }

        // ---------------- Torre infinita ----------------

        IEnumerator TowerRun()
        {
            Debug.Log("[Chapter6] Tower run");
            yield return ChapterCard.Opening(_fader.transform, Resources.Load<Sprite>("Modes/Open_Tower"), "MODO EXTRA", "Torre infinita",
                Daily.Active ? $"Desafio do dia: {Daily.TodayChallenge.Goal}" : $"Quantos andares você sobe sem ser pego?  ·  recorde: {TowerBest}", 2.8f);
            _lives = 3;
            int floor = 1;
            var rng = new System.Random();
            while (true)
            {
                int art = floor <= 2 ? floor - 1 : rng.Next(TowerArts.Length);
                int layout = floor == 1 ? 1 : floor == 2 ? 2 : rng.Next(10) < 6 ? 2 : 1;
                _mirror = floor > 2 && rng.Next(2) == 0;
                bool cleared = false;
                yield return TowerFloor(floor, art, layout, r => cleared = r);
                if (!cleared) break;
                if (floor > TowerBest) { PlayerPrefs.SetInt(TowerBestKey, floor); PlayerPrefs.Save(); }
                Daily.Report(Daily.Kind.Tower, floor);
                floor++;
            }
            yield return TowerOver(floor - 1);
        }

        float TowerSpeed(int floor) => 1f + Mathf.Min(0.15f, 0.025f * (floor - 1));

        IEnumerator TowerFloor(int floor, int art, int layout, System.Action<bool> result)
        {
            _floor = layout;
            var lift = Resources.Load<Sprite>("Modes/Card_Elevator");
            if (lift != null) yield return ChapterCard.Opening(_fader.transform, lift, "SUBINDO...", $"ANDAR {floor}", TowerNames[art], 1.8f);
            else yield return FloorCard($"ANDAR {floor}", TowerNames[art]);
            bool hacked = false, done = false;
            var quiz = TerminalQuiz.Tower[(floor - 1) % TerminalQuiz.Tower.Length];
            var roomArt = TowerArts[art] == null ? hallArt : Resources.Load<Sprite>(TowerArts[art]);
            bool painted = art <= 1; // the two server halls have crates and a terminal painted in
            float termX = Mx(1071f);

            void Setup()
            {
                SetRoom(roomArt != null ? roomArt : hallArt, 645);
                _bg.flipX = _mirror;
                PlaceCat(Mx(22), !_mirror);
                ShowBip(_kind);
                float k = TowerSpeed(floor);
                Guard G(float x, float min, float max, bool right, float speed)
                {
                    float a = Img(Mx(min), 0).x, b = Img(Mx(max), 0).x;
                    var g = Guard.Create(RobotFor(art), Img(Mx(x), 0).x, _floorY, Mathf.Min(a, b), Mathf.Max(a, b), 3.0f, _mirror ? !right : right);
                    if (speed > 0f) g.speed = speed * GameTuning.GuardSpeedScale;
                    g.speed *= k;
                    _guards.Add(g);
                    return g;
                }
                float[] hides;
                if (layout == 1)
                {
                    G(640, 400, 980, true, 0f);
                    hides = new[] { 450f, 1230f };
                }
                else
                {
                    G(620, 380, 760, false, 0f);
                    G(1340, 1230, 1440, true, 1.9f);
                    hides = new[] { 450f, 860f, 1230f };
                }
                foreach (var hx in hides)
                {
                    bool needsCrate = !painted || (layout == 2 && hx == 860f && art == 0);
                    var crateSprite = Resources.Load<Sprite>("Modes/Prop_Crate_" + TowerCrates[art]) ?? crateArt;
                    if (needsCrate && crateSprite != null) _temp.Add(MakeCrate(crateSprite, Img(Mx(hx), 0).x).gameObject);
                    Interactable spot = null;
                    spot = AddSpot("Hide", Mx(hx), 1.3f, "Esconder atrás da caixa", 0.7f, () => ToggleHide(spot), Palette.Props);
                }
                Interactable terminal = null;
                terminal = AddSpot("Terminal", termX, 2.2f, hacked ? "Desligar os robôs (5 s)" : "Hackear o terminal", 0.7f, () =>
                {
                    if (hacked)
                    {
                        foreach (var g in _guards) g.Stun(5f);
                        Sfx.Play("chime", 0.5f);
                        Toast("Robôs desligados por 5 segundos. CORRE pra porta!", Palette.Success, 2.5f);
                        return;
                    }
                    StartCoroutine(Hack(quiz, ok =>
                    {
                        if (!ok) return;
                        hacked = true;
                        Sfx.Play("chime", 0.5f);
                        foreach (var g in _guards) g.Stun(5f);
                        TerminalOn(_termArt);
                        Toast("Porta destrancada! CORRE pra porta!", Palette.Success, 2.5f);
                        if (terminal != null) terminal.prompt = "Desligar os robôs (5 s)";
                        AddSpot("Door", Mx(1489), 2.2f, "Subir para o próximo andar", 0.6f, () => done = true, Palette.Success);
                        Objective("Chegue na porta sem ser visto");
                    }));
                }, Palette.Live);
                if (!painted)
                {
                    var t = new GameObject("TermArt").transform;
                    t.position = new Vector3(Img(termX, 0).x, _floorY + 1.2f, 0f);
                    BuildTerminal(t);
                    _temp.Add(t.gameObject);
                    _termArt = t;
                    if (hacked) TerminalOn(t);
                }
                if (hacked) AddSpot("Door", Mx(1489), 2.2f, "Subir para o próximo andar", 0.6f, () => done = true, Palette.Success);
                Objective(hacked ? "Chegue na porta" : "Hackeie o terminal sem ser visto, depois a porta");
                ModeLabel().text = $"ANDAR {floor}  ·  recorde {Mathf.Max(TowerBest, floor - 1)}\n<size=80%><color=#FF747C>vidas: {_lives}/3</color></size>";
            }

            Setup();
            yield return Fade(1f, 0f, 0.5f);
            if (floor == 1) Toast(_isTouch ? "< > andar  ·  Interagir: esconder / hackear" : "A/D andar  ·  E: esconder / hackear / porta", Palette.Props, 3f);
            Stealth();
            while (!done)
            {
                if (_caught)
                {
                    _caught = false;
                    _lives--;
                    yield return CaughtRoutine();
                    if (_lives <= 0) { _bg.flipX = false; result(false); yield break; }
                    Setup();
                    yield return Fade(1f, 0f, 0.4f);
                    Toast($"Restam {_lives} {(_lives == 1 ? "vida" : "vidas")}. Do começo do andar!", Palette.Warn, 2.2f);
                    Stealth();
                }
                yield return null;
            }
            Busy();
            Sfx.Play("chime", 0.4f);
            yield return Fade(0f, 1f, 0.5f);
            _bg.flipX = false;
            ClearRoom();
            result(true);
        }

        IEnumerator TowerOver(int floors)
        {
            Debug.Log($"[Chapter6] Tower over: {floors} floors (record {TowerBest})");
            bool record = floors > 0 && floors >= TowerBest;
            yield return ModeOver("End_Tower", record ? "NOVO RECORDE!" : "OS ROBÔS TE PEGARAM!", $"{floors} {(floors == 1 ? "andar" : "andares")}  ·  recorde: {TowerBest}",
                record, "Subir de novo", () => StartMode(Mode.Tower));
        }

        // ---------------- Arena do chefão ----------------

        IEnumerator ArenaRun()
        {
            Debug.Log("[Chapter6] Arena");
            string best = Daily.Active ? $"Desafio do dia: {Daily.TodayChallenge.Goal}" : ArenaBestTime > 0f ? $"melhor tempo: {Clock(ArenaBestTime)}" : "vença a IA o mais rápido que puder";
            yield return ChapterCard.Opening(_fader.transform, Resources.Load<Sprite>("Modes/Open_Arena"), "MODO EXTRA", "Arena do chefão", best, 2.8f);
            _arenaTime = 0f;
            _arenaClock = true;
            yield return BossFight(0);
            _arenaClock = false;
            float t = _arenaTime;
            bool record = ArenaBestTime <= 0f || t < ArenaBestTime;
            if (record) PlayerPrefs.SetFloat(ArenaBestKey, t);
            PlayerPrefs.SetInt(ArenaWinsKey, ArenaWins + 1);
            PlayerPrefs.Save();
            Daily.Report(Daily.Kind.Arena, t);
            Debug.Log($"[Chapter6] Arena won in {t:0.0}s (record {record})");
            yield return Fade(0f, 0.85f, 0.4f);
            yield return ModeOver("End_Arena", record ? "NOVO RECORDE!" : "IA DERROTADA!", $"Tempo: {Clock(t)}  ·  melhor: {Clock(ArenaBestTime)}  ·  vitórias: {ArenaWins}",
                record, "Lutar de novo", () => StartMode(Mode.Arena));
        }

        public static string Clock(float s) => $"{(int)(s / 60f)}:{(int)(s % 60f):00}";

        void UpdateModes()
        {
            if (!_arenaClock) return;
            if (_state == State.Boss && !_quizOpen) _arenaTime += Time.deltaTime;
            ModeLabel().text = $"TEMPO {Clock(_arenaTime)}" + (ArenaBestTime > 0f ? $"\n<size=75%><color=#A8B5C8>melhor {Clock(ArenaBestTime)}</color></size>" : "");
        }

        // ---------------- Shared end screen ----------------

        IEnumerator ModeOver(string artName, string title, string line, bool record, string againLabel, System.Action again)
        {
            Busy();
            if (_modeText != null) _modeText.text = "";
            _fader.alpha = Mathf.Max(_fader.alpha, 0.85f);
            _fader.blocksRaycasts = true;
            var art = Resources.Load<Sprite>("Modes/" + artName);
            RectTransform card;
            TextMeshProUGUI a, b;
            if (art != null)
            {
                // Painted end screen: the scene on the right, title and buttons in the dark left column.
                var frame = ChapterCard.Backdrop(_fader.transform, art, out _);
                card = frame.parent != null ? (RectTransform)frame.parent : frame;
                var plate = UIKit.Panel(frame, "Plate", Palette.WithAlpha(Palette.Ink, 0.82f), 24).rectTransform;
                plate.anchorMin = new Vector2(0.03f, 0.22f);
                plate.anchorMax = new Vector2(0.47f, 0.8f);
                plate.offsetMin = plate.offsetMax = Vector2.zero;
                var col = ChapterCard.LeftColumn(frame, 0.05f, 0.46f);
                a = UIKit.Label(col, title, 66, record ? Palette.Warn : Palette.Live, TextAlignmentOptions.Left, FontStyles.Bold);
                UIKit.Place(a.rectTransform, new Vector2(0f, 0.5f), new Vector2(0, 170), new Vector2(760, 90), new Vector2(0f, 0.5f));
                a.enableAutoSizing = true; a.fontSizeMin = 30; a.fontSizeMax = 66;
                b = UIKit.Label(col, line.Replace("  ·  ", "\n"), 40, Palette.Paper, TextAlignmentOptions.TopLeft);
                UIKit.Place(b.rectTransform, new Vector2(0f, 0.5f), new Vector2(0, 30), new Vector2(760, 170), new Vector2(0f, 0.5f));
                yield return null;
                int pick = 0;
                var again2 = UIKit.Button(col, againLabel, Palette.Glow, Palette.Ink, 32, () => pick = 1, 28);
                UIKit.Place((RectTransform)again2.transform, new Vector2(0f, 0.5f), new Vector2(0, -150), new Vector2(380, 86), new Vector2(0f, 0.5f));
                var menu2 = UIKit.Button(col, "Menu", Palette.Props, Palette.Paper, 32, () => pick = 2, 28);
                UIKit.Place((RectTransform)menu2.transform, new Vector2(0f, 0.5f), new Vector2(400, -150), new Vector2(260, 86), new Vector2(0f, 0.5f));
                UIKit.Pop(a.rectTransform, 0.12f, 0.4f);
                if (record) Sfx.Play("fanfare", 0.5f);
                while (pick == 0)
                {
                    var k = Controls.Kb;
                    if (k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame)) pick = 1;
                    if (k != null && k.escapeKey.wasPressedThisFrame) pick = 2;
                    yield return null;
                }
                if (pick == 1) again();
                else { GameSave.ClearModes(); GameSave.ToMenu(); }
                yield break;
            }
            card = UIKit.Stretch(UIKit.Node("ModeOver", _fader.transform));
            a = UIKit.Label(card, title, 76, record ? Palette.Warn : Palette.Live, TextAlignmentOptions.Center, FontStyles.Bold);
            UIKit.Place(a.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 160), new Vector2(1600, 100));
            b = UIKit.Label(card, line, 38, Palette.Paper);
            UIKit.Place(b.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 50), new Vector2(1600, 80));
            UIKit.Pop(a.rectTransform, 0.12f, 0.4f);
            if (record) { Sfx.Play("fanfare", 0.5f); Fx.Sparkle(new Vector2(0f, 2f), Palette.Warn, 20, 2.4f); }
            int choice = 0;
            var again1 = UIKit.Button(card, againLabel, Palette.Glow, Palette.Ink, 34, () => choice = 1, 30);
            UIKit.Place((RectTransform)again1.transform, new Vector2(0.5f, 0.5f), new Vector2(-220, -90), new Vector2(400, 90));
            var menu = UIKit.Button(card, "Menu", Palette.Props, Palette.Paper, 34, () => choice = 2, 30);
            UIKit.Place((RectTransform)menu.transform, new Vector2(0.5f, 0.5f), new Vector2(220, -90), new Vector2(300, 90));
            while (choice == 0)
            {
                var k = Controls.Kb;
                if (k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame)) choice = 1;
                if (k != null && k.escapeKey.wasPressedThisFrame) choice = 2;
                yield return null;
            }
            if (choice == 1) again();
            else { GameSave.ClearModes(); GameSave.ToMenu(); }
        }
    }
}
