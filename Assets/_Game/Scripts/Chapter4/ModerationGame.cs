using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ElGato
{
    // "Modere o chat": click the hater messages to ban them. Don't ban the fans... and NEVER ban your mom.
    public class ModerationGame : Minigame
    {
        public static Sprite[] Avatars;

        static readonly string[] Toxic =
        {
            "JOGO LIXO", "isso é um gato ou uma batata?", "desinstala", "meu micro-ondas tem gráfico melhor",
            "kkkkk que vergonha", "volta pro emprego", "nem minha vó jogaria", "esse jogo me deu sono",
            "fake", "CHATOOOO", "unfollow", "programador de PowerPoint",
        };

        static readonly string[] Nice =
        {
            "tô gostando!", "bora gato!", "que jogo massa", "vai dar certo!", "primeira vez aqui, curti",
            "esse céu azul tem personalidade", "salve!", "força, dev!",
        };

        class Msg
        {
            public RectTransform rt;
            public bool toxic, mom, done;
        }

        const int Goal = 8;
        readonly List<Msg> _msgs = new List<Msg>();
        RectTransform _feed;
        TextMeshProUGUI _counter;
        int _banned;
        float _spawnTimer;

        protected override string Title => "Modere o chat!";
        protected override string HowTo => "Clique nas mensagens de HATER para banir 8. Não bana os fãs... nem a sua mãe!";

        protected override void Build()
        {
            Duration = 14f;
            var box = UIKit.Panel(Content, "Feed", Palette.Ink, 20).rectTransform;
            UIKit.Stretch(box, 120, 120, 0, 64);
            box.gameObject.AddComponent<RectMask2D>();
            _feed = UIKit.Stretch(UIKit.Node("Messages", box), 16, 16, 0, 0);
            _counter = UIKit.Label(Content, "", 36, Palette.Ink, TextAlignmentOptions.Center, FontStyles.Bold);
            UIKit.Place(_counter.rectTransform, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(900, 54), new Vector2(0.5f, 0f));
            UpdateCounter();
        }

        void UpdateCounter() => _counter.text = $"Haters banidos: {_banned}/{Goal}";

        protected override void Tick(float dt)
        {
            _spawnTimer -= dt;
            if (_spawnTimer <= 0f)
            {
                _spawnTimer = Random.Range(0.6f, 0.85f);
                Spawn();
            }
            float speed = 125f; // spawn gap * speed must stay above the message height (64)
            float top = _feed.rect.height;
            for (int i = _msgs.Count - 1; i >= 0; i--)
            {
                var m = _msgs[i];
                if (m.rt == null) { _msgs.RemoveAt(i); continue; }
                m.rt.anchoredPosition += new Vector2(0f, speed * dt);
                if (m.rt.anchoredPosition.y > top + 10f)
                {
                    Destroy(m.rt.gameObject);
                    _msgs.RemoveAt(i);
                }
            }
        }

        void Spawn()
        {
            float roll = Random.value;
            bool mom = roll < 0.12f;
            bool toxic = !mom && roll < 0.62f;
            int user = mom ? 5 : Random.Range(0, 5);
            string text = mom ? "Filho, come alguma coisa! Te amo!!" : toxic ? Toxic[Random.Range(0, Toxic.Length)] : Nice[Random.Range(0, Nice.Length)];

            var bg = UIKit.Panel(_feed, "Msg", Palette.WithAlpha(Palette.Wall, 0.9f), 14);
            var rt = bg.rectTransform;
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(-Random.Range(0f, 200f), 64f);
            rt.anchoredPosition = new Vector2(0f, 0f);
            if (Avatars != null && user < Avatars.Length && Avatars[user] != null)
            {
                var img = UIKit.Node("Avatar", rt).gameObject.AddComponent<Image>();
                img.sprite = Avatars[user];
                img.preserveAspect = true;
                img.raycastTarget = false;
                UIKit.Place(img.rectTransform, new Vector2(0f, 0.5f), new Vector2(8, 0), new Vector2(50, 50), new Vector2(0f, 0.5f));
            }
            var label = UIKit.Label(rt, $"<b>{ChatFeed.Names[user]}</b>  {text}", 26, Palette.Paper, TextAlignmentOptions.Left);
            UIKit.Stretch(label.rectTransform, 70, 12, 4, 4);

            var msg = new Msg { rt = rt, toxic = toxic, mom = mom };
            var btn = bg.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            btn.onClick.AddListener(() => Ban(msg, bg, label));
            _msgs.Add(msg);
        }

        void Ban(Msg m, Image bg, TextMeshProUGUI label)
        {
            if (!Running || m.done) return;
            m.done = true;
            if (m.mom)
            {
                bg.color = Palette.Danger;
                label.text = "<b>VOCÊ BANIU SUA MÃE.</b> Ela vai ligar pra você.";
                Instructions.text = "Você baniu a própria mãe. A live inteira viu.";
                Sfx.Play("buzz", 0.5f);
                UIKit.Shake(Window, Vector2.zero, 16f, 0.35f);
                Finish(false);
                return;
            }
            if (m.toxic)
            {
                _banned++;
                bg.color = Palette.Success;
                label.text = "<b>BANIDO!</b>";
                Sfx.Play("step", 0.5f);
                Sfx.Play("chime", 0.25f);
                UpdateCounter();
                UIKit.Pop(_counter.rectTransform, 0.15f, 0.2f);
                if (_banned >= Goal) Finish(true);
            }
            else
            {
                bg.color = Palette.WithAlpha(Palette.Danger, 0.6f);
                label.text = "<b>Você baniu um fã...</b> (-2 segundos)";
                TimeLeft -= 2f;
                Sfx.Play("buzz", 0.3f);
            }
        }
    }
}
