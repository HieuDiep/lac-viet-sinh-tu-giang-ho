using UnityEngine;

namespace LacViet.Minimap
{
    /// <summary>Small anti-aliased UI sprites drawn in code (circle, ring, arrow), created once per run.</summary>
    public static class MinimapSprites
    {
        private static Sprite s_Circle, s_Ring, s_Arrow;

        public static Sprite Circle => s_Circle != null ? s_Circle : (s_Circle = Make("MinimapCircle", 128, (x, y) => Disc(x, y, 1f)));
        public static Sprite Ring => s_Ring != null ? s_Ring : (s_Ring = Make("MinimapRing", 128, (x, y) => Mathf.Min(Disc(x, y, 1f), 1f - Disc(x, y, 0.72f))));
        public static Sprite Arrow => s_Arrow != null ? s_Arrow : (s_Arrow = Make("MinimapArrow", 128, ArrowShape));

        /// <summary>Coverage of a disc of radius r (in -1..1 units) at (x, y), 1-pixel soft edge.</summary>
        private static float Disc(float x, float y, float r)
        {
            float d = Mathf.Sqrt(x * x + y * y);
            return Mathf.Clamp01((r - d) * 64f + 0.5f);
        }

        /// <summary>Arrow head pointing up (+y) with a notch cut out of its back.</summary>
        private static float ArrowShape(float x, float y)
        {
            float tri = Triangle(x, y, 0f, 0.95f, -0.75f, -0.8f, 0.75f, -0.8f);
            float notch = Triangle(x, y, 0f, -0.35f, -0.8f, -0.85f, 0.8f, -0.85f);
            return Mathf.Min(tri, 1f - notch);
        }

        /// <summary>Coverage of a counter-clockwise triangle.</summary>
        private static float Triangle(float x, float y, float ax, float ay, float bx, float by, float cx, float cy)
            => Mathf.Min(Edge(x, y, ax, ay, bx, by), Mathf.Min(Edge(x, y, bx, by, cx, cy), Edge(x, y, cx, cy, ax, ay)));

        /// <summary>Coverage of the half-plane left of a→b, soft over about one pixel.</summary>
        private static float Edge(float x, float y, float ax, float ay, float bx, float by)
        {
            float ex = bx - ax, ey = by - ay;
            float len = Mathf.Sqrt(ex * ex + ey * ey);
            float d = ((x - ax) * -ey + (y - ay) * ex) / len; // > 0 on the left
            return Mathf.Clamp01(d * 64f + 0.5f);
        }

        private delegate float Shape(float x, float y);

        private static Sprite Make(string name, int size, Shape shape)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave,
            };
            var px = new Color32[size * size];
            for (int j = 0; j < size; j++)
            for (int i = 0; i < size; i++)
            {
                float x = (i + 0.5f) / size * 2f - 1f, y = (j + 0.5f) / size * 2f - 1f;
                byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(shape(x, y)) * 255f);
                px[j * size + i] = new Color32(255, 255, 255, a);
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            sprite.name = name;
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }
    }
}
