using System;
using System.Collections.Generic;
using UnityEngine;

namespace Bubble3D
{
    // Small effect textures painted in code: glow, beam, sparkle, ring. The screens are pictures in Resources/UI.
    public static class Art
    {
        static Color A(Color c, float a) { c.a = a; return c; }
        static readonly Color White = Color.white;
        static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();
        static Texture2D Make(string key, int w, int h, float scale, Action<Paint> draw)
        {
            Texture2D t; if (cache.TryGetValue(key, out t) && t != null) return t;
            var p = new Paint(w, h, scale); draw(p); t = p.ToTexture(); cache[key] = t; return t;
        }
        static float F(System.Random r) { return (float)r.NextDouble(); }
        static string N(float v) { return v.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture); }

        public static Texture2D Beam()
        {
            return Make("beam", 8, 64, 1f, p => { for (int y = 0; y < 64; y++) { float q = Mathf.Abs(y - 31.5f) / 32f, a = q < .45f ? 1 : q < .7f ? Mathf.Lerp(1, .5f, (q - .45f) / .25f) : Mathf.Lerp(.5f, 0, (q - .7f) / .3f); p.Rect(0, y, 8, 1, 0, A(White, a)); } });
        }
        public static Texture2D Sparkle()
        {
            return Make("sparkle", 96, 96, 1f, p => p.Glow(48, 48, 26, A(White, .8f)).Path("M48 2Q50 46 94 48Q50 50 48 94Q46 50 2 48Q46 46 48 2Z", White));
        }
        public static Texture2D RingTex()
        {
            return Make("ringtex", 128, 128, 1f, p => { for (int i = 0; i < 24; i++) { float r = 38 + i, a = Mathf.Sin((i + .5f) / 24 * Mathf.PI); var l = new List<Vector2>(); for (int k = 0; k <= 48; k++) l.Add(new Vector2(64 + r * Mathf.Cos(k * .1309f), 64 + r * Mathf.Sin(k * .1309f))); p.Stroke(l, 1.2f, A(White, a * a * .9f)); } });
        }
        public static Texture2D Dot() { return Make("dot", 64, 64, 1f, p => p.Glow(32, 32, 31, White)); }
    }
}
