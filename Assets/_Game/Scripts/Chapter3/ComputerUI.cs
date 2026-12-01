using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ElGato
{
    // El Gato's home PC ("PeixeOS"): Freelas (real bug fixing), Estudo (lessons + quiz), Montar PC.
    public class ComputerUI : MonoBehaviour
    {
        public event Action Closed;
        public event Action AssembleRequested;
        public event Action<CodePuzzle, int> JobDone;   // puzzle, money earned
        public event Action<Lesson, bool> LessonDone;   // lesson, tier went up

        public bool IsOpen { get; private set; }

        RectTransform _monitor, _content, _toast, _desk, _window, _screen;
        TextMeshProUGUI _logo;

        // Text never smaller than ~13 px on the real screen (small phones), in canvas units.
        float Min(float size, float px)
        {
            var c = GetComponentInParent<Canvas>();
            float s = c != null ? Mathf.Max(0.1f, c.rootCanvas.scaleFactor) : 1f;
            return Mathf.Max(size, UIKit.MinPx(px, px * 1.2f) / s); // on a phone: ~15 dp for 12.5 px
        }
        CanvasGroup _group;
        TextMeshProUGUI _status, _toastText;
        Coroutine _toastTween;
        static readonly Vector2 MonitorPos = Vector2.zero;

        public static ComputerUI Create(Transform canvas)
        {
            var rt = UIKit.Stretch(UIKit.Node("Computer", canvas));
            var ui = rt.gameObject.AddComponent<ComputerUI>();
            ui.Build();
            rt.gameObject.SetActive(false);
            return ui;
        }

        static string Code(string s) => "<mspace=0.56em><noparse>" + s + "</noparse></mspace>";

        void Build()
        {
            _group = gameObject.AddComponent<CanvasGroup>();
            gameObject.AddComponent<Image>().color = Palette.WithAlpha(Palette.Ink, 0.85f);

            _monitor = UIKit.Panel(transform, "Monitor", Palette.Ink, 40).rectTransform;
            UIKit.Place(_monitor, new Vector2(0.5f, 0.5f), MonitorPos, new Vector2(1620, 960));
            var screen = UIKit.Panel(_monitor, "Screen", PeixeCode.Bar, 22).rectTransform;
            _screen = screen;
            UIKit.Stretch(screen, 26, 26, 26, 26);
            screen.gameObject.AddComponent<RectMask2D>();
            var wall = Resources.Load<Sprite>("PeixeOS_Wallpaper");
            if (wall != null)
            {
                var wp = UIKit.Node("Wallpaper", screen).gameObject.AddComponent<Image>();
                UIKit.Stretch(wp.rectTransform);
                wp.sprite = wall;
                wp.raycastTarget = false;
                var fit = wp.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fit.aspectRatio = wall.rect.width / wall.rect.height;
            }

            var bar = UIKit.Panel(screen, "Taskbar", PeixeCode.Bar, 0).rectTransform;
            UIKit.TopStretch(bar, 64, 0);
            _logo = UIKit.Label(bar, "<color=#56E2EA>><(°></color> PeixeOS", 32, PeixeCode.Text, TextAlignmentOptions.Left, FontStyles.Bold);
            var logo = _logo;
            UIKit.Stretch(logo.rectTransform, 24, 24, 0, 0);
            _status = UIKit.Label(bar, "", 28, PeixeCode.Text, TextAlignmentOptions.Center, FontStyles.Bold);
            _status.enableAutoSizing = true;
            _status.fontSizeMin = 14;
            _status.fontSizeMax = 28;
            UIKit.Stretch(_status.rectTransform, 340, 200, 0, 0);
            var off = UIKit.Button(bar, "Desligar", Palette.Danger, Palette.White, 26, Close, 16);
            UIKit.Place((RectTransform)off.transform, new Vector2(1f, 0.5f), new Vector2(-12, 0), new Vector2(170, 48), new Vector2(1f, 0.5f));

            // Desktop (icons over the wallpaper)
            _desk = UIKit.Node("Desktop", screen);
            UIKit.Stretch(_desk, 30, 30, 86, 24);

            // App window for the light apps (Estudo, Meu Jogo, lessons)
            _window = UIKit.Panel(screen, "Window", Palette.ScreenBg, 18).rectTransform;
            UIKit.Stretch(_window, 18, 18, 76, 14);
            _content = UIKit.Node("Content", _window);
            UIKit.Stretch(_content, 22, 22, 18, 18);

            _toast = UIKit.Panel(screen, "Toast", Palette.Ink, 22).rectTransform;
            UIKit.Place(_toast, new Vector2(0.5f, 0f), new Vector2(0, -120), new Vector2(1100, 86), new Vector2(0.5f, 0f));
            _toastText = UIKit.Label(_toast, "", 28, Palette.Paper);
            UIKit.Stretch(_toastText.rectTransform, 20, 20, 6, 6);
        }

        void OnEnable() => Progress.Changed += RefreshStatus;
        void OnDisable() => Progress.Changed -= RefreshStatus;

        void RefreshStatus()
        {
            var d = Progress.D;
            _status.text = FreelanceCareer.Active
                ? $"Dia {d.day}  ·  R$ {d.money}  ·  Energia {d.energy}/{Progress.MaxEnergy}  ·  {FreelanceCareer.RankName}  ·  Rep. {d.reputation:0.#}/{Progress.MaxReputation:0}"
                : $"Dia {d.day}  ·  R$ {d.money}  ·  Energia {d.energy}/{Progress.MaxEnergy}  ·  {GameData.TierNames[Progress.Tier]}  ·  {Progress.ReputationText}";
        }

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            gameObject.SetActive(true);
            _status.fontSizeMax = Min(28f, 13f);
            _logo.fontSize = Min(32f, 14f);
            RefreshStatus();
            ShowDesktop();
            Sfx.Play("open", 0.4f);
            Tween.Run(0.35f, t =>
            {
                _group.alpha = Mathf.Clamp01(t * 2f);
                _monitor.localScale = Vector3.one * Mathf.LerpUnclamped(0.9f, 1f, Tween.OutBack(t));
            });
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            _mission = null;
            CloseCode();
            Sfx.Play("close", 0.4f);
            Tween.Run(0.2f, t => _group.alpha = 1f - t, () =>
            {
                gameObject.SetActive(false);
                Closed?.Invoke();
            });
        }

        public void Toast(string text, Color color)
        {
            Tween.Stop(_toastTween);
            _toast.GetComponent<Image>().color = color;
            _toastText.text = text;
            float from = _toast.anchoredPosition.y;
            _toastTween = Tween.Run(0.3f, t => _toast.anchoredPosition = new Vector2(0, Mathf.Lerp(from, 20, Tween.OutBack(t))), () =>
                _toastTween = Tween.Delay(2.6f, () =>
                    _toastTween = Tween.Run(0.25f, t => _toast.anchoredPosition = new Vector2(0, Mathf.Lerp(20, -120, t)))));
        }

        CardumeBrowser _browserView;

        void Clear()
        {
            CloseCode();
            if (_browserView != null) Destroy(_browserView.gameObject);
            _browserView = null;
            if (_jobsView != null) Destroy(_jobsView.gameObject);
            _jobsView = null;
            for (int i = _desk.childCount - 1; i >= 0; i--) Destroy(_desk.GetChild(i).gameObject);
            _window.gameObject.SetActive(true);
            for (int i = _content.childCount - 1; i >= 0; i--) Destroy(_content.GetChild(i).gameObject);
        }

        TextMeshProUGUI Header(string text, float top = 0f, float size = 44f)
        {
            var h = UIKit.Label(_content, text, size, Palette.Ink, TextAlignmentOptions.Left, FontStyles.Bold);
            UIKit.TopStretch(h.rectTransform, size + 16, top);
            return h;
        }

        Button BackButton(Action onClick, string label = "Voltar")
        {
            var b = UIKit.Button(_content, label, Palette.Props, Palette.Paper, 26, () => onClick(), 18);
            UIKit.Place((RectTransform)b.transform, new Vector2(1f, 1f), Vector2.zero, new Vector2(200, 56));
            return b;
        }

        // ---------------- Desktop ----------------

        void ShowDesktop()
        {
            Clear();
            _window.gameObject.SetActive(false);

            int partsLeft = GameData.Parts.Length - Progress.D.parts.Count;
            var urgent = Progress.UrgentToday();
            int jobs = 0;
            foreach (var p in GameData.Puzzles) if (PeixeJobs.StateOf(p) == PeixeJobs.JobState.Available || PeixeJobs.StateOf(p) == PeixeJobs.JobState.Urgent) jobs++;

            // Icon grid on the left, two columns, like a real desktop.
            int slot = 0;
            Button Icon(string glyph, string name, string sub, Color color, Action onClick, int badge = 0)
            {
                int col = slot % 2, row = slot / 2;
                slot++;
                var b = UIKit.Button(_desk, "", PeixeCode.WithAlpha(PeixeCode.PanelBg, 0.88f), PeixeCode.Text, Min(26f, 13.5f), () => onClick(), 22);
                var rt = (RectTransform)b.transform;
                UIKit.Place(rt, new Vector2(0f, 1f), new Vector2(col * 262f, -row * 262f), new Vector2(248, 248), new Vector2(0f, 1f));
                var tile = UIKit.Panel(rt, "Tile", color, 22).rectTransform;
                UIKit.Place(tile, new Vector2(0.5f, 1f), new Vector2(0, -16), new Vector2(104, 104), new Vector2(0.5f, 1f));
                var g = UIKit.Label(tile, glyph, 46, PeixeCode.Bar, TextAlignmentOptions.Center, FontStyles.Bold);
                g.font = PeixeCode.Mono;
                UIKit.Stretch(g.rectTransform);
                var label = b.GetComponentInChildren<TextMeshProUGUI>();
                label.text = $"<b>{name}</b>\n<size={Min(19f, 11.5f):0}><color=#A8B5C8>{sub}</color></size>";
                label.alignment = TextAlignmentOptions.Top;
                UIKit.Stretch(label.rectTransform, 8, 8, 128, 8);
                if (badge > 0)
                {
                    var bd = UIKit.Panel(rt, "Badge", Palette.Danger, 20).rectTransform;
                    UIKit.Place(bd, new Vector2(1f, 1f), new Vector2(-30, -8), new Vector2(46, 40), new Vector2(1f, 1f));
                    var bt = UIKit.Label(bd, badge.ToString(), 24, Palette.White, TextAlignmentOptions.Center, FontStyles.Bold);
                    UIKit.Stretch(bt.rectTransform);
                }
                return b;
            }
            Icon("</>", "PeixeJobs", urgent != null ? "<color=#FF747C>1 urgente hoje!</color>" : "Freelas", PeixeCode.Cyan, ShowFreelas, jobs);
            Icon("Aa", "Estudo", $"{Progress.D.lessons.Count}/{GameData.Lessons.Length} aulas", Palette.Warn, ShowStudy);
            Icon("▶", "Meu Jogo", $"{Progress.D.gameStages.Count}/{GameData.Stages.Length} etapas", Palette.Purple, ShowMyGame);
            if (!FreelanceCareer.Active)
            {
                var build = Icon("[#]", "Montar PC", partsLeft > 0 ? $"faltam {partsLeft} peças" : "<color=#6EE7A3>pronto!</color>", PeixeCode.Green, () =>
                {
                    Close();
                    AssembleRequested?.Invoke();
                });
                build.interactable = partsLeft == 0;
            }
            Icon("?", "Cardume", "perguntas de dev", new Color(0.98f, 0.6f, 0.25f), () =>
            {
                Clear();
                _browserView = CardumeBrowser.Open(_screen, null, () => { _browserView = null; ShowDesktop(); });
                _toast.SetAsLastSibling();
            });
            Icon("Zz", "Dormir", "encerra o dia", Palette.PropsLight, Close);

            // Goal widget on the right.
            var goal = UIKit.Panel(_desk, "Goal", PeixeCode.WithAlpha(PeixeCode.PanelBg, 0.9f), 22).rectTransform;
            UIKit.Place(goal, new Vector2(1f, 0f), new Vector2(0, 0), new Vector2(Min(560f, 300f), Min(210f, 110f)), new Vector2(1f, 0f));
            int missing = 0;
            foreach (var part in GameData.Parts) if (!Progress.D.parts.Contains(part.Id)) missing += Progress.PartPrice(part);
            string goalText = FreelanceCareer.Active
                ? $"<color=#56E2EA><b>CARREIRA</b></color>  {FreelanceCareer.RankName}  ·  pagamento x{FreelanceCareer.PayMultiplier():0.0#}\n" +
                  (FreelanceCareer.NextRankAt > 0
                      ? $"Próximo cargo: {FreelanceCareer.Ranks[FreelanceCareer.Rank + 1]} (faltam R$ {FreelanceCareer.NextRankAt - Progress.D.earnedTotal})\n"
                      : "Você é uma LENDA dos freelas!\n") +
                  $"<color=#A8B5C8>Ganhos: R$ {Progress.D.earnedTotal}  ·  freelas: {Progress.D.jobsTotal}  ·  peças: {Progress.D.parts.Count}/{GameData.Parts.Length}</color>"
                : $"<color=#56E2EA><b>META</b></color>\nComprar as {GameData.Parts.Length} peças na PeçaCerta e montar o PC novo.\n" +
                  $"<color=#A8B5C8>Peças: {Progress.D.parts.Count}/{GameData.Parts.Length}  ·  falta juntar R$ {Mathf.Max(0, missing - Progress.D.money)}</color>";
            var gt = UIKit.Label(goal, goalText,
                Min(25f, 12.5f), PeixeCode.Text, TextAlignmentOptions.TopLeft);
            UIKit.Stretch(gt.rectTransform, 24, 24, 18, 18);
        }

        // ---------------- Freelas ----------------

        PeixeJobs _jobsView;

        void ShowFreelas()
        {
            _mission = null; // leaving a mission (gave up) never carries it into a regular job
            Clear();
            _window.gameObject.SetActive(false);
            _jobsView = PeixeJobs.Open(_screen, TryStart, ShowDesktop);
            _toast.SetAsLastSibling();
        }

        void TryStart(CodePuzzle p)
        {
            if (!Progress.UseEnergy(p.Energy))
            {
                Toast("Sem energia pra isso... Dorme ou compra um café no mercadinho.", Palette.Danger);
                Sfx.Play("buzz", 0.35f);
                return;
            }
            ShowPuzzle(p);
        }

        PeixeCode _codeView;

        // The job opens in PeixeCode (full-screen editor app inside the monitor).
        void ShowPuzzle(CodePuzzle p)
        {
            Clear();
            bool urgent = _mission == null && IsUrgent(p);
            // Pedido-surpresa: only on regular jobs, never on top of today's urgent one.
            var surprise = _mission == null && !urgent ? PeixeCode.Roll(UnityEngine.Random.value, UnityEngine.Random.value) : PeixeCode.Surprise.None;
            _codeView = PeixeCode.Open(_screen, p,
                m => _mission != null ? Pay(p, m) : FinalPay(p, m, urgent),
                (m, bonus) => { var note = _codeView != null ? _codeView.BonusNote : ""; CloseCode(); Deliver(p, m, urgent, bonus, note); },
                () =>
                {
                    CloseCode();
                    if (_mission != null) { _mission = null; Close(); }
                    else ShowFreelas();
                }, surprise);
            _toast.SetAsLastSibling();
        }

        void CloseCode()
        {
            if (_codeView != null) Destroy(_codeView.gameObject);
            _codeView = null;
        }

        void Deliver(CodePuzzle p, int mistakes, bool urgent, float bonus, string note)
        {
            int pay = _mission != null ? Pay(p, mistakes) : FinalPay(p, mistakes, urgent);
            pay = Mathf.RoundToInt(pay * bonus / 5f) * 5;
            float repDelta = mistakes == 0 ? GameTuning.RepPerFlawlessJob : mistakes >= 3 ? -GameTuning.RepLossSloppyJob : 0f;
            Progress.AddMoney(pay);
            Sfx.Play("chime", 0.5f);
            if (_mission != null)
            {
                var done = _mission;
                _mission = null;
                Close();
                done(pay);
                return;
            }
            Progress.Mark(Progress.D.puzzles, p.Id);
            if (repDelta != 0f) Progress.AddReputation(repDelta);
            JobDone?.Invoke(p, pay);
            ShowFreelas();
            string rep = repDelta > 0 ? "  Reputação subiu!" : repDelta < 0 ? "  Reputação caiu (muitos erros)." : "";
            Toast($"+R$ {pay}{(urgent ? " (urgente!)" : "")}{(bonus > 1f && note != "" ? $" ({note})" : "")}.{rep}", repDelta < 0 ? Palette.Warn : Palette.Success);
        }

        // Pay for a finished job, rounded to R$ 5.
        public static int Pay(CodePuzzle p, int mistakes) =>
            Mathf.RoundToInt(p.Reward * Mathf.Max(GameTuning.FreelaMinPay, 1f - GameTuning.FreelaMistakePenalty * mistakes) / 5f) * 5;

        Action<int> _mission;

        static bool IsUrgent(CodePuzzle p)
        {
            var u = Progress.UrgentToday();
            return u != null && u.Id == p.Id;
        }

        // Base pay with the reputation bonus, and +50% for today's urgent contract.
        public static int FinalPay(CodePuzzle p, int mistakes, bool urgent)
        {
            float k = (1f + GameTuning.RepPayBonusPerStar * Progress.D.reputation) * (urgent ? GameTuning.UrgentPayMultiplier : 1f);
            if (FreelanceCareer.Active) k *= FreelanceCareer.PayMultiplier();
            return Mathf.RoundToInt(Pay(p, mistakes) * k / 5f) * 5;
        }

        // A neighborhood favor: opens the computer straight on the mission's code.
        public void OpenMission(Mission m, Action<int> done)
        {
            Open();
            _mission = done;
            if (!Progress.UseEnergy(m.Puzzle.Energy))
            {
                _mission = null;
                ShowDesktop();
                Toast("Sem energia pra ajudar agora. Dorme e volta amanhã.", Palette.Danger);
                return;
            }
            ShowPuzzle(m.Puzzle);
        }

        // ---------------- Meu Jogo ----------------

        void ShowMyGame()
        {
            Clear();
            Header($"Meu Jogo: Gato de Telhado  ·  {Progress.D.gameStages.Count}/{GameData.Stages.Length} etapas", 0f, 40f);
            BackButton(ShowDesktop);
            var sub = UIKit.Label(_content, "Opcional: cada etapa deixa o jogo melhor para a primeira live (Capítulo 4).", 24, Palette.InkSoft, TextAlignmentOptions.Left);
            UIKit.TopStretch(sub.rectTransform, 34, 62);
            for (int i = 0; i < GameData.Stages.Length; i++)
            {
                var st = GameData.Stages[i];
                bool done = Progress.D.gameStages.Contains(st.Id);
                bool prevDone = i == 0 || Progress.D.gameStages.Contains(GameData.Stages[i - 1].Id);
                bool tierOk = Progress.Tier >= st.MinTier;
                var card = UIKit.Panel(_content, "Stage", done ? Palette.SuccessSoft : Palette.Paper, 20).rectTransform;
                UIKit.TopStretch(card, 120, 110 + i * 132);
                var t = UIKit.Label(card, $"<b>{i + 1}. {st.Title}</b>\n<size=24>{st.Description}</size>", 30, Palette.Ink, TextAlignmentOptions.Left);
                UIKit.Stretch(t.rectTransform, 24, 380, 8, 8);
                if (done)
                {
                    var ok = UIKit.Label(card, "Pronta!", 28, Palette.Success, TextAlignmentOptions.Right, FontStyles.Bold);
                    UIKit.Stretch(ok.rectTransform, 24, 30, 0, 0);
                    continue;
                }
                string why = !prevDone ? "Termine a anterior" : !tierOk ? $"Precisa ser {GameData.TierNames[st.MinTier]}" : null;
                if (why != null)
                {
                    var lockLabel = UIKit.Label(card, why, 24, Palette.WithAlpha(Palette.InkSoft, 0.7f), TextAlignmentOptions.Right);
                    UIKit.Stretch(lockLabel.rectTransform, 24, 30, 0, 0);
                    continue;
                }
                var stage = st;
                var b = UIKit.Button(card, $"Desenvolver (-{st.Energy} energia)", Palette.Purple, Palette.White, 24, () =>
                {
                    if (!Progress.UseEnergy(stage.Energy))
                    {
                        Toast("Sem energia pra programar agora.", Palette.Danger);
                        Sfx.Play("buzz", 0.35f);
                        return;
                    }
                    ShowStageQuiz(stage);
                }, 18);
                UIKit.Place((RectTransform)b.transform, new Vector2(1f, 0.5f), new Vector2(-16, 0), new Vector2(330, 70), new Vector2(1f, 0.5f));
            }
        }

        void ShowStageQuiz(GameStage st)
        {
            Clear();
            Header($"Meu Jogo: {st.Title}");
            var q = st.Quiz;
            var question = UIKit.Label(_content, q.Text, 36, Palette.Ink, TextAlignmentOptions.Left, FontStyles.Bold);
            UIKit.TopStretch(question.rectTransform, 110, 80);
            var why = UIKit.Label(_content, "", 28, Palette.InkSoft, TextAlignmentOptions.Left);
            UIKit.Place(why.rectTransform, new Vector2(0f, 0f), new Vector2(0, 110), new Vector2(1500, 60), new Vector2(0f, 0f));
            var order = new List<int> { 0, 1, 2 };
            for (int i = order.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }
            bool answered = false;
            for (int k = 0; k < order.Count; k++)
            {
                int opt = order[k];
                Button b = null;
                b = UIKit.Button(_content, q.Options[opt], Palette.Paper, Palette.Ink, 30, () =>
                {
                    if (answered) return;
                    if (opt == 0)
                    {
                        answered = true;
                        ((Image)b.targetGraphic).color = Palette.Success;
                        why.text = "Isso! " + q.Why;
                        Progress.Mark(Progress.D.gameStages, st.Id);
                        Sfx.Play("fanfare", 0.4f);
                        var back = UIKit.Button(_content, "Ver o jogo", Palette.Purple, Palette.White, 30, ShowMyGame, 20);
                        UIKit.Place((RectTransform)back.transform, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(320, 80), new Vector2(0.5f, 0f));
                        Toast($"Etapa \"{st.Title}\" pronta! O jogo ficou melhor.", Palette.Success);
                    }
                    else
                    {
                        b.interactable = false;
                        ((Image)b.targetGraphic).color = Palette.WithAlpha(Palette.Danger, 0.4f);
                        why.text = "Hmm, não. O jogo travou. Tenta outra!";
                        Sfx.Play("buzz", 0.3f);
                    }
                }, 20);
                UIKit.TopStretch((RectTransform)b.transform, 80, 210 + k * 96, 0, 0);
            }
        }

        // ---------------- Estudo ----------------

        void ShowStudy()
        {
            Clear();
            Header($"Estudo  ·  {Progress.D.lessons.Count}/{GameData.Lessons.Length} aulas  ·  nível {GameData.TierNames[Progress.Tier]}");
            BackButton(ShowDesktop);
            int nextIndex = Progress.D.lessons.Count;
            for (int i = 0; i < GameData.Lessons.Length; i++)
            {
                var l = GameData.Lessons[i];
                bool done = Progress.D.lessons.Contains(l.Title);
                bool next = i == nextIndex;
                var card = UIKit.Panel(_content, "Lesson", done ? Palette.SuccessSoft : Palette.Paper, 18).rectTransform;
                UIKit.TopStretch(card, 76, 78 + i * 84);
                var t = UIKit.Label(card, l.Title, 30, next || done ? Palette.Ink : Palette.WithAlpha(Palette.InkSoft, 0.6f), TextAlignmentOptions.Left, FontStyles.Bold);
                UIKit.Stretch(t.rectTransform, 24, 340, 0, 0);
                string unlock = "";
                for (int tier = 1; tier < GameData.LessonsForTier.Length; tier++)
                    if (i + 1 == GameData.LessonsForTier[tier]) unlock = $"  (libera nível {GameData.TierNames[tier]})";
                if (unlock.Length > 0)
                {
                    t.text += $"<size=22><color=#{ColorUtility.ToHtmlStringRGB(Palette.Props)}>{unlock}</color></size>";
                }
                if (done)
                {
                    var ok = UIKit.Label(card, "Concluída", 26, Palette.Success, TextAlignmentOptions.Right, FontStyles.Bold);
                    UIKit.Stretch(ok.rectTransform, 24, 24, 0, 0);
                }
                else if (next)
                {
                    var lesson = l;
                    var b = UIKit.Button(card, $"Estudar  (-{GameData.EnergyPerLesson} energia)", Palette.Warn, Palette.Ink, 24, () =>
                    {
                        if (!Progress.UseEnergy(GameData.EnergyPerLesson))
                        {
                            Toast("Cérebro desligado. Sem energia pra estudar.", Palette.Danger);
                            Sfx.Play("buzz", 0.35f);
                            return;
                        }
                        ShowLesson(lesson);
                    }, 18);
                    UIKit.Place((RectTransform)b.transform, new Vector2(1f, 0.5f), new Vector2(-16, 0), new Vector2(310, 64), new Vector2(1f, 0.5f));
                }
                else
                {
                    var lockLabel = UIKit.Label(card, "Termine a anterior", 24, Palette.WithAlpha(Palette.InkSoft, 0.6f), TextAlignmentOptions.Right);
                    UIKit.Stretch(lockLabel.rectTransform, 24, 24, 0, 0);
                }
            }
        }

        void ShowLesson(Lesson l)
        {
            Clear();
            Header(l.Title);
            var body = UIKit.Panel(_content, "Body", Palette.Paper, 20).rectTransform;
            UIKit.Stretch(body, 0, 0, 80, 110);
            var text = UIKit.Label(body, l.Body, 32, Palette.Ink, TextAlignmentOptions.TopLeft);
            UIKit.Stretch(text.rectTransform, 40, 40, 30, 30);
            var go = UIKit.Button(_content, "Fazer o quiz", Palette.Warn, Palette.Ink, 32, () => ShowQuestion(l, 0, 0), 22);
            UIKit.Place((RectTransform)go.transform, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(380, 84), new Vector2(0.5f, 0f));
        }

        void ShowQuestion(Lesson l, int index, int mistakes)
        {
            if (index >= l.Quiz.Length)
            {
                int tierBefore = Progress.Tier;
                Progress.Mark(Progress.D.lessons, l.Title);
                bool tierUp = Progress.Tier > tierBefore;
                LessonDone?.Invoke(l, tierUp);
                ShowStudy();
                if (tierUp) Toast($"SUBIU DE NÍVEL: {GameData.TierNames[Progress.Tier]}! Freelas novos liberados.", Palette.Success);
                else Toast("Aula concluída! Conhecimento +1.", Palette.Success);
                Sfx.Play(tierUp ? "fanfare" : "chime", 0.45f);
                return;
            }

            Clear();
            var q = l.Quiz[index];
            Header($"Quiz {index + 1}/{l.Quiz.Length}");
            var question = UIKit.Label(_content, q.Text, 38, Palette.Ink, TextAlignmentOptions.Left, FontStyles.Bold);
            UIKit.TopStretch(question.rectTransform, 110, 80);
            var why = UIKit.Label(_content, "", 28, Palette.InkSoft, TextAlignmentOptions.Left);
            UIKit.Place(why.rectTransform, new Vector2(0f, 0f), new Vector2(0, 110), new Vector2(1500, 60), new Vector2(0f, 0f));

            var order = new List<int>();
            for (int i = 0; i < q.Options.Length; i++) order.Add(i);
            for (int i = order.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }
            bool answered = false;
            for (int k = 0; k < order.Count; k++)
            {
                int opt = order[k];
                Button b = null;
                b = UIKit.Button(_content, q.Options[opt], Palette.Paper, Palette.Ink, 30, () =>
                {
                    if (answered) return;
                    if (opt == 0)
                    {
                        answered = true;
                        ((Image)b.targetGraphic).color = Palette.Success;
                        why.text = "Isso! " + q.Why;
                        Sfx.Play("chime", 0.4f);
                        var next = UIKit.Button(_content, "Próxima", Palette.Warn, Palette.Ink, 30, () => ShowQuestion(l, index + 1, mistakes), 20);
                        UIKit.Place((RectTransform)next.transform, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(300, 80), new Vector2(0.5f, 0f));
                    }
                    else
                    {
                        mistakes++;
                        b.interactable = false;
                        ((Image)b.targetGraphic).color = Palette.WithAlpha(Palette.Danger, 0.4f);
                        why.text = "Hmm, não. Pensa de novo!";
                        Sfx.Play("buzz", 0.3f);
                    }
                }, 20);
                UIKit.TopStretch((RectTransform)b.transform, 80, 210 + k * 96, 0, 0);
            }
        }
    }
}
