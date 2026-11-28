using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ElGato
{
    // "Termine o código": press the shown key sequence (W A S D / arrows / on-screen keys) before time runs out.
    public class TypingGame : Minigame
    {
        static readonly string[] Keys = { "W", "A", "S", "D" };
        static readonly string Code =
            "void Update() {\n  if (chefe.Olhando()) Trabalhar();\n  else Chorar();\n  // TODO: pedir aumento\n}";

        const int Length = 10;
        readonly List<int> _sequence = new List<int>();
        readonly List<Image> _caps = new List<Image>();
        readonly List<TextMeshProUGUI> _capLabels = new List<TextMeshProUGUI>();
        RectTransform _capsRow;
        TextMeshProUGUI _code;
        int _index;

        protected override string Title => "Termine o código antes do almoço";
        protected override string HowTo => "Aperte as teclas na ordem: W A S D (ou setas, ou os botões)";

        protected override void Build()
        {
            Duration = 9f;
            var terminal = UIKit.Panel(Content, "Terminal", Palette.Ink, 20).rectTransform;
            UIKit.TopStretch(terminal, 220, 0);
            _code = UIKit.Label(terminal, "", 28, Palette.Glow, TextAlignmentOptions.TopLeft);
            UIKit.Stretch(_code.rectTransform, 30, 30, 20, 20);
            _code.maxVisibleCharacters = 0;
            _code.text = Code;

            _capsRow = UIKit.Node("Caps", Content);
            UIKit.Place(_capsRow, new Vector2(0.5f, 0.5f), new Vector2(0, -10), new Vector2(1100, 110));
            for (int i = 0; i < Length; i++)
            {
                int k = Random.Range(0, Keys.Length);
                _sequence.Add(k);
                var cap = UIKit.Panel(_capsRow, "Cap", Palette.ScreenBg, 18);
                UIKit.Place(cap.rectTransform, new Vector2(0.5f, 0.5f), new Vector2((i - (Length - 1) / 2f) * 106f, 0), new Vector2(92, 92));
                var t = UIKit.Label(cap.rectTransform, Keys[k], 50, Palette.Ink, TextAlignmentOptions.Center, FontStyles.Bold);
                UIKit.Stretch(t.rectTransform);
                _caps.Add(cap);
                _capLabels.Add(t);
            }

            for (int i = 0; i < Keys.Length; i++)
            {
                int k = i;
                KeyButton(Content, Keys[i], new Vector2((i - 1.5f) * 190f, 0), new Vector2(160, 130), () => Press(k));
            }
            Highlight();
        }

        protected override void Tick(float dt)
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame) Press(0);
            if (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame) Press(1);
            if (kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame) Press(2);
            if (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame) Press(3);
        }

        void Press(int key)
        {
            if (!Running || _index >= Length) return;
            if (key == _sequence[_index])
            {
                _caps[_index].color = Palette.Success;
                _capLabels[_index].color = Palette.White;
                UIKit.Pop(_caps[_index].rectTransform, 0.2f, 0.2f);
                Sfx.Play("tap", 0.45f);
                _index++;
                _code.maxVisibleCharacters = Mathf.RoundToInt(Code.Length * (_index / (float)Length));
                if (_index >= Length) Finish(true);
                else Highlight();
            }
            else
            {
                // Wrong key: lose time and shake
                TimeLeft -= 0.6f;
                _caps[_index].color = Palette.Danger;
                UIKit.Shake(_capsRow, new Vector2(0, -10), 14f, 0.25f);
                Sfx.Play("buzz", 0.3f);
                Tween.Delay(0.2f, () => { if (this != null && _index < Length) Highlight(); });
            }
        }

        void Highlight()
        {
            for (int i = _index; i < Length; i++)
                _caps[i].color = i == _index ? Palette.Warn : Palette.ScreenBg;
        }
    }
}
