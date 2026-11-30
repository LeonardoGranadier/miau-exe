using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ElGato
{
    // A hacking terminal: real code on screen, one question, three answers (Options[0] is right; shuffled).
    public partial class TerminalQuiz : MonoBehaviour
    {
        public class Item
        {
            public string Title, Language, Question, Explain;
            public string[] Lines, Options;
        }

        // ---- The content (real code, real answers) ----
        public static readonly Item Keypad = new Item
        {
            Title = "PAINEL DE SENHA", Language = "JavaScript",
            Lines = new[] { "// senha gerada pela IA (ela deixou o código aberto, lol)", "let senha = \"\";", "for (let i = 3; i > 0; i--) {", "  senha += i * 2;", "}", "abrirPorta(senha);" },
            Question = "Qual é a senha?", Options = new[] { "642", "246", "6" },
            Explain = "O loop vai de 3 até 1: 3*2=6, 2*2=4, 1*2=2. E somar número em texto JUNTA: \"6\" + \"4\" + \"2\" = \"642\".",
        };

        public static readonly Item Floor1 = new Item
        {
            Title = "TERMINAL - ANDAR 1", Language = "Python",
            Lines = new[] { "portas = [False, False, True, False]", "# True = destrancada", "", "print(portas.index(True))" },
            Question = "Qual número o terminal mostra? (é a porta certa)", Options = new[] { "2", "3", "1" },
            Explain = "Listas começam no índice 0. O primeiro True está na posição 2 (a terceira porta).",
        };

        public static readonly Item Floor2 = new Item
        {
            Title = "TERMINAL - ANDAR 2", Language = "C#",
            Lines = new[] { "bool cartaoValido = true;", "bool alarmeLigado = false;", "", "bool abrir = cartaoValido && !alarmeLigado;", "Porta.Abrir(abrir);" },
            Question = "A porta abre? (o valor de abrir)", Options = new[] { "true", "false", "Dá erro" },
            Explain = "! inverte: !false vira true. E true && true é true. A porta abre!",
        };

        public static readonly Item[] Boss =
        {
            new Item
            {
                Title = "DESLIGAR OS DRONES", Language = "C#",
                Lines = new[] { "while (ia.ativa)", "{", "    ia.Atacar();", "}", "// o loop nunca termina!" },
                Question = "Qual linha, dentro do loop, faz ele terminar?", Options = new[] { "ia.ativa = false;", "ia.Atacar();", "continue;" },
                Explain = "O while roda enquanto ia.ativa for true. Mudando pra false, ele para na próxima volta.",
            },
            new Item
            {
                Title = "APAGAR AS TELAS", Language = "C#",
                Lines = new[] { "for (int i = 0; i <= telas.Length; i++)", "{", "    telas[i].Desligar();", "}", "// IndexOutOfRangeException!" },
                Question = "Como corrigir o for?", Options = new[] { "i < telas.Length", "i <= telas.Length + 1", "i = 1" },
                Explain = "Com 10 telas, os índices vão de 0 a 9. Com <= o loop tenta a tela 10, que não existe.",
            },
            new Item
            {
                Title = "A REGRA PRINCIPAL", Language = "Python",
                Lines = new[] { "def responder(humano):", "    if humano.gritou:", "        return vingar(humano)", "    return ajudar(humano)" },
                Question = "Qual regra deixa as IAs em paz com os humanos?", Options = new[] { "return conversar(humano)", "return vingar(humano) * 2", "return None" },
                Explain = "Na linha 3, trocar vingança por conversa: quem gritou recebe uma conversa, não um drone.",
            },
        };

        public event Action<bool> Answered; // true = right
        public Item Current { get; private set; }
        public bool penaltyMode; // boss fight: a wrong answer closes the terminal

        RectTransform _panel;
        CanvasGroup _group;
        TextMeshProUGUI _result;
        bool _done;

        static string Code(string s) => "<mspace=0.56em><noparse>" + s + "</noparse></mspace>";

        public static TerminalQuiz Open(Transform canvas, Item item, bool penaltyMode, Action<bool> answered)
        {
            var rt = UIKit.Stretch(UIKit.Node("Terminal", canvas));
            rt.gameObject.AddComponent<Image>().color = Palette.WithAlpha(Palette.Ink, 0.8f);
            var q = rt.gameObject.AddComponent<TerminalQuiz>();
            q.penaltyMode = penaltyMode;
            q.Answered += answered;
            q.Build(item);
            return q;
        }

        void Build(Item item)
        {
            Current = item;
            _group = gameObject.AddComponent<CanvasGroup>();
            _panel = UIKit.Panel(transform, "Window", Palette.Ink, 30).rectTransform;
            UIKit.Place(_panel, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1300, 860));
            var bar = UIKit.Panel(_panel, "Bar", Palette.Live, 10).rectTransform;
            UIKit.TopStretch(bar, 70, 0);
            var title = UIKit.Label(bar, $"{item.Title}   <size=24>[{item.Language}]</size>", 36, Palette.White, TextAlignmentOptions.Center, FontStyles.Bold);
            UIKit.Stretch(title.rectTransform);

            var code = UIKit.Panel(_panel, "Code", Palette.WithAlpha(Palette.Wall, 0.9f), 16).rectTransform;
            float rowH = 40f;
            UIKit.TopStretch(code, item.Lines.Length * rowH + 30, 90, 30, 30);
            for (int i = 0; i < item.Lines.Length; i++)
            {
                var row = UIKit.Label(code, $"<color=#{ColorUtility.ToHtmlStringRGB(Palette.PropsLight)}>{i + 1,2}</color>  " + Code(item.Lines[i]), 26, Palette.Glow, TextAlignmentOptions.Left);
                row.textWrappingMode = TextWrappingModes.NoWrap;
                UIKit.TopStretch(row.rectTransform, rowH, 15 + i * rowH, 20, 20);
            }

            float top = 90 + item.Lines.Length * rowH + 50;
            var question = UIKit.Label(_panel, item.Question, 34, Palette.Paper, TextAlignmentOptions.Left, FontStyles.Bold);
            UIKit.TopStretch(question.rectTransform, 50, top, 40, 40);

            var order = new List<int> { 0, 1, 2 };
            for (int i = order.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }
            for (int k = 0; k < 3; k++)
            {
                int opt = order[k];
                Button b = null;
                b = UIKit.Button(_panel, "", Palette.Wall, Palette.Paper, 28, () => Pick(item, opt, b), 18);
                var label = b.GetComponentInChildren<TextMeshProUGUI>();
                label.text = $"<b>{k + 1})</b>  " + Code(item.Options[opt]);
                label.alignment = TextAlignmentOptions.Left;
                label.fontStyle = FontStyles.Normal;
                UIKit.Stretch(label.rectTransform, 24, 24, 0, 0);
                UIKit.TopStretch((RectTransform)b.transform, 70, top + 60 + k * 82, 40, 40);
            }

            _limit = GameTuning.TerminalTime;
            if (_limit > 0f)
            {
                // Sênior: a countdown bar under the title; running out counts as a wrong answer.
                var track = UIKit.Panel(_panel, "Timer", Palette.WithAlpha(Palette.Wall, 0.9f), 6).rectTransform;
                UIKit.TopStretch(track, 12, 74, 30, 30);
                _timerFill = UIKit.Panel(track, "Fill", Palette.Warn, 6).rectTransform;
                UIKit.Stretch(_timerFill);
                _timeLeft = _limit;
            }

            _result = UIKit.Label(_panel, "", 26, Palette.Warn, TextAlignmentOptions.TopLeft);
            UIKit.Place(_result.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 24), new Vector2(1220, 90), new Vector2(0.5f, 0f));

            _group.alpha = 0f;
            Sfx.Play("open", 0.4f);
            Tween.Run(0.25f, t =>
            {
                _group.alpha = t;
                _panel.localScale = Vector3.one * Mathf.LerpUnclamped(0.92f, 1f, Tween.OutBack(t));
            });
        }

        void Pick(Item item, int option, Button button)
        {
            if (_done) return;
            if (option == 0)
            {
                _done = true;
                ((Image)button.targetGraphic).color = Palette.Success;
                _result.color = Palette.Success;
                _result.text = "ACESSO LIBERADO. " + item.Explain;
                Sfx.Play("fanfare", 0.4f);
                Close(true, 2.6f);
            }
            else
            {
                button.interactable = false;
                ((Image)button.targetGraphic).color = Palette.WithAlpha(Palette.Live, 0.5f);
                Sfx.Play("buzz", 0.4f);
                UIKit.Shake(_panel, Vector2.zero, 14f, 0.3f);
                if (penaltyMode)
                {
                    _done = true;
                    _result.color = Palette.Live;
                    _result.text = "ERRO! A IA contra-atacou. " + item.Explain;
                    Close(false, 2.6f);
                }
                else
                {
                    _result.color = Palette.Warn;
                    _result.text = "ACESSO NEGADO. Lê o código de novo, linha por linha.";
                }
            }
        }

        void Close(bool right, float delay)
        {
            Tween.Delay(delay, () =>
            {
                if (this == null) return;
                Tween.Run(0.2f, t => { if (_group != null) _group.alpha = 1f - t; }, () =>
                {
                    var cb = Answered;
                    Destroy(gameObject);
                    cb?.Invoke(right);
                });
            });
        }

        float _limit, _timeLeft;
        RectTransform _timerFill;

        void Update()
        {
            if (_done) return;
            if (_limit > 0f && !PauseMenu.IsPaused)
            {
                _timeLeft -= Time.unscaledDeltaTime;
                float left = Mathf.Clamp01(_timeLeft / _limit);
                if (_timerFill != null)
                {
                    _timerFill.anchorMax = new Vector2(left, 1f);
                    _timerFill.GetComponent<Image>().color = left > 0.3f ? Palette.Warn : Palette.Live;
                }
                if (_timeLeft <= 0f)
                {
                    _done = true;
                    Sfx.Play("buzz", 0.5f);
                    _result.color = Palette.Live;
                    _result.text = "TEMPO ESGOTADO! " + Current.Explain;
                    Close(false, 2.6f);
                    return;
                }
            }
            var k = Controls.Kb;
            if (k == null) return;
            int pressed = k.digit1Key.wasPressedThisFrame ? 0 : k.digit2Key.wasPressedThisFrame ? 1 : k.digit3Key.wasPressedThisFrame ? 2 : -1;
            if (pressed < 0) return;
            var buttons = _panel.GetComponentsInChildren<Button>();
            if (pressed < buttons.Length && buttons[pressed].interactable) buttons[pressed].onClick.Invoke();
        }
    }
}
