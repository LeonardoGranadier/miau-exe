using System.Collections.Generic;
using UnityEngine;

namespace ElGato
{
    // Placeholder art generated in code: rounded shapes with baked ink outlines.
    // Swap these for drawn sprites later without touching gameplay code.
    public static class SpriteFactory
    {
        public const int PPU = 100;
        public static Material SpriteMaterial;

        static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
        static Sprite _solid, _glow;

        // A 1x1 unit white square; tint with SpriteRenderer.color and scale freely.
        public static Sprite Solid
        {
            get
            {
                if (_solid != null) return _solid;
                var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Solid" };
                var px = new Color32[16];
                for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
                tex.SetPixels32(px);
                tex.Apply(false, true);
                _solid = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4, 0, SpriteMeshType.FullRect);
                return _solid;
            }
        }

        // Soft radial glow, 1 unit wide, white (tint it).
        public static Sprite Glow
        {
            get
            {
                if (_glow != null) return _glow;
                const int s = 128;
                var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Glow" };
                var px = new Color32[s * s];
                for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float dx = (x + 0.5f) / s * 2f - 1f, dy = (y + 0.5f) / s * 2f - 1f;
                    float d = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                    float a = (1f - d) * (1f - d);
                    px[y * s + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
                tex.SetPixels32(px);
                tex.Apply(false, true);
                _glow = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s, 0, SpriteMeshType.FullRect);
                return _glow;
            }
        }

        // Rounded rectangle with colors baked in. Sizes are in world units.
        public static Sprite Shape(float wUnits, float hUnits, float radiusUnits, Color fill, Color outline,
            float outlineUnits = 0.05f, Vector2? pivot = null)
        {
            int w = Mathf.Max(2, Mathf.RoundToInt(wUnits * PPU));
            int h = Mathf.Max(2, Mathf.RoundToInt(hUnits * PPU));
            float r = Mathf.Min(radiusUnits * PPU, Mathf.Min(w, h) * 0.5f);
            float b = outlineUnits * PPU;
            var pv = pivot ?? new Vector2(0.5f, 0.5f);
            string key = $"{w}x{h}r{r:0.#}f{ColorUtility.ToHtmlStringRGBA(fill)}o{ColorUtility.ToHtmlStringRGBA(outline)}b{b:0.#}p{pv.x:0.##},{pv.y:0.##}";
            if (Cache.TryGetValue(key, out var cached)) return cached;

            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = key };
            tex.SetPixels32(Rasterize(w, h, r, fill, outline, b));
            tex.Apply(false, true);
            var sprite = Sprite.Create(tex, new Rect(0, 0, w, h), pv, PPU, 0, SpriteMeshType.FullRect);
            Cache[key] = sprite;
            return sprite;
        }

        // White 9-sliced rounded panel for uGUI (tint with Image.color).
        public static Sprite UIRounded(int radius)
        {
            radius = Mathf.Max(radius, 4);
            string key = "ui" + radius;
            if (Cache.TryGetValue(key, out var cached)) return cached;
            int size = radius * 2 + 4;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = key };
            tex.SetPixels32(Rasterize(size, size, radius, Palette.White, Palette.UiOutline, 3f));
            tex.Apply(false, true);
            float border = radius + 2;
            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100, 0,
                SpriteMeshType.FullRect, new Vector4(border, border, border, border));
            Cache[key] = sprite;
            return sprite;
        }

        static Color32[] Rasterize(int w, int h, float r, Color fill, Color outline, float border)
        {
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float d = SdRoundRect(x + 0.5f, y + 0.5f, w, h, r);
                float a = Mathf.Clamp01(0.5f - d);
                if (a <= 0f)
                {
                    px[y * w + x] = new Color32(0, 0, 0, 0);
                    continue;
                }
                float t = border > 0f ? Mathf.Clamp01(d + border + 0.5f) : 0f;
                var c = Color.Lerp(fill, outline, t);
                c.a *= a;
                px[y * w + x] = c;
            }
            return px;
        }

        static float SdRoundRect(float px, float py, float w, float h, float r)
        {
            float cx = Mathf.Abs(px - w * 0.5f) - (w * 0.5f - r);
            float cy = Mathf.Abs(py - h * 0.5f) - (h * 0.5f - r);
            float ox = Mathf.Max(cx, 0f), oy = Mathf.Max(cy, 0f);
            return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(cx, cy), 0f) - r;
        }

        // ---- Scene helpers ----

        public static SpriteRenderer Make(string name, Transform parent, Sprite sprite, Vector3 localPos, int order, Color? tint = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            if (SpriteMaterial != null) sr.sharedMaterial = SpriteMaterial;
            if (tint.HasValue) sr.color = tint.Value;
            return sr;
        }

        public static SpriteRenderer Rect(string name, Transform parent, Vector2 center, Vector2 size, Color color, int order)
        {
            var sr = Make(name, parent, Solid, center, order, color);
            sr.transform.localScale = new Vector3(size.x, size.y, 1f);
            return sr;
        }

        public static SpriteRenderer ShapeAt(string name, Transform parent, float w, float h, float radius, Color fill,
            Vector2 pos, int order, float rotation = 0f, Color? outline = null, float outlineWidth = 0.05f, Vector2? pivot = null)
        {
            var sprite = Shape(w, h, radius, fill, outline ?? Palette.Ink, outlineWidth, pivot);
            var sr = Make(name, parent, sprite, pos, order);
            if (rotation != 0f) sr.transform.localRotation = Quaternion.Euler(0, 0, rotation);
            return sr;
        }

        public static SpriteRenderer GlowAt(string name, Transform parent, Vector2 pos, float size, Color tint, int order)
        {
            var sr = Make(name, parent, Glow, pos, order, tint);
            sr.transform.localScale = new Vector3(size, size, 1f);
            return sr;
        }
    }
}
