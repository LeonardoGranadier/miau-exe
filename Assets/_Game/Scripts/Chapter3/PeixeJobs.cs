using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ElGato
{
    // PeixeJobs: the freelance board of PeixeOS. Big cards with client, objective, language, difficulty,
    // reward, energy, state and requirements; filters by availability and language. Same rules as before.
    public class PeixeJobs : MonoBehaviour
    {
        static readonly Color Bar = PeixeCode.Bar, Panel = PeixeCode.PanelBg, Text = PeixeCode.Text, Soft = PeixeCode.Comment,
            Cyan = PeixeCode.Cyan, Green = PeixeCode.Green, Error = PeixeCode.Error, Gold = PeixeCode.Number;

        Action<CodePuzzle> _accept;
        Action _back;
        RectTransform _root;
        TextMeshProUGUI _status;
        float _body, _builtScale;
        bool _onlyAvailable = true;
        string _language = "Todas";

        public static PeixeJobs Open(RectTransform screen, Action<CodePuzzle> accept, Action back)
        {
            var go = UIKit.Stretch(UIKit.Node("PeixeJobs", screen)).gameObject;
            var v = go.AddComponent<PeixeJobs>();
            v._accept = accept;
            v._back = back;
            v._root = (RectTransform)go.transform;
            go.AddComponent<Image>().color = Bar;
            v.Build();
            return v;
        }

        public enum JobState { Available, Urgent, Done, Locked }

        public static JobState StateOf(CodePuzzle p)
        {
            if (Progress.D.puzzles.Contains(p.Id)) return JobState.Done;
            if (p.Tier > Progress.Tier) return JobState.Locked;
            var u = Progress.UrgentToday();
            return u != null && u.Id == p.Id ? JobState.Urgent : JobState.Available;
        }

        // Base language name for the filter ("C# (Unity)" -> "C#").
        public static string LanguageGroup(string language) => language != null && language.StartsWith("C#") ? "C#" : language;

        void Build()
        {
            var canvas = GetComponentInParent<Canvas>();
            float s = canvas != null ? Mathf.Max(0.1f, canvas.rootCanvas.scaleFactor) : 1f;
            _builtScale = canvas != null ? canvas.rootCanvas.scaleFactor : 1f;
            _body = Mathf.Max(26f, UIKit.MinPx(13.5f, 16f) / s);
            for (int i = _root.childCount - 1; i >= 0; i--) Destroy(_root.GetChild(i).gameObject);

            float barH = _body * 2f;
            var bar = UIKit.Panel(_root, "TopBar", Panel, 0).rectTransform;
            UIKit.TopStretch(bar, barH, 0);
            var app = UIKit.Label(bar, "<color=#56E2EA>[$]</color> PeixeJobs  <size=70%><color=#A8B5C8>freelas digitais</color></size>", _body * 1.1f, Text, TextAlignmentOptions.Left, FontStyles.Bold);
            UIKit.Stretch(app.rectTransform, 20, 0, 0, 0);
            _status = UIKit.Label(bar, "", _body * 0.85f, Soft, TextAlignmentOptions.Right);
            _status.enableAutoSizing = true;
            _status.fontSizeMin = 12;
            _status.fontSizeMax = _body * 0.85f;
            UIKit.Stretch(_status.rectTransform, _body * 12f, 200, 0, 0);
            RefreshStatus();
            var back = UIKit.Button(bar, "Voltar", PeixeCode.Line, Text, _body * 0.85f, () => _back?.Invoke(), 12);
            UIKit.Place((RectTransform)back.transform, new Vector2(1f, 0.5f), new Vector2(-12, 0), new Vector2(170, barH - 14), new Vector2(1f, 0.5f));

            // Filters
            float chipH = _body * 1.7f, y = barH + 14f, x = 20f;
            RectTransform Chip(string label, bool on, Action click)
            {
                float w = label.Length * _body * 0.6f + 44f;
                var b = UIKit.Button(_root, label, on ? Cyan : Panel, on ? Bar : Text, _body * 0.8f, () => { click(); Build(); }, 14);
                var rt = (RectTransform)b.transform;
                UIKit.Place(rt, new Vector2(0f, 1f), new Vector2(x, -y), new Vector2(w, chipH), new Vector2(0f, 1f));
                x += w + 10f;
                return rt;
            }
            Chip("Disponíveis", _onlyAvailable, () => _onlyAvailable = true);
            Chip("Todos", !_onlyAvailable, () => _onlyAvailable = false);
            x += 24f;
            var langs = new List<string> { "Todas" };
            langs.AddRange(GameData.Puzzles.Select(p => LanguageGroup(p.Language)).Distinct());
            foreach (var l in langs) { var lang = l; Chip(l, _language == l, () => _language = lang); }

            // Cards (scrolling grid)
            var jobs = GameData.Puzzles
                .Where(p => _language == "Todas" || LanguageGroup(p.Language) == _language)
                .Where(p => !_onlyAvailable || StateOf(p) == JobState.Available || StateOf(p) == JobState.Urgent)
                .OrderBy(p => StateOf(p) == JobState.Urgent ? 0 : StateOf(p) == JobState.Available ? 1 : StateOf(p) == JobState.Locked ? 2 : 3)
                .ThenBy(p => p.Tier).ToList();

            float top = y + chipH + 16f, footH = _body * 1.8f;
            var view = UIKit.Node("Cards", _root);
            UIKit.Stretch(view, 16, 16, top, footH + 8f);
            view.gameObject.AddComponent<RectMask2D>();
            view.gameObject.AddComponent<Image>().color = Palette.Clear;
            var content = UIKit.Node("Grid", view);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = view;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = _body * 3f;

            // Columns by available width (at least ~520 canvas units per card).
            float width = Mathf.Max(400f, _root.rect.width > 0 ? _root.rect.width - 32f : 1500f);
            int cols = Mathf.Clamp(Mathf.FloorToInt(width / Mathf.Max(480f, _body * 17f)), 1, 3);
            float cardH = _body * 9.6f, gap = 14f;
            int rows = Mathf.CeilToInt(jobs.Count / (float)cols);
            content.sizeDelta = new Vector2(0f, Mathf.Max(1, rows) * (cardH + gap));
            for (int i = 0; i < jobs.Count; i++) Card(content, jobs[i], i % cols, i / cols, cols, cardH, gap);

            if (jobs.Count == 0)
            {
                var none = UIKit.Label(view, _onlyAvailable
                    ? "Nenhum freela disponível com esse filtro.\nEstude no app Estudo para liberar os de nível maior, ou veja \"Todos\"."
                    : "Nenhum freela com esse filtro.", _body, Soft);
                UIKit.Stretch(none.rectTransform, 40, 40, 40, 40);
            }

            int open = GameData.Puzzles.Count(p => StateOf(p) == JobState.Available || StateOf(p) == JobState.Urgent);
            int locked = GameData.Puzzles.Count(p => StateOf(p) == JobState.Locked);
            var foot = UIKit.Label(_root, $"{open} disponíveis  ·  {locked} bloqueados (estude para liberar)  ·  reputação aumenta o pagamento até +25%",
                _body * 0.75f, Soft, TextAlignmentOptions.Left);
            foot.enableAutoSizing = true;
            foot.fontSizeMin = 12;
            foot.fontSizeMax = _body * 0.75f;
            foot.rectTransform.anchorMin = new Vector2(0f, 0f);
            foot.rectTransform.anchorMax = new Vector2(1f, 0f);
            foot.rectTransform.pivot = new Vector2(0.5f, 0f);
            foot.rectTransform.offsetMin = new Vector2(20f, 6f);
            foot.rectTransform.offsetMax = new Vector2(-20f, footH);
        }

        void Card(RectTransform content, CodePuzzle p, int col, int row, int cols, float h, float gap)
        {
            var state = StateOf(p);
            Color accent = state == JobState.Urgent ? Error : state == JobState.Done ? Green : state == JobState.Locked ? Soft : Cyan;
            var card = UIKit.Panel(content, "Job_" + p.Id, Panel, 18).rectTransform;
            card.anchorMin = new Vector2(col / (float)cols, 1f);
            card.anchorMax = new Vector2((col + 1) / (float)cols, 1f);
            card.pivot = new Vector2(0.5f, 1f);
            card.offsetMin = new Vector2(gap / 2f, -(row + 1) * (h + gap) + gap);
            card.offsetMax = new Vector2(-gap / 2f, -row * (h + gap));
            var strip = UIKit.Panel(card, "Accent", accent, 8).rectTransform;
            UIKit.TopStretch(strip, 8, 0, 0, 0);

            // State badge (text + color, never color alone)
            string badge = state == JobState.Urgent ? "URGENTE · só hoje · +50%" : state == JobState.Done ? "✓ CONCLUÍDO" :
                state == JobState.Locked ? "BLOQUEADO" : "DISPONÍVEL";
            var b = UIKit.Label(card, $"<b>{badge}</b>", _body * 0.65f, accent, TextAlignmentOptions.TopLeft);
            UIKit.TopStretch(b.rectTransform, _body, 18, 18, 18);
            var lang = UIKit.Label(card, $"<b>{p.Language}</b>", _body * 0.65f, Soft, TextAlignmentOptions.TopRight);
            UIKit.TopStretch(lang.rectTransform, _body, 18, 18, 18);

            var title = UIKit.Label(card, p.Client, _body * 1.05f, Text, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            title.enableAutoSizing = true;
            title.fontSizeMin = 14;
            title.fontSizeMax = _body * 1.05f;
            UIKit.TopStretch(title.rectTransform, _body * 1.4f, 18 + _body * 1.1f, 18, 18);
            var brief = UIKit.Label(card, p.Brief, _body * 0.75f, Soft, TextAlignmentOptions.TopLeft);
            brief.overflowMode = TextOverflowModes.Ellipsis;
            UIKit.TopStretch(brief.rectTransform, _body * 2.5f, 18 + _body * 2.6f, 18, 18);

            // Difficulty, reward, energy
            string stars = $"<color=#FBBF6A>{new string('★', p.Tier + 1)}</color><color=#475569>{new string('★', Mathf.Max(0, GameData.TierNames.Length - p.Tier - 1))}</color> {GameData.TierNames[p.Tier]}";
            bool urgent = state == JobState.Urgent;
            var info = UIKit.Label(card,
                $"<color=#A8B5C8>Nível</color> {stars}\n" +
                $"<color=#6EE7A3><b>R$ {ComputerUI.FinalPay(p, 0, urgent)}</b></color>   <color=#A8B5C8>·  -{p.Energy} energia</color>",
                _body * 0.8f, Text, TextAlignmentOptions.BottomLeft);
            info.rectTransform.anchorMin = new Vector2(0f, 0f);
            info.rectTransform.anchorMax = new Vector2(0.62f, 0f);
            info.rectTransform.pivot = new Vector2(0f, 0f);
            info.rectTransform.offsetMin = new Vector2(18f, 14f);
            info.rectTransform.offsetMax = new Vector2(0f, 14f + _body * 2.4f);

            string label = state == JobState.Done ? "Feito" : state == JobState.Locked ? $"Requer {GameData.TierNames[p.Tier]}" : "Aceitar";
            var accept = UIKit.Button(card, label, state == JobState.Available || urgent ? Cyan : PeixeCode.Line,
                state == JobState.Available || urgent ? Bar : Soft, _body * 0.8f, () => _accept?.Invoke(p), 14);
            accept.interactable = state == JobState.Available || urgent;
            var t = accept.GetComponentInChildren<TextMeshProUGUI>();
            t.enableAutoSizing = true;
            t.fontSizeMin = 12;
            t.fontSizeMax = _body * 0.8f;
            var art = (RectTransform)accept.transform;
            art.anchorMin = new Vector2(0.64f, 0f);
            art.anchorMax = new Vector2(1f, 0f);
            art.pivot = new Vector2(1f, 0f);
            art.offsetMin = new Vector2(0f, 14f);
            art.offsetMax = new Vector2(-16f, 14f + _body * 2f);
        }

        void RefreshStatus()
        {
            if (_status == null) return;
            var d = Progress.D;
            string level = FreelanceCareer.Active ? $"{FreelanceCareer.RankName} · estudo {GameData.TierNames[Progress.Tier]}" : GameData.TierNames[Progress.Tier];
            _status.text = $"Dia {d.day}  ·  R$ {d.money}  ·  Energia {d.energy}  ·  {level}  ·  Rep. {d.reputation:0.#}";
        }

        void OnEnable() => Progress.Changed += RefreshStatus;
        void OnDisable() => Progress.Changed -= RefreshStatus;

        void Update()
        {
            var canvas = GetComponentInParent<Canvas>();
            float scale = canvas != null ? canvas.rootCanvas.scaleFactor : 1f;
            if (Mathf.Abs(scale - _builtScale) > 0.01f) Build();
        }
    }
}
