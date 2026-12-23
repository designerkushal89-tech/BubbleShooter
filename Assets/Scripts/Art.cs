using System;
using System.Collections.Generic;
using UnityEngine;

namespace Bubble3D
{
    // All 2D art of the web version (scenery, mascot, map, wood, buttons, icons), painted in code.
    public static class Art
    {
        class Pal
        {
            public Color s0, s1, far, mid, g0, g1, sand, water; public Color[] lf, fl; public string deco, extra;
            public Pal(int a, int b, int f, int m, int g, int h, int[] l, int[] fw, int sd, int w, string d, string x)
            { s0 = C(a); s1 = C(b); far = C(f); mid = C(m); g0 = C(g); g1 = C(h); lf = Array.ConvertAll(l, C); fl = Array.ConvertAll(fw, C); sand = C(sd); water = C(w); deco = d; extra = x; }
        }
        static Color C(int h) { return ThemeData.Hex(h); }
        static Color A(Color c, float a) { c.a = a; return c; }
        static readonly Color White = Color.white;
        static readonly Pal[] P = {
            new Pal(0x58c8ff,0xd9f6ff,0x4f9fc4,0x2f9a7a,0x44cf9a,0x1f8a66,new[]{0x1f8f4f,0x2fbf6a,0x7be08a},new[]{0xff7aa8,0xffd23f,0xffffff},0xf3dca6,0x34c1f0,"round","falls"),
            new Pal(0x2f8a57,0xb7ecaa,0x2f7a4a,0x1f5f38,0x58b043,0x2b7a2c,new[]{0x1f7a35,0x3dbb4a,0x9be36b},new[]{0xff5c8a,0xffd23f,0xff9f43},0xdcbc7c,0x2fb5d8,"round","falls"),
            new Pal(0x05071a,0x2c3280,0x3a3f8f,0x232a66,0x3d42a8,0x191c4a,new[]{0x4a55d6,0x7b8cff,0xb8c3ff},new[]{0xffffff,0xffe27a,0x9be8ff},0x7479d0,0x6aa3ff,"crystal","stars"),
            new Pal(0x1a0714,0xb04545,0x5a1f35,0x3a1226,0x85304a,0x3a1226,new[]{0xe85d04,0xff9f1c,0xffd166},new[]{0xffd23f,0xff6b6b,0xffffff},0xe0a85f,0x3b4b8f,"round","lanterns"),
            new Pal(0xffcf8a,0xfff3d6,0xe0a35a,0xcf8a3c,0xecc074,0xc98a40,new[]{0x4f8a3a,0x7fb069,0xb5d99c},new[]{0xe2574c,0xffffff,0xffd23f},0xf8e6b4,0x38b6a8,"cactus","dunes"),
            new Pal(0x8fcbf2,0xeaf7ff,0xb0cfe6,0xd4e8f5,0xf6fcff,0xc4dff0,new[]{0x9ccbe6,0xcfe9f7,0xffffff},new[]{0x7fd1ff,0xffffff,0xc4a1ff},0xe9f2f8,0x6ec6ff,"pine","snow"),
            new Pal(0xffa8d6,0xfff0fa,0xf58fc4,0xe871b0,0xff9ecf,0xff6fb0,new[]{0x3fcf9e,0x7ef0c8,0xc9ffec},new[]{0xffffff,0xffe45e,0x56cbf9},0xffe3f1,0x8fe3ff,"lolli","clouds"),
            new Pal(0x240805,0xff6a2a,0x4a1a10,0x2e120c,0x4d2c1d,0x1f0f0a,new[]{0xc93a14,0xff7a2f,0xffb000},new[]{0xffd400,0xff3b1f,0xffffff},0x6e4a33,0xff6a1a,"crystal","lava"),
            new Pal(0x07060f,0x3a1a6a,0x2a1f5a,0x17122e,0x2a2056,0x120e2a,new[]{0x00c8d6,0xff2bd6,0xfff200},new[]{0x00f0ff,0xff2bd6,0x39ff14},0x3d3774,0x00c8ff,"crystal","city"),
            new Pal(0x62aaf5,0xfff6e0,0xa8c8f0,0xd8e6fa,0xffffff,0xd6e4fa,new[]{0xcfe0ff,0xffffff,0xf5d27a},new[]{0xffd966,0xffffff,0xff9fb8},0xfff1c9,0x9fd0ff,"puff","clouds"),
        };
        public static Color MapBottom(int ti) { return P[ti].g1; }

        static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();
        static Texture2D Make(string key, int w, int h, float scale, Action<Paint> draw)
        {
            Texture2D t; if (cache.TryGetValue(key, out t) && t != null) return t;
            var p = new Paint(w, h, scale); draw(p); t = p.ToTexture(); cache[key] = t; return t;
        }
        static float F(System.Random r) { return (float)r.NextDouble(); }
        static string N(float v) { return v.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture); }

        // ---------- mascot ----------
        static void DrawMascot(Paint p)
        {
            Color fur = C(0x9aa5b0), dark = C(0x353a42), mask = C(0x2e3238), pale = C(0xf4f6f8);
            const string tail = "M138 196C186 192 196 150 172 126";
            p.Stroke(tail, 30, C(0x8f99a4)).Stroke(tail, 30, dark, 9, 17).Circle(172, 126, 15, dark);
            p.Ellipse(82, 224, 22, 6, dark).Ellipse(118, 224, 22, 6, dark).Ellipse(100, 172, 54, 56, fur).Ellipse(100, 184, 35, 42, pale);
            p.Circle(56, 40, 19, C(0x6f7a85)).Circle(56, 42, 10, C(0xf6b8c4)).Circle(144, 40, 19, C(0x6f7a85)).Circle(144, 42, 10, C(0xf6b8c4));
            p.Ellipse(100, 80, 56, 47, pale).Path("M54 64C60 40 140 40 146 64C130 57 70 57 54 64Z", C(0x8f99a4));
            p.Ellipse(72, 80, 21, 16, mask, -20).Ellipse(128, 80, 21, 16, mask, 20);
            for (int k = 0; k < 2; k++)
            {
                float x = k == 0 ? 73 : 127, q = k == 0 ? 75 : 125;
                p.Circle(x, 80, 10, White).Circle(q, 83, 6.5f, C(0x6b3b1f)).Circle(q, 83, 3.4f, C(0x1d1208)).Circle(q + 2.5f, 80, 2.4f, White);
            }
            p.Ellipse(100, 98, 9, 6.5f, mask).Ellipse(97, 96, 3, 1.8f, A(White, .5f));
            p.Path("M88 106Q100 128 112 106Z", C(0x7a2434)).Path("M94 116Q100 123 106 116Q100 112 94 116Z", C(0xff8aa0));
            p.Stroke("M56 134C46 150 52 166 68 166", 22, fur).Stroke("M144 134C154 150 148 166 132 166", 22, fur);
            p.Ellipse(68, 162, 12, 11, mask).Ellipse(132, 162, 12, 11, mask);
        }
        public static Texture2D Mascot() { return Make("mascot", 340, 391, 1.7f, DrawMascot); }

        // ---------- background scenery (100 x 200 units) ----------
        static void Leaf(Paint p, float x, float y, float deg, float sc, Color col)
        {
            p.At(x, y, sc, deg).Path("M0 0C-10 -6 -9 -26 0 -34C9 -26 10 -6 0 0Z", col)
             .Path("M0 -1C-6 -8 -6 -22 0 -31Z", A(White, .2f)).Stroke("M0 -1V-28", 1.1f, new Color(0, 0, 0, .33f)).Reset();
        }
        static void Fan(Paint p, System.Random r, float x, float y, float deg, int n, float spread, float sc, Color[] cols)
        {
            for (int i = 0; i < n; i++) Leaf(p, x, y, deg + (i / (float)(n - 1) - .5f) * spread + (F(r) - .5f) * 14, sc * (.75f + F(r) * .5f), cols[i % cols.Length]);
        }
        static void Flower(Paint p, float x, float y, Color col, float s)
        {
            for (int i = 0; i < 5; i++) { float t = i * 72 * Mathf.Deg2Rad; p.Circle(x + Mathf.Cos(t) * 1.5f * s, y + Mathf.Sin(t) * 1.5f * s, 1.15f * s, col); }
            p.Circle(x, y, .85f * s, C(0xffd23f));
        }
        static void Puff(Paint p, float x, float y, float s)
        {
            var w = A(White, .92f); p.At(x, y, s).Path("M-11 5C-13 -3 -6 -7 -4 -5C-2 -11 7 -11 7 -4C12 -6 15 2 12 5Z", w).Reset();
        }
        public static Texture2D Scenery(int ti)
        {
            foreach (var k in new List<string>(cache.Keys)) if (k.StartsWith("bg") && k != "bg" + ti) { UnityEngine.Object.Destroy(cache[k]); cache.Remove(k); }
            return Make("bg" + ti, 512, 1024, 5.12f, p =>
            {
                var t = P[ti]; var r = new System.Random(7 + ti);
                if (ti == 0) { Beach(p, r); return; }
                if (ti == 1) { Forest(p, r); return; }
                if (ti == 3) { Fireworks(p, r); return; }
                p.Rect(0, 0, 100, 160, 0, t.s0, t.s1);
                switch (t.extra)
                {
                    case "stars": for (int i = 0; i < 70; i++) p.Circle(F(r) * 100, F(r) * 125, .15f + F(r) * .45f, A(White, .4f + F(r) * .6f)); break;
                    case "dunes": p.Glow(72, 38, 26, A(White, .7f)).Circle(72, 38, 10, C(0xfff6c9)); break;
                    case "clouds": Puff(p, 18, 46, 1.5f); Puff(p, 70, 62, 1.9f); Puff(p, 46, 98, 1.2f); Puff(p, 88, 30, 1.1f); break;
                    case "lanterns":
                        for (int i = 0; i < 8; i++)
                        {
                            float x = 8 + i * 12.5f + F(r) * 4, y = 34 + F(r) * 34;
                            p.Rect(x - .2f, 0, .4f, y, 0, C(0xffd9a0)).Glow(x, y + 3, 8, A(C(0xffd9a0), .6f)).Rect(x - 2.6f, y, 5.2f, 7, 2.2f, C(0xffa040), C(0xff6a10));
                        }
                        break;
                }
                p.Path("M0 118L14 92L26 108L42 80L58 106L72 88L88 110L100 96V142H0Z", t.far);
                switch (t.extra)
                {
                    case "falls":
                        p.Rect(26, 90, 6.5f, 36, 0, White, A(t.water, .8f)).Ellipse(29.2f, 127, 9, 2.6f, A(White, .55f)).Rect(75, 98, 5, 30, 0, White, A(t.water, .8f)).Ellipse(77.5f, 129, 7, 2, A(White, .55f)); break;
                    case "snow": p.Path("M14 92L9.6 100.5L12.5 98.5L14 101L16 98.8L18.6 101Z M42 80L36 91L39.5 88.8L42 92L44.8 88.5L48 91.5Z M72 88L67 97L70 95L72 98L74.5 95L77.5 97.5Z", White); break;
                    case "dunes": p.Path("M0 138C22 124 40 134 62 126C80 120 92 130 100 126V150H0Z", A(t.mid, .9f)); break;
                    case "lava":
                        p.Glow(43, 74, 18, A(C(0xffd0a0), .6f)).Path("M18 128L40 78L46 78L68 128Z", C(0x2a1410)).Ellipse(43, 78, 4, 1.3f, C(0xffb000)).Stroke("M43 79L40 100L44 112L38 128", 1.8f, C(0xff6a1a));
                        p.Circle(46, 66, 5, A(C(0x3a2018), .7f)).Circle(52, 58, 7, A(C(0x3a2018), .55f)); break;
                    case "city":
                        for (int i = 0; i < 15; i++)
                        {
                            float w = 4 + F(r) * 3.5f, h = 14 + F(r) * 34, x = i * 7 + F(r) * 2; var wc = new[] { C(0xffe27a), C(0x00f0ff), C(0xff2bd6) }[r.Next(3)];
                            p.Rect(x, 126 - h, w, h + 10, 0, t.far); for (int k = 0; k < h / 5 - 1; k++) p.Rect(x + 1, 128 - h + k * 5, 1.1f, 1.7f, 0, wc).Rect(x + w - 2.2f, 128 - h + k * 5, 1.1f, 1.7f, 0, wc);
                        }
                        break;
                }
                p.Path("M0 134C20 118 34 128 50 121C70 113 86 128 100 119V165H0Z", t.mid);
                p.Path("M0 152C25 144 40 152 60 147C80 142 90 149 100 145V200H0Z", t.g0, t.g1).Ellipse(50, 172, 25, 5.5f, A(t.sand, .85f));
                Fan(p, r, -3, 46, 78, 6, 70, .62f, t.lf); Fan(p, r, -3, 92, 96, 7, 80, .72f, t.lf); Fan(p, r, -3, 138, 104, 7, 70, .8f, t.lf);
                Fan(p, r, 103, 52, -78, 6, 70, .62f, t.lf); Fan(p, r, 103, 100, -96, 7, 80, .72f, t.lf); Fan(p, r, 103, 146, -104, 7, 70, .8f, t.lf);
                Fan(p, r, 6, 208, 20, 7, 90, 1.05f, t.lf); Fan(p, r, 94, 208, -20, 7, 90, 1.05f, t.lf);
                float[] fl = { 6, 182, 0, 14, 190, 1, 24, 197, 2, 80, 189, 1, 90, 181, 0, 94, 195, 2, 70, 199, 0 };
                for (int i = 0; i < fl.Length; i += 3) Flower(p, fl[i], fl[i + 1], t.fl[(int)fl[i + 2]], 1.3f);
            });
        }

        static void Cloud(Paint p, System.Random r, float x, float y, float s, Color c)
        { for (int i = 0; i < 9; i++) { float a = i / 8f * 2 - 1; p.Circle(x + a * 15 * s, y - (1 - a * a) * 7 * s * (.6f + F(r) * .6f), (3.5f + 3.5f * (1 - a * a)) * s, c); } p.Rect(x - 18 * s, y - 2 * s, 36 * s, 7 * s, 3.5f * s, c); }
        static void Beach(Paint p, System.Random r)
        {
            p.Rect(0, 0, 100, 122, 0, C(0x1c4fd0), C(0x8fd4ff));
            Cloud(p, r, 8, 78, 1.3f, C(0x6fb4f4)); Cloud(p, r, 4, 88, 1.1f, C(0x9ad0fb)); Cloud(p, r, 95, 92, 1.2f, C(0x7fc0f8)); Cloud(p, r, 98, 102, .9f, C(0xaadcff)); Cloud(p, r, 40, 104, .5f, C(0xb4e2ff));
            p.Path("M-2 121C6 112 14 116 20 118C26 119 28 121 30 122Z", C(0x86b48c)).Path("M76 122C84 114 92 112 102 116V122Z", C(0x86b48c));
            p.Rect(0, 121, 100, 42, 0, C(0x1f78d8), C(0x35c4dc)); var foam = A(White, .75f);
            for (int i = 0; i < 26; i++) { float x = F(r) * 100, y = 124 + F(r) * 20, w = 3 + F(r) * 9; p.Rect(x, y, w, .45f, .2f, A(White, .28f)); }
            p.Path("M0 152C20 146 34 158 54 152C74 146 86 156 100 150V200H0Z", C(0x7fdcc8)).Path("M0 157C20 152 36 163 56 157C76 152 88 161 100 155V200H0Z", C(0xe6d79a), C(0xc9a95c));
            p.Stroke("M0 151C20 145 34 157 54 151C74 145 86 155 100 149", 1.6f, foam).Stroke("M0 156.5C20 151.5 36 162.5 56 156.5C76 151.5 88 160.5 100 154.5", 1.2f, foam);
            for (int i = 0; i < 7; i++) { float x = i * 15 + F(r) * 6; p.Stroke("M" + N(x) + " 146Q" + N(x + 5) + " " + N(141 + F(r) * 3) + " " + N(x + 11) + " 147", .8f, A(White, .55f)); }
            p.Ellipse(91, 168, 12, 2.6f, new Color(0, 0, 0, .15f)).Path("M80 167C79 155 84 146 91 145C99 145 104 156 103 168Z", C(0x9cc7a4), C(0x5f8f7c)).Path("M83 164C83 156 86 150 90 149C87 154 86 160 87 165Z", A(White, .25f));
            p.Ellipse(10, 188, 6, 1.4f, new Color(0, 0, 0, .15f)); for (int i = 0; i < 5; i++) { p.At(9, 183, 1, i * 72 + 12).Path("M-2 0C-1.6 -4 -.8 -7 0 -7.4C.8 -7 1.6 -4 2 0Z", C(0xff7d5e)); } p.Reset().Circle(9, 183, 2.2f, C(0xff9a78));
            for (int i = 0; i < 26; i++) p.Ellipse(F(r) * 100, 166 + F(r) * 34, .5f + F(r) * .9f, .3f + F(r) * .3f, new Color(.5f, .35f, .1f, .3f));
            p.Ellipse(86, 190, 5, 2.6f, C(0x9fae8a), C(0x74826a)).Ellipse(20, 172, 3, 1.6f, C(0xa6b592), C(0x7d8b70));
        }
        static void Curl(Paint p, float x, float y, float s, float dir, Color c)
        { var l = new List<Vector2> { new Vector2(x, 165) }; for (int i = 0; i <= 26; i++) { float k = i / 26f, a = -k * 9.5f, q = 9 * s * (1 - k * .82f); l.Add(new Vector2(x + dir * (9 * s - Mathf.Cos(a) * q), y + Mathf.Sin(a) * q)); } p.Stroke(l, 1.7f * s, c); }
        static void Forest(Paint p, System.Random r)
        {
            p.Rect(0, 0, 100, 112, 0, C(0x04203c), C(0x0c86d0)).Rect(0, 111, 100, 30, 0, C(0x0c88d2), C(0x18d0c4));
            var far = A(C(0x0a66b0), .55f); for (int i = 0; i < 9; i++) { float x = F(r) * 100, w = 3 + F(r) * 5; p.Path("M" + N(x) + " 0H" + N(x + w) + "L" + N(x + w + 2) + " 138H" + N(x - 2) + "Z", far); }
            for (int i = 0; i < 12; i++) Leaf(p, F(r) * 100, 25 + F(r) * 70, F(r) * 360, .5f + F(r) * .4f, A(C(0x1392d8), .3f));
            for (int i = 0; i < 9; i++) { float x = 4 + F(r) * 92, y = 50 + F(r) * 60; p.Glow(x, y, 7 + F(r) * 5, A(C(0x35f0ff), .65f)).Circle(x, y, 1.5f, C(0xaef8ff)); }
            p.Path("M0 137C25 130 60 130 100 137V165H0Z", C(0x1fd8b8), C(0x0a5f7a)).Path("M0 150C30 144 70 146 100 151V200H0Z", C(0x0b4a60), C(0x071c30));
            Curl(p, 14, 112, 1.2f, 1, C(0x0a5b86)); Curl(p, 6, 100, 1f, 1, C(0x0b6a96)); Curl(p, 88, 120, .9f, -1, C(0x0a5b86));
            float[] cr = { 4, 152, 1, 13, 156, .8f, 21, 158, .62f, 96, 156, .7f };
            for (int i = 0; i < cr.Length; i += 3) p.At(cr[i], cr[i + 1], cr[i + 2]).Path("M-7 4L-6 -28L0 -35L7 -29L8 4Z", C(0x1c5468), C(0x0a2436)).Path("M0 -35L7 -29L8 4H1Z", C(0x0c3448), C(0x061826)).Path("M-6 -28L0 -35L1 -24L-4 -20Z", A(White, .18f)).Reset();
            Fan(p, r, 101, 165, -28, 5, 80, .95f, new[] { C(0x0b3c50), C(0x0e4c60), C(0x0a3044) });
            for (int i = 0; i < 40; i++) p.Glow(F(r) * 100, 60 + F(r) * 110, .7f + F(r) * 1.4f, A(C(0x8dfff0), .9f));
        }
        static void Burst(Paint p, System.Random r, float x, float y, float s, Color c)
        {
            p.Glow(x, y, 15 * s, A(c, .55f)); for (int i = 0; i < 34; i++) { float a = i / 34f * 6.283f + F(r) * .12f, q0 = (3 + F(r) * 2) * s, q1 = (9 + F(r) * 7) * s; float cx = Mathf.Cos(a), cy = Mathf.Sin(a); p.Stroke(new List<Vector2> { new Vector2(x + cx * q0, y + cy * q0), new Vector2(x + cx * q1, y + cy * q1) }, .5f * s, i % 3 == 0 ? White : c).Circle(x + cx * q1, y + cy * q1, .5f * s, White); }
            p.Glow(x, y, 5 * s, White);
        }
        static void Fireworks(Paint p, System.Random r)
        {
            p.Rect(0, 0, 100, 200, 0, C(0x0a0c34), C(0x2468ac)); for (int i = 0; i < 70; i++) p.Circle(F(r) * 100, F(r) * 140, .15f + F(r) * .35f, A(White, .4f + F(r) * .6f));
            Burst(p, r, 20, 106, .95f, C(0xff8a5a)); Burst(p, r, 84, 94, 1.25f, C(0xf08cff)); Burst(p, r, 62, 128, .6f, C(0xffd866)); Burst(p, r, 40, 70, .7f, C(0x6fe0ff));
            foreach (float x in new[] { 24f, 76f, 91f }) for (int i = 0; i < 16; i++) p.Glow(x + i * .25f, 128 + x * .15f + i * 1.3f, 1.7f - i * .08f, A(C(0xffe9a8), .9f - i * .05f));
            for (int i = 0; i < 7; i++) Cloud(p, r, i * 17, 184 + F(r) * 10, 1.2f + F(r) * .4f, C(i % 2 == 0 ? 0x4a86bc : 0x5f9aca)); for (int i = 0; i < 6; i++) Cloud(p, r, i * 20, 199, 1.4f, C(0x86b6da));
            for (int i = 0; i < 12; i++) { float x = 4 + i * 8.4f; p.Glow(x, 176, 4, A(C(0xffb040), .8f)).Path("M" + N(x - 2.2f) + " 177Q" + N(x) + " 181 " + N(x + 2.2f) + " 177Z", C(0xc65a20)).Ellipse(x, 175.4f, .6f, 1.5f, C(0xfff2a0)); }
        }

        // ---------- level map region (420 x 1760 units, 20 levels) ----------
        public const float MW = 420, RH = 1760;
        public static Vector2 NodeXY(int k) { return new Vector2(210 + 117.6f * Mathf.Sin(2 * Mathf.PI * 2.5f * k / 19f), RH - 110 - k * 79.5f); }
        static List<Vector2> Smooth(List<Vector2> p)
        {
            var o = new List<Vector2>();
            for (int i = 0; i < p.Count - 1; i++)
            {
                Vector2 a = p[Mathf.Max(0, i - 1)], b = p[i], c = p[i + 1], d = p[Mathf.Min(p.Count - 1, i + 2)];
                for (int k = 0; k < 8; k++)
                {
                    float t = k / 8f, t2 = t * t, t3 = t2 * t;
                    o.Add(0.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t2 + (3 * b - a - 3 * c + d) * t3));
                }
            }
            o.Add(p[p.Count - 1]); return o;
        }
        static bool Near(float x, float y, List<Vector2> l, float d) { foreach (var q in l) if ((q.x - x) * (q.x - x) + (q.y - y) * (q.y - y) < d * d) return true; return false; }

        public static Texture2D MapRegion(int ti)
        {
            // keep only neighbouring regions in memory
            foreach (var k in new List<string>(cache.Keys)) if (k.StartsWith("map") && Mathf.Abs(int.Parse(k.Substring(3)) - ti) > 1) { UnityEngine.Object.Destroy(cache[k]); cache.Remove(k); }
            return Make("map" + ti, 420, 1760, 1f, p =>
            {
                var t = P[ti]; var r = new System.Random(500 + ti * 31);
                p.Rect(0, 0, MW, RH, 0, t.g0, t.g1);
                for (int i = 0; i < 9; i++) p.Glow(F(r) * MW, F(r) * RH, 90 + F(r) * 110, A(White, .3f));
                var rv = new List<Vector2>(); for (float y = RH + 20; y >= -20; y -= 40) rv.Add(new Vector2(Mathf.Clamp(210 + 150 * Mathf.Sin(y / 210 + ti * 1.3f), 30, 390), y));
                var nd = new List<Vector2> { new Vector2(210, RH + 30) }; for (int k = 0; k < 20; k++) nd.Add(NodeXY(k)); nd.Add(new Vector2(210, -30));
                var rs = Smooth(rv); var ps = Smooth(nd);
                p.Stroke(rs, 86, A(White, .4f)).Stroke(rs, 76, t.water).Stroke(rs, 3, A(White, .5f), 14, 40);
                var edge = t.sand * .74f; edge.a = 1;
                p.At(0, 5).Stroke(ps, 66, new Color(0, 0, 0, .25f)).Reset().Stroke(ps, 60, edge).Stroke(ps, 52, t.sand).Stroke(ps, 3, A(White, .5f), 3, 12);
                var items = new List<Vector3>(); var taken = new List<Vector2>();
                for (int i = 0; i < 90 && items.Count < 30; i++)
                {
                    float x = 14 + F(r) * 392, y = 70 + F(r) * (RH - 100), q = F(r); bool tree = q < .52f;
                    if (Near(x, y, ps, tree ? 62 : 46) || Near(x, y, rs, tree ? 58 : 40) || Near(x, y, taken, 34)) continue;
                    items.Add(new Vector3(x, y, q)); taken.Add(new Vector2(x, y));
                }
                items.Sort((a, b) => a.y.CompareTo(b.y));
                foreach (var it in items) Decor(p, t, r, it.x, it.y, it.z);
            });
        }
        static void Decor(Paint p, Pal t, System.Random r, float x, float y, float q)
        {
            if (q >= .52f && q < .72f) { for (int i = 0; i < 4; i++) Flower(p, x - 16 + i * 11, y + F(r) * 10 - 5, t.fl[r.Next(3)], 4); return; }
            p.At(x, y).Ellipse(0, 2, 22, 6, new Color(0, 0, 0, .2f));
            if (q >= .88f) p.Circle(-10, -8, 12, t.lf[0]).Circle(9, -9, 13, t.lf[1]).Circle(0, -17, 11, A(t.lf[2], .9f));
            else if (q >= .72f) p.Path("M-18 2L-12 -14L2 -20L16 -10L20 2Z", C(0x8f969e)).Path("M-12 -14L2 -20L4 -8L-8 -4Z", C(0xc3c9d0));
            else switch (t.deco)
                {
                    case "pine": p.Rect(-4, -22, 8, 24, 3, C(0x7a4a22)).Path("M-27 -14L27 -14L0 -54Z", C(0x3f7fa8)).Path("M-21 -36L21 -36L0 -74Z", C(0x5b9cc4)).Path("M-8 -60L8 -60L0 -74Z", White); break;
                    case "cactus": { var g = C(0x4f9a52); p.Rect(-8, -54, 16, 56, 8, g).Rect(-24, -34, 18, 9, 4, g).Rect(-24, -46, 9, 20, 4, g).Rect(6, -28, 18, 9, 4, g).Rect(15, -40, 9, 20, 4, g).Rect(-4, -48, 3, 42, 1.5f, A(C(0x8fd69a), .6f)); break; }
                    case "lolli": { var c = C(new[] { 0xff4f81, 0xffb42e, 0x56cbf9, 0xb388eb }[r.Next(4)]); p.Rect(-2.5f, -34, 5, 36, 2, White).Circle(0, -48, 19, c).Circle(0, -48, 14, White).Circle(0, -48, 10, c).Circle(0, -48, 6, White).Circle(0, -48, 3, c); break; }
                    case "crystal": p.Path("M-16 2L-10 -34L-3 2Z", t.lf[0]).Path("M-6 2L2 -56L12 2Z", t.lf[1]).Path("M6 2L16 -30L22 2Z", t.lf[2]).Path("M2 -56L6 -20L12 2L2 2Z", A(White, .22f)); break;
                    case "puff": p.Circle(-12, -8, 11, White).Circle(2, -16, 14, White).Circle(15, -8, 11, White).Rect(-24, -8, 50, 10, 5, White).Ellipse(0, -4, 20, 3, A(C(0xcfe0ff), .6f)); break;
                    default: p.Rect(-4, -22, 8, 24, 3, C(0x7a4a22)).Circle(0, -36, 23, t.lf[1]).Circle(-15, -27, 16, t.lf[0]).Circle(16, -28, 16, t.lf[0]).Circle(-6, -44, 10, A(t.lf[2], .75f)); break;
                }
            p.Reset();
        }

        // ---------- wood, buttons (nine-slice, 2 px per unit) ----------
        static void Planks(Paint p, float x, float y, float w, float h)
        {
            for (float yy = y + 4; yy < y + h - 2; yy += 7) p.Rect(x, yy, w, 1.6f, 0, new Color(1, 1, 1, .07f));
        }
        public static Texture2D WoodBar()
        {
            return Make("wbar", 256, 128, 1f, p => { p.Rect(0, 0, 256, 128, 0, C(0xc1904f), C(0x7a4d28)); Planks(p, 0, 0, 256, 128); for (int x = 52; x < 256; x += 54) p.Rect(x, 0, 2, 128, 0, new Color(0, 0, 0, .2f)); });
        }
        public static Texture2D WoodCard()
        {
            return Make("wcard", 160, 160, 2f, p => { p.Rect(0, 4, 80, 76, 24, C(0x3a210f)).Rect(0, 0, 80, 75, 24, C(0x4a2c14)).Rect(4, 4, 72, 67, 20, C(0xe1b26f)).Rect(7, 7, 66, 61, 17, C(0xb98849), C(0x7a4d28)); });
        }
        public static Texture2D Button(string key, int c1, int c2, int c3)
        {
            return Make("b_" + key, 160, 160, 2f, p =>
            {
                p.Rect(0, 5, 80, 75, 20, C(c3)).Rect(0, 0, 80, 74, 20, A(White, 1)).Rect(3, 3, 74, 68, 17, C(c1), C(c2));
                p.Rect(9, 6, 62, 14, 9, A(White, .55f), A(White, .1f));
            });
        }
        public static Texture2D Node(string key, int hi, int c, int lo)
        {
            return Make("n_" + key, 144, 144, 2f, p =>
            {
                p.Ellipse(36, 41, 33, 28, new Color(0, 0, 0, .25f)).Ellipse(36, 37, 33, 28, C(lo)).Ellipse(36, 30, 33, 28, Color.Lerp(C(hi), White, .4f)).Ellipse(36, 30, 30, 25, C(hi), C(c));
                p.Ellipse(26, 15, 13, 5, A(White, .65f), -12);
            });
        }
        public static Texture2D Ribbon()
        {
            return Make("ribbon", 600, 120, 2f, p => p.At(0, 4).Path("M0 0H300L284 27L300 54H0L16 27Z", new Color(0, 0, 0, .35f)).Reset().Path("M0 0H300L284 27L300 54H0L16 27Z", C(0x78cbff), C(0x2a7fe0)).Rect(18, 4, 264, 3, 1.5f, A(White, .5f)));
        }
        public static Texture2D Pill() { return Make("pill", 80, 80, 2f, p => p.Rect(0, 0, 40, 40, 14, C(0xe1b26f)).Rect(3, 3, 34, 34, 11, C(0x2a1a0c))); }
        public static Texture2D Basket()
        {
            return Make("basket", 200, 190, 2f, p =>
            {
                p.Path("M6 20H94L84 78Q82 92 68 92H32Q18 92 16 78Z", C(0x6e4423)).Path("M10 20H90L80 76Q78 88 66 88H34Q22 88 20 76Z", C(0xe0ad6a), C(0xa8743f));
                for (int i = 0; i < 6; i++) { p.Stroke("M" + (14 + i * 14) + " 26L" + (24 + i * 10) + " 84", 1.6f, new Color(0, 0, 0, .16f)); }
                for (int i = 0; i < 4; i++) p.Stroke("M" + (14 + i * 2) + " " + (36 + i * 13) + "H" + (86 - i * 2), 1.6f, new Color(0, 0, 0, .16f));
                p.Ellipse(50, 18, 48, 13, C(0x6e4423)).Ellipse(50, 17, 44, 10, C(0xf0c485), C(0xb07a45)).Ellipse(50, 18, 36, 6, C(0x5a361b));
            });
        }
        public static Texture2D Slot(bool on)
        {
            return Make("slot" + on, 100, 48, 2f, p => { p.Ellipse(25, 12, 24, 11, on ? White : C(0xcfc5de)); if (on) p.Ellipse(25, 12, 21, 8.4f, C(0xfff0a0), C(0xff9a1f)); else p.Ellipse(25, 12, 21, 8.4f, C(0x33104a), C(0x6a2a8f)); });
        }

        // ---------- icons ----------
        public static Texture2D Icon(string k)
        {
            float vb = k == "bomb" || k == "rainbow" ? 48 : 24;
            return Make("i_" + k, 128, 128, 128 / vb, p =>
            {
                switch (k)
                {
                    case "star":
                        { const string s = "M12 1.8l3 6.4 7 .8-5.2 4.8 1.4 6.9L12 17.2l-6.2 3.5 1.4-6.9L2 9l7-.8z"; p.Path(s, C(0xfff0a0), C(0xff9500)).Stroke(s, 1.6f, C(0x8a4a00)).Stroke("M8.5 9.6l2.2-.3 1-2.2", 1.2f, A(White, .8f)); break; }
                    case "pause": p.Rect(6, 4.5f, 4.2f, 15, 1.6f, White).Rect(13.8f, 4.5f, 4.2f, 15, 1.6f, White); break;
                    case "swap": p.Stroke("M5 9C7 4 13 2.5 17.5 5.8", 2.8f, White).Stroke("M19 15C17 20 11 21.5 6.5 18.2", 2.8f, White).Path("M20 1.8l-.6 6.6-6.4-1.8z", White).Path("M4 22.2l.6-6.6 6.4 1.8z", White); break;
                    case "x": p.Stroke("M6 6l12 12", 4, White).Stroke("M18 6L6 18", 4, White); break;
                    case "lock": p.Stroke("M8 11V8C8 2.7 16 2.7 16 8V11", 2.6f, C(0xe6ecf2)).Rect(4.2f, 9.7f, 15.6f, 12.6f, 3.4f, C(0x46525f)).Rect(5.6f, 11, 12.8f, 10, 2.6f, C(0xe6ecf2)).Circle(12, 16, 1.8f, C(0x46525f)); break;
                    case "coin": p.Circle(12, 12, 11.2f, C(0x8a4a00)).Circle(12, 12, 9.8f, C(0xfff3a8)).Circle(12, 12, 8.6f, C(0xffc93c)).Path("M12 6.8l1.7 3.5 3.8.4-2.8 2.6.8 3.7L12 15l-3.5 2 .8-3.7-2.8-2.6 3.8-.4z", C(0xfff3a8)); break;
                    case "bub": p.Circle(12, 12, 10.8f, C(0x145a78)).Circle(12, 12, 9.4f, C(0x4cc9f0)).Ellipse(8.5f, 8, 3.4f, 2, A(White, .75f), -35); break;
                    case "flame":
                    case "fire":
                        { const string s = "M12 22c-4.4 0-7.5-3-7.5-7 0-3.4 2.3-5.6 4-7.6.3 1.9 1.2 3 2.4 3.6C10.4 7 12.2 3.7 14.8 2c-.3 3 1.2 4.9 2.7 6.7 1.2 1.5 2 3.4 2 5.3 0 4.6-3.1 8-7.5 8z"; p.Path(s, C(0xff8a1f)).Stroke(s, 1.4f, C(0x8a2a00)).Path("M12 21c-2 0-3.4-1.4-3.4-3.3 0-1.8 1.3-3 2.3-4.2.7 1.3 2.6 1.7 3.4 3 .4.6.6 1.2.6 1.8 0 1.6-1.2 2.7-2.9 2.7z", C(0xffe27a)); break; }
                    case "down": p.Rect(3, 2.5f, 18, 4.5f, 2, C(0xff6f59)).Stroke("M12 10v9", 3, White).Stroke("M7 14l5 5 5-5", 3, White); break;
                    case "bomb":
                        p.Circle(22, 28, 16, C(0x0b0d12)).Circle(22, 28, 14, C(0x3a4050), C(0x20232c)).Ellipse(16.5f, 22, 5, 3.2f, A(White, .4f), -30).Rect(18, 9, 8, 6, 2, C(0x8a8f9a)).Stroke("M26 11C32 4 38 8 40 3.5", 3, C(0xd9a566)).Circle(40, 5, 3.8f, C(0xffd84d)).Circle(40, 5, 1.6f, White); break;
                    case "rainbow":
                        {
                            int[] c = { 0xff4d6d, 0xffc93c, 0x3ddc97, 0x4cc9f0, 0xc77dff, 0xff8c42 }; p.Circle(24, 26, 19.4f, White);
                            for (int i = 0; i < 6; i++) { string s = "M24 26"; for (int j = 0; j <= 6; j++) { float t = (i + j / 6f) * Mathf.PI / 3; s += "L" + N(24 + 18 * Mathf.Cos(t)) + " " + N(26 + 18 * Mathf.Sin(t)); } p.Path(s + "Z", C(c[i])); }
                            p.Ellipse(17, 16.5f, 5.5f, 2.8f, A(White, .6f), -35); break;
                        }
                }
            });
        }
        public static Texture2D Beam()
        {
            return Make("beam", 8, 64, 1f, p => { for (int y = 0; y < 64; y++) { float q = Mathf.Abs(y - 31.5f) / 32f, a = q < .45f ? 1 : q < .7f ? Mathf.Lerp(1, .5f, (q - .45f) / .25f) : Mathf.Lerp(.5f, 0, (q - .7f) / .3f); p.Rect(0, y, 8, 1, 0, A(White, a)); } });
        }
        public static Texture2D Sparkle()
        {
            return Make("sparkle", 96, 96, 1f, p => p.Glow(48, 48, 26, A(White, .8f)).Path("M48 2Q50 46 94 48Q50 50 48 94Q46 50 2 48Q46 46 48 2Z", White));
        }
        public static Texture2D RainbowSkin()
        {
            return Make("skinR", 256, 256, 2.56f, p =>
            {
                int[] c = { 0xff2a1a, 0xffc81a, 0x4fd81a, 0x12b8a4, 0x2440e0, 0x8a2be0 };
                for (int i = 0; i < 6; i++) { float y = -8 + i * 18.5f; p.Path("M-5 " + N(y + 8) + "Q50 " + N(y - 4) + " 105 " + N(y - 4) + "V120H-5Z", C(c[i])); if (i > 0) p.Stroke("M-5 " + N(y + 8) + "Q50 " + N(y - 4) + " 105 " + N(y - 4), 2.4f, new Color(.1f, .05f, .2f, .6f)); }
            });
        }
        public static Texture2D BombSkin()
        {
            return Make("skinB", 256, 256, 2.56f, p =>
            {
                p.Rect(0, 0, 100, 100, 0, C(0x4a4650), C(0x2c2a33));
                foreach (var s in new[] { "M22 30L34 42L30 54L44 62L40 78", "M58 14L54 32L64 44L56 58L68 70L62 88", "M8 60L20 62L28 72", "M74 34L84 46L80 60L92 68" }) p.Stroke(s, 6, A(C(0xff5a10), .55f)).Stroke(s, 2.6f, C(0xffd23f));
            });
        }
        public static Texture2D Dot() { return Make("dot", 64, 64, 1f, p => p.Glow(32, 32, 31, White)); }
        public static Texture2D AppIcon()
        {
            return Make("appicon", 512, 512, 2.56f, p =>
            {
                p.Rect(0, 0, 200, 200, 0, C(0x58c8ff), C(0x1f8a66));
                int[] c = { 0xff4d6d, 0xffc93c, 0x3ddc97, 0xc77dff, 0xff8c42 };
                for (int i = 0; i < 5; i++) { float x = 20 + i * 40; p.Circle(x, 26, 21, C(c[i])).Ellipse(x - 7, 17, 6, 3.6f, A(White, .75f), -35); }
                p.Glow(100, 130, 100, A(White, .45f)); DrawMascot(p.At(18, 42, .82f));
            });
        }
    }
}
