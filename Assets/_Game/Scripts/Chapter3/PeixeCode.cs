using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ElGato
{
    // PeixeCode: the code editor app of PeixeOS. Readability first: monospaced font, line numbers,
    // syntax colors (plus bold/italic, so color is never the only cue), adaptive sizes, zoom 80-160%,
    // scrolling instead of shrinking text, a task panel and a terminal with explicit results.
    // Gameplay is the same as before: find the buggy line, pick the right fix, deliver.
    public class PeixeCode : MonoBehaviour
    {
        // Palette from the UI plan (all text pairs are above 4.5:1 contrast on their background).
        public static readonly Color EditorBg = Hex("#111827"), PanelBg = Hex("#1E293B"), Text = Hex("#F1F5F9"),
            Comment = Hex("#A8B5C8"), Cyan = Hex("#56E2EA"), Green = Hex("#6EE7A3"), Error = Hex("#FF747C"),
            Keyword = Hex("#C4B5FD"), Number = Hex("#FBBF6A"), Bar = Hex("#0B1120"), Line = Hex("#334155");

        const string ZoomKey = "ElGato.CodeZoom";
        public static float Zoom
        {
            get => Mathf.Clamp(PlayerPrefs.GetFloat(ZoomKey, 1f), 0.8f, 1.6f);
            set { PlayerPrefs.SetFloat(ZoomKey, Mathf.Clamp(Mathf.Round(value * 10f) / 10f, 0.8f, 1.6f)); PlayerPrefs.Save(); }
        }

        // Type the fix yourself (true) or pick from three options. Typing pays a craft bonus.
        const string TypeKey = "ElGato.TypeFixes";
        public static bool TypeMode
        {
            get => PlayerPrefs.GetInt(TypeKey, 1) == 1;
            set { PlayerPrefs.SetInt(TypeKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }
        public const float TypedBonus = 1.25f;
        // What "Copiar" in the Cardume browser copied; the editor's "Colar" pastes it (works on phones too).
        public static string Clipboard = "";

        static TMP_FontAsset _mono;
        public static TMP_FontAsset Mono => _mono != null ? _mono : (_mono = Resources.Load<TMP_FontAsset>("Fonts/CodeMono SDF"));

        CodePuzzle _p;
        Func<int, int> _payFor;
        Action<int, float> _deliver;
        TMP_InputField _input;
        string _draft;
        int _caret, _solvedFrame = -10, _typedHints;
        bool _typedSolve, _twistDone, _duckUsed;
        List<CodeEval.CaseResult> _lastCases;
        public const float TwistBonus = 1.2f;

        // ---- Pedidos-surpresa: a few seconds into a regular freela the client sends a message. ----
        public enum Surprise { None, Rush, Neat }
        public const float SurpriseChance = 0.4f, RushBonus = 1.15f, NeatBonus = 1.15f, SurpriseDelay = 4f, TwistExtraSeconds = 45f;
        public static Surprise Roll(float r1, float r2) => r1 >= SurpriseChance ? Surprise.None : r2 < 0.5f ? Surprise.Rush : Surprise.Neat;
        // Generous on purpose (Easy): longer code, typing, reviews and whole functions all get more time.
        public static int RushSeconds(CodePuzzle p) =>
            90 + 8 * p.Lines.Length + (TypeMode ? 30 : 0) + (p.Kind == PuzzleKind.WriteCode ? 90 : 0) + (p.Kind == PuzzleKind.Review && p.Issues != null ? 30 * p.Issues.Length : 0);
        public static float SurpriseBonus(Surprise s, bool inTime, int mistakes) =>
            s == Surprise.Rush ? (inTime ? RushBonus : 1f) : s == Surprise.Neat ? (mistakes == 0 ? NeatBonus : 1f) : 1f;
        Surprise _surprise;
        bool _surpriseShown, _neatLost, _doneShown;
        float _surpriseIn = SurpriseDelay, _rushLeft;
        int _rushShown = -1;
        TextMeshProUGUI _surpriseLabel;
        Surprise ActiveSurprise => _surpriseShown ? _surprise : Surprise.None;
        // What the delivery toast lists, e.g. "código seu +25%, no prazo +15%".
        public string BonusNote
        {
            get
            {
                var parts = new List<string>();
                if (_typedSolve) parts.Add("código seu +25%");
                if (_twistDone) parts.Add("extra +20%");
                if (ActiveSurprise == Surprise.Rush && _rushLeft > 0f) parts.Add("no prazo +15%");
                if (ActiveSurprise == Surprise.Neat && _mistakes == 0) parts.Add("capricho +15%");
                return string.Join(", ", parts);
            }
        }
        CardumeBrowser _browser;
        Action _giveUp;
        RectTransform _root, _side, _sideBody, _options, _rowsRoot, _viewport;
        ScrollRect _scroll;
        TextMeshProUGUI _status, _zoomLabel, _terminal, _stepsText, _hintText;
        Button _deliverButton, _hintButton, _collapseButton;
        readonly List<(Image bg, Image[] border, TextMeshProUGUI code, TextMeshProUGUI mark)> _rows = new List<(Image, Image[], TextMeshProUGUI, TextMeshProUGUI)>();
        float _builtScale;
        readonly List<string> _log = new List<string>();
        int _mistakes, _focusRow = -1, _step = 1, _hintsUsed;
        bool _sideCollapsed;
        float _body, _code, _touch, _rowH;
        float K => _body / 27f; // how much bigger than the PC layout the text is (1 on a monitor)
        List<int> _fixOrder;
        readonly List<Button> _fixButtons = new List<Button>();
        string[] _lines;          // what the editor shows now (shuffled for OrderLines, fixed after solving)
        List<int> _order;         // OrderLines: original index of each shown line
        int _placed;              // OrderLines: how many lines are already in place
        PuzzleKind Kind => _p.Kind;
        bool Block => Kind == PuzzleKind.Refactor || Kind == PuzzleKind.WriteCode; // choices are whole multi-line versions
        bool HasTests => (Kind == PuzzleKind.PassTests || Kind == PuzzleKind.WriteCode) && _p.Tests != null;
        string _pendingInsert;    // WriteCode: indentation to add after Enter (auto-indent)
        // Review: which problems already got their comment, and the one being commented now.
        readonly HashSet<int> _reviewed = new HashSet<int>();
        int _activeIssue = -1;
        int _fixIssue = -1;                                  // Review in Digitar mode: the problem whose line is being retyped
        readonly HashSet<int> _fixedTyped = new HashSet<int>();
        bool ReviewHasFixes => IsReview && _p.Issues.Any(i => i.Fix != null);
        float _sideW;
        bool IsReview => Kind == PuzzleKind.Review && _p.Issues != null;
        string[] Choices => IsReview && _activeIssue >= 0 ? _p.Issues[_activeIssue].Comments : _p.Fixes;
        int IssueAt(int line) { if (!IsReview) return -1; for (int i = 0; i < _p.Issues.Length; i++) if (_p.Issues[i].Line == line) return i; return -1; }
        // The line hints and the duck point at: the bug, or in a review the next problem still to comment.
        int TargetLine
        {
            get
            {
                if (!IsReview) return _p.BugLine;
                for (int i = 0; i < _p.Issues.Length; i++) if (!_reviewed.Contains(i)) return _p.Issues[i].Line;
                return _p.BugLine;
            }
        }
        string RowText(int i)
        {
            string code = Highlight(_lines[i], _p.Language);
            int issue = IssueAt(i);
            if (issue < 0 || !_reviewed.Contains(issue)) return code;
            return _fixedTyped.Contains(issue) ? code + $"  <color=#6EE7A3>◀ <noparse>{_p.Issues[issue].Tag}</noparse> ✓</color>"
                : code + $"  <color=#FBBF6A>◀ <noparse>{_p.Issues[issue].Tag}</noparse></color>";
        }

        // WriteCode: the template with the function body replaced.
        string[] WithBody(string body)
        {
            var list = new List<string>(_p.Lines.Take(_p.BugLine));
            list.AddRange(body.Replace("\r", "").Split('\n'));
            list.AddRange(_p.Lines.Skip(_p.BugLine + _p.BodyLines));
            return list.ToArray();
        }

        int EditRows => Mathf.Max(_p.BodyLines + 5, (_draft ?? "").Split('\n').Length + 3, 8);

        public static PeixeCode Open(RectTransform screen, CodePuzzle p, Func<int, int> payFor, Action<int, float> deliver, Action giveUp, Surprise surprise = Surprise.None)
        {
            var go = UIKit.Stretch(UIKit.Node("PeixeCode", screen)).gameObject;
            var v = go.AddComponent<PeixeCode>();
            v._p = p; v._payFor = payFor; v._deliver = deliver; v._giveUp = giveUp;
            v._surprise = surprise;
            v._rushLeft = RushSeconds(p);
            v._root = (RectTransform)go.transform;
            go.AddComponent<Image>().color = Bar;
            v.Prepare();
            v.Build();
            return v;
        }

        public static Color WithAlpha(Color c, float a) { c.a = a; return c; }

        void Prepare()
        {
            _lines = (string[])_p.Lines.Clone();
            if (Kind == PuzzleKind.OrderLines)
            {
                _order = new List<int>();
                for (int i = 0; i < _lines.Length; i++) _order.Add(i);
                for (int tries = 0; tries < 10; tries++)
                {
                    for (int i = _order.Count - 1; i > 0; i--) { int j = UnityEngine.Random.Range(0, i + 1); (_order[i], _order[j]) = (_order[j], _order[i]); }
                    bool sorted = true;
                    for (int i = 0; i < _order.Count; i++) if (_order[i] != i) sorted = false;
                    if (!sorted) break;
                }
                for (int i = 0; i < _order.Count; i++) _lines[i] = _p.Lines[_order[i]];
            }
            _draft = Kind == PuzzleKind.CompleteLine ? _p.Lines[_p.BugLine].Replace("____", "") : CodeAnswer.Original(_p);
            // CompleteLine, Refactor and WriteCode start straight at "choose" / "write".
            if (Kind == PuzzleKind.CompleteLine || Kind == PuzzleKind.Refactor || Kind == PuzzleKind.WriteCode) _step = 2;
        }

        bool Typing => _step == 2 && (_fixIssue >= 0 || TypeMode && CodeAnswer.Typeable(_p));
        int EditingRow => !Typing ? -1 : _fixIssue >= 0 ? _p.Issues[_fixIssue].Line : _p.BugLine;
        // What "Restaurar linha" puts back: the line as the job started.
        string StartLine => _fixIssue >= 0 ? _p.Lines[_p.Issues[_fixIssue].Line] : Kind == PuzzleKind.CompleteLine ? _p.Lines[_p.BugLine].Replace("____", "") : CodeAnswer.Original(_p);
        float Bonus => (_typedSolve ? TypedBonus : 1f) * (_twistDone ? TwistBonus : 1f) * SurpriseBonus(ActiveSurprise, _rushLeft > 0f, _mistakes);
        int PayNow => Mathf.RoundToInt(_payFor(_mistakes) * Bonus / 5f) * 5;

        // Shared by the task panel and the terminal.
        string StepText(int n)
        {
            if (n == 2 && TypeMode && CodeAnswer.Typeable(_p))
                return Kind == PuzzleKind.CompleteLine ? "Escreva a linha que falta" : Kind == PuzzleKind.WriteCode ? "Escreva a função e teste" : "Reescreva a linha e teste";
            switch (Kind)
            {
                case PuzzleKind.OrderLines: return n == 1 ? "Clique nas linhas na ordem certa" : n == 2 ? "Confira o resultado" : "Entregue ao cliente";
                case PuzzleKind.CompleteLine: return n == 1 ? "Leia a função" : n == 2 ? "Complete a linha ____" : "Entregue ao cliente";
                case PuzzleKind.Refactor: return n == 1 ? "Leia (já funciona)" : n == 2 ? "Versão mais limpa, mesmo resultado" : "Entregue ao cliente";
                case PuzzleKind.PassTests: return n == 1 ? "Ache a linha que falha" : n == 2 ? "Correção que passa nos testes" : "Entregue ao cliente";
                case PuzzleKind.Review: return n == 1 ? "Marque as linhas com problema" : n == 2 ? (TypeMode && ReviewHasFixes ? "Comente e corrija a linha" : "Escolha o comentário certo") : "Envie a review";
                case PuzzleKind.WriteCode: return n == 1 ? "Leia o pedido" : n == 2 ? "Escolha a função que passa nos testes" : "Entregue ao cliente";
                default: return n == 1 ? "Encontre a linha com o bug" : n == 2 ? "Escolha a correção certa" : "Entregue ao cliente";
            }
        }
        static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
        static string HexOf(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);

        // Sizes in canvas units, never smaller than ~15 px (code) / ~13 px (text) on the real screen.
        void ComputeSizes()
        {
            var canvas = GetComponentInParent<Canvas>();
            float s = canvas != null ? Mathf.Max(0.1f, canvas.rootCanvas.scaleFactor) : 1f;
            _builtScale = canvas != null ? canvas.rootCanvas.scaleFactor : 1f;
            // On a phone: body ~16 dp and code ~17 dp, so text reads like the phone's own apps.
            _body = Mathf.Max(27f, UIKit.MinPx(13.5f, 16f) / s);
            _code = Mathf.Max(30f, UIKit.MinPx(15.5f, 17f) / s) * Zoom;
            _touch = UIKit.Dp(44f) / s; // a comfortable finger target (~7 mm), in canvas units
            _rowH = Mathf.Max(_code * 1.55f, UIKit.Phone ? UIKit.Dp(34f) / s : 0f);
        }

        void Build()
        {
            ComputeSizes();
            for (int i = _root.childCount - 1; i >= 0; i--) Destroy(_root.GetChild(i).gameObject);
            _kbStrip = null;
            _rows.Clear();
            _fixButtons.Clear();
            _input = null;

            float barH = Mathf.Max(_body * 2f, _touch + 14f);
            // Top bar: app, day/money/energy/level/reputation, zoom and give up.
            var bar = UIKit.Panel(_root, "TopBar", PanelBg, 0).rectTransform;
            UIKit.TopStretch(bar, barH, 0);
            var app = UIKit.Label(bar, "<color=#56E2EA></></color> PeixeCode", _body * 1.1f, Text, TextAlignmentOptions.Left, FontStyles.Bold);
            UIKit.Stretch(app.rectTransform, 20, 0, 0, 0);
            _status = UIKit.Label(bar, "", _body * 0.85f, Comment, TextAlignmentOptions.Center);
            UIKit.Stretch(_status.rectTransform, _body * 8f, 650 * K, 0, 0);
            _status.enableAutoSizing = true;
            _status.textWrappingMode = TextWrappingModes.NoWrap; // one line: shrink rather than wrap into the title
            _status.fontSizeMin = 12;
            _status.fontSizeMax = _body * 0.85f;
            RefreshStatus();
            var giveUp = SmallButton(bar, "Desistir", Hex("#7F1D1D"), Text, () => AskGiveUp());
            // Widths grow with the text (K) and buttons are never narrower than a finger.
            float bh = barH - 14, sq = Mathf.Max(64 * K, _touch);
            float x = 12; PlaceRight(giveUp, x, 170 * K, bh); x += 170 * K + 14;
            var plus = SmallButton(bar, "A+", Line, Text, () => SetZoom(Zoom + 0.1f));
            PlaceRight(plus, x, sq, bh); x += sq + 8;
            _zoomLabel = UIKit.Label(bar, $"{Mathf.RoundToInt(Zoom * 100)}%", _body * 0.85f, Text, TextAlignmentOptions.Center, FontStyles.Bold);
            UIKit.Place(_zoomLabel.rectTransform, new Vector2(1f, 0.5f), new Vector2(-x, 0), new Vector2(84 * K, barH), new Vector2(1f, 0.5f)); x += 84 * K + 8;
            var minus = SmallButton(bar, "A-", Line, Text, () => SetZoom(Zoom - 0.1f));
            PlaceRight(minus, x, sq, bh); x += sq + 12;
            var search = SmallButton(bar, "<color=#56E2EA>?</color> Cardume", Line, Text, () => OpenBrowser());
            PlaceRight(search, x, 200 * K, bh); x += 200 * K + 12;
            if (Progress.D.duck)
            {
                var duck = SmallButton(bar, "<color=#FBBF6A>●</color> Pato", Line, Text, TalkToDuck);
                PlaceRight(duck, x, 150 * K, bh); x += 150 * K + 12;
                _status.rectTransform.offsetMax = new Vector2(-x, _status.rectTransform.offsetMax.y);
            }

            // Mission header: client, language, objective.
            var header = UIKit.Node("Header", _root);
            var brief = $"<size={_body * 1.25f:0}><b>{_p.Client}</b></size>   <color=#56E2EA><b>[{_p.Language}]</b></color>\n" +
                        $"<color=#A8B5C8>Objetivo:</color> {_p.Brief}";
            var head = UIKit.Label(header, brief, _body, Text, TextAlignmentOptions.TopLeft);
            // A long request shrinks a little instead of being cut off at the bottom.
            head.enableAutoSizing = true;
            head.fontSizeMin = _body * 0.7f;
            head.fontSizeMax = _body;
            // Room on the right for the surprise (kept even before it arrives, so the brief never jumps).
            float surW = _surprise != Surprise.None ? _body * 10f : 0f;
            UIKit.Stretch(head.rectTransform, 24, 24 + surW, 10, 0);
            _surpriseLabel = null;
            if (surW > 0f)
            {
                _surpriseLabel = UIKit.Label(header, "", _body * 0.9f, Number, TextAlignmentOptions.TopRight);
                UIKit.Stretch(_surpriseLabel.rectTransform, 24, 24, 10, 0);
                _surpriseLabel.rectTransform.offsetMin = new Vector2(-surW - 24f, 0f);
                _surpriseLabel.rectTransform.anchorMin = new Vector2(1f, 0f);
                RefreshSurprise();
            }
            float headH = _body * 3.6f;
            UIKit.TopStretch(header, headH, barH);

            // A phone has little height to spare: three terminal lines instead of five.
            float termH = _body * 1.4f * (UIKit.Phone ? 3f : 5f) + 20f;
            float top = barH + headH;

            // Side panel (task, steps, fixes, hint, deliver). Collapsible so the code gets the room.
            float sideW = _sideW = _sideCollapsed ? 64f : Block || IsReview ? Mathf.Clamp(_body * 24f, 560f, 780f) : Mathf.Clamp(_body * 15f, 420f, 640f);
            _side = UIKit.Panel(_root, "Side", PanelBg, 14).rectTransform;
            _side.anchorMin = new Vector2(1f, 0f);
            _side.anchorMax = new Vector2(1f, 1f);
            _side.pivot = new Vector2(1f, 1f);
            // Phone: the task panel runs down to the bottom (the terminal sits under the code only) so the choices fit.
            _side.offsetMin = new Vector2(-sideW - 16f, UIKit.Phone ? 12f : termH + 16f);
            _side.offsetMax = new Vector2(-16f, -top);
            BuildSide(sideW);

            // Editor: tab + scrollable code with line numbers.
            var editor = UIKit.Panel(_root, "Editor", EditorBg, 14).rectTransform;
            editor.anchorMin = Vector2.zero;
            editor.anchorMax = Vector2.one;
            editor.offsetMin = new Vector2(16f, termH + 16f);
            editor.offsetMax = new Vector2(-sideW - 32f, -top);
            float tabH = _body * 1.7f;
            var tab = UIKit.Panel(editor, "Tab", PanelBg, 10).rectTransform;
            UIKit.Place(tab, new Vector2(0f, 1f), new Vector2(10, -8), new Vector2(_body * 8f, tabH), new Vector2(0f, 1f));
            var tabText = UIKit.Label(tab, "<color=#56E2EA>●</color> " + FileName(_p.Language), _body * 0.9f, Text, TextAlignmentOptions.Center);
            tabText.font = Mono;
            UIKit.Stretch(tabText.rectTransform);
            BuildCode(editor, tabH + 16f);

            // Terminal with explicit, labelled results.
            var term = UIKit.Panel(_root, "Terminal", EditorBg, 14).rectTransform;
            term.anchorMin = new Vector2(0f, 0f);
            term.anchorMax = new Vector2(1f, 0f);
            term.pivot = new Vector2(0.5f, 0f);
            term.offsetMin = new Vector2(16f, 12f);
            term.offsetMax = new Vector2(UIKit.Phone ? -sideW - 32f : -16f, termH);
            var termTitle = UIKit.Label(term, ">_ Terminal", _body * 0.8f, Comment, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            termTitle.font = Mono;
            UIKit.TopStretch(termTitle.rectTransform, _body * 1.3f, 8, 18, 18);
            // Newest lines at the bottom; older ones scroll off the top (clipped below the title).
            var clip = UIKit.Node("Output", term);
            UIKit.Stretch(clip, 18, 18, _body * 1.4f + 8f, 10);
            clip.gameObject.AddComponent<RectMask2D>();
            _terminal = UIKit.Label(clip, "", _body * 0.85f, Text, TextAlignmentOptions.BottomLeft);
            _terminal.font = Mono;
            _terminal.overflowMode = TextOverflowModes.Overflow;
            UIKit.Stretch(_terminal.rectTransform);
            if (_log.Count == 0)
            {
                Log($"<color=#A8B5C8>PeixeOS@DevMiau:~/freela$</color> abrir {FileName(_p.Language)}");
                if (HasTests)
                    Log($"<color=#A8B5C8>$</color> testar", $"<color=#FF747C>× {_p.Tests.Length} teste(s) do cliente: pelo menos um falha.</color> Veja a lista na TAREFA.");
                Log("<color=#A8B5C8>" + (Kind == PuzzleKind.OrderLines ? "As linhas estão embaralhadas. Clique na que vem primeiro (ou ↑ ↓ e Enter)." :
                    Kind == PuzzleKind.CompleteLine ? "Falta uma linha (____). Escolha o que vai nela." :
                    Kind == PuzzleKind.Refactor ? "O código funciona, mas está comprido. Escolha a versão mais limpa." :
                    IsReview ? $"Revisão de código: ache as {_p.Issues.Length} linhas com problema (clique ou ↑ ↓ e Enter). Cada uma pede um comentário." :
                    Kind == PuzzleKind.WriteCode ? (Typing ? $"A função está pela metade. Escreva o corpo dela no editor (Enter = nova linha) e toque em Testar." : "A função está pela metade. Escolha a versão que passa nos testes.") :
                    "Clique na linha com o bug (ou use ↑ ↓ e Enter).") + "</color>");
            }
            else RefreshTerminal();
            RefreshSteps();
        }

        void BuildSide(float w)
        {
            _collapseButton = SmallButton(_side, _sideCollapsed ? "◂" : "▸", Line, Text, () => { _sideCollapsed = !_sideCollapsed; Build(); });
            var crt = (RectTransform)_collapseButton.transform;
            crt.anchorMin = crt.anchorMax = new Vector2(1f, 1f);
            crt.pivot = new Vector2(1f, 1f);
            crt.sizeDelta = new Vector2(44, 44);
            crt.anchoredPosition = new Vector2(-10, -10);
            if (_sideCollapsed) { _sideBody = null; _options = null; return; }

            _sideBody = UIKit.Node("Body", _side);
            UIKit.Stretch(_sideBody, 20, 20, 16, 16);
            var title = UIKit.Label(_sideBody, "TAREFA", _body * 0.85f, Cyan, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            UIKit.TopStretch(title.rectTransform, _body * 1.3f, 0, 0, 50);
            _stepsText = UIKit.Label(_sideBody, "", _body * 0.9f, Text, TextAlignmentOptions.TopLeft);
            float testsH = HasTests ? _body * 1.15f * (_p.Tests.Length + 1) : 0f;
            float stepsH = UIKit.Phone
                ? _body * (1.7f + (IsReview || Kind == PuzzleKind.OrderLines ? 1f : 0f)) + testsH
                : (HasTests ? _body * 4.6f + testsH : IsReview ? _body * 5.8f : _body * 4.6f);
            UIKit.TopStretch(_stepsText.rectTransform, stepsH, _body * 1.5f);

            // Fix choices scroll when the screen is small (text is never shrunk to fit).
            var fixView = UIKit.Node("FixesView", _sideBody);
            fixView.anchorMin = new Vector2(0f, 0f);
            fixView.anchorMax = new Vector2(1f, 1f);
            fixView.offsetMin = new Vector2(0f, _body * 2.6f + 16f);
            fixView.offsetMax = new Vector2(0f, -(stepsH + _body * 1.8f));
            fixView.gameObject.AddComponent<RectMask2D>();
            fixView.gameObject.AddComponent<Image>().color = Palette.Clear;
            _options = UIKit.Node("Fixes", fixView);
            _options.anchorMin = new Vector2(0f, 1f);
            _options.anchorMax = new Vector2(1f, 1f);
            _options.pivot = new Vector2(0.5f, 1f);
            _options.sizeDelta = new Vector2(0f, 10f);
            var fixScroll = fixView.gameObject.AddComponent<ScrollRect>();
            fixScroll.viewport = fixView;
            fixScroll.content = _options;
            fixScroll.horizontal = false;
            fixScroll.movementType = ScrollRect.MovementType.Clamped;
            fixScroll.scrollSensitivity = _body * 2f;

            _hintText = UIKit.Label(_sideBody, "", _body * 0.8f, Comment, TextAlignmentOptions.BottomLeft, FontStyles.Italic);
            _hintText.rectTransform.anchorMin = new Vector2(0f, 0f);
            _hintText.rectTransform.anchorMax = new Vector2(1f, 0f);
            _hintText.rectTransform.offsetMin = new Vector2(0f, _body * 2.6f + 20f);
            _hintText.rectTransform.offsetMax = new Vector2(0f, _body * 5.2f);

            _hintButton = SmallButton(_sideBody, "Dica", Line, Text, Hint);
            var hrt = (RectTransform)_hintButton.transform;
            hrt.anchorMin = new Vector2(0f, 0f); hrt.anchorMax = new Vector2(0.48f, 0f);
            hrt.pivot = new Vector2(0f, 0f); hrt.offsetMin = Vector2.zero; hrt.offsetMax = new Vector2(0, _body * 2.4f);
            _deliverButton = SmallButton(_sideBody, "Entregar", Green, Bar, Deliver);
            var drt = (RectTransform)_deliverButton.transform;
            drt.anchorMin = new Vector2(0.52f, 0f); drt.anchorMax = new Vector2(1f, 0f);
            drt.pivot = new Vector2(1f, 0f); drt.offsetMin = Vector2.zero; drt.offsetMax = new Vector2(0, _body * 2.4f);
            _deliverButton.interactable = _step >= 3 || Typing;
            if (Typing) _deliverButton.GetComponentInChildren<TextMeshProUGUI>().text = "Testar ▶";
            if (_step >= 3) _deliverButton.GetComponentInChildren<TextMeshProUGUI>().text = (IsReview ? "Enviar" : "Entregar") + $" R$ {PayNow}";
            if (_step == 2) BuildFixes();
        }

        void BuildCode(RectTransform editor, float top)
        {
            _viewport = UIKit.Node("Viewport", editor);
            UIKit.Stretch(_viewport, 8, 8, top, 8);
            _viewport.gameObject.AddComponent<RectMask2D>();
            _viewport.gameObject.AddComponent<Image>().color = Palette.Clear;
            _rowsRoot = UIKit.Node("Rows", _viewport);
            _rowsRoot.anchorMin = _rowsRoot.anchorMax = new Vector2(0f, 1f);
            _rowsRoot.pivot = new Vector2(0f, 1f);

            float rowH = _rowH, gutter = _code * 2.6f;
            int longest = 0;
            foreach (var l in _lines) longest = Mathf.Max(longest, l.Length);
            if (IsReview) foreach (var issue in _p.Issues) longest = Mathf.Max(longest, Mathf.Max(_lines[issue.Line].Length, issue.Fix?.Length ?? 0) + issue.Tag.Length + 8);
            if (EditingRow >= 0) longest = Mathf.Max(longest + 24, 64);
            // WriteCode while typing: the body lines become one code area, EditRows tall.
            bool area = Kind == PuzzleKind.WriteCode && EditingRow >= 0;
            int extra = area ? EditRows - _p.BodyLines : 0;
            if (area) foreach (var l in _draft.Split('\n')) longest = Mathf.Max(longest, l.Length + 8);
            float width = gutter + longest * _code * 0.62f + 60f;
            _rowsRoot.sizeDelta = new Vector2(width, (_lines.Length + extra) * rowH + 16f);

            _scroll = editor.gameObject.AddComponent<ScrollRect>();
            _scroll.viewport = _viewport;
            _scroll.content = _rowsRoot;
            _scroll.horizontal = true;
            _scroll.vertical = true;
            _scroll.movementType = ScrollRect.MovementType.Clamped;
            _scroll.scrollSensitivity = rowH;

            for (int i = 0; i < _lines.Length; i++)
            {
                int index = i;
                var row = UIKit.Node("Line" + (i + 1), _rowsRoot);
                row.anchorMin = new Vector2(0f, 1f);
                row.anchorMax = new Vector2(1f, 1f);
                row.pivot = new Vector2(0f, 1f);
                int vi = area && i >= _p.BugLine + _p.BodyLines ? i + extra : i;
                row.offsetMin = new Vector2(0f, -8f - (vi + 1) * rowH);
                row.offsetMax = new Vector2(0f, -8f - vi * rowH);
                var bg = row.gameObject.AddComponent<Image>();
                bg.color = Palette.Clear;
                // Selection border: four thin strips (an Outline effect would also thicken the fill).
                var border = new Image[4];
                for (int e = 0; e < 4; e++)
                {
                    var strip = UIKit.Node("Border", row).gameObject.AddComponent<Image>();
                    strip.raycastTarget = false;
                    var rt = strip.rectTransform;
                    bool horiz = e < 2;
                    rt.anchorMin = new Vector2(e == 3 ? 1f : 0f, e == 0 ? 1f : 0f);
                    rt.anchorMax = new Vector2(e == 2 ? 0f : 1f, e == 1 ? 0f : 1f);
                    rt.pivot = new Vector2(e == 3 ? 1f : 0f, e == 0 ? 1f : 0f);
                    rt.sizeDelta = horiz ? new Vector2(0f, 3f) : new Vector2(3f, 0f);
                    rt.anchoredPosition = Vector2.zero;
                    strip.enabled = false;
                    border[e] = strip;
                }
                var mark = UIKit.Label(row, "", _code * 0.8f, Cyan, TextAlignmentOptions.Left, FontStyles.Bold);
                mark.font = Mono;
                UIKit.Place(mark.rectTransform, new Vector2(0f, 0.5f), new Vector2(4, 0), new Vector2(_code, rowH), new Vector2(0f, 0.5f));
                var num = UIKit.Label(row, (i + 1).ToString(), _code * 0.8f, Comment, TextAlignmentOptions.Right);
                num.font = Mono;
                UIKit.Place(num.rectTransform, new Vector2(0f, 0.5f), new Vector2(_code * 0.9f, 0), new Vector2(_code * 1.3f, rowH), new Vector2(0f, 0.5f));
                bool inArea = area && i > _p.BugLine && i < _p.BugLine + _p.BodyLines;
                if (inArea) num.text = "";
                var code = UIKit.Label(row, inArea ? "" : RowText(i), _code, Text, TextAlignmentOptions.Left);
                code.font = Mono;
                code.textWrappingMode = TextWrappingModes.NoWrap;
                code.overflowMode = TextOverflowModes.Overflow;
                UIKit.Stretch(code.rectTransform, gutter, 10, 0, 0);
                _rows.Add((bg, border, code, mark));
                if (i == EditingRow) { BuildLineInput(row, gutter, rowH); continue; }
                if (inArea) continue;
                if (string.IsNullOrEmpty(_lines[i].Trim())) continue;
                var btn = row.gameObject.AddComponent<Button>();
                btn.targetGraphic = bg;
                var colors = btn.colors;
                colors.normalColor = Palette.White;
                colors.highlightedColor = Palette.White;
                btn.colors = colors;
                btn.onClick.AddListener(() => PickLine(index));
                var trigger = row.gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();
                var enter = new UnityEngine.EventSystems.EventTrigger.Entry { eventID = UnityEngine.EventSystems.EventTriggerType.PointerEnter };
                enter.callback.AddListener(_ => { if (_step == 1) Focus(index, false); });
                trigger.triggers.Add(enter);
            }
            RefreshRows();
        }

        // ---------------- Gameplay ----------------

        void PickLine(int index)
        {
            if (_step != 1) return;
            Focus(index, true);
            if (Kind == PuzzleKind.OrderLines) { PickOrder(index); return; }
            if (IsReview) { PickReviewLine(index); return; }
            if (index == _p.BugLine)
            {
                _step = 2;
                Sfx.Play("chime", 0.35f);
                Log($"<color=#A8B5C8>$</color> marcar linha {index + 1}", $"<color=#6EE7A3>✓ Linha {index + 1} encontrada:</color> é aqui que o resultado sai errado.");
                if (Typing) { Log("<color=#A8B5C8>Reescreva a linha no editor e toque em Testar (ou Enter).</color>"); Build(); FocusInput(true); return; }
                RefreshRows();
                RefreshSteps();
                BuildFixes();
            }
            else
            {
                _mistakes++;
                Sfx.Play("buzz", 0.3f);
                Log($"<color=#A8B5C8>$</color> marcar linha {index + 1}", $"<color=#FF747C>× Linha {index + 1} está correta.</color> Procure de novo (cada erro reduz um pouco o pagamento).");
                var row = _rows[index];
                Tween.Run(0.6f, t => { if (row.bg != null) row.bg.color = Palette.WithAlpha(Error, 0.35f * (1f - t)); }, null, true);
            }
        }

        void PickReviewLine(int index)
        {
            int issue = IssueAt(index);
            if (issue >= 0 && _reviewed.Contains(issue)) return; // already commented
            if (issue >= 0)
            {
                _activeIssue = issue;
                _fixOrder = null;
                _step = 2;
                Sfx.Play("chime", 0.35f);
                Log($"<color=#A8B5C8>$</color> comentar linha {index + 1}", $"<color=#6EE7A3>✓ Linha {index + 1}: tem problema mesmo.</color> Agora escolha o comentário que explica o porquê.");
                RefreshRows();
                RefreshSteps();
                BuildFixes();
                return;
            }
            _mistakes++;
            Sfx.Play("buzz", 0.3f);
            Log($"<color=#A8B5C8>$</color> comentar linha {index + 1}", $"<color=#FF747C>× A linha {index + 1} está ok.</color> Comentário à toa irrita o colega (cada erro reduz um pouco o pagamento).");
            var row = _rows[index];
            Tween.Run(0.6f, t => { if (row.bg != null) row.bg.color = Palette.WithAlpha(Error, 0.35f * (1f - t)); }, null, true);
        }

        void PickComment(int fix, int slot)
        {
            var issue = _p.Issues[_activeIssue];
            if (fix != 0)
            {
                _mistakes++;
                if (slot < _fixButtons.Count)
                {
                    _fixButtons[slot].interactable = false;
                    ((Image)_fixButtons[slot].targetGraphic).color = Palette.WithAlpha(Error, 0.5f);
                }
                Sfx.Play("buzz", 0.3f);
                Log($"<color=#FF747C>× Esse comentário não explica o problema da linha {issue.Line + 1}.</color> Leia de novo o que ela faz.");
                if (issue.Wrong != null && fix - 1 < issue.Wrong.Length)
                    Log("<color=#A8B5C8>Por que não:</color> <noparse>" + issue.Wrong[fix - 1] + "</noparse>");
                return;
            }
            int done = _activeIssue;
            _reviewed.Add(_activeIssue);
            _activeIssue = -1;
            _fixOrder = null;
            _rows[issue.Line].code.text = RowText(issue.Line);
            Log($"<color=#FBBF6A>// review, linha {issue.Line + 1}:</color> <noparse>{issue.Comments[0]}</noparse>");
            if (TypeMode && issue.Fix != null)
            {
                // Digitar: after the comment, fix the line yourself; the tests run your code.
                _fixIssue = done;
                _draft = _p.Lines[issue.Line];
                _caret = _draft.Length;
                _lastCases = null;
                Sfx.Play("tap", 0.5f);
                Log($"<color=#A8B5C8>Agora corrija a linha {issue.Line + 1} no editor e toque em Testar (ou Enter).</color>");
                Build();
                FocusInput(true);
                return;
            }
            NextReviewIssue();
        }

        // After a problem is commented (and fixed, in Digitar): look for the next one or finish the review.
        void NextReviewIssue()
        {
            if (_reviewed.Count < _p.Issues.Length)
            {
                _step = 1;
                Sfx.Play("tap", 0.5f);
                Log($"<color=#A8B5C8>{_reviewed.Count} de {_p.Issues.Length} problemas comentados. Procure o próximo.</color>");
                Build();
                return;
            }
            _step = 3;
            _solvedFrame = Time.frameCount;
            Sfx.Play("fanfare", 0.4f);
            Log($"<color=#6EE7A3>✓ Review completa: {_p.Issues.Length} de {_p.Issues.Length} problemas comentados.</color>");
            if (_fixedTyped.Count > 0 && _fixedTyped.Count == _p.Issues.Count(i => i.Fix != null)) // every fixable line typed
            {
                _typedSolve = true;
                Log($"<color=#FBBF6A>★ {_fixedTyped.Count} linha(s) corrigida(s) por você: +25% no pagamento.</color>");
            }
            Log("<color=#A8B5C8>Por quê:</color> " + _p.Explanation);
            Build();
        }

        void PickOrder(int index)
        {
            if (_order[index] < _placed) return; // already in place
            if (_order[index] == _placed)
            {
                _placed++;
                Sfx.Play("tap", 0.5f);
                Log($"<color=#6EE7A3>✓ {_placed}ª linha:</color> <noparse>{_lines[index].Trim()}</noparse>");
                RefreshSteps();
                if (_placed == _lines.Length)
                {
                    _lines = (string[])_p.Lines.Clone();
                    for (int i = 0; i < _order.Count; i++) _order[i] = i;
                    _step = 3;
                    Sfx.Play("fanfare", 0.4f);
                    Log("<color=#6EE7A3>✓ Programa na ordem certa: executou sem erro.</color>", "<color=#A8B5C8>Por quê:</color> " + _p.Explanation);
                    Build();
                    return;
                }
                RefreshRows();
            }
            else
            {
                _mistakes++;
                Sfx.Play("buzz", 0.3f);
                Log($"<color=#FF747C>× Ainda não é a vez dessa linha.</color> Qual precisa vir antes?");
                var row = _rows[index];
                Tween.Run(0.6f, t => { if (row.bg != null) row.bg.color = Palette.WithAlpha(Error, 0.35f * (1f - t)); }, null, true);
            }
        }

        // Why a wrong option fails: run it against the client's tests when the job has them, plus the
        // hand-written reason when there is one. Null when there's nothing concrete to say.
        public static string WhyWrong(CodePuzzle p, int fix)
        {
            if (p == null || p.Fixes == null || fix <= 0 || fix >= p.Fixes.Length) return null;
            var parts = new List<string>();
            if (CodeEval.HasCases(p))
            {
                var runs = CodeEval.RunCases(p, p.Fixes[fix]);
                var f = runs.FirstOrDefault(r => !r.Pass);
                if (f.Label != null)
                {
                    bool error = f.Got != null && (f.Got.Contains("Error") || f.Got.Contains("Exception") || f.Got.StartsWith("Loop") || f.Got.StartsWith("erro"));
                    parts.Add(error
                        ? $"rodei essa opção: <noparse>{f.Label}</noparse> deu <color=#FF747C><noparse>{f.Got}</noparse></color>."
                        : $"rodei essa opção: <noparse>{f.Label}</noparse> devolveu <color=#FF747C><noparse>{f.Got}</noparse></color>, o cliente esperava <noparse>{f.Expected}</noparse>.");
                }
            }
            if (p.Wrong != null && fix - 1 < p.Wrong.Length && !string.IsNullOrEmpty(p.Wrong[fix - 1]))
                parts.Add("<noparse>" + p.Wrong[fix - 1] + "</noparse>");
            return parts.Count == 0 ? null : "<color=#A8B5C8>Por que não:</color> " + string.Join(" ", parts);
        }

        void BuildFixes()
        {
            if (_options == null) return;
            for (int i = _options.childCount - 1; i >= 0; i--) Destroy(_options.GetChild(i).gameObject);
            _fixButtons.Clear();
            float toggleH = 0f;
            if (_fixIssue >= 0) { BuildTypedPanel(0f); return; }
            if (CodeAnswer.Typeable(_p) || ReviewHasFixes)
            {
                toggleH = _body * 2.2f + 12f;
                var pick = SmallButton(_options, "Escolher", TypeMode ? Line : Cyan, TypeMode ? Text : Bar, () => SetTypeMode(false));
                var type = SmallButton(_options, "Digitar <size=75%>+25%</size>", TypeMode ? Cyan : Line, TypeMode ? Bar : Text, () => SetTypeMode(true));
                var prt = (RectTransform)pick.transform; var trt = (RectTransform)type.transform;
                UIKit.TopStretch(prt, _body * 2.2f, 0); prt.anchorMax = new Vector2(0.42f, 1f);
                UIKit.TopStretch(trt, _body * 2.2f, 0); trt.anchorMin = new Vector2(0.45f, 1f);
                if (TypeMode && !IsReview) { BuildTypedPanel(toggleH); return; }
            }
            if (_fixOrder == null)
            {
                _fixOrder = new List<int> { 0, 1, 2 };
                for (int i = _fixOrder.Count - 1; i > 0; i--)
                {
                    int j = UnityEngine.Random.Range(0, i + 1);
                    (_fixOrder[i], _fixOrder[j]) = (_fixOrder[j], _fixOrder[i]);
                }
            }
            int maxLines = 1;
            foreach (var f in _p.Fixes) maxLines = Mathf.Max(maxLines, f.Split('\n').Length);
            if (IsReview)
            {
                // Comments are sentences: size each button for its wrapped text.
                float size = _body * 0.85f, inner = Mathf.Max(200f, _sideW - 72f);
                float y = toggleH;
                for (int k = 0; k < _fixOrder.Count; k++)
                {
                    int fix = _fixOrder[k], slot = k;
                    string text = Choices[fix];
                    int lines = Mathf.CeilToInt((text.Length + 4) * size * 0.52f / inner);
                    float bh = Mathf.Max(_body * 2.4f, lines * size * 1.3f + 24f);
                    var b = UIKit.Button(_options, "", Text, Bar, size, () => PickFix(fix, slot), 12);
                    UIKit.TopStretch((RectTransform)b.transform, bh, y);
                    var label = b.GetComponentInChildren<TextMeshProUGUI>();
                    label.fontStyle = FontStyles.Normal;
                    label.text = $"<b>{k + 1}.</b> <noparse>{text}</noparse>";
                    label.alignment = TextAlignmentOptions.Left;
                    label.textWrappingMode = TextWrappingModes.Normal;
                    label.enableAutoSizing = false;
                    UIKit.Stretch(label.rectTransform, 14, 10, 4, 4);
                    _fixButtons.Add(b);
                    y += bh + 10f;
                }
                _options.sizeDelta = new Vector2(0f, y);
                return;
            }
            float h = Block ? _code * 0.7f * 1.35f * maxLines + 24f : Mathf.Max(_body * 2.4f, _code * 0.75f * 2.6f);
            _options.sizeDelta = new Vector2(0f, toggleH + _fixOrder.Count * (h + 10f));
            for (int k = 0; k < _fixOrder.Count; k++)
            {
                int fix = _fixOrder[k], slot = k;
                var b = UIKit.Button(_options, "", Text, Bar, Block ? _code * 0.7f : _code * 0.75f, () => PickFix(fix, slot), 12);
                var rt = (RectTransform)b.transform;
                UIKit.TopStretch(rt, h, toggleH + k * (h + 10f));
                var label = b.GetComponentInChildren<TextMeshProUGUI>();
                label.font = Mono;
                label.fontStyle = FontStyles.Normal;
                label.text = Block
                    ? $"<b>{k + 1}.</b>\n<noparse>{_p.Fixes[fix]}</noparse>"
                    : $"<b>{k + 1}.</b> <noparse>{_p.Fixes[fix].Trim()}</noparse>";
                label.alignment = Block ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.Left;
                label.textWrappingMode = Block ? TextWrappingModes.NoWrap : TextWrappingModes.Normal;
                label.enableAutoSizing = false;
                UIKit.Stretch(label.rectTransform, 14, 10, 4, 4);
                _fixButtons.Add(b);
            }
        }

        void PickFix(int fix, int slot)
        {
            if (_step != 2) return;
            if (IsReview) { PickComment(fix, slot); return; }
            if (fix == 0)
            {
                if (!Block && TryTwist(_p.Fixes[0], false)) return;
                _step = 3;
                Sfx.Play("fanfare", 0.4f);
                if (Kind == PuzzleKind.WriteCode)
                {
                    _lines = WithBody(_p.Fixes[0]);
                    Log($"<color=#A8B5C8>$</color> testar {FileName(_p.Language)}", $"<color=#6EE7A3>✓ {_p.Tests?.Length ?? 1} de {_p.Tests?.Length ?? 1} testes passaram.</color>",
                        "<color=#A8B5C8>Por quê:</color> " + _p.Explanation);
                    Build();
                    return;
                }
                if (Kind == PuzzleKind.Refactor)
                {
                    _lines = _p.Fixes[0].Split('\n');
                    Log($"<color=#A8B5C8>$</color> testar {FileName(_p.Language)}", "<color=#6EE7A3>✓ Mesmo resultado, código mais curto.</color>",
                        "<color=#A8B5C8>Por quê:</color> " + _p.Explanation);
                    Build();
                    return;
                }
                _lines[_p.BugLine] = _p.Fixes[0];
                _rows[_p.BugLine].code.text = Highlight(_p.Fixes[0], _p.Language);
                Log($"<color=#A8B5C8>$</color> testar {FileName(_p.Language)}",
                    Kind == PuzzleKind.PassTests && _p.Tests != null ? $"<color=#6EE7A3>✓ {_p.Tests.Length} de {_p.Tests.Length} testes passaram.</color>" : "<color=#6EE7A3>✓ Teste do cliente: aprovado.</color>",
                    "<color=#A8B5C8>Por quê:</color> " + _p.Explanation);
                foreach (var b in _fixButtons) b.interactable = false;
                if (_deliverButton != null)
                {
                    _deliverButton.interactable = true;
                    _deliverButton.GetComponentInChildren<TextMeshProUGUI>().text = $"Entregar R$ {PayNow}";
                    UIKit.Pop((RectTransform)_deliverButton.transform, 0.1f, 0.3f);
                }
                RefreshRows();
                RefreshSteps();
            }
            else
            {
                _mistakes++;
                if (slot < _fixButtons.Count)
                {
                    _fixButtons[slot].interactable = false;
                    ((Image)_fixButtons[slot].targetGraphic).color = Palette.WithAlpha(Error, 0.5f);
                }
                Sfx.Play("buzz", 0.3f);
                Log($"<color=#A8B5C8>$</color> testar {FileName(_p.Language)}", Kind == PuzzleKind.Refactor
                    ? "<color=#FF747C>× O resultado mudou.</color> Refatorar é deixar mais limpo SEM mudar o que o código faz."
                    : Kind == PuzzleKind.WriteCode ? "<color=#FF747C>× Algum teste do cliente falhou.</color> Leia com calma: a ordem dos if e onde fica o return importam."
                    : "<color=#FF747C>× Teste do cliente: falhou.</color> Essa correção não resolve. Tente outra.");
                var why = WhyWrong(_p, fix);
                if (why != null) Log(why);
            }
        }

        // ---------------- Typing the fix ----------------

        void SetTypeMode(bool on)
        {
            if (TypeMode == on) return;
            TypeMode = on;
            Sfx.Play("tap", 0.4f);
            Build();
            if (on) FocusInput(true);
        }

        void BuildLineInput(RectTransform row, float gutter, float rowH)
        {
            var r = _rows[_rows.Count - 1];
            r.code.text = "";
            bool area = Kind == PuzzleKind.WriteCode;
            _input = CodeField.Create(row, "Edit", area ? _code * 0.9f : _code, PeixeCode.WithAlpha(Bar, 0.9f), Text,
                Kind == PuzzleKind.CompleteLine ? "escreva aqui a linha que falta..." : area ? "escreva aqui o corpo da função..." : "reescreva a linha aqui...", true, area);
            if (area)
            {
                var irt = (RectTransform)_input.transform;
                irt.anchorMin = new Vector2(0f, 1f); irt.anchorMax = new Vector2(1f, 1f); irt.pivot = new Vector2(0.5f, 1f);
                irt.offsetMin = new Vector2(gutter - 8f, -EditRows * rowH + 3f);
                irt.offsetMax = new Vector2(-10f, -3f);
                r.mark.text = "<color=#FBBF6A>✎</color>";
                // Enter keeps the indentation (and adds a level after ':' or '{'); Tab = 4 spaces.
                _input.onValidateInput = (text, pos, ch) =>
                {
                    if (ch == '\t') { _pendingInsert = "    "; return '\0'; }
                    if (ch == '\n') { _pendingInsert = AutoIndent(text, pos); return '\n'; }
                    return ch;
                };
            }
            else UIKit.Stretch((RectTransform)_input.transform, gutter - 8f, 10, 3, 3);
            _input.text = _draft;
            _input.onValueChanged.AddListener(t => _draft = t);
            if (!area) _input.onSubmit.AddListener(_ => TestTyped());
            _caret = Mathf.Clamp(_caret == 0 ? _draft.Length : _caret, 0, _draft.Length);
        }

        // Indentation for a new line typed at pos: same as the current line, one level more after ':' or '{'.
        static string AutoIndent(string text, int pos)
        {
            pos = Mathf.Clamp(pos, 0, text.Length);
            int start = text.LastIndexOf('\n', Mathf.Max(0, pos - 1)) + 1;
            if (pos == 0) start = 0;
            var line = text.Substring(start, pos - start);
            var indent = line.Substring(0, line.Length - line.TrimStart().Length);
            var t = line.TrimEnd();
            return t.EndsWith(":") || t.EndsWith("{") ? indent + "    " : indent;
        }

        void BuildTypedPanel(float top)
        {
            float pad = 10f, btnH = Mathf.Max(_body * 1.9f, _touch * 0.9f), gap = 8f;
            var info = UIKit.Label(_options, Kind == PuzzleKind.WriteCode
                    ? "Escreva o corpo da função no editor. Enter pula linha e mantém o recuo. Qualquer jeito que passe nos testes vale."
                    : Kind == PuzzleKind.CompleteLine
                    ? $"Escreva na linha {_p.BugLine + 1} o código que falta. Do seu jeito: qualquer forma certa vale."
                    : _fixIssue >= 0 ? $"Corrija a linha {EditingRow + 1} direto no editor, numa linha só. Do seu jeito: os testes rodam o seu código."
                    : $"Edite a linha {_p.BugLine + 1} direto no editor. Do seu jeito: qualquer forma certa vale.",
                _body * 0.78f, Comment, TextAlignmentOptions.TopLeft);
            float infoH = _body * 2.6f;
            UIKit.TopStretch(info.rectTransform, infoH, top);
            float y = top + infoH + pad;

            Button Wide(string label, Color bg, Color fg, float x0, float x1, UnityEngine.Events.UnityAction onClick)
            {
                var b = SmallButton(_options, label, bg, fg, onClick);
                var rt = (RectTransform)b.transform;
                UIKit.TopStretch(rt, btnH, y);
                rt.anchorMin = new Vector2(x0, 1f); rt.anchorMax = new Vector2(x1, 1f);
                rt.offsetMin = new Vector2(gap / 2f, rt.offsetMin.y); rt.offsetMax = new Vector2(-gap / 2f, rt.offsetMax.y);
                return b;
            }
            Wide("Colar", Line, Text, 0f, 0.5f, () =>
            {
                if (string.IsNullOrEmpty(Clipboard)) { Log("<color=#A8B5C8>Nada copiado ainda. No Cardume, toque em Copiar num código.</color>"); return; }
                InsertToken(Kind == PuzzleKind.WriteCode ? Clipboard.Trim() : Clipboard.Trim().Replace("\n", " "));
            });
            Wide(Kind == PuzzleKind.WriteCode ? "Recomeçar" : "Restaurar linha", Line, Text, 0.5f, 1f, () =>
            {
                _draft = StartLine;
                if (_input != null) _input.text = _draft;
                _caret = _draft.Length;
            });
            y += btnH + pad;
            // Symbol bar: what is painful to type on a phone keyboard.
            var tokens = Tokens(_p.Language);
            if (Kind == PuzzleKind.WriteCode) tokens = new[] { "↵", "⇥" }.Concat(tokens).ToArray();
            const int cols = 5;
            for (int i = 0; i < tokens.Length; i++)
            {
                string tok = tokens[i];
                int c = i % cols, r = i / cols;
                var b = SmallButton(_options, "<noparse>" + tok.Trim() + "</noparse>", Line, Text,
                    () => InsertToken(tok == "⇥" ? "    " : tok == "↵" ? "\n" + AutoIndent(_input != null ? _input.text : "", _caret) : tok));
                var label = b.GetComponentInChildren<TextMeshProUGUI>();
                label.font = Mono;
                var rt = (RectTransform)b.transform;
                rt.anchorMin = new Vector2((float)c / cols, 1f);
                rt.anchorMax = new Vector2((float)(c + 1) / cols, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.offsetMin = new Vector2(gap / 2f, -(y + r * (btnH + gap) + btnH));
                rt.offsetMax = new Vector2(-gap / 2f, -(y + r * (btnH + gap)));
            }
            y += ((tokens.Length + cols - 1) / cols) * (btnH + gap) + pad;
            _options.sizeDelta = new Vector2(0f, y);
        }

        static string[] Tokens(string language)
        {
            var l = (language ?? "").ToLowerInvariant();
            if (l == "python") return new[] { "(", ")", "[", "]", ":", "\"", "'", "=", "==", "!=", "<", ">", "<=", ">=", "+", "-", "*", "/", ".", ",", "_", "if ", "else ", "not ", "len(" };
            if (l == "sql") return new[] { "(", ")", "'", "=", "<>", "<", ">", ";", ",", ".", "*", "_", "WHERE ", "AND ", "OR ", "IS ", "NULL", "ON ", "JOIN ", "NOT " };
            if (l == "javascript") return new[] { "(", ")", "[", "]", "{", "}", "\"", ";", "=", "===", "!==", "<", ">", "<=", "+", "-", "*", "/", ".", ",", "=>", "&&", "||", "!", "await " };
            return new[] { "(", ")", "[", "]", "{", "}", "\"", ";", "=", "==", "!=", "<", ">", "<=", "+", "-", "*", "/", ".", ",", "=>", "&&", "||", "!", "?" };
        }

        void InsertToken(string tok)
        {
            if (_input == null) return;
            var t = _input.text ?? "";
            int c = Mathf.Clamp(_caret, 0, t.Length);
            _input.text = t.Insert(c, tok);
            _caret = c + tok.Length;
            Sfx.Play("tap", 0.25f);
            // On a phone, reopening the keyboard after every symbol would flicker: just keep the caret.
            FocusInput(!Application.isMobilePlatform);
        }

        void FocusInput(bool activate)
        {
            if (_input == null) return;
            if (activate && isActiveAndEnabled) StartCoroutine(FocusNextFrame());
        }

        IEnumerator FocusNextFrame()
        {
            if (_input == null) yield break;
            _input.ActivateInputField();
            yield return null;
            if (_input == null) yield break;
            _input.stringPosition = Mathf.Clamp(_caret, 0, _input.text.Length);
        }

        void TestTyped()
        {
            if (!Typing || _input == null) return;
            if (_fixIssue >= 0) { TestReviewFix(); return; }
            string typed = _input.text ?? "";
            var res = CodeAnswer.Check(_p, typed, CodeAnswer.Original(_p));
            string file = FileName(_p.Language);
            _lastCases = res.Cases;
            if (res.Verdict == CodeAnswer.Verdict.Pass && Kind == PuzzleKind.WriteCode)
            {
                _typedSolve = true;
                _solvedFrame = Time.frameCount;
                _step = 3;
                _lines = WithBody(typed);
                Sfx.Play("fanfare", 0.4f);
                Log($"<color=#A8B5C8>$</color> testar {file}", "<color=#6EE7A3>✓ Compilou.</color> " +
                    $"<color=#6EE7A3>✓ {res.Cases?.Count ?? _p.Tests?.Length ?? 1} de {res.Cases?.Count ?? _p.Tests?.Length ?? 1} testes passaram (rodei o seu código).</color>",
                    "<color=#FBBF6A>★ Código escrito por você: +25% no pagamento.</color>",
                    "<color=#A8B5C8>Por quê:</color> " + _p.Explanation);
                _input = null;
                Build();
                if (_deliverButton != null) UIKit.Pop((RectTransform)_deliverButton.transform, 0.1f, 0.3f);
                return;
            }
            if (res.Verdict == CodeAnswer.Verdict.Pass)
            {
                string indented = typed.Length > 0 && !char.IsWhiteSpace(typed[0])
                    ? _p.Lines[_p.BugLine].Substring(0, _p.Lines[_p.BugLine].Length - _p.Lines[_p.BugLine].TrimStart().Length) + typed : typed;
                if (TryTwist(indented, true)) return;
                _typedSolve = true;
                _solvedFrame = Time.frameCount;
                _step = 3;
                // Keep the player's indentation when they typed none.
                string indent = _p.Lines[_p.BugLine].Substring(0, _p.Lines[_p.BugLine].Length - _p.Lines[_p.BugLine].TrimStart().Length);
                _lines[_p.BugLine] = typed.Length > 0 && !char.IsWhiteSpace(typed[0]) ? indent + typed : typed;
                Sfx.Play("fanfare", 0.4f);
                bool same = CodeAnswer.Normalize(typed, _p.Language) == CodeAnswer.Normalize(_p.Fixes[0], _p.Language);
                Log($"<color=#A8B5C8>$</color> testar {file}", "<color=#6EE7A3>✓ Compilou.</color> " +
                    (res.Cases != null ? $"<color=#6EE7A3>✓ {res.Cases.Count} de {res.Cases.Count} testes passaram (rodei o seu código).</color>" :
                     Kind == PuzzleKind.PassTests && _p.Tests != null ? $"<color=#6EE7A3>✓ {_p.Tests.Length} de {_p.Tests.Length} testes passaram.</color>" : "<color=#6EE7A3>✓ Teste do cliente: aprovado.</color>"),
                    "<color=#FBBF6A>★ Código escrito por você: +25% no pagamento.</color>" +
                    (same ? "" : $" <color=#A8B5C8>Outra forma: <noparse>{_p.Fixes[0].Trim()}</noparse></color>"),
                    "<color=#A8B5C8>Por quê:</color> " + _p.Explanation);
                _input = null;
                Build();
                if (_deliverButton != null) UIKit.Pop((RectTransform)_deliverButton.transform, 0.1f, 0.3f);
                return;
            }
            Log($"<color=#A8B5C8>$</color> testar {file}");
            if (res.Verdict == CodeAnswer.Verdict.Fail)
            {
                _mistakes++;
                Sfx.Play("buzz", 0.3f);
                if (res.Cases != null)
                {
                    foreach (var c in res.Cases)
                        Log(c.Pass ? $"<color=#6EE7A3>✓</color> <noparse>{c.Label}</noparse>"
                                   : $"<color=#FF747C>✗</color> <noparse>{c.Label}</noparse> <color=#A8B5C8>esperava</color> <noparse>{c.Expected}</noparse><color=#A8B5C8>, veio</color> <color=#FF747C><noparse>{c.Got}</noparse></color>");
                    Log($"<color=#FF747C>× {res.Cases.Count(c => c.Pass)} de {res.Cases.Count} testes passaram.</color> <color=#A8B5C8>(cada falha reduz um pouco o pagamento)</color>");
                    RefreshSteps();
                }
                else
                    Log((Kind == PuzzleKind.PassTests ? "<color=#FF747C>× Pelo menos um teste ainda falha.</color> " : "<color=#FF747C>× Teste do cliente: falhou.</color> ") +
                        res.Message + " <color=#A8B5C8>(cada falha reduz um pouco o pagamento)</color>");
                if (res.WrongFix > 0 && _p.Wrong != null && res.WrongFix - 1 < _p.Wrong.Length)
                    Log("<color=#A8B5C8>Por que não:</color> <noparse>" + _p.Wrong[res.WrongFix - 1] + "</noparse>");
                var row = _rows[_p.BugLine];
                Tween.Run(0.6f, t => { if (row.bg != null) row.bg.color = Palette.WithAlpha(Error, 0.35f * (1f - t)); }, () => RefreshRows(), true);
            }
            else
            {
                Sfx.Play("tap", 0.3f);
                Log((res.Verdict == CodeAnswer.Verdict.Syntax ? "<color=#FF747C>× " : "<color=#FBBF6A>! ") + res.Message + "</color> <color=#A8B5C8>(não conta como erro)</color>");
            }
            FocusInput(!Application.isMobilePlatform);
        }

        void TestReviewFix()
        {
            var issue = _p.Issues[_fixIssue];
            var fp = CodeAnswer.ReviewFix(_p, _fixIssue);
            string typed = _input.text ?? "", file = FileName(_p.Language);
            var res = CodeAnswer.Check(fp, typed, _p.Lines[issue.Line]);
            _lastCases = res.Cases;
            Log($"<color=#A8B5C8>$</color> testar linha {issue.Line + 1}");
            if (res.Verdict == CodeAnswer.Verdict.Pass)
            {
                string indent = issue.Fix.Substring(0, issue.Fix.Length - issue.Fix.TrimStart().Length);
                _lines[issue.Line] = typed.Length > 0 && !char.IsWhiteSpace(typed[0]) ? indent + typed : typed;
                _fixedTyped.Add(_fixIssue);
                _fixIssue = -1;
                _input = null;
                Sfx.Play("chime", 0.4f);
                bool same = CodeAnswer.Normalize(typed, _p.Language) == CodeAnswer.Normalize(issue.Fix, _p.Language);
                int n = res.Cases?.Count ?? issue.Cases?.Length ?? 1;
                Log($"<color=#6EE7A3>✓ {n} de {n} testes passaram.</color>" +
                    (same ? "" : $" <color=#A8B5C8>Outra forma: <noparse>{issue.Fix.Trim()}</noparse></color>"));
                NextReviewIssue();
                return;
            }
            if (res.Verdict == CodeAnswer.Verdict.Fail)
            {
                _mistakes++;
                Sfx.Play("buzz", 0.3f);
                if (res.Cases != null)
                    foreach (var c in res.Cases)
                        Log(c.Pass ? $"<color=#6EE7A3>✓</color> <noparse>{c.Label}</noparse>"
                                   : $"<color=#FF747C>✗</color> <noparse>{c.Label}</noparse> <color=#A8B5C8>esperava</color> <noparse>{c.Expected}</noparse><color=#A8B5C8>, veio</color> <color=#FF747C><noparse>{c.Got}</noparse></color>");
                Log($"<color=#FF747C>× A correção ainda não passa.</color> <color=#A8B5C8>(cada falha reduz um pouco o pagamento)</color>");
                var row = _rows[issue.Line];
                Tween.Run(0.6f, t => { if (row.bg != null) row.bg.color = Palette.WithAlpha(Error, 0.35f * (1f - t)); }, () => RefreshRows(), true);
            }
            else
            {
                Sfx.Play("tap", 0.3f);
                Log((res.Verdict == CodeAnswer.Verdict.Syntax ? "<color=#FF747C>× " : "<color=#FBBF6A>! ") + res.Message + "</color> <color=#A8B5C8>(não conta como erro)</color>");
            }
            FocusInput(!Application.isMobilePlatform);
        }

        void OpenBrowser()
        {
            if (_browser != null) return;
            if (_input != null) _input.DeactivateInputField();
            Sfx.Play("open", 0.35f);
            _browser = CardumeBrowser.Open(_root, _p.Language, () => _browser = null);
        }

        // ---------------- The client changes their mind ----------------

        bool TryTwist(string solvedLine, bool typed)
        {
            var tw = _p.Twist;
            if (tw == null || _twistDone) return false;
            _twistDone = true;
            _typedSolve = false;
            if (ActiveSurprise == Surprise.Rush && _rushLeft > 0f) _rushLeft += TwistExtraSeconds;
            _typedHints = 0; // the extra gets its own Cardume hint first
            var lines = (string[])(tw.Lines ?? _p.Lines).Clone();
            lines[_p.BugLine] = solvedLine;
            _p = new CodePuzzle
            {
                Id = _p.Id, Client = _p.Client, Language = _p.Language, Tier = _p.Tier, Reward = _p.Reward, Energy = _p.Energy,
                Kind = _p.Kind == PuzzleKind.PassTests ? PuzzleKind.PassTests : PuzzleKind.FixBug,
                Brief = tw.Brief, Lines = lines, BugLine = _p.BugLine, Fixes = tw.Fixes, Accept = tw.Accept,
                Harness = tw.Harness, Cases = tw.Cases, Tests = tw.Tests, Explanation = tw.Explanation, Wrong = tw.Wrong,
            };
            _lines = (string[])lines.Clone();
            _draft = solvedLine;
            _caret = _draft.Length;
            _fixOrder = null;
            _lastCases = null;
            _step = 2;
            Sfx.Play("chime", 0.45f);
            Log($"<color=#A8B5C8>$</color> testar {FileName(_p.Language)}", "<color=#6EE7A3>✓ Passou!</color> Mandando para o cliente...",
                $"<color=#FBBF6A>✉ {_p.Client}:</color> <noparse>{tw.Message}</noparse>",
                "<color=#A8B5C8>Pedido extra: ajuste a mesma linha. Entregar com o extra paga +20%.</color>");
            Build();
            ShowClientMessage(tw.Message);
            return true;
        }

        void ShowClientMessage(string message)
        {
            var veil = UIKit.Stretch(UIKit.Node("Confirm", _root));
            veil.gameObject.AddComponent<Image>().color = WithAlpha(Bar, 0.75f);
            float w = Mathf.Min(_body * 30f, 1300f);
            var card = UIKit.Panel(veil, "Message", PanelBg, 18).rectTransform;
            UIKit.Place(card, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(w, _body * 9.5f));
            var head = UIKit.Label(card, $"<color=#FBBF6A>✉</color> <b>Nova mensagem de {_p.Client}</b>", _body * 1.05f, Text, TextAlignmentOptions.TopLeft);
            UIKit.TopStretch(head.rectTransform, _body * 1.6f, 24, 30, 30);
            var body = UIKit.Label(card, $"\"<noparse>{message}</noparse>\"", _body * 0.95f, Text, TextAlignmentOptions.TopLeft, FontStyles.Italic);
            UIKit.Stretch(body.rectTransform, 30, 30, _body * 1.6f + 40f, _body * 2.6f + 30f);
            var ok = SmallButton(card, "Ok, deixa comigo", Cyan, Bar, () => { Destroy(veil.gameObject); FocusInput(!Application.isMobilePlatform); });
            UIKit.Place((RectTransform)ok.transform, new Vector2(1f, 0f), new Vector2(-30, 24), new Vector2(Mathf.Min(_body * 11f, 460f), _body * 2.2f), new Vector2(1f, 0f));
            UIKit.Pop(card, 0.06f, 0.25f);
        }

        // ---------------- Rubber duck ----------------

        void TalkToDuck()
        {
            if (_duckUsed || _step != 1 || Kind == PuzzleKind.OrderLines) { Log("<color=#A8B5C8>O pato está descansando. (Um uso por freela, antes de achar a linha.)</color>"); return; }
            _duckUsed = true;
            StartCoroutine(DuckRoutine());
        }

        IEnumerator DuckRoutine()
        {
            Sfx.Play("tap", 0.4f);
            Log("<color=#FBBF6A>Pato:</color> ...", "<color=#A8B5C8>El Gato explica o código, linha por linha, para o patinho de borracha.</color>");
            int target = TargetLine;
            for (int i = 0; i <= target && i < _lines.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(_lines[i])) continue;
                if (_step != 1) yield break;
                Focus(i, true);
                yield return new WaitForSeconds(0.45f);
            }
            if (_step != 1) yield break;
            Sfx.Play("chime", 0.4f);
            Log($"<color=#FBBF6A>Pato: Quack?!</color> Explicando a linha {target + 1} em voz alta, o Gato percebe: <i>\"peraí... isso não faz o que eu disse.\"</i>");
            Focus(target, true);
        }

        void Hint()
        {
            _hintsUsed++;
            if (_step == 1 && Kind == PuzzleKind.OrderLines)
            {
                int next = _order.IndexOf(_placed);
                _hintText.text = $"Dica: a próxima é a linha {next + 1} da tela.";
                Focus(next, true);
            }
            else if (_step == 1 && MissionLog.IsDone("mentor_primeiro_bug"))
            {
                // Reward from Nestor's mentoring in Chapter 2: his hint points at the exact line.
                _hintText.text = $"Dica do Nestor: olha a linha {TargetLine + 1}. Lê o que ela faz com os dados.";
                Focus(TargetLine, true);
            }
            else if (_step == 1)
            {
                int from = Mathf.Max(1, TargetLine), to = Mathf.Min(_p.Lines.Length, TargetLine + 2);
                _hintText.text = IsReview ? $"Dica: um dos problemas está entre as linhas {from} e {to}. Pergunte \"e se...?\" para cada uma."
                    : $"Dica: o bug está entre as linhas {from} e {to}. Leia o que cada uma faz com os dados.";
            }
            else if (_fixIssue >= 0)
            {
                string fix = _p.Issues[_fixIssue].Fix.Trim();
                _typedHints++;
                _hintText.text = $"Dica: a linha certa começa com <noparse>{fix.Substring(0, Mathf.Max(1, Mathf.Min(fix.Length, fix.Length * Mathf.Min(_typedHints, 2) / 3)))}</noparse>...";
            }
            else if (Typing)
            {
                _typedHints++;
                var thread = ForumData.ForPuzzle(_twistDone ? _p.Id + "+extra" : _p.Id); // pedidos extras have their own thread
                string fix = _p.Fixes[0].Trim();
                var fixLines = _p.Fixes[0].Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0).ToArray();
                if (Kind == PuzzleKind.WriteCode && !(_typedHints == 1 && thread != null))
                    _hintText.text = "Dica: começa assim: <noparse>" + string.Join("  /  ", fixLines.Take(Mathf.Clamp(_typedHints - 1, 1, 3))) + "</noparse>";
                else _hintText.text = _typedHints == 1 && thread != null
                    ? $"Dica: pesquise no Cardume (botão no topo). Tente: \"{thread.Hint}\""
                    : $"Dica: a linha certa começa com <noparse>{fix.Substring(0, Mathf.Max(1, fix.Length / 3))}</noparse>...";
            }
            else if (_step == 2)
            {
                // Remove one wrong fix.
                for (int k = 0; k < _fixOrder.Count; k++)
                    if (_fixOrder[k] != 0 && _fixButtons[k].interactable)
                    {
                        _fixButtons[k].interactable = false;
                        ((Image)_fixButtons[k].targetGraphic).color = Palette.WithAlpha(Comment, 0.4f);
                        break;
                    }
                _hintText.text = "Dica: uma alternativa errada foi riscada.";
            }
            else _hintText.text = "Tudo certo! Clique em Entregar.";
            Sfx.Play("tap", 0.4f);
        }

        void Deliver()
        {
            if (Typing) { TestTyped(); return; }
            if (_step < 3) return;
            _deliver?.Invoke(_mistakes, Bonus);
        }

        void AskGiveUp()
        {
            Confirm.Show(_root, "Desistir deste freela?", "A energia gasta não volta. O freela continua na lista para depois.",
                "Desistir", "Continuar", () => _giveUp?.Invoke());
        }

        // ---------------- Keyboard ----------------

        void Update()
        {
            // The screen changed size (window, rotation): rebuild with sizes for the new scale.
            var canvas = GetComponentInParent<Canvas>();
            float scale = canvas != null ? canvas.rootCanvas.scaleFactor : 1f;
            if (Mathf.Abs(scale - _builtScale) > 0.01f) { Build(); if (_focusRow >= 0) Focus(_focusRow, true); }
            TickSurprise();
            FollowKeyboard(scale);
            if (_pendingInsert != null && _input != null)
            {
                var ins = _pendingInsert;
                _pendingInsert = null;
                int c = Mathf.Clamp(_input.stringPosition, 0, _input.text.Length);
                _input.text = _input.text.Insert(c, ins);
                _input.stringPosition = c + ins.Length;
            }
            if (_input != null && _input.isFocused) { _caret = _input.stringPosition; return; }
            if (PauseMenu.IsPaused || transform.Find("Confirm") != null || _browser != null) return;
            var k = Controls.Kb;
            if (k == null) return;
            if (_step == 1)
            {
                if (k.downArrowKey.wasPressedThisFrame) MoveFocus(1);
                if (k.upArrowKey.wasPressedThisFrame) MoveFocus(-1);
                if ((k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame) && _focusRow >= 0) PickLine(_focusRow);
            }
            else if (_step == 2 && !Typing)
            {
                for (int i = 0; i < 3; i++)
                    if (k[UnityEngine.InputSystem.Key.Digit1 + i].wasPressedThisFrame && i < _fixButtons.Count && _fixButtons[i].interactable)
                        PickFix(_fixOrder[i], i);
            }
            else if (_step >= 3 && k.enterKey.wasPressedThisFrame && Time.frameCount > _solvedFrame + 2) Deliver();
            if (k.equalsKey.wasPressedThisFrame || k.numpadPlusKey.wasPressedThisFrame) SetZoom(Zoom + 0.1f);
            if (k.minusKey.wasPressedThisFrame || k.numpadMinusKey.wasPressedThisFrame) SetZoom(Zoom - 0.1f);
        }

        // ---------------- Phone keyboard ----------------
        // On a landscape phone the on-screen keyboard can cover two thirds of the screen, and Android often reports
        // its height wrong (without the suggestion row, or not at all). So the size is not trusted: while it is open
        // the whole app slides up until the line being typed sits at the TOP of the screen, under a strip with the
        // hint and a Testar button. The top of the screen is free whatever the keyboard's size.
        public static float KeyboardPreviewPx; // > 0: pretend a keyboard this tall is open (Editor previews)
        float _kbShift, _kbHold;
        RectTransform _kbStrip;

        bool KeyboardOpen()
        {
            if (_input == null) return false;
            if (KeyboardPreviewPx > 0f) return true;
            if (!TouchScreenKeyboard.isSupported || !_input.isFocused) return false;
            // Some Android keyboards never set "visible": a focused field on a phone means the keyboard is up.
            return TouchScreenKeyboard.visible || Application.isMobilePlatform;
        }

        void FollowKeyboard(float scale)
        {
            float s = Mathf.Max(0.1f, scale);
            // Keep the layout still a moment after the keyboard closes, so a tap on the strip's Testar
            // (which closes the keyboard on touch-down) still lands on the button at touch-up.
            bool open = KeyboardOpen();
            if (open) _kbHold = 0.4f; else _kbHold -= Time.unscaledDeltaTime;
            bool show = open || (_kbHold > 0f && _kbShift > 0f);
            float stripH = Mathf.Max(_body * 1.9f, _touch);
            float want = _kbShift;
            if (show && _input != null)
            {
                if (open)
                {
                    // Where the line (or the top of a function body) is on screen, without the current shift.
                    var c = new Vector3[4];
                    ((RectTransform)_input.transform).GetWorldCorners(c);
                    float top = c[1].y / s - _kbShift;
                    float screenTop = Screen.height / s;
                    want = Mathf.Max(0f, screenTop - stripH - 8f - top);
                }
            }
            else want = 0f;
            _kbShift = Mathf.Abs(want - _kbShift) < 1f ? want : Mathf.Lerp(_kbShift, want, 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
            _root.offsetMin = new Vector2(_root.offsetMin.x, _kbShift);
            _root.offsetMax = new Vector2(_root.offsetMax.x, _kbShift);

            if (show && _kbStrip == null)
            {
                _kbStrip = UIKit.Panel(_root, "KeyboardStrip", PanelBg, 0).rectTransform;
                var t = UIKit.Label(_kbStrip, Kind == PuzzleKind.WriteCode
                        ? "<color=#56E2EA>Enter</color> pula linha  ·  toque fora para fechar o teclado"
                        : "Digite a linha  ·  toque fora para fechar o teclado",
                    _body * 0.8f, Comment, TextAlignmentOptions.Left);
                UIKit.Stretch(t.rectTransform, 16, _body * 7f + 24f, 0, 0);
                t.enableAutoSizing = true;
                t.fontSizeMin = 12;
                t.fontSizeMax = _body * 0.8f;
                var test = SmallButton(_kbStrip, "Testar ▶", Green, Bar, Deliver);
                var trt = (RectTransform)test.transform;
                trt.anchorMin = new Vector2(1f, 0f); trt.anchorMax = new Vector2(1f, 1f); trt.pivot = new Vector2(1f, 0.5f);
                trt.offsetMin = new Vector2(-_body * 7f - 12f, 4f);
                trt.offsetMax = new Vector2(-12f, -4f);
            }
            if (_kbStrip != null)
            {
                _kbStrip.gameObject.SetActive(show);
                _kbStrip.SetAsLastSibling();
                // Pinned to the top of the screen (the root itself is shifted up by _kbShift).
                _kbStrip.anchorMin = new Vector2(0f, 1f); _kbStrip.anchorMax = new Vector2(1f, 1f); _kbStrip.pivot = new Vector2(0.5f, 1f);
                _kbStrip.offsetMin = new Vector2(0f, -_kbShift - stripH);
                _kbStrip.offsetMax = new Vector2(0f, -_kbShift);
            }
        }

        // The clock only runs while the player is in the editor (not paused, not reading the Cardume, not in a dialog)
        // and stops for good once the job is solved.
        void TickSurprise()
        {
            if (_surprise == Surprise.None) return;
            // Solved: the clock stops and the label turns green (once; the client's extra puts the job back to work).
            if (_step >= 3) { if (_surpriseShown && !_doneShown) { _doneShown = true; RefreshSurprise(); } return; }
            _doneShown = false;
            if (PauseMenu.IsPaused || transform.Find("Confirm") != null || _browser != null) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.25f);
            if (!_surpriseShown)
            {
                _surpriseIn -= dt;
                if (_surpriseIn > 0f) return;
                // Already made a mistake? A "no mistakes" tip would be lost on arrival: the client just doesn't ask.
                if (_surprise == Surprise.Neat && _mistakes > 0) { _surprise = Surprise.None; return; }
                _surpriseShown = true;
                Sfx.Play("chime", 0.4f);
                int sec = Mathf.CeilToInt(_rushLeft);
                Log(_surprise == Surprise.Rush
                    ? $"<color=#FBBF6A>✉ {_p.Client}:</color> Surgiu uma reunião! Se ficar pronto em {sec / 60}:{sec % 60:00}, pago +15%."
                    : $"<color=#FBBF6A>✉ {_p.Client}:</color> O último dev quebrou tudo... Se vier sem nenhum erro, dou +15% de gorjeta.",
                    "<color=#A8B5C8>Pedido-surpresa: é só um bônus. Sem ele, o pagamento normal continua.</color>");
                RefreshSurprise();
                return;
            }
            if (_surprise == Surprise.Rush && _rushLeft > 0f)
            {
                _rushLeft = Mathf.Max(0f, _rushLeft - dt);
                if (_rushLeft <= 0f)
                    Log($"<color=#FBBF6A>✉ {_p.Client}:</color> A reunião começou, mas tudo bem. Pode terminar com calma.");
                if (Mathf.CeilToInt(_rushLeft) != _rushShown) RefreshSurprise();
            }
            if (_surprise == Surprise.Neat && _mistakes > 0 && !_neatLost)
            {
                _neatLost = true;
                Log($"<color=#FBBF6A>✉ {_p.Client}:</color> Hmm, vi um erro. A gorjeta fica para a próxima.");
                RefreshSurprise();
            }
        }

        void RefreshSurprise()
        {
            if (_surpriseLabel == null) return;
            _rushShown = Mathf.CeilToInt(_rushLeft);
            if (!_surpriseShown) { _surpriseLabel.text = ""; return; }
            bool done = _step >= 3;
            if (_surprise == Surprise.Rush)
            {
                int sec = _rushShown;
                _surpriseLabel.text = _rushLeft <= 0f ? "<color=#A8B5C8><b>PRAZO</b> passou\n<s>+15%</s></color>"
                    : done ? "<color=#6EE7A3><b>PRAZO</b> ✓\nno prazo: +15%</color>"
                    : $"<color={(sec <= 20 ? "#FF747C" : "#FBBF6A")}><b>PRAZO</b> {sec / 60}:{sec % 60:00}</color>\n<color=#A8B5C8>no prazo: +15%</color>";
            }
            else
            {
                _surpriseLabel.text = _mistakes > 0 ? "<color=#A8B5C8><b>CAPRICHO</b>\n<s>sem erros: +15%</s></color>"
                    : done ? "<color=#6EE7A3><b>CAPRICHO</b> ✓\nsem erros: +15%</color>"
                    : "<b>CAPRICHO</b>\n<color=#A8B5C8>sem erros: +15%</color>";
            }
        }

        void MoveFocus(int dir)
        {
            int i = _focusRow;
            for (int n = 0; n < _lines.Length; n++)
            {
                i = i < 0 ? (dir > 0 ? 0 : _lines.Length - 1) : (i + dir + _lines.Length) % _lines.Length;
                if (!string.IsNullOrEmpty(_lines[i].Trim())) break;
            }
            Focus(i, true);
        }

        void Focus(int index, bool scroll)
        {
            _focusRow = index;
            RefreshRows();
            if (!scroll || _scroll == null) return;
            float rowH = _rowH, viewH = _viewport.rect.height, y = 8f + index * rowH;
            var pos = _rowsRoot.anchoredPosition;
            if (y < pos.y) pos.y = y;
            else if (y + rowH > pos.y + viewH) pos.y = y + rowH - viewH;
            _rowsRoot.anchoredPosition = pos;
        }

        void RefreshRows()
        {
            for (int i = 0; i < _rows.Count; i++)
            {
                var r = _rows[i];
                bool lineKind = Kind == PuzzleKind.FixBug || Kind == PuzzleKind.PassTests || Kind == PuzzleKind.CompleteLine;
                bool bug = lineKind && _step >= 2 && i == _p.BugLine, fixedRow = lineKind && _step >= 3 && i == _p.BugLine, focus = _step == 1 && i == _focusRow;
                if (Kind == PuzzleKind.OrderLines && _step == 1 && _order[i] < _placed)
                {
                    r.bg.color = Palette.WithAlpha(Green, 0.14f);
                    foreach (var strip in r.border) strip.enabled = false;
                    r.mark.text = $"<color=#6EE7A3>{_order[i] + 1}</color>";
                    continue;
                }
                if (IsReview)
                {
                    int issue = IssueAt(i);
                    bool done = issue >= 0 && _reviewed.Contains(issue) && issue != _fixIssue, active = issue >= 0 && (issue == _activeIssue || issue == _fixIssue);
                    r.bg.color = done ? Palette.WithAlpha(Number, 0.12f) : active ? Palette.WithAlpha(Number, 0.14f) : focus ? Palette.WithAlpha(Cyan, 0.1f) : Palette.Clear;
                    foreach (var strip in r.border) { strip.enabled = active || focus; strip.color = active ? Number : Cyan; }
                    r.mark.text = issue >= 0 && _fixedTyped.Contains(issue) ? "<color=#6EE7A3>✓</color>" : issue >= 0 && issue == _fixIssue ? "<color=#FBBF6A>✎</color>" : done ? "<color=#FBBF6A>●</color>" : active ? "<color=#FBBF6A>►</color>" : focus ? "►" : "";
                    continue;
                }
                r.bg.color = fixedRow ? Palette.WithAlpha(Green, 0.14f) : bug ? Palette.WithAlpha(Number, 0.14f) : focus ? Palette.WithAlpha(Cyan, 0.1f) : Palette.Clear;
                foreach (var strip in r.border)
                {
                    strip.enabled = bug || focus;
                    strip.color = fixedRow ? Green : bug ? Number : Cyan;
                }
                r.mark.text = fixedRow ? "<color=#6EE7A3>✓</color>" : bug ? "<color=#FBBF6A>►</color>" : focus ? "►" : "";
            }
        }

        void RefreshSteps()
        {
            if (_stepsText == null) return;
            string S(int n, string text) => _step > n ? $"<color=#6EE7A3>✓ {text}</color>" : _step == n ? $"<b><color=#56E2EA>► {text}</color></b>" : $"<color=#A8B5C8>• {text}</color>";
            // On a phone only the current step shows, so the choices below get the room.
            int cur = Mathf.Clamp(_step, 1, 3);
            _stepsText.text = (UIKit.Phone ? $"<b><color=#56E2EA>► {StepText(cur)}</color></b>  <size=80%><color=#A8B5C8>(passo {cur} de 3)</color></size>"
                                           : S(1, StepText(1)) + "\n" + S(2, StepText(2)) + "\n" + S(3, StepText(3))) +
                              (_step == 2 && !Typing && !UIKit.Phone ? "\n<size=80%><color=#A8B5C8>Teclas 1, 2, 3 escolhem.</color></size>" : "") +
                              (Kind == PuzzleKind.OrderLines && _step == 1 ? $"\n<size=80%><color=#A8B5C8>{_placed}/{_lines.Length} no lugar.</color></size>" : "") +
                              (IsReview ? $"\n<size=80%><color=#A8B5C8>{_reviewed.Count}/{_p.Issues.Length} problemas comentados.</color></size>" : "");
            if (HasTests)
            {
                var sb = new StringBuilder("\n<size=85%><color=#56E2EA><b>Testes do cliente</b></color>");
                for (int i = 0; i < _p.Tests.Length; i++)
                {
                    string mark = _step >= 3 ? "<color=#6EE7A3>✓</color>" : _lastCases != null && i < _lastCases.Count
                        ? (_lastCases[i].Pass ? "<color=#6EE7A3>✓</color>" : "<color=#FF747C>✗</color>") : "<color=#FF747C>?</color>";
                    sb.Append("\n").Append(mark).Append(" <noparse>").Append(_p.Tests[i]).Append("</noparse>");
                }
                _stepsText.text += sb.Append("</size>").ToString();
            }
        }

        void RefreshStatus()
        {
            if (_status == null) return;
            var d = Progress.D;
            _status.text = UIKit.Phone // little room next to the bigger buttons: the essentials only
                ? $"Dia {d.day}  ·  R$ {d.money}  ·  Energia {d.energy}"
                : $"Dia {d.day}  ·  R$ {d.money}  ·  Energia {d.energy}  ·  {GameData.TierNames[Progress.Tier]}  ·  Rep. {d.reputation:0.#}";
        }

        void OnEnable() => Progress.Changed += RefreshStatus;
        void OnDisable() => Progress.Changed -= RefreshStatus;

        void SetZoom(float z)
        {
            Zoom = z;
            Build();
            if (_focusRow >= 0) Focus(_focusRow, true);
        }

        void Log(params string[] lines)
        {
            _log.AddRange(lines);
            while (_log.Count > 12) _log.RemoveAt(0);
            RefreshTerminal();
        }

        void RefreshTerminal()
        {
            if (_terminal != null) _terminal.text = string.Join("\n", _log);
        }

        // ---------------- Helpers ----------------

        Button SmallButton(Transform parent, string label, Color bg, Color fg, UnityEngine.Events.UnityAction onClick)
        {
            var b = UIKit.Button(parent, label, bg, fg, _body * 0.85f, onClick, 12);
            var t = b.GetComponentInChildren<TextMeshProUGUI>();
            t.enableAutoSizing = true;
            t.fontSizeMin = 14;
            t.fontSizeMax = _body * 0.85f;
            return b;
        }

        static void PlaceRight(Button b, float right, float w, float h)
        {
            UIKit.Place((RectTransform)b.transform, new Vector2(1f, 0.5f), new Vector2(-right, 0), new Vector2(w, h), new Vector2(1f, 0.5f));
        }

        public static string FileName(string language)
        {
            var l = (language ?? "").ToLowerInvariant();
            if (l.StartsWith("c#")) l = "c#";
            switch (l)
            {
                case "python": return "main.py";
                case "javascript": return "app.js";
                case "java": return "Main.java";
                case "sql": return "consulta.sql";
                case "c#": return "Program.cs";
                case "html": return "index.html";
                case "css": return "estilo.css";
                default: return "codigo.txt";
            }
        }

        static readonly HashSet<string> PyKw = new HashSet<string> { "def", "return", "if", "elif", "else", "for", "in", "while", "and", "or", "not", "None", "True", "False", "import", "from", "class", "try", "except", "len", "range", "print", "is", "with", "as", "lambda", "break", "continue", "pass" };
        static readonly HashSet<string> JsKw = new HashSet<string> { "function", "return", "if", "else", "for", "while", "const", "let", "var", "new", "null", "true", "false", "undefined", "of", "in", "await", "async", "class", "this", "typeof", "break", "continue" };
        static readonly HashSet<string> JavaKw = new HashSet<string> { "public", "private", "static", "void", "int", "double", "boolean", "String", "class", "return", "if", "else", "for", "while", "new", "null", "true", "false", "this", "List", "final", "string", "var", "bool", "foreach", "in", "using", "namespace" };
        static readonly HashSet<string> SqlKw = new HashSet<string> { "SELECT", "FROM", "WHERE", "AND", "OR", "NOT", "NULL", "IS", "JOIN", "LEFT", "INNER", "ON", "GROUP", "BY", "ORDER", "UPDATE", "SET", "INSERT", "INTO", "VALUES", "COUNT", "AS", "DELETE", "LIMIT", "DESC", "ASC", "IN", "LIKE", "SUM", "AVG", "HAVING", "DISTINCT" };

        // Token colors, with bold keywords and italic comments so color is never the only cue.
        public static string Highlight(string line, string language)
        {
            var lang = (language ?? "").ToLowerInvariant();
            if (lang.StartsWith("c#")) lang = "c#";
            var kw = lang == "python" ? PyKw : lang == "javascript" ? JsKw : lang == "java" || lang == "c#" ? JavaKw : lang == "sql" ? SqlKw : null;
            string comment = lang == "python" ? "#" : lang == "sql" ? "--" : "//";
            var sb = new StringBuilder();
            int i = 0;
            void Emit(string text, string color, string style = null)
            {
                if (style != null) sb.Append('<').Append(style).Append('>');
                if (color != null) sb.Append("<color=").Append(color).Append('>');
                sb.Append("<noparse>").Append(text).Append("</noparse>");
                if (color != null) sb.Append("</color>");
                if (style != null) sb.Append("</").Append(style).Append('>');
            }
            while (i < line.Length)
            {
                char c = line[i];
                if (line.Substring(i).StartsWith(comment)) { Emit(line.Substring(i), "#A8B5C8", "i"); break; }
                if (c == '"' || c == '\'' || c == '`')
                {
                    int j = line.IndexOf(c, i + 1);
                    j = j < 0 ? line.Length - 1 : j;
                    Emit(line.Substring(i, j - i + 1), "#6EE7A3");
                    i = j + 1;
                    continue;
                }
                if (char.IsDigit(c))
                {
                    int j = i;
                    while (j < line.Length && (char.IsDigit(line[j]) || line[j] == '.')) j++;
                    Emit(line.Substring(i, j - i), "#FBBF6A");
                    i = j;
                    continue;
                }
                if (char.IsLetter(c) || c == '_')
                {
                    int j = i;
                    while (j < line.Length && (char.IsLetterOrDigit(line[j]) || line[j] == '_')) j++;
                    var word = line.Substring(i, j - i);
                    bool isKw = kw != null && (kw.Contains(word) || (lang == "sql" && kw.Contains(word.ToUpperInvariant())));
                    bool isCall = !isKw && j < line.Length && line[j] == '(';
                    if (isKw) Emit(word, "#C4B5FD", "b");
                    else if (isCall) Emit(word, "#56E2EA");
                    else Emit(word, null);
                    i = j;
                    continue;
                }
                int k = i;
                while (k < line.Length && !char.IsLetterOrDigit(line[k]) && line[k] != '_' && line[k] != '"' && line[k] != '\'' && line[k] != '`'
                       && !line.Substring(k).StartsWith(comment)) k++;
                if (k == i) k = i + 1;
                Emit(line.Substring(i, k - i), null);
                i = k;
            }
            return sb.ToString();
        }
    }
}
