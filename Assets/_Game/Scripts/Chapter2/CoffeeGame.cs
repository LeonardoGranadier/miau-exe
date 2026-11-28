using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ElGato
{
    // "Café do chefe": carry a full cup to the boss. Hold to tilt right, release to tilt left. Don't spill!
    public class CoffeeGame : Minigame
    {
        float _p, _v, _gustTimer = 1f;
        RectTransform _tray, _cup, _needle, _walker;
        HoldButton _hold;
        TextMeshProUGUI _status;

        protected override string Title => "O café do chefe (sem açúcar. com açúcar. sem.)";
        protected override string HowTo => "Segure ESPAÇO (ou o botão) para inclinar pra direita. Solte para voltar. Não derrame!";

        protected override void Build()
        {
            Duration = 9f;

            // Path to the boss's office
            var path = UIKit.Panel(Content, "Path", Palette.ScreenBg, 16).rectTransform;
            UIKit.TopStretch(path, 70, 0, 60, 60);
            var door = UIKit.Label(path, "SALA DO CHEFE", 22, Palette.Danger, TextAlignmentOptions.Right, FontStyles.Bold);
            UIKit.Stretch(door.rectTransform, 20, 20, 0, 0);
            _walker = UIKit.Panel(path, "Walker", Palette.Hoodie, 20).rectTransform;
            UIKit.Place(_walker, new Vector2(0f, 0.5f), new Vector2(20, 0), new Vector2(46, 46), new Vector2(0f, 0.5f));

            // Tray and cup
            var stage = UIKit.Node("Stage", Content);
            UIKit.Place(stage, new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(600, 260));
            _tray = UIKit.Panel(stage, "Tray", Palette.PropsLight, 10).rectTransform;
            UIKit.Place(_tray, new Vector2(0.5f, 0.5f), new Vector2(0, -60), new Vector2(520, 26));
            _cup = UIKit.Node("Cup", _tray);
            UIKit.Place(_cup, new Vector2(0.5f, 1f), new Vector2(0, 0), new Vector2(110, 130), new Vector2(0.5f, 0f));
            var mug = UIKit.Panel(_cup, "Mug", Palette.Paper, 18).rectTransform;
            UIKit.Stretch(mug, 0, 0, 0, 0);
            var coffee = UIKit.Panel(mug, "Coffee", Palette.HoodieDark, 10).rectTransform;
            UIKit.TopStretch(coffee, 26, 10, 10, 10);
            var handle = UIKit.Panel(_cup, "Handle", Palette.Paper, 16).rectTransform;
            UIKit.Place(handle, new Vector2(1f, 0.5f), new Vector2(-6, 0), new Vector2(44, 60), new Vector2(0f, 0.5f));
            handle.SetAsFirstSibling();
            var steam = UIKit.Label(_cup, "~ ~", 40, Palette.WithAlpha(Palette.InkSoft, 0.6f), TextAlignmentOptions.Center, FontStyles.Bold);
            UIKit.Place(steam.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, 10), new Vector2(120, 50), new Vector2(0.5f, 0f));

            // Balance meter
            var meter = UIKit.Panel(Content, "Meter", Palette.Danger, 16).rectTransform;
            UIKit.Place(meter, new Vector2(0.5f, 0f), new Vector2(0, 170), new Vector2(760, 40), new Vector2(0.5f, 0f));
            var safe = UIKit.Panel(meter, "Safe", Palette.Success, 14).rectTransform;
            UIKit.Place(safe, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(440, 32));
            _needle = UIKit.Panel(meter, "Needle", Palette.Ink, 6).rectTransform;
            UIKit.Place(_needle, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(14, 64));

            var holdBtn = UIKit.Button(Content, "SEGURAR", Palette.Ink, Palette.Paper, 44, null, 26);
            UIKit.Place((RectTransform)holdBtn.transform, new Vector2(0.5f, 0f), new Vector2(0, 0), new Vector2(420, 140), new Vector2(0.5f, 0f));
            _hold = holdBtn.gameObject.AddComponent<HoldButton>();

            _status = UIKit.Label(Content, "", 28, Palette.InkSoft);
            UIKit.Place(_status.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 220), new Vector2(900, 40), new Vector2(0.5f, 0f));
        }

        protected override void Tick(float dt)
        {
            bool holding = _hold.Held || (Keyboard.current != null && Keyboard.current.spaceKey.isPressed);
            _v += (holding ? 1.7f : -1.7f) * dt;
            _gustTimer -= dt;
            if (_gustTimer <= 0f)
            {
                _gustTimer = Random.Range(0.7f, 1.4f);
                _v += Random.Range(-0.5f, 0.5f); // someone bumps into you
            }
            _v *= 1f - 1.5f * dt;
            _p += _v * dt;

            float k = 1f - Mathf.Clamp01(TimeLeft / Duration);
            _walker.anchoredPosition = new Vector2(20 + k * (((RectTransform)_walker.parent).rect.width - 260), 0);
            _tray.localRotation = Quaternion.Euler(0, 0, -_p * 30f);
            _cup.anchoredPosition = new Vector2(_p * 150f, 0);
            _needle.anchoredPosition = new Vector2(Mathf.Clamp(_p, -1.1f, 1.1f) * 360f, 0);
            _status.text = Mathf.Abs(_p) > 0.6f ? "CUIDADO! Vai derramar!" : "Equilibrando...";
            _status.color = Mathf.Abs(_p) > 0.6f ? Palette.Danger : Palette.InkSoft;

            if (Mathf.Abs(_p) > 1f)
            {
                Instructions.text = "SPLASH! Café na camisa do chefe.";
                UIKit.Shake(Window, Vector2.zero, 18f, 0.3f);
                Finish(false);
            }
        }

        protected override void OnTimeUp()
        {
            Instructions.text = "Café entregue. Ele nem agradeceu.";
            Finish(true);
        }
    }
}
