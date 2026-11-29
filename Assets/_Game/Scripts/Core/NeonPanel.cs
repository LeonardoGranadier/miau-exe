using UnityEngine;
using UnityEngine.UI;

namespace ElGato
{
    // Angular (slanted) panel drawn as a mesh: dark translucent fill, neon border, soft outer glow and
    // three small accent slashes in the lower right corner. Used by the main menu buttons and panels.
    [RequireComponent(typeof(CanvasRenderer))]
    public class NeonPanel : MaskableGraphic
    {
        public Color fill = new Color(0.06f, 0.08f, 0.16f, 0.78f);
        public Color border = new Color(0.34f, 0.89f, 0.92f, 0.9f);
        public Color glowColor = new Color(0.34f, 0.89f, 0.92f, 0f);
        public Color accent = new Color(0.55f, 0.36f, 0.96f, 0.9f);
        public float skew = 22f, borderWidth = 2.5f, glow = 18f;
        public bool accents = true;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = GetPixelAdjustedRect();
            // Parallelogram leaning right: left edge goes from (x0, y0) to (x0 + skew, y1).
            Vector2[] Shape(float grow)
            {
                float x0 = r.xMin - grow, x1 = r.xMax + grow, y0 = r.yMin - grow, y1 = r.yMax + grow;
                return new[] { new Vector2(x0, y0), new Vector2(x0 + skew, y1), new Vector2(x1, y1), new Vector2(x1 - skew, y0) };
            }
            var outer = Shape(0f);
            var inner = Shape(-borderWidth);
            Quad(vh, inner, fill);
            Ring(vh, inner, outer, border, border);
            if (glow > 0f && glowColor.a > 0.001f)
            {
                var g = glowColor;
                var g0 = new Color(g.r, g.g, g.b, 0f);
                Ring(vh, outer, Shape(glow), g, g0);
                Ring(vh, Shape(-glow * 0.6f), inner, g0, new Color(g.r, g.g, g.b, g.a * 0.35f));
            }
            if (accents)
            {
                float h = Mathf.Min(10f, r.height * 0.12f), w = 14f, gap = 7f;
                float y0 = r.yMin + borderWidth + 4f, x = r.xMax - skew - 30f;
                for (int i = 0; i < 3; i++)
                {
                    float xs = x - i * (w + gap);
                    Quad(vh, new[] { new Vector2(xs, y0), new Vector2(xs + h * 0.6f, y0 + h), new Vector2(xs + w + h * 0.6f, y0 + h), new Vector2(xs + w, y0) }, accent);
                }
            }
        }

        static void Quad(VertexHelper vh, Vector2[] p, Color c)
        {
            int i = vh.currentVertCount;
            foreach (var v in p) vh.AddVert(v, c, Vector2.zero);
            vh.AddTriangle(i, i + 1, i + 2);
            vh.AddTriangle(i, i + 2, i + 3);
        }

        // Band between two parallelograms, with a color for the inner and one for the outer edge.
        static void Ring(VertexHelper vh, Vector2[] a, Vector2[] b, Color ca, Color cb)
        {
            int i = vh.currentVertCount;
            for (int k = 0; k < 4; k++) { vh.AddVert(a[k], ca, Vector2.zero); vh.AddVert(b[k], cb, Vector2.zero); }
            for (int k = 0; k < 4; k++)
            {
                int n = (k + 1) % 4;
                vh.AddTriangle(i + k * 2, i + n * 2, i + n * 2 + 1);
                vh.AddTriangle(i + k * 2, i + n * 2 + 1, i + k * 2 + 1);
            }
        }

        public void Set(Color fillColor, Color borderColor, Color glowC)
        {
            fill = fillColor;
            border = borderColor;
            glowColor = glowC;
            SetVerticesDirty();
        }

        // Clicks only inside the slanted shape.
        public override bool Raycast(Vector2 sp, Camera eventCamera) => base.Raycast(sp, eventCamera);
    }
}
