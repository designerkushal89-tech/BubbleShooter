using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Bubble3D
{
    // Small anti-aliased 2D rasteriser. Draws SVG-style paths into a texture (y goes down, like SVG).
    public class Paint
    {
        readonly int W, H;
        readonly Color[] px; // premultiplied
        float a, b, c, d, e, f; // current transform
        readonly float baseScale;

        public Paint(int w, int h, float scale)
        { W = w; H = h; px = new Color[w * h]; baseScale = scale; Reset(); }

        public Paint Reset() { a = d = baseScale; b = c = e = f = 0; return this; }
        public Paint At(float x, float y, float scale = 1f, float deg = 0f)
        {
            float r = deg * Mathf.Deg2Rad, k = baseScale * scale;
            a = Mathf.Cos(r) * k; b = Mathf.Sin(r) * k; c = -b; d = a; e = x * baseScale; f = y * baseScale; return this;
        }
        Vector2 T(float x, float y) { return new Vector2(a * x + c * y + e, b * x + d * y + f); }
        float Zoom { get { return Mathf.Sqrt(a * a + b * b); } }

        // ---------- shapes ----------
        public Paint Path(string s, Color col) { Fill(Parse(s), col, col); return this; }
        public Paint Path(string s, Color top, Color bottom) { Fill(Parse(s), top, bottom); return this; }
        public Paint Circle(float x, float y, float r, Color col) { return Ellipse(x, y, r, r, col); }
        public Paint Circle(float x, float y, float r, Color top, Color bottom) { return Ellipse(x, y, r, r, top, bottom); }
        public Paint Ellipse(float x, float y, float rx, float ry, Color col, float deg = 0) { return Ellipse(x, y, rx, ry, col, col, deg); }
        public Paint Ellipse(float x, float y, float rx, float ry, Color top, Color bottom, float deg = 0)
        {
            int n = Mathf.Clamp((int)(Mathf.Max(rx, ry) * Zoom * 0.9f), 12, 90); var p = new List<Vector2>(n);
            float cs = Mathf.Cos(deg * Mathf.Deg2Rad), sn = Mathf.Sin(deg * Mathf.Deg2Rad);
            for (int i = 0; i < n; i++)
            {
                float t = i * Mathf.PI * 2 / n, ex = Mathf.Cos(t) * rx, ey = Mathf.Sin(t) * ry;
                p.Add(T(x + ex * cs - ey * sn, y + ex * sn + ey * cs));
            }
            Fill(new List<List<Vector2>> { p }, top, bottom); return this;
        }
        public Paint Rect(float x, float y, float w, float h, float r, Color col) { return Rect(x, y, w, h, r, col, col); }
        public Paint Rect(float x, float y, float w, float h, float r, Color top, Color bottom)
        {
            var p = new List<Vector2>(); r = Mathf.Min(r, Mathf.Min(w, h) / 2);
            if (r <= 0.001f) { p.Add(T(x, y)); p.Add(T(x + w, y)); p.Add(T(x + w, y + h)); p.Add(T(x, y + h)); }
            else for (int q = 0; q < 4; q++)
                {
                    float cx = q == 0 || q == 3 ? x + w - r : x + r, cy = q < 2 ? y + h - r : y + r;
                    for (int i = 0; i <= 8; i++) { float t = (q + i / 8f) * Mathf.PI / 2; p.Add(T(cx + Mathf.Cos(t) * r, cy + Mathf.Sin(t) * r)); }
                }
            Fill(new List<List<Vector2>> { p }, top, bottom); return this;
        }
        public Paint Glow(float x, float y, float r, Color col)
        {
            var o = T(x, y); float R = r * Zoom;
            for (int yy = Mathf.Max(0, (int)(o.y - R)); yy < Mathf.Min(H, o.y + R); yy++)
                for (int xx = Mathf.Max(0, (int)(o.x - R)); xx < Mathf.Min(W, o.x + R); xx++)
                {
                    float q = 1 - Mathf.Sqrt((xx - o.x) * (xx - o.x) + (yy - o.y) * (yy - o.y)) / R;
                    if (q > 0) Blend(yy * W + xx, col, q);
                }
            return this;
        }

        // ---------- strokes ----------
        public Paint Stroke(string s, float w, Color col, float dash = 0, float gap = 0)
        { foreach (var l in Parse(s, false)) StrokePx(l, w * Zoom, col, dash * Zoom, gap * Zoom); return this; }
        public Paint Stroke(List<Vector2> pts, float w, Color col, float dash = 0, float gap = 0)
        {
            var l = new List<Vector2>(pts.Count); foreach (var p in pts) l.Add(T(p.x, p.y));
            StrokePx(l, w * Zoom, col, dash * Zoom, gap * Zoom); return this;
        }
        void StrokePx(List<Vector2> p, float w, Color col, float dash, float gap)
        {
            if (p.Count < 2) return;
            var segs = new List<Vector4>();
            if (dash <= 0) { for (int i = 0; i < p.Count - 1; i++) segs.Add(new Vector4(p[i].x, p[i].y, p[i + 1].x, p[i + 1].y)); }
            else
            {
                bool on = true; float left = dash;
                for (int i = 0; i < p.Count - 1; i++)
                {
                    Vector2 q = p[i], z = p[i + 1]; float len = (z - q).magnitude; if (len < 1e-4f) continue; var dir = (z - q) / len;
                    while (len > 1e-4f)
                    {
                        float st = Mathf.Min(left, len); var n = q + dir * st;
                        if (on) segs.Add(new Vector4(q.x, q.y, n.x, n.y));
                        q = n; len -= st; left -= st;
                        if (left <= 1e-4f) { on = !on; left = Mathf.Max(0.05f, on ? dash : gap); }
                    }
                }
            }
            if (segs.Count == 0) return;
            float hw = w / 2, x0 = 1e9f, y0 = 1e9f, x1 = -1e9f, y1 = -1e9f;
            foreach (var g in segs)
            {
                x0 = Mathf.Min(x0, Mathf.Min(g.x, g.z)); x1 = Mathf.Max(x1, Mathf.Max(g.x, g.z));
                y0 = Mathf.Min(y0, Mathf.Min(g.y, g.w)); y1 = Mathf.Max(y1, Mathf.Max(g.y, g.w));
            }
            int bx = Mathf.Max(0, (int)(x0 - hw - 1)), by = Mathf.Max(0, (int)(y0 - hw - 1));
            int bw = Mathf.Min(W, (int)(x1 + hw + 2)) - bx, bh = Mathf.Min(H, (int)(y1 + hw + 2)) - by;
            if (bw <= 0 || bh <= 0) return;
            var mask = new float[bw * bh]; bool butt = dash > 0 && dash < w;
            foreach (var g in segs)
            {
                float vx = g.z - g.x, vy = g.w - g.y, ll = vx * vx + vy * vy;
                int ya = Mathf.Max(0, (int)(Mathf.Min(g.y, g.w) - hw - 1) - by), yb = Mathf.Min(bh - 1, (int)(Mathf.Max(g.y, g.w) + hw + 1) - by);
                int xa = Mathf.Max(0, (int)(Mathf.Min(g.x, g.z) - hw - 1) - bx), xb = Mathf.Min(bw - 1, (int)(Mathf.Max(g.x, g.z) + hw + 1) - bx);
                for (int y = ya; y <= yb; y++) for (int x = xa; x <= xb; x++)
                    {
                        float qx = x + bx + 0.5f - g.x, qy = y + by + 0.5f - g.y, t = ll > 1e-6f ? (qx * vx + qy * vy) / ll : 0;
                        if (butt && (t < 0 || t > 1)) continue;
                        t = Mathf.Clamp01(t); qx -= vx * t; qy -= vy * t;
                        float cv = Mathf.Clamp01(hw - Mathf.Sqrt(qx * qx + qy * qy) + 0.5f);
                        if (cv > mask[y * bw + x]) mask[y * bw + x] = cv;
                    }
            }
            for (int y = 0; y < bh; y++) for (int x = 0; x < bw; x++) if (mask[y * bw + x] > 0) Blend((y + by) * W + x + bx, col, mask[y * bw + x]);
        }

        // ---------- scanline fill ----------
        void Fill(List<List<Vector2>> polys, Color top, Color bottom)
        {
            float y0 = 1e9f, y1 = -1e9f;
            foreach (var p in polys) foreach (var q in p) { y0 = Mathf.Min(y0, q.y); y1 = Mathf.Max(y1, q.y); }
            int ya = Mathf.Max(0, Mathf.FloorToInt(y0)), yb = Mathf.Min(H - 1, Mathf.FloorToInt(y1));
            var cov = new float[W]; var xs = new List<float>(); const int SS = 4;
            for (int y = ya; y <= yb; y++)
            {
                int lo = W, hi = -1;
                for (int s = 0; s < SS; s++)
                {
                    float sy = y + (s + 0.5f) / SS; xs.Clear();
                    foreach (var p in polys)
                        for (int i = 0, j = p.Count - 1; i < p.Count; j = i++)
                        {
                            Vector2 u = p[j], v = p[i];
                            if ((u.y <= sy) != (v.y <= sy)) xs.Add(u.x + (sy - u.y) / (v.y - u.y) * (v.x - u.x));
                        }
                    xs.Sort();
                    for (int i = 0; i + 1 < xs.Count; i += 2)
                    {
                        float l = Mathf.Max(0, xs[i]), r = Mathf.Min(W, xs[i + 1]); if (r <= l) continue;
                        int il = (int)l, ir = Mathf.Min(W - 1, (int)r);
                        if (il < lo) lo = il; if (ir > hi) hi = ir;
                        if (il == ir) { cov[il] += (r - l) / SS; continue; }
                        cov[il] += (il + 1 - l) / SS; for (int x = il + 1; x < ir; x++) cov[x] += 1f / SS; cov[ir] += (r - ir) / SS;
                    }
                }
                var col = Color.Lerp(top, bottom, y1 > y0 ? (y - y0) / (y1 - y0) : 0);
                for (int x = lo; x <= hi; x++) { if (cov[x] > 0) Blend(y * W + x, col, Mathf.Min(1, cov[x])); cov[x] = 0; }
            }
        }
        void Blend(int i, Color s, float k)
        {
            float al = s.a * k, q = 1 - al; var o = px[i];
            o.r = s.r * al + o.r * q; o.g = s.g * al + o.g * q; o.b = s.b * al + o.b * q; o.a = al + o.a * q; px[i] = o;
        }

        // ---------- SVG path parser: M L H V C Q Z, absolute and relative ----------
        List<List<Vector2>> Parse(string s, bool close = true)
        {
            var res = new List<List<Vector2>>(); List<Vector2> cur = null; int i = 0; char cmd = 'M'; float x = 0, y = 0, sx = 0, sy = 0;
            Func<bool> more = () => { while (i < s.Length && (s[i] == ' ' || s[i] == ',' || s[i] == '\n')) i++; return i < s.Length; };
            Func<float> num = () =>
            {
                more(); int st = i; if (i < s.Length && (s[i] == '-' || s[i] == '+')) i++;
                bool dot = false; while (i < s.Length && (char.IsDigit(s[i]) || (s[i] == '.' && !dot))) { if (s[i] == '.') dot = true; i++; }
                return float.Parse(s.Substring(st, i - st), CultureInfo.InvariantCulture);
            };
            while (more())
            {
                if (char.IsLetter(s[i])) { cmd = s[i++]; if (cmd == 'Z' || cmd == 'z') { x = sx; y = sy; if (!close && cur != null) cur.Add(cur[0]); continue; } }
                bool rel = char.IsLower(cmd); float ox = rel ? x : 0, oy = rel ? y : 0;
                switch (char.ToUpperInvariant(cmd))
                {
                    case 'M': x = ox + num(); y = oy + num(); sx = x; sy = y; cur = new List<Vector2> { T(x, y) }; res.Add(cur); cmd = rel ? 'l' : 'L'; break;
                    case 'L': x = ox + num(); y = oy + num(); cur.Add(T(x, y)); break;
                    case 'H': x = ox + num(); cur.Add(T(x, y)); break;
                    case 'V': y = oy + num(); cur.Add(T(x, y)); break;
                    case 'C':
                    case 'Q':
                        {
                            bool cub = char.ToUpperInvariant(cmd) == 'C'; Vector2 p0 = new Vector2(x, y), p1 = new Vector2(ox + num(), oy + num());
                            Vector2 p2 = cub ? new Vector2(ox + num(), oy + num()) : p1, p3 = new Vector2(ox + num(), oy + num());
                            for (int k = 1; k <= 14; k++)
                            {
                                float t = k / 14f, u = 1 - t;
                                var p = cub ? p0 * (u * u * u) + p1 * (3 * u * u * t) + p2 * (3 * u * t * t) + p3 * (t * t * t) : p0 * (u * u) + p1 * (2 * u * t) + p3 * (t * t);
                                cur.Add(T(p.x, p.y));
                            }
                            x = p3.x; y = p3.y; break;
                        }
                    default: throw new FormatException("path command " + cmd);
                }
            }
            return res;
        }

        public Texture2D ToTexture()
        {
            var o = new Color32[W * H];
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
                {
                    var p = px[y * W + x]; if (p.a > 0) { p.r /= p.a; p.g /= p.a; p.b /= p.a; }
                    o[(H - 1 - y) * W + x] = p;
                }
            var t = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
            t.SetPixels32(o); t.Apply(false, false); return t;
        }
    }
}
