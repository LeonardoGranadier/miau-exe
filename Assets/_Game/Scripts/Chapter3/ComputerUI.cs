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

        RectTransform _monitor, _content, _toast;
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
            var screen = UIKit.Panel(_monitor, "Screen", Palette.ScreenBg, 22).rectTransform;
            UIKit.Stretch(screen, 26, 26, 26, 26);
            screen.gameObject.AddComponent<RectMask2D>();

            var bar = UIKit.Panel(screen, "Taskbar", Palette.Props, 6).rectTransform;
            UIKit.TopStretch(bar, 64, 0);
            var logo = UIKit.Label(bar, "PeixeOS", 32, Palette.Paper, TextAlignmentOptions.Left, FontStyles.Bold);
            UIKit.Stretch(logo.rectTransform, 24, 24, 0, 0);
            _status = UIKit.Label(bar, "", 28, Palette.Paper, TextAlignmentOptions.Center, FontStyles.Bold);
            UIKit.Stretch(_status.rectTransform, 260, 260, 0, 0);
            var off = UIKit.Button(bar, "Desligar", Palette.Danger, Palette.White, 26, Close, 16);
            UIKit.Place((RectTransform)off.transform, new Vector2(1f, 0.5f), new Vector2(-12, 0), new Vector2(170, 48), new Vector2(1f, 0.5f));

            _content = UIKit.Node("Content", screen);
            UIKit.Stretch(_content, 34, 34, 88, 26);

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
            _status.text = $"Dia {d.day}  ·  R$ {d.money}  ·  Energia {d.energy}/{Progress.MaxEnergy}  ·  {GameData.TierNames[Progress.Tier]}  ·  {Progress.ReputationText}";
        }

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            gameObject.SetActive(true);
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

        void Clear()
        {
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
            Header("Área de trabalho");
            var hint = UIKit.Label(_content, "Meta: comprar as 5 peças na PeçaCerta e montar o PC novo.", 28, Palette.InkSoft, TextAlignmentOptions.Left);
            UIKit.TopStretch(hint.rectTransform, 40, 70);

            int partsLeft = GameData.Parts.Length - Progress.D.parts.Count;
            var urgent = Progress.UrgentToday();
            AppIcon("Freelas", urgent != null ? "Corrija bugs de verdade\n<color=#E5484D><b>1 contrato URGENTE hoje</b></color>" : "Corrija bugs de verdade\ne ganhe dinheiro",
                Palette.Glow, new Vector2(-620, -40), ShowFreelas);
            AppIcon("Estudo", "Aulas que liberam\nfreelas que pagam mais", Palette.Warn, new Vector2(-310, -40), ShowStudy);
            AppIcon("Meu Jogo", $"Gato de Telhado\n{Progress.D.gameStages.Count}/{GameData.Stages.Length} etapas (opcional)", Palette.Purple, new Vector2(0, -40), ShowMyGame);
            var build = AppIcon("Montar PC", partsLeft > 0 ? $"Faltam {partsLeft} peças\n(compre na PeçaCerta)" : "Todas as peças em casa!\nBora montar!",
                Palette.Success, new Vector2(310, -40), () =>
                {
                    Close();
                    AssembleRequested?.Invoke();
                });
            build.interactable = partsLeft == 0;
            AppIcon("Dormir", "Desligar e encerrar\no dia (a cama)", Palette.PropsLight, new Vector2(620, -40), Close);
        }

        Button AppIcon(string title, string subtitle, Color color, Vector2 pos, Action onClick)
        {
            var b = UIKit.Button(_content, "", color, Palette.Ink, 30, () => onClick(), 30);
            var rt = (RectTransform)b.transform;
            UIKit.Place(rt, new Vector2(0.5f, 0.5f), pos, new Vector2(290, 330));
            var label = b.GetComponentInChildren<TextMeshProUGUI>();
            label.text = $"<size=40><b>{title}</b></size>\n\n<size=22>{subtitle}</size>";
            label.fontStyle = FontStyles.Normal;
            return b;
        }

        // ---------------- Freelas ----------------

        void ShowFreelas()
        {
            _mission = null; // leaving a mission (gave up) never carries it into a regular job
            Clear();
            Header($"Freelas  ·  {GameData.TierNames[Progress.Tier]}  ·  {Progress.ReputationText}", 0f, 40f);
            BackButton(ShowDesktop);

            var available = new List<CodePuzzle>();
            int locked = 0;
            foreach (var p in GameData.Puzzles)
            {
                if (Progress.D.puzzles.Contains(p.Id)) continue;
                if (p.Tier <= Progress.Tier) available.Add(p);
                else locked++;
            }

            if (available.Count == 0)
            {
                var none = UIKit.Label(_content, locked > 0
                    ? "Nenhum freela no seu nível agora.\nEstude no app Estudo para liberar os que pagam mais!"
                    : "Você fez TODOS os freelas! Agora é com a loja.", 34, Palette.InkSoft);
                UIKit.Stretch(none.rectTransform, 0, 0, 120, 0);
                return;
            }

            var urgent = Progress.UrgentToday();
            if (urgent != null && available.Remove(urgent)) available.Insert(0, urgent);
            for (int i = 0; i < Mathf.Min(4, available.Count); i++) JobCard(available[i], i);

            if (locked > 0)
            {
                var info = UIKit.Label(_content, $"+{locked} freelas bloqueados. Estude para subir de nível. Reputação alta paga até +25%.", 24, Palette.InkSoft);
                UIKit.Place(info.rectTransform, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(1400, 40), new Vector2(0.5f, 0f));
            }
        }

        void JobCard(CodePuzzle p, int slot)
        {
            bool urgent = IsUrgent(p);
            var card = UIKit.Panel(_content, "Job", urgent ? Palette.WithAlpha(Palette.Warn, 0.35f) : Palette.Paper, 22).rectTransform;
            UIKit.TopStretch(card, 140, 80 + slot * 152);
            if (urgent)
            {
                var tag = UIKit.Panel(card, "Urgent", Palette.Danger, 12).rectTransform;
                UIKit.Place(tag, new Vector2(1f, 1f), new Vector2(-370, -10), new Vector2(250, 34), new Vector2(1f, 1f));
                var tl = UIKit.Label(tag, "URGENTE: só hoje, +50%", 20, Palette.White, TextAlignmentOptions.Center, FontStyles.Bold);
                UIKit.Stretch(tl.rectTransform);
            }
            var title = UIKit.Label(card, $"{p.Client}   <size=22><color=#{ColorUtility.ToHtmlStringRGB(Palette.Props)}>[{p.Language}]</color></size>", 30, Palette.Ink, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            UIKit.TopStretch(title.rectTransform, 40, 14, 24, 360);
            var brief = UIKit.Label(card, p.Brief, 24, Palette.InkSoft, TextAlignmentOptions.TopLeft);
            UIKit.TopStretch(brief.rectTransform, 70, 56, 24, 360);
            var pay = UIKit.Label(card, $"R$ {FinalPay(p, 0, urgent)}\n<size=22>-{p.Energy} energia</size>", 34, Palette.Success, TextAlignmentOptions.Right, FontStyles.Bold);
            UIKit.Place(pay.rectTransform, new Vector2(1f, 0.5f), new Vector2(-200, 0), new Vector2(150, 100), new Vector2(1f, 0.5f));
            var accept = UIKit.Button(card, "Aceitar", Palette.Glow, Palette.Ink, 28, () => TryStart(p), 20);
            UIKit.Place((RectTransform)accept.transform, new Vector2(1f, 0.5f), new Vector2(-20, 0), new Vector2(160, 70), new Vector2(1f, 0.5f));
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

        void ShowPuzzle(CodePuzzle p)
        {
            Clear();
            int mistakes = 0;
            bool lineFound = false;

            var head = UIKit.Label(_content, $"<b>{p.Client}</b>  <size=24>[{p.Language}]</size>\n<size=26>{p.Brief}</size>", 32, Palette.Ink, TextAlignmentOptions.TopLeft);
            UIKit.TopStretch(head.rectTransform, 96, 0, 0, 220);
            var giveUp = BackButton(ShowFreelas, "Desistir");

            var step = UIKit.Label(_content, "1) Clique na linha que tem o BUG", 30, Palette.Props, TextAlignmentOptions.Left, FontStyles.Bold);
            UIKit.TopStretch(step.rectTransform, 40, 104);

            var codeBox = UIKit.Panel(_content, "Code", Palette.Ink, 18).rectTransform;
            float rowH = 38f;
            UIKit.TopStretch(codeBox, p.Lines.Length * rowH + 24, 152);
            var rows = new List<(Image bg, TextMeshProUGUI text)>();

            var options = UIKit.Node("Options", _content);
            UIKit.Stretch(options, 0, 0, 152 + p.Lines.Length * rowH + 44, 0);

            for (int i = 0; i < p.Lines.Length; i++)
            {
                int index = i;
                var row = UIKit.Node("Row", codeBox);
                UIKit.TopStretch(row, rowH, 12 + i * rowH, 8, 8);
                var bg = row.gameObject.AddComponent<Image>();
                bg.color = Palette.Clear;
                var num = UIKit.Label(row, (i + 1).ToString(), 22, Palette.WithAlpha(Palette.PropsLight, 0.8f), TextAlignmentOptions.Right);
                UIKit.Place(num.rectTransform, new Vector2(0f, 0.5f), new Vector2(0, 0), new Vector2(44, rowH), new Vector2(0f, 0.5f));
                var text = UIKit.Label(row, Code(p.Lines[i]), 23, Palette.Glow, TextAlignmentOptions.Left);
                text.textWrappingMode = TextWrappingModes.NoWrap;
                UIKit.Stretch(text.rectTransform, 64, 8, 0, 0);
                rows.Add((bg, text));
                if (string.IsNullOrEmpty(p.Lines[i])) continue;

                var btn = row.gameObject.AddComponent<Button>();
                btn.targetGraphic = bg;
                var colors = btn.colors;
                colors.highlightedColor = Palette.WithAlpha(Palette.Glow, 0.25f);
                colors.normalColor = Palette.White;
                btn.colors = colors;
                btn.onClick.AddListener(() =>
                {
                    if (lineFound) return;
                    if (index == p.BugLine)
                    {
                        lineFound = true;
                        bg.color = Palette.WithAlpha(Palette.Warn, 0.45f);
                        Sfx.Play("chime", 0.35f);
                        step.text = "2) Agora escolha a correção certa para essa linha";
                        ShowFixes(p, options, rows[p.BugLine], step, giveUp, () => mistakes, () => mistakes++);
                    }
                    else
                    {
                        mistakes++;
                        Sfx.Play("buzz", 0.3f);
                        Tween.Run(0.5f, t => { if (bg != null) bg.color = Palette.WithAlpha(Palette.Danger, 0.5f * (1f - t)); });
                        Toast("Essa linha está certa. Procure de novo! (cada erro reduz o pagamento)", Palette.Danger);
                    }
                });
            }
        }

        void ShowFixes(CodePuzzle p, RectTransform options, (Image bg, TextMeshProUGUI text) bugRow, TextMeshProUGUI step,
            Button giveUp, Func<int> getMistakes, Action addMistake)
        {
            var order = new List<int> { 0, 1, 2 };
            for (int i = order.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }

            for (int k = 0; k < order.Count; k++)
            {
                int fix = order[k];
                Button b = null;
                b = UIKit.Button(options, "", Palette.Paper, Palette.Ink, 22, () =>
                {
                    if (fix == 0)
                    {
                        bugRow.text.text = Code(p.Fixes[0]);
                        bugRow.text.color = Palette.Success;
                        bugRow.bg.color = Palette.WithAlpha(Palette.Success, 0.25f);
                        Sfx.Play("fanfare", 0.4f);
                        giveUp.gameObject.SetActive(false);
                        ShowResult(p, options, step, getMistakes());
                    }
                    else
                    {
                        addMistake();
                        b.interactable = false;
                        ((Image)b.targetGraphic).color = Palette.WithAlpha(Palette.Danger, 0.35f);
                        Sfx.Play("buzz", 0.3f);
                        Toast("O cliente testou e... não funcionou. Tente outra!", Palette.Danger);
                    }
                }, 14);
                var rt = (RectTransform)b.transform;
                UIKit.TopStretch(rt, 58, k * 68);
                var label = b.GetComponentInChildren<TextMeshProUGUI>();
                label.text = Code(p.Fixes[fix].TrimStart());
                label.alignment = TextAlignmentOptions.Left;
                label.fontStyle = FontStyles.Normal;
                label.textWrappingMode = TextWrappingModes.NoWrap;
                UIKit.Stretch(label.rectTransform, 24, 24, 0, 0);
                UIKit.Pop(rt, 0.05f, 0.2f);
            }
        }

        // Pay for a finished job, rounded to R$ 5.
        public static int Pay(CodePuzzle p, int mistakes) =>
            Mathf.RoundToInt(p.Reward * Mathf.Max(GameTuning.FreelaMinPay, 1f - GameTuning.FreelaMistakePenalty * mistakes) / 5f) * 5;

        void ShowResult(CodePuzzle p, RectTransform options, TextMeshProUGUI step, int mistakes)
        {
            for (int i = options.childCount - 1; i >= 0; i--) Destroy(options.GetChild(i).gameObject);
            bool urgent = _mission == null && IsUrgent(p);
            int pay = _mission != null ? Pay(p, mistakes) : FinalPay(p, mistakes, urgent);
            step.text = mistakes == 0 ? "Bug corrigido de primeira! Cliente feliz." : $"Bug corrigido! ({mistakes} erro{(mistakes > 1 ? "s" : "")} no caminho)";

            var why = UIKit.Panel(options, "Why", Palette.Paper, 20).rectTransform;
            UIKit.TopStretch(why, 120, 0);
            var whyText = UIKit.Label(why, "<b>Por que estava errado?</b> " + p.Explanation, 24, Palette.Ink, TextAlignmentOptions.TopLeft);
            UIKit.Stretch(whyText.rectTransform, 20, 20, 12, 12);

            float repDelta = mistakes == 0 ? GameTuning.RepPerFlawlessJob : mistakes >= 3 ? -GameTuning.RepLossSloppyJob : 0f;
            var get = UIKit.Button(options, $"Receber R$ {pay}", Palette.Success, Palette.White, 32, () =>
            {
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
                Toast($"+R$ {pay}{(urgent ? " (urgente!)" : "")}.{rep}", repDelta < 0 ? Palette.Warn : Palette.Success);
            }, 22);
            UIKit.Place((RectTransform)get.transform, new Vector2(0.5f, 1f), new Vector2(0, -136), new Vector2(380, 70), new Vector2(0.5f, 1f));
            UIKit.Pop((RectTransform)get.transform, 0.12f, 0.3f);
        }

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
