using System.Collections.Generic;
using UnityEngine;

namespace Bubble3D
{
    // What the player can choose: the bubble set and the launcher with its laser. Also the hint and the skins page.
    public partial class GameController
    {
        // ---------- bubble sets: 0 = plain glossy balls, then Resources/UI/set_00 ... (red, yellow, blue / green, purple, pink) ----------
        static readonly string[] SETS = { "Classic", "Explorer", "Fairy Tale", "Magic Lamp", "Legends", "Wonderland", "Power", "Seaside", "Cute Animals", "Zen Garden", "Monsters", "Party", "Treasure", "Seasons", "Knights", "Sweet Dreams", "Lucky Ocean", "Elements", "Dreamland", "Fruit Mix", "Fruit Basket", "Neon Fruits", "Candy Shop", "Pirate Bay" };
        Material setMat; Mesh[] setMesh; int setNow;
        static string SetPic(int i) { return i == 0 ? "balls" : "set_" + (i - 1).ToString("00"); }
        void LoadSet()
        {
            setNow = Mathf.Clamp(prog.ball, 0, SETS.Length - 1); if (setNow == 0) return;
            if (setMat == null) setMat = GlowMat(null, Color.white, 2975); setMat.mainTexture = Pic(SetPic(setNow));
            if (setMesh == null) { setMesh = new Mesh[6]; for (int i = 0; i < 6; i++) { var m = Instantiate(Visuals.Get("ball")); float x = i % 3 / 3f, y = i < 3 ? .5f : 0; m.uv = new[] { new Vector2(x, y), new Vector2(x, y + .5f), new Vector2(x + 1 / 3f, y + .5f), new Vector2(x + 1 / 3f, y) }; setMesh[i] = m; } }
        }
        GameObject BallGo(int ci)
        {
            if (setNow == 0) return Visuals.MeshObject("ball", mats[ci], dynRoot);
            var g = Visuals.MeshObject("ball", setMat, dynRoot); g.GetComponent<MeshFilter>().sharedMesh = setMesh[ci % 6]; return g;
        }

        // ---------- launchers and their lasers ----------
        class Gun
        {
            public string name, pic; public float x, y, r, nx, ny, nr, px, py;   // loaded ball and next ball in the picture, corner of the picture (design pixels)
            public int c, c2, ct;                                                  // colours: laser, second colour, target
            public float dot, gap = 1, beam, spiral, ring, ringGap = 2, chev, chevGap = 1, fanLen = 8.5f, size = 4; public int fan = -1, tgt = -1; public bool rainbow, tip, bounce, stars, leaves, arrows, taper;
        }
        static readonly Gun[] GUNS = {
            new Gun { name = "Magic Ring", c = 0x05b4ff, dot = 1, gap = .95f, beam = .3f },
            new Gun { name = "Magma Blaster", pic = "gun_01", x = 171, y = 16, r = 46, nx = 171, ny = 165, nr = 34, px = 4, py = 40, c = 0xff7a14, c2 = 0xffa030, ct = 0xffb52a, beam = 1.1f, spiral = 1.15f, tgt = 4 },
            new Gun { name = "Crystal Cannon", pic = "gun_02", x = 161, y = 66, r = 54, nx = 162, ny = 198, nr = 34, px = 28, py = 8, c = 0x2aa8ff, ct = 0xffc22a, dot = .95f, gap = .9f, beam = .35f, fan = 2, tgt = 0 },
            new Gun { name = "Golden Wings", pic = "gun_03", x = 162, y = 66, r = 50, nx = 163, ny = 181, nr = 38, px = 28, py = 10, c = 0xffb400, ct = 0xffd84a, dot = 1.25f, gap = .85f, tip = true, bounce = true, tgt = 5, size = 3.4f },
            new Gun { name = "Star Angel", pic = "gun_04", x = 160, y = 62, r = 54, nx = 160, ny = 185, nr = 31, px = 26, py = 6, c = 0x3cc4ff, ct = 0xffb52a, dot = .85f, gap = .9f, beam = .3f, tgt = 1 },
            new Gun { name = "Robo Scanner", pic = "gun_05", x = 163, y = 64, r = 50, nx = 160, ny = 197, nr = 27, px = 50, py = 14, c = 0x1fc8ff, ct = 0x8fe8ff, beam = .4f, chev = 1.35f, chevGap = 1.3f, fan = 3, fanLen = 6.6f, tgt = 5, size = 3.4f },
            new Gun { name = "Violet Scope", pic = "gun_06", x = 161, y = 28, r = 46, nx = 161, ny = 145, nr = 36, px = 12, py = 50, c = 0xb23cff, ct = 0xd46bff, dot = 1, gap = 1.3f, beam = .5f, tgt = 1 },
            new Gun { name = "Ice Lotus", pic = "gun_07", x = 162, y = 44, r = 46, nx = 160, ny = 195, nr = 30, px = 25, py = 70, c = 0x22b4ff, c2 = 0xffc040, ct = 0xff6a3a, chev = 1.4f, chevGap = 1.2f, fan = 1, tgt = 6 },
            new Gun { name = "Rainbow Beam", c = 0xff5ae0, c2 = 0xffa8f0, ct = 0xffd24a, beam = 2.1f, rainbow = true, stars = true, spiral = 1.5f, tgt = 5, size = 3.4f },
            new Gun { name = "Lotus Light", pic = "gun_09", x = 160, y = 117, r = 46, nx = 160, ny = 205, nr = 22, px = 28, py = 66, c = 0xffa040, c2 = 0xffc860, ct = 0xffc46a, beam = 1, spiral = 1.35f, leaves = true, tgt = 3 },
            new Gun { name = "Orbit Orb", pic = "gun_10", x = 162, y = 125, r = 46, nx = 162, ny = 196, nr = 22, px = 22, py = 54, c = 0x8f4bff, c2 = 0xc080ff, ct = 0xc45bff, beam = .75f, ring = 1.15f, ringGap = 1.9f, tgt = 1 },
            new Gun { name = "Magic Dome", pic = "gun_11", x = 161, y = 92, r = 47, nx = 160, ny = 204, nr = 32, px = 2, py = 46, c = 0xffa51e, ct = 0xffc02a, dot = 1, gap = .72f, beam = .5f, tgt = 0 },
            new Gun { name = "Neon Mech", pic = "gun_12", x = 163, y = 140, r = 47, nx = 162, ny = 232, nr = 22, px = 52, py = 56, c = 0x12d0ff, c2 = 0x9af0ff, ct = 0xff4fd0, beam = .55f, ring = .6f, ringGap = 1.5f, tgt = 1 },
            new Gun { name = "Gold Tower", pic = "gun_13", x = 161, y = 62, r = 56, nx = 160, ny = 222, nr = 34, px = 38, py = 4, c = 0x2aa0ff, ct = 0xffb060, dot = .8f, gap = .6f, chev = 1.8f, chevGap = 4.2f, tgt = 4 },
            new Gun { name = "Green Radar", pic = "gun_14", x = 160, y = 75, r = 56, nx = 160, ny = 191, nr = 25, px = 44, py = 20, c = 0x2af01e, c2 = 0xe8ffe0, ct = 0x6bff3a, beam = 1.5f, taper = true, chev = 1.2f, chevGap = 2.2f, fan = 0, tgt = 0 },
            new Gun { name = "Royal Dragon", pic = "gun_15", x = 160, y = 92, r = 50, nx = 160, ny = 213, nr = 29, px = 20, py = 34, c = 0x2f96ff, c2 = 0xff5ae0, ct = 0xff7ac0, beam = 1.7f, chev = 1.05f, chevGap = 1.8f, spiral = 1.3f, tgt = 5 },
            new Gun { name = "Hi-Tech Core", pic = "gun_16", x = 163, y = 94, r = 46, nx = 162, ny = 185, nr = 21, px = 28, py = 70, c = 0x1fc8ff, c2 = 0xff6ae0, ct = 0x7fe6ff, beam = .35f, chev = .95f, chevGap = .95f, ring = 1.3f, ringGap = 3, fan = 2, tgt = 2 },
            new Gun { name = "Arrow Ring", c = 0xa83cff, ct = 0xd890ff, dot = .75f, gap = .6f, chev = 1, chevGap = 3, arrows = true, tip = true, bounce = true },
            new Gun { name = "Prism Color", pic = "gun_18", x = 160, y = 40, r = 46, nx = 160, ny = 155, nr = 42, px = 10, py = 62, c = 0x8fd8ff, ct = 0xff5a5a, chev = 1.4f, chevGap = .95f, rainbow = true, fan = 2, tgt = 6 } };
        Gun gun = GUNS[0]; Transform gunT; Material gunMat; float gunS = 1, curK = 1.3f, nextK = 1.07f; Vector3 nextAt = new Vector3(0, SHOOT_Y - 3.1f, 0); Vector2 swapAt;
        void LoadGun()
        {
            gun = GUNS[Mathf.Clamp(prog.gun, 0, GUNS.Length - 1)]; bool own = gun.pic != null; ringA.gameObject.SetActive(!own); ringB.gameObject.SetActive(!own);
            if (gunT == null) { gunT = new GameObject("Launcher").transform; gunT.SetParent(sceneRoot, false); gunMat = GlowMat(null, Color.white, 2913); var g = Glow("Picture", gunMat, gunT); }
            gunT.gameObject.SetActive(own); swapAt = own ? new Vector2(3.4f, SHOOT_Y + .4f) : new Vector2(2.9f, SHOOT_Y - 3.4f); curK = 1.3f; nextK = 1.07f; nextAt = new Vector3(0, SHOOT_Y - 3.1f, 0); if (!own) return;
            var t = Pic(gun.pic); gunMat.mainTexture = t; float foot = gun.py + t.height; gunS = Mathf.Clamp(5.2f / (foot - gun.y), .021f, .026f); // stands on the ground, with the loaded ball where shots start
            gunT.position = new Vector3((gun.px + t.width / 2f - gun.x) * gunS, SHOOT_Y - (foot - gun.y) * gunS, .9f); var q = gunT.GetChild(0); q.localPosition = new Vector3(0, t.height * gunS / 2, 0); q.localScale = new Vector3(t.width * gunS, t.height * gunS, 1);
            curK = Mathf.Max(1.05f, gun.r * gunS); nextK = Mathf.Max(.58f, gun.nr * gunS); nextAt = new Vector3((gun.nx - gun.x) * gunS, SHOOT_Y - (gun.ny - gun.y) * gunS, 0);
        }

        // ---------- laser: everything in one mesh, one draw call. Parts are cells of Resources/UI/laser_parts ----------
        Mesh laMesh; readonly List<Vector3> laV = new List<Vector3>(); readonly List<Vector2> laU = new List<Vector2>(); readonly List<Color> laC = new List<Color>(); readonly List<int> laT = new List<int>();
        readonly List<Vector3> aimPath = new List<Vector3>(), hintPath = new List<Vector3>(); // start, wall hits, end
        bool laserOn = true; int hints; float hintA;
        static Rect Cell128(int i) { return new Rect(i % 8 / 8f, 1 - (i / 8 + 1) / 8f, 1 / 8f, 1 / 8f); }
        static Rect Cell256(int i) { return new Rect(i % 4 / 4f, 1 - (i / 4 + 1) / 4f, 1 / 4f, 1 / 4f); }
        static readonly Rect LDot = Cell128(0), LChev = Cell128(2), LTip = Cell128(3), LRing = Cell128(4), LStar = Cell128(5), LLeaf = Cell128(6), LFlare = Cell128(7), LGlow = Cell128(8);
        void BuildLaser()
        {
            laMesh = new Mesh(); laMesh.MarkDynamic(); var m = new Material(Resources.Load<Shader>("Shaders/Laser")) { mainTexture = Pic("laser_parts"), renderQueue = 2955 }; laserOn = PlayerPrefs.GetInt("bubble3d-laser", 1) == 1;
            var g = new GameObject("Laser"); g.transform.SetParent(sceneRoot, false); g.AddComponent<MeshFilter>().sharedMesh = laMesh; g.AddComponent<MeshRenderer>().sharedMaterial = m;
        }
        static Color Hue(float h, float a = 1) { var c = Color.HSVToRGB(Mathf.Repeat(h, 1), .85f, 1); c.a = a; return c; }
        static Color Al(Color c, float a) { c.a = a; return c; }
        // four corners in the order of the part: lower left, upper left, upper right, lower right
        void LaQuad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Rect u, Color c0, Color c1)
        {
            int n = laV.Count; laV.Add(a); laV.Add(b); laV.Add(c); laV.Add(d); laU.Add(new Vector2(u.xMin, u.yMin)); laU.Add(new Vector2(u.xMin, u.yMax)); laU.Add(new Vector2(u.xMax, u.yMax)); laU.Add(new Vector2(u.xMax, u.yMin));
            c0 = c0.linear; c1 = c1.linear; laC.Add(c0); laC.Add(c1); laC.Add(c1); laC.Add(c0); laT.Add(n); laT.Add(n + 1); laT.Add(n + 2); laT.Add(n); laT.Add(n + 2); laT.Add(n + 3);
        }
        // a part around a point; up = where its upper side looks
        void LaPart(Vector2 p, Vector2 up, float w, float h, Rect u, Color c) { var r = new Vector2(up.y, -up.x) * (w / 2); up *= h / 2; LaQuad(p - r - up, p - r + up, p + r + up, p + r - up, u, c, c); }
        // a light line between two points
        void LaLine(Vector2 a, Vector2 b, float wa, float wb, Color ca, Color cb) { var d = b - a; if (d.sqrMagnitude < 1e-6f) return; d.Normalize(); var n = new Vector2(-d.y, d.x) / 2; LaQuad2(a - n * wa, a + n * wa, b + n * wb, b - n * wb, ca, cb); }
        void LaQuad2(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color ca, Color cb) { const float x = 1.5f / 8, y0 = 7 / 8f + .002f, y1 = 1 - .002f; int n = laV.Count; laV.Add(a); laV.Add(b); laV.Add(c); laV.Add(d); laU.Add(new Vector2(x, y0)); laU.Add(new Vector2(x, y1)); laU.Add(new Vector2(x, y1)); laU.Add(new Vector2(x, y0)); ca = ca.linear; cb = cb.linear; laC.Add(ca); laC.Add(ca); laC.Add(cb); laC.Add(cb); laT.Add(n); laT.Add(n + 1); laT.Add(n + 2); laT.Add(n); laT.Add(n + 2); laT.Add(n + 3); }

        static float PathLen(List<Vector3> p) { float l = 0; for (int i = 1; i < p.Count; i++) l += Vector3.Distance(p[i - 1], p[i]); return l; }
        static Vector2 PathAt(List<Vector3> p, float s, out Vector2 dir)
        {
            for (int i = 1; i < p.Count; i++) { float l = Vector3.Distance(p[i - 1], p[i]); if (s <= l || i == p.Count - 1) { dir = l > 1e-4f ? (Vector2)(p[i] - p[i - 1]) / l : Vector2.up; return (Vector2)p[i - 1] + dir * s; } s -= l; }
            dir = Vector2.up; return Vector2.zero;
        }
        void UpdateLaser()
        {
            laV.Clear(); laU.Clear(); laC.Clear(); laT.Clear();
            if (state == St.Play && moving == null && cur != null)
            {
                bool onHint = hintPath.Count > 1 && Mathf.Abs(angle - hintA) < .001f; // aim stands on the hint: only the green dots
                if (hintPath.Count > 1) { var hc = new Color(.12f, 1, .1f, .95f); float hz = onHint ? 1.25f : .8f; float hl = PathLen(hintPath); Vector2 hd; for (float s = curK + 1; s < hl - 1.2f; s += .8f) LaPart(PathAt(hintPath, s, out hd), Vector2.up, hz, hz, LDot, hc); float hs = 3.4f + .4f * Mathf.Sin(clock * 6); LaPart(PathAt(hintPath, hl, out hd), Vector2.up, hs, hs, Cell256(9), hc); }
                if (aimPath.Count > 1 && !onHint) { if (laserOn) DrawLaser(); else for (int i = 0; i < 4; i++) { Vector2 d; LaPart(PathAt(aimPath, curK + .8f + i, out d), Vector2.up, 1.05f, 1.05f, LDot, Al(ThemeData.Hex(0x05b4ff), 1 - i * .22f)); } }
            }
            laMesh.Clear(); laMesh.SetVertices(laV); laMesh.SetUVs(0, laU); laMesh.SetColors(laC); laMesh.SetTriangles(laT, 0); laMesh.bounds = new Bounds(Vector3.zero, Vector3.one * 200);
        }
        void DrawLaser()
        {
            var g = gun; Color c = ThemeData.Hex(g.c), c2 = ThemeData.Hex(g.c2 == 0 ? g.c : g.c2), ct = ThemeData.Hex(g.ct == 0 ? g.c : g.ct); float len = PathLen(aimPath), from = curK + .3f, to = g.tgt >= 0 ? len - g.size * .26f : len - .3f, run = Mathf.Repeat(clock * 2.2f, 100); Vector2 d, p;
            var first = ((Vector2)(aimPath[1] - aimPath[0])).normalized; Vector2 o = aimPath[0]; float seg = Vector3.Distance(aimPath[0], aimPath[1]);
            if (g.fan >= 0) { bool scale = g.fan == 3; var up = scale ? Vector2.up : first; float L = scale ? g.fanLen : Mathf.Min(g.fanLen, Mathf.Max(4, seg)); LaPart(o + up * (L / 2 + (scale ? .3f : .6f)), up, scale ? L * 1.05f : 8.5f * Mathf.Lerp(.75f, 1, L / 8.5f), L, Cell256(12 + g.fan), Al(c, .8f)); }
            if (pictureGlow > 0) LaPart(o, Vector2.up, curK * 4.4f, curK * 4.4f, LGlow, Al(c, .55f * pictureGlow));
            if (g.beam > 0)
            {
                float s0 = from; for (int i = 1; i < aimPath.Count && s0 < to; i++)
                {
                    float a0 = 0; for (int j = 1; j < i; j++) a0 += Vector3.Distance(aimPath[j - 1], aimPath[j]); float a1 = Mathf.Min(to, a0 + Vector3.Distance(aimPath[i - 1], aimPath[i])); s0 = Mathf.Max(from, a0);
                    int n = g.rainbow ? Mathf.Max(1, Mathf.CeilToInt((a1 - s0) / .9f)) : 1;
                    for (int k = 0; k < n; k++)
                    {
                        float q0 = Mathf.Lerp(s0, a1, k / (float)n), q1 = Mathf.Lerp(s0, a1, (k + 1f) / n); var x0 = PathAt(aimPath, q0, out d); var x1 = PathAt(aimPath, q1, out d); float w0 = g.taper ? Mathf.Lerp(g.beam, .5f, q0 / len) : g.beam, w1 = g.taper ? Mathf.Lerp(g.beam, .5f, q1 / len) : g.beam;
                        LaLine(x0, x1, w0 * 1.5f, w1 * 1.5f, g.rainbow ? Hue(q0 * .045f - clock * .25f, .8f) : Al(c, .85f), g.rainbow ? Hue(q1 * .045f - clock * .25f, .8f) : Al(c, .85f));
                    }
                }
            }
            if (g.spiral > 0)
            {
                Vector2 prev = Vector2.zero; bool has = false; float top = Mathf.Min(to, from + 16);
                for (float s = from; s < top; s += .3f)
                {
                    p = PathAt(aimPath, s, out d); float w = s * 1.15f - clock * 3, amp = g.spiral * Mathf.Clamp01((s - from) / 2) * Mathf.Lerp(1, .45f, (s - from) / 16); var x = p + new Vector2(-d.y, d.x) * (Mathf.Sin(w) * amp) + d * (Mathf.Cos(w) * amp * .3f);
                    float front = .35f + .5f * (.5f + .5f * Mathf.Cos(w)); if (has) LaLine(prev, x, .34f, .34f, Al(c2, front), Al(c2, front)); prev = x; has = true;
                    if (g.leaves && Mathf.RoundToInt(s / .3f) % 11 == 5) { float t = s * 7 + clock; LaPart(x, new Vector2(Mathf.Sin(t), Mathf.Cos(t)), .8f, .8f, LLeaf, c2); }
                }
            }
            if (g.dot > 0) { float mv = g == GUNS[0] ? 0 : Mathf.Repeat(run * .5f, g.gap); for (float s = from + .5f + mv; s < to; s += g.gap) { p = PathAt(aimPath, s, out d); LaPart(p, Vector2.up, 1.15f * g.dot, 1.15f * g.dot, LDot, c); } }
            if (g.stars) for (float s = from + Mathf.Repeat(run, 2); s < to; s += 2) { p = PathAt(aimPath, s, out d); float k = 1 + .35f * Mathf.Sin(s * 2.1f); LaPart(p, d, k, k, LStar, new Color(1, .85f, 1, .95f)); }
            if (g.ring > 0) for (float s = from + .6f + Mathf.Repeat(run * .6f, g.ringGap); s < to; s += g.ringGap) { p = PathAt(aimPath, s, out d); float w = g.ring * 2.1f * Mathf.Lerp(1.1f, .85f, s / len); LaPart(p, d, w, w * .36f, LRing, Al(c2, Mathf.Clamp01((s - from) * 1.2f))); }
            if (g.chev > 0) for (float s = from + .5f + Mathf.Repeat(run, g.chevGap); s < to; s += g.chevGap) { p = PathAt(aimPath, s, out d); LaPart(p, d, 1.25f * g.chev, 1.25f * g.chev, g.arrows ? LTip : LChev, Al(g.rainbow ? Hue(.5f + s * .055f) : g.c2 != 0 && g.fan == 1 ? Color.Lerp(c, c2, s / len) : c, Mathf.Clamp01((s - from) * 1.4f))); }
            if (g.bounce) for (int i = 1; i < aimPath.Count - 1; i++) { float w = 2.3f + .3f * Mathf.Sin(clock * 5 + i); LaPart(aimPath[i], Vector2.up, w, w, Cell256(9), ct); }
            var end = PathAt(aimPath, len, out d); if (g.tip) LaPart(end - d * (g.tgt >= 0 ? g.size * .3f : .2f), d, 1.7f, 1.7f, LTip, c);
            if (g.tgt >= 0 && aimShots <= 0) { float w = g.size * (1 + .04f * Mathf.Sin(clock * 5)), t = g.tgt == 3 || g.tgt == 6 ? clock * .7f : 0; LaPart(end, Vector2.up, w * .9f, w * .9f, LGlow, Al(ct, .5f)); LaPart(end, new Vector2(Mathf.Sin(t), Mathf.Cos(t)), w, w, Cell256(4 + g.tgt), ct); }
        }
        float pictureGlow { get { return gun.pic != null ? .8f + .2f * Mathf.Sin(clock * 4) : 0; } }

        // ---------- hint: looks for the shot that clears most ----------
        int Loose(List<int[]> gone) // bubbles that would fall
        {
            var keep = new List<Cell>(); foreach (var g in gone) { keep.Add(grid[g[0]][g[1]]); grid[g[0]][g[1]] = null; }
            var seen = new HashSet<int>(); var q = new Stack<int[]>(); for (int c = 0; c < ColsIn(0); c++) if (grid[0][c] != null) { seen.Add(c); q.Push(new[] { 0, c }); }
            while (q.Count > 0) { var p = q.Pop(); foreach (var n in Neighbors(p[0], p[1])) if (grid[n[0]][n[1]] != null && seen.Add(n[0] * 100 + n[1])) q.Push(n); }
            int left = CountCells() - seen.Count; for (int i = 0; i < gone.Count; i++) grid[gone[i][0]][gone[i][1]] = keep[i]; return left;
        }
        bool BestShot(int ci, out float at, out int best)
        {
            const int N = 100; var tmp = new List<Vector3>(); var val = new Dictionary<int, int>(); var hits = new List<KeyValuePair<int, float>>(); best = 0; int bestKey = -1; at = angle;
            for (int i = 0; i <= N; i++)
            {
                float a = Mathf.Lerp(.1f, .9f, i / (float)N) * Mathf.PI; Trace(a, tmp); var cell = FindCell(hitX, hitY); if (cell == null) continue; int k = cell[0] * 100 + cell[1], v;
                if (!val.TryGetValue(k, out v)) { grid[cell[0]][cell[1]] = new Cell { ci = ci }; var g = GroupOf(cell[0], cell[1]); v = g.Count >= 3 ? g.Count * 10 + Loose(g) * 12 : g.Count; grid[cell[0]][cell[1]] = null; val[k] = v; }
                hits.Add(new KeyValuePair<int, float>(k, a)); if (v > best) { best = v; bestKey = k; }
            }
            // the middle of the longest run of angles that lead to that place: easy to hit
            int run = 0, most = 0; for (int i = 0; i < hits.Count; i++) { run = hits[i].Key == bestKey ? run + 1 : 0; if (run > most) { most = run; at = hits[i - run / 2].Value; } }
            return bestKey >= 0;
        }
        void UseHint()
        {
            if (state != St.Play || moving != null || cur == null) return; if (cur.kind != "normal") { Toast("Aim and shoot!"); return; } if (hints <= 0) { Toast("No hints left in this level"); return; }
            float a, b; int va, vb = 0; BestShot(cur.ci, out a, out va); if (va < 30 && next.ci != cur.ci && BestShot(next.ci, out b, out vb) && vb >= 30) { Swap(); a = b; va = vb; }
            if (va >= 30) hints--; hintA = angle = ClampA(a); homing = false; Trace(hintA, hintPath); UpdateGuide(); sfx.Play("power"); Toast(va >= 30 ? "Shoot along the green dots!" : "Try the green spot!");
        }
        void HintBtns(float cy, bool play)
        {
            float x = Mathf.Max(8, (vw - 924) / 2), y = cy - 30; bool can = play && moving == null;
            Chip(new Rect(x, y + 3, 196, 54), iceShots > 0 ? "i_ice" : "i_time", iceShots > 0 ? "Ice: " + iceShots : (every - shots % every) + (every - shots % every == 1 ? " shot" : " shots")); Chip(new Rect(x + 204, y + 3, 170, 54), "i_trophy", N(score));
            laserRect = new Rect(x + 546, y, 226, 60); hintRect = new Rect(x + 780, y, 144, 60);
            Nine(laserRect, "white", 30, 31, ThemeData.Hex(0x4f8dff)); Nine(new Rect(laserRect.x + 4, y + 4, 218, 52), "white", 26, 31, ThemeData.Hex(0x1a1464)); Icon(laserRect.x + 34, cy, 42, "i_target"); TL(laserRect.x + 60, cy, 88, 30, "Laser", White, None);
            var t = new Rect(laserRect.xMax - 78, y + 12, 66, 36); Nine(t, "white", 18, 31, ThemeData.Hex(laserOn ? 0x22c522 : 0x6a6f8c)); Icon(laserOn ? t.xMax - 18 : t.x + 18, cy, 30, "white", White);
            if (Hot(laserRect, play)) { laserOn = !laserOn; PlayerPrefs.SetInt("bubble3d-laser", laserOn ? 1 : 0); PlayerPrefs.Save(); }
            Nine(hintRect, "white", 30, 31, ThemeData.Hex(0x4f8dff)); Nine(new Rect(hintRect.x + 4, y + 4, 136, 52), "white", 26, 31, ThemeData.Hex(0x1a1464)); Icon(hintRect.x + 32, cy, 46, "i_bulb"); TL(hintRect.x + 56, cy, 74, 32, "Hint", White, None);
            Icon(hintRect.xMax - 10, y + 4, 42, "badge"); TC(hintRect.xMax - 10, y + 6, 36, 27, hints.ToString(), White, None); if (Hot(hintRect, can)) UseHint();
        }
        Rect laserRect, hintRect;

        // ---------- skins page: tap a card and it is in use ----------
        int skinTab, skinPage;
        void PSkins()
        {
            Sheet("s_style"); TopBar(); if (page != "skins") return; string[] tn = { "Bubbles", "Launchers" };
            for (int i = 0; i < 2; i++) { var r = new Rect(62 + 412 * i, 416, 404, 88); if (Btn(r, tn[i], i == skinTab ? "t_on" : "t_off", true, 42)) { skinTab = i; skinPage = (i == 0 ? prog.ball : prog.gun) / 9; } }
            int n = skinTab == 0 ? SETS.Length : GUNS.Length, pages = (n + 8) / 9, now = skinTab == 0 ? prog.ball : prog.gun; skinPage = Mathf.Clamp(skinPage, 0, pages - 1);
            for (int k = 0; k < 9; k++)
            {
                int i = skinPage * 9 + k; if (i >= n) break; var r = new Rect(30 + 298 * (k % 3), 520 + 304 * (k / 3), 284, 292); bool on = i == now;
                Nine(r, "white", 34, 31, ThemeData.Hex(on ? 0xffc21a : 0x6a3fd8)); Nine(new Rect(r.x + 6, r.y + 6, r.width - 12, r.height - 12), "white", 29, 31, ThemeData.Hex(on ? 0x3a1f9c : 0x24136e));
                if (skinTab == 0) { var t = Pic(SetPic(i)); for (int b = 0; b < 6; b++) Part2D(new Rect(r.x + 19 + 83 * (b % 3), r.y + 22 + 86 * (b / 3), 80, 80), t, new Rect(b % 3 / 3f, b < 3 ? .5f : 0, 1 / 3f, .5f)); }
                else Part2D(new Rect(r.x + 42, r.y + 14, 200, 194), Pic("guns"), new Rect(i % 5 / 5f, 1 - (i / 5 + 1) / 4f + .006f, .2f, .238f));
                TC(r.center.x, r.y + 232, 262, 32, skinTab == 0 ? SETS[i] : GUNS[i].name, White, None); if (on) { TC(r.center.x, r.y + 264, 240, 24, "In use", Gold, None); Icon(r.xMax - 16, r.y + 18, 52, "i_check"); }
                if (Hot(r, true, 34) && !on) { if (skinTab == 0) prog.ball = i; else prog.gun = i; prog.Save(); sfx.Play("swap"); }
            }
            if (pages > 1)
            {
                if (Hot(new Rect(230, 1436, 120, 80), skinPage > 0)) skinPage--; if (Hot(new Rect(590, 1436, 120, 80), skinPage < pages - 1)) skinPage++;
                TC(290, 1476, 100, 74, "<", skinPage > 0 ? Gold : new Color(1, 1, 1, .25f), None); TC(650, 1476, 100, 74, ">", skinPage < pages - 1 ? Gold : new Color(1, 1, 1, .25f), None); TC(470, 1476, 200, 40, (skinPage + 1) + " / " + pages, White, None);
            }
            BackBtn(1512); if (Hot(new Rect(264, 1520, 414, 122))) Back();
        }
        void SkinBtn(float x, float y) { Icon(x, y, 124, "skin_btn"); TC(x, y + 74, 150, 34, "Skins", White, Line); if (Hot(new Rect(x - 64, y - 64, 128, 158), true, 40)) OpenSkins(); }
        void OpenSkins() { skinPage = (skinTab == 0 ? prog.ball : prog.gun) / 9; Go("skins"); }
    }
}
