using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ElGato
{
    // Golden fish and secret bugs hidden in the rooms of every chapter (plus 3 golden fish in the chapter 5 run).
    // They are placed on the room art itself (by the background sprite's name and a point of the painting), so any
    // scene that shows that room gets them. Walk up to one (if it is low enough) or click/tap it.
    // A golden fish is collected at once; a bug opens a "secret contract" terminal, and a right answer squashes it.
    // Found items are remembered forever (a new game does not hide them again).
    public static class Collectibles
    {
        public const string FoundKey = "ElGato.Found";

        public class Spot
        {
            public string Id, Room;
            public Vector2 Px;     // point of the 1672x941 painting
            public bool Bug;
            public int Secret;     // index in SecretContracts for bugs
        }

        static Spot F(string id, string room, float x, float y) => new Spot { Id = id, Room = room, Px = new Vector2(x, y) };
        static Spot B(string id, string room, float x, float y, int secret) => new Spot { Id = id, Room = room, Px = new Vector2(x, y), Bug = true, Secret = secret };

        public static readonly Spot[] Spots =
        {
            // Golden fish (15 in rooms + 3 in the chapter 5 run = 18)
            F("fish_quarto_cama", "Room_Bedroom", 325, 705),
            F("fish_quarto_estante", "Room_Bedroom", 1090, 232),
            F("fish_entrevista", "Room_Interview", 480, 435),
            F("fish_escritorio", "Room_Office", 965, 520),
            F("fish_escritorio_noite", "Room_OfficeNight", 480, 800),
            F("fish_sala_chefe", "Room_BossOffice", 1110, 240),
            F("fish_reuniao", "Room_Meeting", 1300, 780),
            F("fish_rua", "Room_Street", 520, 760),
            F("fish_pecacerta", "Room_Store", 1190, 330),
            F("fish_mercadinho", "Room_Market", 90, 640),
            F("fish_live_cama", "Room_Streamer", 395, 705),
            F("fish_live_estante", "Room_Streamer", 1180, 250),
            F("fish_dominado", "Room_Dominated", 230, 715),
            F("fish_torre", "Room_Tower", 230, 650),
            F("fish_servidores", "Room_ServerHall", 440, 450),
            // Secret bugs (one secret contract each)
            B("bug_quarto", "Room_Bedroom", 1550, 370, 0),
            B("bug_escritorio", "Room_OfficeNight", 300, 560, 1),
            B("bug_pecacerta", "Room_Store", 1450, 500, 2),
            B("bug_dominado", "Room_Dominated", 1290, 510, 3),
            B("bug_torre", "Room_Tower", 1500, 500, 4),
            B("bug_estudio", "Room_Studio", 1560, 250, 5),
        };

        public static readonly string[] RunFish = { "fish_corrida_1", "fish_corrida_2", "fish_corrida_3" };
        public static readonly float[] RunFishAt = { 250f, 600f, 950f };

        public static int FishTotal => RunFish.Length + Array.FindAll(Spots, s => !s.Bug).Length;
        public static int BugTotal => Array.FindAll(Spots, s => s.Bug).Length;
        public static int FishFound { get { int n = 0; foreach (var id in FoundSet) if (id.StartsWith("fish_")) n++; return n; } }
        public static int BugsFound { get { int n = 0; foreach (var id in FoundSet) if (id.StartsWith("bug_")) n++; return n; } }

        static HashSet<string> _found;
        static HashSet<string> FoundSet => _found ??= new HashSet<string>(PlayerPrefs.GetString(FoundKey, "").Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries));

        public static void Reload() => _found = null;
        public static bool Has(string id) => FoundSet.Contains(id);

        // Returns true the first time.
        public static bool Mark(string id)
        {
            if (!FoundSet.Add(id)) return false;
            PlayerPrefs.SetString(FoundKey, string.Join("|", FoundSet));
            PlayerPrefs.Save();
            return true;
        }

        public static string FishLine => $"Peixinho dourado {FishFound}/{FishTotal}!";

        // Harder questions behind the secret bugs. Options[0] is right.
        public static readonly TerminalQuiz.Item[] SecretContracts =
        {
            new TerminalQuiz.Item { Title = "CONTRATO SECRETO · BUG DO QUARTO", Language = "Python",
                Lines = new[] { "lista = [3, 1, 2]", "lista.sort()", "lista.append(lista[0])", "print(lista)" },
                Question = "O que o programa mostra?", Options = new[] { "[1, 2, 3, 1]", "[3, 1, 2, 3]", "[1, 2, 3, 3]" },
                Explain = "sort() deixa [1, 2, 3]. Depois append(lista[0]) coloca o primeiro (1) no fim." },
            new TerminalQuiz.Item { Title = "CONTRATO SECRETO · BUG DO ESCRITÓRIO", Language = "JavaScript",
                Lines = new[] { "const horas = [8, 9, 10];", "const extras = horas.map(h => h + 2).filter(h => h > 10);", "console.log(extras.length);" },
                Question = "Quantas horas extras sobraram?", Options = new[] { "2", "3", "1" },
                Explain = "map soma 2: [10, 11, 12]. filter fica só com os maiores que 10: [11, 12]. São 2." },
            new TerminalQuiz.Item { Title = "CONTRATO SECRETO · BUG DA PEÇACERTA", Language = "C#",
                Lines = new[] { "int preco = 100;", "preco += preco / 4;", "preco -= 5;", "Console.WriteLine(preco);" },
                Question = "Qual preço aparece?", Options = new[] { "120", "125", "95" },
                Explain = "100 / 4 = 25, então 125. Menos 5 dá 120." },
            new TerminalQuiz.Item { Title = "CONTRATO SECRETO · BUG DA LIVE", Language = "Python",
                Lines = new[] { "chat = \"miau miau oi miau\"", "print(chat.count(\"miau\"))" },
                Question = "Quantos \"miau\" tem no chat?", Options = new[] { "3", "4", "2" },
                Explain = "count conta quantas vezes o texto aparece: miau, miau e miau. São 3." },
            new TerminalQuiz.Item { Title = "CONTRATO SECRETO · BUG DA TORRE", Language = "Java",
                Lines = new[] { "int x = 5;", "int y = x++ + ++x;", "System.out.println(y);" },
                Question = "Qual é o valor de y?", Options = new[] { "12", "11", "10" },
                Explain = "x++ usa 5 e depois x vira 6. ++x soma antes: x vira 7. Então y = 5 + 7 = 12." },
            new TerminalQuiz.Item { Title = "CONTRATO SECRETO · O ÚLTIMO BUG", Language = "C#",
                Lines = new[] { "string s = \"gato\";", "string r = \"\";", "for (int i = s.Length - 1; i >= 0; i--)", "    r += s[i];", "Console.WriteLine(r);" },
                Question = "O que aparece na tela?", Options = new[] { "otag", "gato", "otaG" },
                Explain = "O loop anda de trás para frente: o, t, a, g. Fica \"otag\"." },
        };
    }

    // Places the hidden items on the room art of the open scene and handles picking them up.
    public class CollectibleScanner : MonoBehaviour
    {
        class Live { public Collectibles.Spot spot; public SpriteRenderer bg; public Sprite bgSprite; public Transform t; public float phase; }

        readonly List<Live> _live = new List<Live>();
        float _nextScan;
        Sprite _fishArt, _bugArt;
        bool _busy;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindAnyObjectByType<CollectibleScanner>() != null) return;
            var go = new GameObject("CollectibleScanner");
            DontDestroyOnLoad(go);
            go.AddComponent<CollectibleScanner>();
        }

        void OnEnable() => SceneManager.sceneLoaded += OnLoaded;
        void OnDisable() => SceneManager.sceneLoaded -= OnLoaded;
        void OnLoaded(Scene s, LoadSceneMode m) { _live.Clear(); _nextScan = 0f; _busy = false; }

        void Update()
        {
            if (Time.unscaledTime >= _nextScan) { _nextScan = Time.unscaledTime + 0.25f; Scan(); }
            if (_live.Count == 0) return;
            var cat = FindAnyObjectByType<CatController>();
            Vector2? click = null;
            var p = Pointer.current;
            var cam = Camera.main;
            if (p != null && cam != null && p.press.wasPressedThisFrame && !PauseMenu.IsPaused)
                click = cam.ScreenToWorldPoint(p.position.ReadValue());
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                var l = _live[i];
                if (l.t == null) { _live.RemoveAt(i); continue; }
                // Gentle bob and glint
                l.phase += Time.deltaTime;
                l.t.GetChild(0).localPosition = new Vector3(0f, Mathf.Sin(l.phase * 2.2f) * 0.06f, 0f);
                if (_busy || !l.t.gameObject.activeInHierarchy || !l.bg.enabled) continue;
                Vector2 pos = l.t.position;
                bool free = cat != null && cat.inputEnabled && cat.gameObject.activeInHierarchy;
                bool near = free && Mathf.Abs(cat.transform.position.x - pos.x) < 0.7f && pos.y < cat.transform.position.y + 2.6f;
                bool clicked = click.HasValue && Vector2.Distance(click.Value, pos) < 0.55f && (!l.spot.Bug || free);
                if (near || clicked) Pick(l, cat);
            }
        }

        void Scan()
        {
            if (_fishArt == null) _fishArt = Resources.Load<Sprite>("Modes/Collect_GoldFish");
            if (_bugArt == null) _bugArt = Resources.Load<Sprite>("Modes/Secret_Bug");
            // Drop items whose room changed (the same renderer can switch art).
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                var l = _live[i];
                if (l.t == null || l.bg == null || l.bg.sprite != l.bgSprite)
                {
                    if (l.t != null) Destroy(l.t.gameObject);
                    _live.RemoveAt(i);
                }
            }
            foreach (var sr in FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
            {
                var s = sr.sprite;
                if (s == null || !s.name.StartsWith("Room_")) continue;
                foreach (var spot in Collectibles.Spots)
                {
                    if (spot.Room != s.name || Collectibles.Has(spot.Id)) continue;
                    if (_live.Exists(x => x.bg == sr && x.spot == spot)) continue;
                    var art = spot.Bug ? _bugArt : _fishArt;
                    if (art == null) continue;
                    _live.Add(Make(sr, spot, art));
                }
            }
        }

        Live Make(SpriteRenderer bg, Collectibles.Spot spot, Sprite art)
        {
            var s = bg.sprite;
            float u = spot.Px.x / 1672f, v = spot.Px.y / 941f;
            if (bg.flipX) u = 1f - u;
            var local = new Vector3((u * s.rect.width - s.pivot.x) / s.pixelsPerUnit, ((1f - v) * s.rect.height - s.pivot.y) / s.pixelsPerUnit, 0f);
            var root = new GameObject("Hidden_" + spot.Id).transform;
            root.SetParent(bg.transform, false);
            root.localPosition = local;
            // Constant world size whatever the background scale.
            float scale = bg.transform.lossyScale.y;
            float size = spot.Bug ? 0.75f : 0.6f;
            var sr = SpriteFactory.Make("Art", root, art, Vector3.zero, bg.sortingOrder + 6);
            float k = size / art.bounds.size.y / Mathf.Max(0.0001f, scale);
            sr.transform.localScale = new Vector3(k, k, 1f);
            var glow = SpriteFactory.GlowAt("Glint", root, Vector2.zero, 1f, Palette.WithAlpha(spot.Bug ? Palette.Purple : Palette.Warn, 0.28f), bg.sortingOrder + 5);
            glow.transform.localScale = Vector3.one * (size * 1.8f / Mathf.Max(0.0001f, scale));
            Pulse.On(glow, 1.6f, 0.5f, 0f);
            return new Live { spot = spot, bg = bg, bgSprite = s, t = root, phase = UnityEngine.Random.Range(0f, 3f) };
        }

        void Pick(Live l, CatController cat)
        {
            if (!l.spot.Bug)
            {
                if (!Collectibles.Mark(l.spot.Id)) return;
                Sfx.Play("fanfare", 0.35f);
                Fx.Sparkle(l.t.position, Palette.Warn, 16, 1.2f);
                Destroy(l.t.gameObject);
                _live.Remove(l);
                Banner.Show("COLEÇÃO", Collectibles.FishLine, _fishArt);
                Debug.Log($"[Collect] {l.spot.Id} ({Collectibles.FishFound}/{Collectibles.FishTotal})");
                return;
            }
            StartCoroutine(Contract(l, cat));
        }

        System.Collections.IEnumerator Contract(Live l, CatController cat)
        {
            _busy = true;
            bool hadInput = cat != null && cat.inputEnabled;
            if (cat != null) cat.inputEnabled = false;
            Sfx.Play("buzz", 0.4f);
            var canvas = UIKit.CreateCanvas("SecretContract", 70);
            bool? ok = null;
            TerminalQuiz.Open(canvas.transform, Collectibles.SecretContracts[l.spot.Secret], false, r => ok = r);
            while (!ok.HasValue) yield return null;
            yield return new WaitForSecondsRealtime(0.2f);
            Destroy(canvas.gameObject);
            if (cat != null && hadInput) cat.inputEnabled = true;
            if (ok.Value && Collectibles.Mark(l.spot.Id))
            {
                Sfx.Play("fanfare", 0.4f);
                if (l.t != null) { Fx.Sparkle(l.t.position, Palette.Purple, 18, 1.3f); Destroy(l.t.gameObject); }
                _live.Remove(l);
                Banner.Show("CONTRATO SECRETO", $"Bug esmagado! {Collectibles.BugsFound}/{Collectibles.BugTotal}", _bugArt);
                Debug.Log($"[Collect] {l.spot.Id} solved");
            }
            else Banner.Show("CONTRATO SECRETO", "O bug fugiu... tente de novo!", _bugArt);
            yield return new WaitForSecondsRealtime(1f); // don't reopen right away
            _busy = false;
        }
    }

    // Small notice in the top right corner (new accessory, golden fish, secret contract...).
    public static class Banner
    {
        static GameObject _current;

        public static void Show(string title, string line, Sprite icon, string hint = null)
        {
            if (!Application.isPlaying) return; // logic tests run in edit mode
            if (_current != null) UnityEngine.Object.Destroy(_current);
            var canvas = UIKit.CreateCanvas("Banner", 90);
            _current = canvas.gameObject;
            var box = UIKit.Panel(canvas.transform, "Banner", Palette.WithAlpha(Palette.Ink, 0.92f), 18).rectTransform;
            UIKit.Place(box, new Vector2(0.5f, 1f), new Vector2(0, -112), new Vector2(660, hint != null ? 140 : 110), new Vector2(0.5f, 1f));
            var t = UIKit.Label(box, $"<color=#F2B134><b>{title}</b></color>\n{line}" + (hint != null ? $"\n<size=75%><color=#A8B5C8>{hint}</color></size>" : ""),
                28, Palette.Paper, TextAlignmentOptions.Left);
            UIKit.Stretch(t.rectTransform, 24, 120, 10, 10);
            if (icon != null)
            {
                var img = UIKit.Node("Icon", box).gameObject.AddComponent<Image>();
                img.sprite = icon;
                img.preserveAspect = true;
                img.raycastTarget = false;
                UIKit.Place(img.rectTransform, new Vector2(1f, 0.5f), new Vector2(-16, 0), new Vector2(90, 90), new Vector2(1f, 0.5f));
            }
            var root = _current;
            Tween.Delay(3.5f, () => { if (root != null) UnityEngine.Object.Destroy(root); });
        }
    }
}
