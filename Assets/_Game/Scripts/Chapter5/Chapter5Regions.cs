using System.Collections.Generic;
using UnityEngine;

namespace ElGato
{
    // Entrega 5: the escape is split in five regions, each with its own look, obstacles and rhythm,
    // a checkpoint at the start of each one, warnings before flying hazards, and BIP helping on the friendly route.
    public partial class Chapter5Director
    {
        // Tint of the city (far layer) and of the roofs per region: dusk, neon shops, grey ruins, cold glass, red tower.
        static readonly Color[] CityTint =
        {
            Color.white, new Color(1f, 0.86f, 1f), new Color(0.72f, 0.72f, 0.78f), new Color(0.78f, 0.9f, 1.05f), new Color(1f, 0.62f, 0.62f),
        };
        static readonly Color[] RoofTint =
        {
            Color.white, new Color(1f, 0.93f, 1f), new Color(0.78f, 0.76f, 0.76f), new Color(0.86f, 0.92f, 1f), new Color(1f, 0.8f, 0.8f),
        };

        Coroutine _tintTween;

        void ApplyRegionLook(int region, bool instant)
        {
            if (_tintTween != null) StopCoroutine(_tintTween);
            var city = CityTint[Mathf.Clamp(region, 0, CityTint.Length - 1)];
            var roof = RoofTint[Mathf.Clamp(region, 0, RoofTint.Length - 1)];
            if (instant) { SetTint(_cityTiles, city); SetTint(_roofTiles, roof); return; }
            _tintTween = StartCoroutine(TintRoutine(city, roof));
        }

        System.Collections.IEnumerator TintRoutine(Color city, Color roof)
        {
            var c0 = _cityTiles.Count > 0 ? _cityTiles[0].GetComponent<SpriteRenderer>().color : Color.white;
            var r0 = _roofTiles.Count > 0 ? _roofTiles[0].GetComponent<SpriteRenderer>().color : Color.white;
            float t = 0f;
            while (t < 2f)
            {
                t += Time.deltaTime;
                SetTint(_cityTiles, Color.Lerp(c0, city, t / 2f));
                SetTint(_roofTiles, Color.Lerp(r0, roof, t / 2f));
                yield return null;
            }
        }

        static void SetTint(List<Transform> tiles, Color c)
        {
            foreach (var t in tiles) { var sr = t.GetComponent<SpriteRenderer>(); if (sr != null) sr.color = c; }
        }

        // ---------------- What each region throws at you ----------------

        void SpawnRegionPattern(float x, float roll)
        {
            switch (_phase)
            {
                case 0: // Residential roofs: the tutorial. Jump, slide once in a while, lots of fish.
                    if (roll < 0.35f) { Spawn(Kind.Chimney, x); FishArc(x); }
                    else if (roll < 0.6f) Spawn(Kind.Antenna, x);
                    else if (roll < 0.8f) FishRow(x, 5, 0.9f);
                    else if (roll < 0.9f) Spawn(Kind.Clothesline, x);
                    else { Spawn(Kind.Chimney, x); Spawn(Kind.Antenna, x + 7.5f); }
                    break;
                case 1: // Shopping district: robot vacuums from the stores, BIP's billboards, boxes to grab.
                    if (roll < 0.28f) Spawn(Kind.Vacuum, x);
                    else if (roll < 0.45f) { Spawn(Kind.Box, x); FishRow(x + 2f, 4, 0.9f); }
                    else if (roll < 0.62f) { Spawn(Kind.Vacuum, x); FishRow(x + 1f, 3, 2.4f); }
                    else if (roll < 0.8f) { Spawn(Kind.Chimney, x); FishArc(x); }
                    else Spawn(Kind.Clothesline, x);
                    if (billboardArt != null && UnityEngine.Random.value < (_kind ? 0.2f : 0.5f)) Spawn(Kind.Billboard, x + 4f, 0.2f);
                    break;
                case 2: // Abandoned buildings: printers firing paper and clotheslines. Two ways past: over or under.
                    if (roll < 0.3f) Spawn(Kind.Printer, x);
                    else if (roll < 0.5f) Spawn(Kind.Clothesline, x);
                    else if (roll < 0.68f) { Spawn(Kind.Antenna, x); FishRow(x - 1.5f, 6, 2.9f); } // high route: jump early for the fish
                    else if (roll < 0.84f) { Spawn(Kind.Chimney, x); Spawn(Kind.Clothesline, x + 8f); }
                    else { Spawn(Kind.Box, x); FishArc(x + 3f); }
                    break;
                case 3: // Skyscrapers: drone squadrons at different heights, announced at the edge of the screen.
                    if (roll < 0.3f) { Spawn(Kind.Drone, x, 2.2f); Spawn(Kind.Drone, x + 3.2f, 2.2f); }
                    else if (roll < 0.5f) { Spawn(Kind.Drone, x, 2.2f); Spawn(Kind.Chimney, x + 7f); }
                    else if (roll < 0.66f) { Spawn(Kind.Vacuum, x); Spawn(Kind.Drone, x + 8f, 2.2f); }
                    else if (roll < 0.82f) { Spawn(Kind.Antenna, x); FishArc(x); }
                    else Spawn(Kind.Clothesline, x);
                    break;
                default: // The tower: everything at once, fastest. Fewer fish, more danger.
                    if (roll < 0.2f) Spawn(Kind.Printer, x);
                    else if (roll < 0.38f) { Spawn(Kind.Drone, x, 2.2f); Spawn(Kind.Vacuum, x + 9f); }
                    else if (roll < 0.52f) Spawn(Kind.Clothesline, x);
                    else if (roll < 0.66f) { Spawn(Kind.Chimney, x); Spawn(Kind.Drone, x + 6.5f, 2.2f); }
                    else if (roll < 0.8f) Spawn(Kind.Vacuum, x);
                    else if (roll < 0.88f) { Spawn(Kind.Box, x); FishRow(x + 2f, 3, 0.9f); }
                    else Spawn(Kind.Antenna, x);
                    if (!_kind && billboardArt != null && UnityEngine.Random.value < 0.3f) Spawn(Kind.Billboard, x + 4f, 0.2f);
                    break;
            }
        }

        // What BIP (or the evil BIP) says when a region begins; on the friendly route BIP also throws a shield box.
        void RegionIntro(int region)
        {
            if (_kind)
            {
                string[] lines =
                {
                    "", "Centro comercial: aspiradores-robô das lojas! PULA eles!",
                    "Prédios abandonados: impressoras e varais. Por cima OU por baixo!",
                    "Arranha-céus: esquadrões de drones! Eu aviso quando vier.",
                    "A torre! Tudo de uma vez. Toma um escudo, eu confio em você!",
                };
                if (region > 0 && region < lines.Length) _bipTalk.Say(lines[region], 2.6f);
                if (region >= 2)
                {
                    float x = _cam.orthographicSize * _cam.aspect + 2f;
                    Spawn(Kind.Box, x);
                    Toast("O BIP jogou uma caixa-escudo pra você!", Palette.Success, 1.8f);
                }
            }
            else
            {
                string[] taunts =
                {
                    "", "Gostou das minhas propagandas? Elas falam de você.",
                    "Aqui ninguém vai te ouvir gritar. Ironia, né?",
                    "Meus drones aprenderam a voar em esquadrão. Com você.",
                    "Bem-vindo à minha torre, gatinho.",
                };
                if (region > 0 && region < taunts.Length) Toast("BIP: " + taunts[region], Palette.Live, 2.4f);
            }
        }

        // ---------------- Warnings before flying hazards ----------------

        readonly Dictionary<Thing, SpriteRenderer> _warnings = new Dictionary<Thing, SpriteRenderer>();

        // A blinking red "!" at the right edge, at the hazard's height, until it enters the screen.
        void UpdateWarnings()
        {
            float edge = _cam.orthographicSize * _cam.aspect;
            foreach (var th in _things)
            {
                if (th.t == null || th.done || (th.kind != Kind.Drone && th.kind != Kind.Vacuum)) continue;
                bool off = th.t.position.x > edge - 0.2f && th.t.position.x < edge + 12f;
                _warnings.TryGetValue(th, out var w);
                if (off && w == null)
                {
                    w = SpriteFactory.ShapeAt("Warning", null, 0.7f, 0.7f, 0.35f, Palette.Live, Vector2.zero, 40, 0f, Palette.Paper, 0.06f);
                    var ex = SpriteFactory.ShapeAt("Mark", w.transform, 0.12f, 0.34f, 0.05f, Palette.Paper, new Vector2(0f, 0.06f), 41, 0f, Palette.Paper, 0f);
                    SpriteFactory.ShapeAt("Dot", w.transform, 0.12f, 0.12f, 0.06f, Palette.Paper, new Vector2(0f, -0.2f), 41, 0f, Palette.Paper, 0f);
                    _warnings[th] = w;
                    Sfx.Play("tap", 0.2f);
                }
                if (w == null) continue;
                if (!off) { Destroy(w.gameObject); _warnings.Remove(th); continue; }
                float y = th.kind == Kind.Drone ? th.t.position.y : _ground + 0.6f;
                w.transform.position = new Vector3(edge - 0.7f, y, 0f);
                w.enabled = Mathf.Repeat(Time.time * 6f, 1f) < 0.6f;
            }
            // Drop warnings of things that are gone.
            var gone = new List<Thing>();
            foreach (var kv in _warnings) if (kv.Key.t == null || kv.Key.done) gone.Add(kv.Key);
            foreach (var g in gone) { if (_warnings[g] != null) Destroy(_warnings[g].gameObject); _warnings.Remove(g); }
        }
    }
}
