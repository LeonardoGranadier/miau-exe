using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ElGato
{
    // "Reunião de 5 minutos" (3 horas): don't fall asleep. Mash SPACE / the button to stay awake.
    public class MeetingGame : Minigame
    {
        static readonly string[] Slides =
        {
            "SINERGIA Q3\nAlinhando os alinhamentos", "KPIs dos KPIs\n(gráfico de pizza de gráficos de pizza)",
            "NOVA MISSÃO\n\"Fazer mais com menos (salário)\"", "PRÓXIMOS PASSOS\nMarcar reunião sobre esta reunião",
            "CULTURA DA EMPRESA\nSomos uma família (você é o primo pobre)",
        };

        static readonly string[] BossLines =
        {
            "Chefe: ...então, basicamente, sinergia.", "Chefe: Vou repetir o slide anterior. Duas vezes.",
            "Chefe: Alguma pergunta? Ótimo, nenhuma.", "Chefe: Isso me lembra de quando eu era jovem...",
            "Chefe: E por isso ninguém ganha aumento.",
        };

        float _sleep = 0.2f, _slideTimer;
        int _slide;
        TextMeshProUGUI _slideText, _bossText;
        RectTransform _lidTop, _lidBottom, _meterFill;
        UnityEngine.UI.Image _meterImg;

        protected override string Title => "Reunião rápida (de 3 horas)";
        protected override string HowTo => "Não durma! Aperte ESPAÇO (ou o botão) várias vezes para ficar acordado.";

        protected override void Build()
        {
            Duration = 10f;
            var screen = UIKit.Panel(Content, "Projector", Palette.White, 12).rectTransform;
            UIKit.TopStretch(screen, 300, 0, 120, 120);
            _slideText = UIKit.Label(screen, Slides[0], 40, Palette.Props, TextAlignmentOptions.Center, FontStyles.Bold);
            UIKit.Stretch(_slideText.rectTransform, 30, 30, 20, 20);
            _bossText = UIKit.Label(Content, BossLines[0], 28, Palette.InkSoft, TextAlignmentOptions.Center, FontStyles.Italic);
            UIKit.TopStretch(_bossText.rectTransform, 44, 312, 40, 40);

            var meterBg = UIKit.Panel(Content, "SleepBg", Palette.ScreenBg, 16).rectTransform;
            UIKit.Place(meterBg, new Vector2(0.5f, 0f), new Vector2(0, 170), new Vector2(760, 40), new Vector2(0.5f, 0f));
            var label = UIKit.Label(meterBg, "SONO", 24, Palette.Ink, TextAlignmentOptions.Center, FontStyles.Bold);
            UIKit.Place(label.rectTransform, new Vector2(0f, 0.5f), new Vector2(-14, 0), new Vector2(100, 40), new Vector2(1f, 0.5f));
            _meterImg = UIKit.Panel(meterBg, "SleepFill", Palette.Props, 14);
            _meterFill = _meterImg.rectTransform;
            _meterFill.anchorMin = Vector2.zero;
            _meterFill.pivot = new Vector2(0f, 0.5f);

            UIKit.Button(Content, "ACORDAR!", Palette.Warn, Palette.Ink, 44, Poke, 26).transform.SetAsLastSibling();
            var btn = (RectTransform)Content.GetChild(Content.childCount - 1);
            UIKit.Place(btn, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(420, 140), new Vector2(0.5f, 0f));

            // Eyelids closing over the whole window
            _lidTop = UIKit.Panel(Window, "LidTop", Palette.Ink, 4).rectTransform;
            _lidBottom = UIKit.Panel(Window, "LidBottom", Palette.Ink, 4).rectTransform;
            foreach (var lid in new[] { _lidTop, _lidBottom })
            {
                lid.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
                lid.anchorMin = new Vector2(0f, lid == _lidTop ? 1f : 0f);
                lid.anchorMax = new Vector2(1f, lid == _lidTop ? 1f : 0f);
                lid.pivot = new Vector2(0.5f, lid == _lidTop ? 1f : 0f);
                lid.sizeDelta = new Vector2(0f, 0f);
                lid.anchoredPosition = Vector2.zero;
            }
            UpdateVisuals();
        }

        void Poke()
        {
            if (!Running) return;
            _sleep = Mathf.Max(0f, _sleep - 0.1f);
            Sfx.Play("tap", 0.35f);
            UIKit.Shake(Window, Vector2.zero, 6f, 0.12f);
        }

        protected override void Tick(float dt)
        {
            if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) Poke();
            float elapsed = Duration - TimeLeft;
            _sleep += (0.18f + 0.04f * elapsed) * dt;

            _slideTimer += dt;
            if (_slideTimer > 2f)
            {
                _slideTimer = 0f;
                _slide = (_slide + 1) % Slides.Length;
                _slideText.text = Slides[_slide];
                _bossText.text = BossLines[_slide];
                UIKit.Pop(_slideText.rectTransform, 0.05f, 0.3f);
            }

            UpdateVisuals();
            if (_sleep >= 1f)
            {
                Instructions.text = "Zzzz... \"DORMINDO NA MINHA REUNIÃO?!\"";
                Finish(false);
            }
        }

        void UpdateVisuals()
        {
            float s = Mathf.Clamp01(_sleep);
            _meterFill.anchorMax = new Vector2(Mathf.Max(0.04f, s), 1f);
            _meterFill.offsetMin = new Vector2(3f, 3f);
            _meterFill.offsetMax = new Vector2(-3f, -3f);
            _meterImg.color = Color.Lerp(Palette.Props, Palette.Danger, s);
            float lid = Mathf.Pow(s, 2.2f) * 430f; // half the window height when fully asleep
            _lidTop.sizeDelta = new Vector2(0f, lid);
            _lidBottom.sizeDelta = new Vector2(0f, lid);
        }

        protected override void OnTimeUp()
        {
            Instructions.text = "Sobreviveu. A reunião acabou (por hoje).";
            Finish(true);
        }
    }
}
