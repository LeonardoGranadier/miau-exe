using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ElGato
{
    // "Caçar bugs": literal bugs crawl over the code. Click/tap them before time runs out.
    public class BugGame : Minigame
    {
        class Bug
        {
            public RectTransform rt;
            public Vector2 velocity;
            public bool dead;
            public float wiggle;
        }

        const int Goal = 10;
        readonly List<Bug> _bugs = new List<Bug>();
        RectTransform _area;
        TextMeshProUGUI _counter;
        int _squashed, _spawned;
        float _spawnTimer;

        protected override string Title => "Tem bug no sistema (literalmente)";
        protected override string HowTo => "Clique ou toque nos bugs para esmagar 10 deles!";

        protected override void Build()
        {
            Duration = 12f;
            var ide = UIKit.Panel(Content, "IDE", Palette.Ink, 20).rectTransform;
            UIKit.Stretch(ide, 0, 0, 0, 60);
            ide.gameObject.AddComponent<RectMask2D>();
            string[] lines =
            {
                "public class Sistema : Legado {", "  // não mexa, ninguém sabe como funciona", "  void Salvar() {",
                "    Thread.Sleep(5000); // performance", "    if (true == true) return;", "  }", "  // feito pelo estagiário em 2009", "}",
            };
            var code = UIKit.Label(ide, string.Join("\n", lines), 26, Palette.WithAlpha(Palette.Glow, 0.55f), TextAlignmentOptions.TopLeft);
            UIKit.Stretch(code.rectTransform, 30, 30, 24, 24);
            _area = UIKit.Stretch(UIKit.Node("Bugs", ide), 10, 10, 10, 10);

            _counter = UIKit.Label(Content, "", 36, Palette.Ink, TextAlignmentOptions.Center, FontStyles.Bold);
            UIKit.Place(_counter.rectTransform, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(800, 54), new Vector2(0.5f, 0f));
            UpdateCounter();
        }

        protected override void OnStart()
        {
            for (int i = 0; i < 3; i++) Spawn();
        }

        void UpdateCounter() => _counter.text = $"Bugs esmagados: {_squashed}/{Goal}";

        void Spawn()
        {
            _spawned++;
            var root = UIKit.Node("Bug", _area);
            var size = _area.rect.size;
            root.anchoredPosition = new Vector2(Random.Range(-size.x / 2f + 60, size.x / 2f - 60), Random.Range(-size.y / 2f + 60, size.y / 2f - 60));
            root.sizeDelta = new Vector2(90, 90);

            // Legs, then body and head on top
            for (int i = 0; i < 3; i++)
            {
                var leg = UIKit.Panel(root, "Leg", Palette.Ink, 4).rectTransform;
                UIKit.Place(leg, new Vector2(0.5f, 0.5f), new Vector2(-18 + i * 18, 0), new Vector2(8, 84));
                leg.localRotation = Quaternion.Euler(0, 0, -20 + i * 20);
            }
            var body = UIKit.Panel(root, "Body", Palette.Danger, 26);
            UIKit.Place(body.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(64, 52));
            var head = UIKit.Panel(root, "Head", Palette.Ink, 14).rectTransform;
            UIKit.Place(head, new Vector2(0.5f, 0.5f), new Vector2(36, 0), new Vector2(28, 28));
            var eye = UIKit.Panel(head, "Eye", Palette.Paper, 4).rectTransform;
            UIKit.Place(eye, new Vector2(0.5f, 0.5f), new Vector2(4, 4), new Vector2(9, 9));

            var bug = new Bug
            {
                rt = root,
                velocity = Random.insideUnitCircle.normalized * Random.Range(180f, 320f),
                wiggle = Random.value * 10f,
            };
            var btn = body.gameObject.AddComponent<Button>();
            btn.targetGraphic = body;
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => Squash(bug));
            _bugs.Add(bug);
        }

        protected override void Tick(float dt)
        {
            var half = _area.rect.size / 2f - new Vector2(45, 45);
            foreach (var b in _bugs)
            {
                if (b.dead) continue;
                b.wiggle += dt * 18f;
                // wander a little
                b.velocity = Quaternion.Euler(0, 0, Mathf.Sin(b.wiggle * 0.3f) * 90f * dt) * b.velocity;
                var p = b.rt.anchoredPosition + b.velocity * dt;
                if (Mathf.Abs(p.x) > half.x) { b.velocity.x = -b.velocity.x; p.x = Mathf.Clamp(p.x, -half.x, half.x); }
                if (Mathf.Abs(p.y) > half.y) { b.velocity.y = -b.velocity.y; p.y = Mathf.Clamp(p.y, -half.y, half.y); }
                b.rt.anchoredPosition = p;
                float angle = Mathf.Atan2(b.velocity.y, b.velocity.x) * Mathf.Rad2Deg;
                b.rt.localRotation = Quaternion.Euler(0, 0, angle + Mathf.Sin(b.wiggle) * 8f);
            }

            int alive = _bugs.FindAll(x => !x.dead).Count;
            _spawnTimer -= dt;
            if (_spawnTimer <= 0f && alive < 5)
            {
                _spawnTimer = 0.55f;
                Spawn();
            }
        }

        void Squash(Bug b)
        {
            if (!Running || b.dead) return;
            b.dead = true;
            _squashed++;
            UpdateCounter();
            UIKit.Pop(_counter.rectTransform, 0.15f, 0.2f);
            Sfx.Play("step", 0.6f);
            Sfx.Play("tap", 0.3f);
            var rt = b.rt;
            Tween.Run(0.35f, t =>
            {
                if (rt == null) return;
                rt.localScale = new Vector3(1f + t * 0.4f, 1f - t * 0.75f, 1f);
            }, () => { if (rt != null) Destroy(rt.gameObject); });
            if (_squashed >= Goal) Finish(true);
        }
    }
}
