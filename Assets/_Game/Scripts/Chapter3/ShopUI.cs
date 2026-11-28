using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ElGato
{
    // Counter screen for the computer store and the corner market.
    public class ShopUI : MonoBehaviour
    {
        public event Action Closed;
        public Func<ShopItem, string> TryBuy; // returns null on success, or a message why not
        public Func<ShopItem, Sprite> Icon;   // optional picture for each item
        public bool IsOpen { get; private set; }

        RectTransform _panel, _list;
        CanvasGroup _group;
        TextMeshProUGUI _title, _clerk, _money;
        ShopItem[] _items;
        Func<ShopItem, bool> _owned;

        public static ShopUI Create(Transform canvas)
        {
            var rt = UIKit.Stretch(UIKit.Node("Shop", canvas));
            var ui = rt.gameObject.AddComponent<ShopUI>();
            ui.Build();
            rt.gameObject.SetActive(false);
            return ui;
        }

        void Build()
        {
            _group = gameObject.AddComponent<CanvasGroup>();
            gameObject.AddComponent<Image>().color = Palette.WithAlpha(Palette.Ink, 0.7f);
            _panel = UIKit.Panel(transform, "Panel", Palette.Paper, 36).rectTransform;
            UIKit.Place(_panel, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1240, 900));
            var bar = UIKit.Panel(_panel, "Bar", Palette.Props, 10).rectTransform;
            UIKit.TopStretch(bar, 84, 0);
            _title = UIKit.Label(bar, "", 40, Palette.Paper, TextAlignmentOptions.Center, FontStyles.Bold);
            UIKit.Stretch(_title.rectTransform, 20, 20, 0, 0);
            _clerk = UIKit.Label(_panel, "", 28, Palette.InkSoft, TextAlignmentOptions.Center, FontStyles.Italic);
            UIKit.TopStretch(_clerk.rectTransform, 80, 96, 40, 40);
            _money = UIKit.Label(_panel, "", 30, Palette.Success, TextAlignmentOptions.Left, FontStyles.Bold);
            UIKit.Place(_money.rectTransform, new Vector2(0f, 0f), new Vector2(40, 30), new Vector2(600, 60), new Vector2(0f, 0f));
            var exit = UIKit.Button(_panel, "Sair", Palette.Props, Palette.Paper, 30, Close, 20);
            UIKit.Place((RectTransform)exit.transform, new Vector2(1f, 0f), new Vector2(-40, 26), new Vector2(220, 70), new Vector2(1f, 0f));
            _list = UIKit.Node("List", _panel);
            UIKit.Stretch(_list, 40, 40, 190, 120);
        }

        public void Open(string title, string clerkLine, ShopItem[] items, Func<ShopItem, bool> owned)
        {
            _items = items;
            _owned = owned;
            _title.text = title;
            Say(clerkLine);
            IsOpen = true;
            gameObject.SetActive(true);
            Refresh();
            Sfx.Play("open", 0.4f);
            _group.alpha = 0f;
            Tween.Run(0.25f, t =>
            {
                _group.alpha = t;
                _panel.localScale = Vector3.one * Mathf.LerpUnclamped(0.9f, 1f, Tween.OutBack(t));
            });
        }

        public void Say(string clerkLine) => _clerk.text = clerkLine;

        void Refresh()
        {
            for (int i = _list.childCount - 1; i >= 0; i--) Destroy(_list.GetChild(i).gameObject);
            _money.text = $"Na carteira: R$ {Progress.D.money}   ·   Energia {Progress.D.energy}";
            for (int i = 0; i < _items.Length; i++)
            {
                var item = _items[i];
                bool owned = _owned != null && _owned(item);
                var row = UIKit.Panel(_list, "Item", owned ? Palette.SuccessSoft : Palette.ScreenBg, 18).rectTransform;
                UIKit.TopStretch(row, 98, i * 110);
                var icon = Icon?.Invoke(item);
                if (icon != null)
                {
                    var pic = UIKit.Node("Icon", row).gameObject.AddComponent<Image>();
                    pic.sprite = icon;
                    pic.preserveAspect = true;
                    pic.raycastTarget = false;
                    UIKit.Place(pic.rectTransform, new Vector2(0f, 0.5f), new Vector2(16, 0), new Vector2(130, 84), new Vector2(0f, 0.5f));
                }
                var name = UIKit.Label(row, $"<b>{item.Name}</b>\n<size=22>{item.Description}</size>", 30, Palette.Ink, TextAlignmentOptions.Left);
                UIKit.Stretch(name.rectTransform, icon != null ? 164 : 24, 420, 6, 6);
                var price = UIKit.Label(row, $"R$ {item.Price}", 34, Palette.Ink, TextAlignmentOptions.Right, FontStyles.Bold);
                UIKit.Place(price.rectTransform, new Vector2(1f, 0.5f), new Vector2(-240, 0), new Vector2(170, 60), new Vector2(1f, 0.5f));
                if (owned)
                {
                    var ok = UIKit.Label(row, "Comprado", 28, Palette.Success, TextAlignmentOptions.Center, FontStyles.Bold);
                    UIKit.Place(ok.rectTransform, new Vector2(1f, 0.5f), new Vector2(-20, 0), new Vector2(200, 60), new Vector2(1f, 0.5f));
                    continue;
                }
                var b = UIKit.Button(row, "Comprar", Palette.Glow, Palette.Ink, 28, () =>
                {
                    var why = TryBuy?.Invoke(item);
                    if (why == null)
                    {
                        Sfx.Play("chime", 0.45f);
                        Refresh();
                    }
                    else
                    {
                        Say(why);
                        Sfx.Play("buzz", 0.35f);
                        UIKit.Shake(_panel, Vector2.zero, 10f, 0.25f);
                    }
                }, 18);
                UIKit.Place((RectTransform)b.transform, new Vector2(1f, 0.5f), new Vector2(-20, 0), new Vector2(200, 64), new Vector2(1f, 0.5f));
            }
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            Sfx.Play("close", 0.4f);
            Tween.Run(0.2f, t => _group.alpha = 1f - t, () =>
            {
                gameObject.SetActive(false);
                Closed?.Invoke();
            });
        }
    }
}
