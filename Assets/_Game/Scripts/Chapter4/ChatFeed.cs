using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ElGato
{
    // The livestream chat: messages with avatar, name and text, newest at the bottom.
    public class ChatFeed : MonoBehaviour
    {
        // Regulars of the chat. Avatars come from the 3x2 sheet in the same order.
        public static readonly string[] Names = { "DogoDev", "SapoSemZap", "CorujaNoturna", "RatoDeCódigo", "PinguimLinux", "Mãe", "Pip_estagiario" };
        public const int Pip = 6; // the intern from chapter 2 (no avatar on the sheet)
        public const int Bot = -1, Donation = -2, SystemMsg = -3;

        static readonly Color[] NameColors =
        {
            new Color(0.95f, 0.69f, 0.2f), new Color(0.3f, 0.76f, 0.54f), new Color(0.62f, 0.55f, 0.9f),
            new Color(0.85f, 0.64f, 0.66f), new Color(0.36f, 0.88f, 0.9f), new Color(0.9f, 0.33f, 0.31f),
            new Color(0.43f, 0.91f, 0.64f),
        };

        Sprite[] _avatars;
        RectTransform _list;
        readonly List<RectTransform> _messages = new List<RectTransform>();
        const float Gap = 8f, MaxMessages = 12;
        static readonly string[] BotNames = { "bot_seguidores99", "user8812", "gamer_random", "anon_kkk", "xX_n00b_Xx", "viewer4521" };

        public static ChatFeed Create(Transform parent, Sprite[] avatars)
        {
            var panel = UIKit.Panel(parent, "Chat", Palette.WithAlpha(Palette.Ink, 0.88f), 24);
            var rt = panel.rectTransform;
            UIKit.Place(rt, new Vector2(1f, 0f), new Vector2(-20, 20), new Vector2(400, 620), new Vector2(1f, 0f));
            var feed = rt.gameObject.AddComponent<ChatFeed>();
            feed._avatars = avatars;
            var title = UIKit.Label(rt, "CHAT AO VIVO", 26, Palette.Paper, TextAlignmentOptions.Left, FontStyles.Bold);
            UIKit.TopStretch(title.rectTransform, 50, 10, 22, 22);
            feed._list = UIKit.Node("Messages", rt);
            UIKit.Stretch(feed._list, 12, 12, 64, 14);
            feed._list.gameObject.AddComponent<RectMask2D>();
            return feed;
        }

        public void Post(int user, string text)
        {
            string name;
            Color nameColor;
            Sprite avatar = null;
            Color bg = Palette.WithAlpha(Palette.Wall, 0.6f);
            if (user >= 0)
            {
                name = Names[user];
                nameColor = NameColors[user];
                if (_avatars != null && user < _avatars.Length) avatar = _avatars[user];
            }
            else if (user == Donation)
            {
                name = "DOAÇÃO";
                nameColor = Palette.Ink;
                bg = Palette.Warn;
            }
            else if (user == SystemMsg)
            {
                name = "SISTEMA";
                nameColor = Palette.Danger;
                bg = Palette.WithAlpha(Palette.Danger, 0.35f);
            }
            else
            {
                name = BotNames[Random.Range(0, BotNames.Length)];
                nameColor = Palette.PropsLight;
            }

            var msg = UIKit.Panel(_list, "Msg", bg, 14).rectTransform;
            msg.anchorMin = new Vector2(0f, 0f);
            msg.anchorMax = new Vector2(1f, 0f);
            msg.pivot = new Vector2(0.5f, 0f);
            float textLeft = avatar != null ? 66f : 14f;
            var label = UIKit.Label(msg, $"<color=#{ColorUtility.ToHtmlStringRGB(nameColor)}><b>{name}</b></color>  {text}", 22,
                user == Donation ? Palette.Ink : Palette.Paper, TextAlignmentOptions.Left);
            float width = ((RectTransform)transform).rect.width - 24f - textLeft - 14f;
            float h = Mathf.Max(56f, label.GetPreferredValues(label.text, width, 0f).y + 16f);
            msg.sizeDelta = new Vector2(0f, h);
            UIKit.Stretch(label.rectTransform, textLeft, 10, 6, 6);
            if (avatar != null)
            {
                var img = UIKit.Node("Avatar", msg).gameObject.AddComponent<Image>();
                img.sprite = avatar;
                img.preserveAspect = true;
                img.raycastTarget = false;
                UIKit.Place(img.rectTransform, new Vector2(0f, 0.5f), new Vector2(8, 0), new Vector2(50, 50), new Vector2(0f, 0.5f));
            }

            // Stack: newest at the bottom, everything else moves up
            _messages.Add(msg);
            float y = 0f;
            for (int i = _messages.Count - 1; i >= 0; i--)
            {
                _messages[i].anchoredPosition = new Vector2(0f, y);
                y += _messages[i].sizeDelta.y + Gap;
            }
            while (_messages.Count > MaxMessages)
            {
                Destroy(_messages[0].gameObject);
                _messages.RemoveAt(0);
            }
            UIKit.Pop(msg, 0.06f, 0.2f);
            Sfx.Play("tap", 0.12f);
        }
    }
}
