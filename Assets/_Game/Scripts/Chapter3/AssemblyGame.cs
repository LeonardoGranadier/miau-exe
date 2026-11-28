using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ElGato
{
    // "Montar o PC": drag each part into the right slot on the motherboard, then press the power button.
    public class AssemblyGame : Minigame
    {
        static readonly (string id, string label, string slot, Vector2 pos, Vector2 size)[] Slots =
        {
            // positions are relative to the motherboard (the power supply bay is in the case)
            ("cooler", "Cooler", "Soquete da CPU", new Vector2(-170, 95), new Vector2(180, 180)),
            ("ram", "RAM", "Slots de memória", new Vector2(70, 105), new Vector2(80, 190)),
            ("ssd", "SSD", "Slot M.2", new Vector2(-170, -45), new Vector2(220, 56)),
            ("gpu", "Placa de vídeo", "Slot PCIe", new Vector2(-50, -140), new Vector2(420, 84)),
            ("fonte", "Fonte", "Espaço da fonte", new Vector2(340, -110), new Vector2(170, 150)),
        };

        static readonly Color[] PartColors = { Palette.PropsLight, Palette.Success, Palette.Warn, Palette.Danger, Palette.Ink };

        readonly Dictionary<string, RectTransform> _slots = new Dictionary<string, RectTransform>();
        readonly Dictionary<string, Image> _slotImages = new Dictionary<string, Image>();
        int _placed;
        Button _power;
        RectTransform _board;

        protected override string Title => "Montando o PC novo";
        protected override string HowTo => "Arraste cada peça até o lugar certo na placa-mãe. Depois, LIGUE!";

        protected override void Build()
        {
            Duration = 45f;
            var caseBg = UIKit.Panel(Content, "Case", Palette.Chair, 24).rectTransform;
            UIKit.Place(caseBg, new Vector2(0.5f, 1f), new Vector2(-90, 0), new Vector2(900, 470), new Vector2(0.5f, 1f));
            _board = UIKit.Panel(caseBg, "Motherboard", Palette.Plant, 14).rectTransform;
            UIKit.Place(_board, new Vector2(0.5f, 0.5f), new Vector2(-100, 0), new Vector2(680, 420));
            // circuit traces for flavor
            for (int i = 0; i < 6; i++)
            {
                var trace = UIKit.Panel(_board, "Trace", Palette.WithAlpha(Palette.Warn, 0.35f), 2).rectTransform;
                UIKit.Place(trace, new Vector2(0.5f, 0.5f), new Vector2(-300 + i * 110, 0), new Vector2(4, 380));
            }

            foreach (var s in Slots)
            {
                var img = UIKit.Panel(s.id == "fonte" ? caseBg : _board, "Slot_" + s.id, Palette.WithAlpha(Palette.Ink, 0.55f), 10);
                var rt = img.rectTransform;
                UIKit.Place(rt, new Vector2(0.5f, 0.5f), s.pos, s.size);
                var label = UIKit.Label(rt, s.slot, 20, Palette.WithAlpha(Palette.Paper, 0.85f), TextAlignmentOptions.Center, FontStyles.Bold);
                UIKit.Stretch(label.rectTransform, 4, 4, 4, 4);
                _slots[s.id] = rt;
                _slotImages[s.id] = img;
            }

            // Parts tray (shuffled)
            var tray = UIKit.Node("Tray", Content);
            UIKit.Place(tray, new Vector2(0.5f, 0f), new Vector2(0, 0), new Vector2(1160, 130), new Vector2(0.5f, 0f));
            var order = new List<int> { 0, 1, 2, 3, 4 };
            for (int i = order.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }
            for (int k = 0; k < order.Count; k++)
            {
                var s = Slots[order[k]];
                var part = UIKit.Panel(tray, "Part_" + s.id, PartColors[order[k]], 16);
                var prt = part.rectTransform;
                UIKit.Place(prt, new Vector2(0.5f, 0.5f), new Vector2((k - 2) * 220, 0), new Vector2(190, 110));
                var label = UIKit.Label(prt, s.label, 26, order[k] == 4 || order[k] == 3 ? Palette.White : Palette.Ink, TextAlignmentOptions.Center, FontStyles.Bold);
                UIKit.Stretch(label.rectTransform, 6, 6, 6, 6);
                var drag = part.gameObject.AddComponent<DragPart>();
                drag.id = s.id;
                drag.RememberHome();
                drag.Dropped = OnDropped;
            }

            _power = UIKit.Button(Content, "LIGAR", Palette.Success, Palette.White, 40, PowerOn, 30);
            UIKit.Place((RectTransform)_power.transform, new Vector2(1f, 1f), new Vector2(0, -170), new Vector2(150, 150), new Vector2(1f, 1f));
            _power.interactable = false;
        }

        bool OnDropped(DragPart part, Vector2 screenPos)
        {
            if (!Running) return false;
            foreach (var kv in _slots)
            {
                if (!RectTransformUtility.RectangleContainsScreenPoint(kv.Value, screenPos, null)) continue;
                if (kv.Key != part.id)
                {
                    Instructions.text = "Essa peça não encaixa aí! (e você quase quebrou o pino)";
                    Sfx.Play("buzz", 0.35f);
                    UIKit.Shake(_board, _board.anchoredPosition, 8f, 0.2f);
                    return false;
                }
                // Snap into the slot
                var prt = (RectTransform)part.transform;
                prt.SetParent(kv.Value, true);
                prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0.5f);
                prt.pivot = new Vector2(0.5f, 0.5f);
                prt.anchoredPosition = Vector2.zero;
                prt.sizeDelta = kv.Value.sizeDelta - new Vector2(8, 8);
                part.Locked = true;
                _slotImages[kv.Key].color = Palette.WithAlpha(Palette.Glow, 0.6f);
                Sfx.Play("step", 0.6f);
                Sfx.Play("chime", 0.3f);
                UIKit.Pop(prt, 0.12f, 0.2f);
                _placed++;
                Instructions.text = _placed < Slots.Length ? $"Encaixou! ({_placed}/{Slots.Length})" : "Tudo encaixado! Aperta o LIGAR!";
                _power.interactable = _placed >= Slots.Length;
                if (_power.interactable) UIKit.Pop((RectTransform)_power.transform, 0.2f, 0.4f);
                return true;
            }
            return false;
        }

        void PowerOn()
        {
            if (!Running || _placed < Slots.Length) return;
            Instructions.text = "Bip! Os LEDs acenderam. O PC LIGOU!";
            Finish(true);
        }

        protected override void OnTimeUp()
        {
            Instructions.text = "Demorou demais... a pasta térmica secou. Tenta de novo!";
            Finish(false);
        }
    }
}
