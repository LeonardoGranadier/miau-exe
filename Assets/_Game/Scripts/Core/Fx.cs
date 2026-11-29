using UnityEngine;

namespace ElGato
{
    // Small particle effects built from glow sprites (no particle system assets needed).
    public static class Fx
    {
        // Dust puff (landing, slams): soft blobs that spread sideways and fade.
        public static void Puff(Vector2 pos, Color color, int count = 8, float size = 0.5f, int order = 35)
        {
            for (int i = 0; i < count; i++)
            {
                var sr = SpriteFactory.GlowAt("Puff", null, pos, size, color, order);
                var tr = sr.transform;
                float dir = (i % 2 == 0 ? 1f : -1f) * Random.Range(0.6f, 1.6f);
                float up = Random.Range(0.1f, 0.6f);
                var start = pos;
                float life = Random.Range(0.35f, 0.6f);
                Tween.Run(life, t =>
                {
                    if (tr == null) return;
                    float e = Tween.OutCubic(t);
                    tr.position = start + new Vector2(dir * e, up * e);
                    float s = size * (1f + e * 1.2f);
                    tr.localScale = new Vector3(s, s, 1f);
                    sr.color = Palette.WithAlpha(color, color.a * (1f - t));
                }, () => { if (tr != null) Object.Destroy(tr.gameObject); });
            }
        }

        // Sparkles (pickups, wins): bright dots that burst outward.
        public static void Sparkle(Vector2 pos, Color color, int count = 10, float radius = 1.2f, int order = 36)
        {
            for (int i = 0; i < count; i++)
            {
                var sr = SpriteFactory.GlowAt("Spark", null, pos, 0.35f, color, order);
                var tr = sr.transform;
                float ang = i / (float)count * Mathf.PI * 2f + Random.Range(-0.2f, 0.2f);
                var dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * Random.Range(0.6f, 1f) * radius;
                var start = pos;
                Tween.Run(Random.Range(0.35f, 0.55f), t =>
                {
                    if (tr == null) return;
                    tr.position = start + dir * Tween.OutCubic(t);
                    float s = 0.35f * (1f - t * 0.7f);
                    tr.localScale = new Vector3(s, s, 1f);
                    sr.color = Palette.WithAlpha(color, 1f - t);
                }, () => { if (tr != null) Object.Destroy(tr.gameObject); });
            }
        }

        // Electric sparks (boss hits): fast, jittery, red-white.
        public static void Sparks(Vector2 pos, int count = 14)
        {
            Sparkle(pos, Palette.Live, count, 2.2f, 40);
            Sparkle(pos, Palette.Paper, count / 2, 1.4f, 41);
        }
    }

    public static class Shadow
    {
        // Soft contact shadow at the feet. Parent it to the character root (not the animated visual).
        public static SpriteRenderer Add(Transform parent, float width, int order, Vector2? local = null)
        {
            var sr = SpriteFactory.GlowAt("Shadow", parent, local ?? new Vector2(0f, 0.03f), 1f, Palette.WithAlpha(Palette.Ink, 0.55f), order);
            sr.transform.localScale = new Vector3(width, width * 0.22f, 1f);
            return sr;
        }
    }

    // Environment life: a light that pulses (monitors, LEDs, neon) and sometimes flickers.
    public class Pulse : MonoBehaviour
    {
        public float speed = 1.5f, depth = 0.35f, flicker;
        SpriteRenderer _sr;
        float _base, _phase;

        public static Pulse On(SpriteRenderer sr, float speed = 1.5f, float depth = 0.35f, float flicker = 0f)
        {
            if (sr == null) return null;
            var p = sr.gameObject.AddComponent<Pulse>();
            p.speed = speed; p.depth = depth; p.flicker = flicker;
            return p;
        }

        void Start()
        {
            _sr = GetComponent<SpriteRenderer>();
            _base = _sr != null ? _sr.color.a : 1f;
            _phase = Random.Range(0f, 6f);
        }

        void Update()
        {
            if (_sr == null) return;
            float k = 1f - depth * (0.5f + 0.5f * Mathf.Sin(Time.time * speed + _phase));
            if (flicker > 0f && !GameSave.ReduceEffects && Mathf.PerlinNoise(Time.time * 7f, _phase) > 1f - flicker) k *= 0.35f;
            var c = _sr.color;
            c.a = _base * k;
            _sr.color = c;
        }
    }

    // Idle life for sprites that would otherwise stand perfectly still: breathe and bob gently.
    public class Breathe : MonoBehaviour
    {
        public float amount = 0.015f, speed = 2.2f, bob;
        Vector3 _scale, _pos;
        float _offset;

        public static Breathe On(Transform t, float amount = 0.015f, float speed = 2.2f, float bob = 0f)
        {
            var b = t.gameObject.AddComponent<Breathe>();
            b.amount = amount;
            b.speed = speed;
            b.bob = bob;
            return b;
        }

        void Start()
        {
            _scale = transform.localScale;
            _pos = transform.localPosition;
            _offset = Random.value * 10f;
        }

        void Update()
        {
            float s = Mathf.Sin(Time.time * speed + _offset);
            transform.localScale = new Vector3(_scale.x * (1f - s * amount * 0.4f), _scale.y * (1f + s * amount), _scale.z);
            if (bob > 0f) transform.localPosition = _pos + new Vector3(0f, Mathf.Sin(Time.time * speed * 0.5f + _offset) * bob, 0f);
        }
    }
}
