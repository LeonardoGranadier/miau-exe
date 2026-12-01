using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ElGato
{
    // "Cardume": the fake developer Q&A site of PeixeOS. Search with your own words, read questions
    // with voted answers (the popular one is not always right), copy code and adapt it in PeixeCode.
    public class CardumeBrowser : MonoBehaviour
    {
        static readonly Color Page = Hex("#F6F3EC"), Ink = Hex("#1F2430"), Muted = Hex("#5B6475"), Brand = Hex("#C2560F"),
            Card = Hex("#FFFFFF"), Edge = Hex("#DDD6C8"), Accept = Hex("#1E7A46"), TagBg = Hex("#E3EEF0"), TagInk = Hex("#1B5966");

        static readonly System.Globalization.CultureInfo PtBr = new System.Globalization.CultureInfo("pt-BR");
        RectTransform _root, _content, _viewport;
        ScrollRect _scroll;
        TextMeshProUGUI _address;
        TMP_InputField _search;
        Button _back;
        Action _onClose;
        string _language;
        float _body, _builtScale;
        readonly Stack<Action> _history = new Stack<Action>();
        Action _current;

        public static CardumeBrowser Open(RectTransform parent, string language, Action onClose)
        {
            var rt = UIKit.Stretch(UIKit.Node("Cardume", parent));
            var go = rt.gameObject;
            go.AddComponent<Image>().color = Page;
            var b = go.AddComponent<CardumeBrowser>();
            b._root = rt;
            b._language = language;
            b._onClose = onClose;
            b.Build();
            b.Go(b.ShowHome, false);
            return b;
        }

        static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

        void ComputeSizes()
        {
            var canvas = GetComponentInParent<Canvas>();
            float s = canvas != null ? Mathf.Max(0.1f, canvas.rootCanvas.scaleFactor) : 1f;
            _builtScale = canvas != null ? canvas.rootCanvas.scaleFactor : 1f;
            _body = Mathf.Max(27f, UIKit.MinPx(13.5f, 16f) / s);
        }

        void Build()
        {
            ComputeSizes();
            for (int i = _root.childCount - 1; i >= 0; i--) Destroy(_root.GetChild(i).gameObject);
            float barH = _body * 2f;
            var bar = UIKit.Panel(_root, "Chrome", PeixeCode.PanelBg, 0).rectTransform;
            UIKit.TopStretch(bar, barH, 0);
            _back = Btn(bar, "◂ Voltar", PeixeCode.Line, PeixeCode.Text, Back);
            UIKit.Place((RectTransform)_back.transform, new Vector2(0f, 0.5f), new Vector2(12, 0), new Vector2(170, barH - 14), new Vector2(0f, 0.5f));
            var home = Btn(bar, "Início", PeixeCode.Line, PeixeCode.Text, () => Go(ShowHome));
            UIKit.Place((RectTransform)home.transform, new Vector2(0f, 0.5f), new Vector2(192, 0), new Vector2(150, barH - 14), new Vector2(0f, 0.5f));
            var addr = UIKit.Panel(bar, "Address", PeixeCode.Bar, 12).rectTransform;
            UIKit.Stretch(addr, 360, 230, 8, 8);
            _address = UIKit.Label(addr, "", _body * 0.8f, PeixeCode.Comment, TextAlignmentOptions.Left);
            _address.font = PeixeCode.Mono;
            _address.textWrappingMode = TextWrappingModes.NoWrap;
            _address.overflowMode = TextOverflowModes.Ellipsis;
            UIKit.Stretch(_address.rectTransform, 16, 16, 0, 0);
            var close = Btn(bar, "✕ Fechar", Hex("#7F1D1D"), PeixeCode.Text, Close);
            UIKit.Place((RectTransform)close.transform, new Vector2(1f, 0.5f), new Vector2(-12, 0), new Vector2(200, barH - 14), new Vector2(1f, 0.5f));

            _viewport = UIKit.Node("Viewport", _root);
            UIKit.Stretch(_viewport, 0, 0, barH, 0);
            _viewport.gameObject.AddComponent<RectMask2D>();
            _viewport.gameObject.AddComponent<Image>().color = Palette.Clear;
            _content = UIKit.Node("Content", _viewport);
            _content.anchorMin = new Vector2(0f, 1f);
            _content.anchorMax = new Vector2(1f, 1f);
            _content.pivot = new Vector2(0.5f, 1f);
            _scroll = _root.gameObject.AddComponent<ScrollRect>();
            _scroll.viewport = _viewport;
            _scroll.content = _content;
            _scroll.horizontal = false;
            _scroll.movementType = ScrollRect.MovementType.Clamped;
            _scroll.scrollSensitivity = _body * 2.5f;
        }

        Button Btn(Transform parent, string label, Color bg, Color fg, UnityEngine.Events.UnityAction onClick)
        {
            var b = UIKit.Button(parent, label, bg, fg, _body * 0.85f, onClick, 12);
            var t = b.GetComponentInChildren<TextMeshProUGUI>();
            t.enableAutoSizing = true;
            t.fontSizeMin = 14;
            t.fontSizeMax = _body * 0.85f;
            return b;
        }

        // ---------------- Navigation ----------------

        void Go(Action page, bool push = true)
        {
            if (push && _current != null) _history.Push(_current);
            _current = page;
            Render();
        }

        void Back()
        {
            if (_history.Count == 0) { Close(); return; }
            _current = _history.Pop();
            Render();
        }

        void Render()
        {
            for (int i = _content.childCount - 1; i >= 0; i--) Destroy(_content.GetChild(i).gameObject);
            _search = null;
            _y = 0f;
            Canvas.ForceUpdateCanvases();
            _current();
            _content.sizeDelta = new Vector2(0f, _y + _body * 2f);
            _content.anchoredPosition = Vector2.zero;
            if (_back != null) _back.GetComponentInChildren<TextMeshProUGUI>().text = _history.Count == 0 ? "◂ Sair" : "◂ Voltar";
        }

        public void Close()
        {
            Sfx.Play("close", 0.35f);
            var cb = _onClose;
            _onClose = null;
            Destroy(gameObject);
            cb?.Invoke();
        }

        // ---------------- Layout helpers (simple vertical flow) ----------------

        float _y;
        float Margin => Mathf.Max(24f, Width * 0.06f);
        float Width => Mathf.Max(600f, _viewport.rect.width);
        float Inner => Width - Margin * 2f;

        TextMeshProUGUI Text(Transform parent, string text, float size, Color color, float x, float w, ref float y, FontStyles style = FontStyles.Normal)
        {
            var t = UIKit.Label(parent, text, size, color, TextAlignmentOptions.TopLeft, style);
            float h = t.GetPreferredValues(text, w, 0f).y + 4f;
            Place(t.rectTransform, x, y, w, h);
            y += h;
            return t;
        }

        static void Place(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
        }

        RectTransform CardAt(float x, float y, float w, float h, Color color, int radius = 14)
        {
            var c = UIKit.Panel(_content, "Card", color, radius).rectTransform;
            Place(c, x, y, w, h);
            return c;
        }

        void SearchBar(string text)
        {
            float h = _body * 2.1f, btnW = Mathf.Min(240f, Inner * 0.3f);
            _search = CodeField.Create(_content, "Search", _body * 0.95f, Card, Ink, "pesquise com suas palavras: erro, linguagem, o que acontece...", false);
            var srt = (RectTransform)_search.transform;
            Place(srt, Margin, _y, Inner - btnW - 12f, h);
            _search.GetComponent<Image>().color = Card;
            var outline = _search.gameObject.AddComponent<Outline>();
            outline.effectColor = Edge;
            outline.effectDistance = new Vector2(2, -2);
            _search.text = text ?? "";
            _search.onSubmit.AddListener(q => DoSearch(q));
            var go = Btn(_content, "Buscar", Brand, Palette.White, () => DoSearch(_search != null ? _search.text : ""));
            Place((RectTransform)go.transform, Margin + Inner - btnW, _y, btnW, h);
            _y += h + _body * 0.8f;
        }

        void DoSearch(string q)
        {
            q = (q ?? "").Trim();
            if (q.Length == 0) return;
            Sfx.Play("tap", 0.35f);
            Go(() => ShowResults(q));
        }

        // ---------------- Pages ----------------

        void ShowHome()
        {
            _address.text = "https://cardume.dev/";
            _y = _body * 1.6f;
            Text(_content, "<color=#C2560F><b>><(((°></b></color>  <b>Cardume</b>", _body * 2.2f, Ink, Margin, Inner, ref _y);
            Text(_content, "Perguntas e respostas de quem programa. Ninguém nasce sabendo: todo mundo pesquisa.", _body * 0.95f, Muted, Margin, Inner, ref _y);
            _y += _body * 0.8f;
            SearchBar("");
            Text(_content, "<b>Dica do El Gato:</b> pesquise o que acontece (\"soma dá texto\", \"lista vazia\") ou a mensagem de erro do terminal.",
                _body * 0.8f, Muted, Margin, Inner, ref _y, FontStyles.Italic);
            _y += _body * 0.6f;
            string lang = PeixeJobs.LanguageGroup(_language);
            var hot = ForumData.Threads.Where(t => lang == null || PeixeJobs.LanguageGroup(t.Lang) == lang || t.Lang == "Geral")
                .OrderByDescending(t => t.Lang == "Geral" ? 0 : 1).ThenByDescending(t => t.Votes).Take(6).ToList();
            Text(_content, lang != null ? $"<b>Em alta em {lang}</b>" : "<b>Perguntas em alta</b>", _body * 1.05f, Ink, Margin, Inner, ref _y);
            _y += 8f;
            foreach (var t in hot) Row(t);
        }

        void ShowResults(string q)
        {
            _address.text = "https://cardume.dev/busca?q=" + q.Replace(' ', '+');
            _y = _body * 1.2f;
            SearchBar(q);
            var found = ForumData.Search(q);
            Text(_content, found.Count == 0
                    ? $"Nenhuma pergunta encontrada para <b><noparse>{q}</noparse></b>. Tente outras palavras: o nome do erro, a linguagem, o que o programa faz de errado."
                    : $"{found.Count} resultado(s) para <b><noparse>{q}</noparse></b>",
                _body * 0.9f, Muted, Margin, Inner, ref _y);
            _y += 10f;
            foreach (var t in found) Row(t);
        }

        void Row(ForumThread t)
        {
            float h = _body * 3.4f, statW = _body * 4.2f;
            var card = CardAt(Margin, _y, Inner, h, Card);
            var b = card.gameObject.AddComponent<Button>();
            b.targetGraphic = card.GetComponent<Image>();
            b.onClick.AddListener(() => { Sfx.Play("tap", 0.35f); Go(() => ShowThread(t)); });
            bool solved = t.Answers.Any(a => a.Accepted);
            var stat = UIKit.Label(card, $"<b>{t.Votes}</b> votos\n<color={(solved ? "#1E7A46" : "#5B6475")}>{(solved ? "✓ " : "")}{t.Answers.Length} resp.</color>",
                _body * 0.72f, Muted, TextAlignmentOptions.Center);
            Place(stat.rectTransform, 8, 10, statW, h - 20);
            float x = statW + 16f, w = Inner - x - 16f, y = 10f;
            var title = Text(card, $"<b><noparse>{t.Title}</noparse></b>", _body * 0.88f, Brand, x, w, ref y);
            title.textWrappingMode = TextWrappingModes.NoWrap;
            title.overflowMode = TextOverflowModes.Ellipsis;
            Text(card, $"<color=#1B5966>[{t.Lang}]</color>  por {t.Asker}  ·  {t.Views.ToString("N0", PtBr)} visualizações{(t.Closed ? "  ·  <color=#B42318>fechada</color>" : "")}",
                _body * 0.68f, Muted, x, w, ref y);
            _y += h + 10f;
        }

        void ShowThread(ForumThread t)
        {
            _address.text = $"https://cardume.dev/perguntas/{t.Id.Replace('_', '-')}";
            _y = _body * 1.2f;
            Text(_content, $"<b><noparse>{t.Title}</noparse></b>", _body * 1.3f, Ink, Margin, Inner, ref _y);
            Text(_content, $"<color=#1B5966>[{t.Lang}]</color>  perguntada por <b>{t.Asker}</b>  ·  {t.Views.ToString("N0", PtBr)} visualizações", _body * 0.72f, Muted, Margin, Inner, ref _y);
            _y += 10f;
            if (t.Closed)
            {
                float by = 12f;
                var banner = CardAt(Margin, _y, Inner, 10f, Hex("#FDECEC"));
                Text(banner, "<b>Pergunta fechada.</b> Precisa de mais detalhes: qual erro aparece, em que linguagem, e o código que você tentou.", _body * 0.78f, Hex("#7A1C1C"), 16, Inner - 32, ref by);
                banner.sizeDelta = new Vector2(Inner, by + 12f);
                _y += by + 22f;
            }
            Post(t.Votes, t.Body, t.Code, t.Lang, t.Asker, null, false, true);
            _y += _body * 0.4f;
            Text(_content, $"<b>{t.Answers.Length} resposta(s)</b>", _body * 1.0f, Ink, Margin, Inner, ref _y);
            _y += 8f;
            foreach (var a in t.Answers.OrderByDescending(a => a.Accepted).ThenByDescending(a => a.Votes))
                Post(a.Votes, a.Text, a.Code, t.Lang, a.Author, a.Comment, a.Accepted, false);
        }

        // A question or answer card: votes on the left, text, optional code with a Copy button, a comment.
        void Post(int votes, string text, string code, string lang, string author, string comment, bool accepted, bool question)
        {
            float voteW = _body * 2.8f, x = voteW + 20f, w = Inner - x - 20f, y = 16f;
            var card = CardAt(Margin, _y, Inner, 10f, question ? Hex("#FFFBF2") : Card);
            var vote = UIKit.Label(card, $"▲\n<b><size=120%>{votes}</size></b>\n▼" + (accepted ? "\n<color=#1E7A46><size=150%>✓</size></color>" : ""),
                _body * 0.8f, votes < 0 ? Hex("#B42318") : Muted, TextAlignmentOptions.Top);
            Place(vote.rectTransform, 8, 14, voteW, _body * 5f);
            if (accepted)
            {
                var tag = UIKit.Label(card, "<b>✓ RESPOSTA ACEITA</b>", _body * 0.66f, Accept, TextAlignmentOptions.TopLeft);
                Place(tag.rectTransform, x, y, w, _body);
                y += _body;
            }
            Text(card, $"<noparse>{text}</noparse>", _body * 0.88f, Ink, x, w, ref y);
            if (!string.IsNullOrEmpty(code))
            {
                y += 8f;
                var lines = code.Split('\n');
                float codeSize = _body * 0.8f, lineH = codeSize * 1.4f, btnH = _body * 1.6f;
                float codeH = lines.Length * lineH + 24f;
                var block = UIKit.Panel(card, "Code", PeixeCode.EditorBg, 10).rectTransform;
                Place(block, x, y, w, codeH + btnH + 10f);
                for (int i = 0; i < lines.Length; i++)
                {
                    var l = UIKit.Label(block, PeixeCode.Highlight(lines[i], lang), codeSize, PeixeCode.Text, TextAlignmentOptions.Left);
                    l.font = PeixeCode.Mono;
                    l.textWrappingMode = TextWrappingModes.NoWrap;
                    l.overflowMode = TextOverflowModes.Ellipsis;
                    Place(l.rectTransform, 16, 12 + i * lineH, w - 32, lineH);
                }
                Button copy = null;
                copy = Btn(block, "Copiar", PeixeCode.Line, PeixeCode.Text, () =>
                {
                    PeixeCode.Clipboard = code;
                    GUIUtility.systemCopyBuffer = code;
                    Sfx.Play("tap", 0.4f);
                    if (copy != null) copy.GetComponentInChildren<TextMeshProUGUI>().text = "Copiado! Cole no editor";
                });
                Place((RectTransform)copy.transform, w - 16f - Mathf.Min(380f, w * 0.6f), codeH, Mathf.Min(380f, w * 0.6f), btnH);
                y += codeH + btnH + 20f;
            }
            if (!string.IsNullOrEmpty(comment))
            {
                y += 4f;
                Text(card, $"<b>Comentário:</b> <i><noparse>{comment}</noparse></i>", _body * 0.74f, Muted, x, w, ref y);
            }
            Text(card, $"— {author}", _body * 0.7f, Brand, x, w, ref y, FontStyles.Bold);
            y += 14f;
            float h = Mathf.Max(y, _body * 5.4f);
            card.sizeDelta = new Vector2(Inner, h);
            if (accepted)
            {
                var o = card.gameObject.AddComponent<Outline>();
                o.effectColor = Accept;
                o.effectDistance = new Vector2(3, -3);
            }
            _y += h + 14f;
        }

        void Update()
        {
            var canvas = GetComponentInParent<Canvas>();
            float scale = canvas != null ? canvas.rootCanvas.scaleFactor : 1f;
            if (Mathf.Abs(scale - _builtScale) > 0.01f) { Build(); Render(); }
            if (_search != null && _search.isFocused) return;
            var k = Controls.Kb;
            if (k != null && k.escapeKey.wasPressedThisFrame) Back();
        }
    }
}
