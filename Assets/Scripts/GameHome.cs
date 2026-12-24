using System; using System.Collections.Generic; using UnityEngine; using UnityEngine.Rendering;
namespace Bubble3D
{
    // The living home page. The design is one picture; a fine mesh over it bends single parts (breathing, swinging, pressed buttons),
    // the result goes into a texture that the page draws like any other picture. Small extras are drawn on top.
    public partial class GameController
    {
        // one moving part: soft area (round or box), a fixed point, and this frame's movement
        class Part
        {
            public Vector2 c, h, pivot; public float soft, sx, sy, rot; public Vector2 t; public bool box; public float round = .55f; public int[] v; public float[] w;
            public Vector2 At(Vector2 p) { var d = p - pivot; return new Vector2(t.x + d.x * sx - d.y * rot, t.y + d.y * sy + d.x * rot); }
            public float Weight(Vector2 p) // 1 inside, falls to 0 over "soft" pixels outside
            {
                var d = new Vector2(Mathf.Abs(p.x - c.x), Mathf.Abs(p.y - c.y)); float o;
                if (box) { float r = Mathf.Min(h.x, h.y) * round; var q = d - h + new Vector2(r, r); o = new Vector2(Mathf.Max(q.x, 0), Mathf.Max(q.y, 0)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0) - r; }
                else { float l = new Vector2(d.x / h.x, d.y / h.y).magnitude; o = l < .001f ? -h.x : d.magnitude * (1 - 1 / l); }
                float k = Mathf.Clamp01(1 - o / soft); return k * k * (3 - 2 * k);
            }
        }
        Mesh hoMesh; Material hoMat; RenderTexture hoRT; CommandBuffer hoCb; Vector2[] hoPos, hoUv, hoBase; List<Part> hoParts; Rect hoView; int hoFrame = -9;
        Part hLogo, hDragon, hWing, hLady, hHair, hLamp, hTree, hIsleA, hIsleB, hBalloon, hGold, hBlue, hPlantL, hPlantR, hLeafL, hLeafR, hStar, hHeart, hGift, hShirt, hShop; readonly Part[] hBtn = new Part[7]; readonly float[] hPress = new float[7], hPop = new float[7];
        static readonly Rect[] HomeBtns = { new Rect(140, 1026, 584, 188), new Rect(192, 1244, 480, 126), new Rect(38, 1494, 185, 197), new Rect(246, 1494, 181, 197), new Rect(448, 1494, 181, 197), new Rect(650, 1494, 181, 197), new Rect(754, 42, 92, 92) };
        Part HP(float cx, float cy, float hx, float hy, float soft, float px, float py, bool box = false) { var p = new Part { c = new Vector2(cx, cy), h = new Vector2(hx, hy), soft = soft, pivot = new Vector2(px, py), box = box }; hoParts.Add(p); return p; }
        static float Soft(float d, float r, float s) { float k = Mathf.Clamp01(1 - (d - r) / s); return k * k * (3 - 2 * k); }
        void BuildHome()
        {
            hoParts = new List<Part>(); hoCb = new CommandBuffer { name = "Home" }; hoMat = new Material(Resources.Load<Shader>("Shaders/Home"));
            hLogo = HP(430, 335, 225, 175, 45, 430, 340); hDragon = HP(225, 800, 165, 180, 48, 225, 1000); hWing = HP(105, 850, 70, 60, 26, 190, 835); hLady = HP(610, 760, 165, 205, 55, 610, 985); hHair = HP(790, 850, 45, 85, 34, 720, 760);
            hLamp = HP(70, 318, 42, 72, 20, 70, 205); hTree = HP(66, 450, 66, 52, 30, 30, 560); hIsleA = HP(790, 290, 62, 120, 40, 790, 290); hIsleB = HP(800, 605, 50, 60, 30, 800, 605); hBalloon = HP(727, 499, 28, 38, 16, 727, 499);
            hGold = HP(62, 709, 47, 45, 24, 62, 709); hBlue = HP(33, 805, 39, 37, 22, 33, 805); hPlantL = HP(55, 1120, 55, 55, 26, 55, 1190); hPlantR = HP(812, 1190, 44, 100, 28, 850, 1300); hLeafL = HP(45, 1760, 55, 50, 34, 0, 1821); hLeafR = HP(820, 1760, 55, 50, 34, 864, 1821);
            hStar = HP(432, 1417, 28, 28, 14, 432, 1419); hHeart = HP(76, 86, 40, 36, 10, 76, 88); hGift = HP(131, 1556, 54, 46, 14, 131, 1602); hShirt = HP(740, 1561, 54, 42, 14, 740, 1520); hShop = HP(336, 1562, 54, 42, 14, 336, 1606);
            float[] soft = { 24, 20, 9, 9, 9, 9, 10 }; for (int i = 0; i < 7; i++) { var r = HomeBtns[i]; hBtn[i] = HP(r.center.x, r.center.y, r.width / 2 + (i == 0 ? 14 : 0), r.height / 2 + (i == 0 ? 10 : 0), soft[i], r.center.x, r.center.y, i < 6); if (i < 2) hBtn[i].round = .98f; }
            // mesh over the whole picture, a point every 14 pixels or so
            const int nx = 80, ny = 146; int n = (nx + 1) * (ny + 1); hoPos = new Vector2[n]; hoBase = new Vector2[n]; hoUv = new Vector2[n]; var pos = new Vector3[n]; var k = new Vector4[n]; var tri = new int[nx * ny * 6]; int q = 0;
            for (int i = 0; i < n; i++) { var p = new Vector2(-130 + 1124f * (i % (nx + 1)) / nx, -80 + 2044f * (i / (nx + 1)) / ny); hoPos[i] = p; pos[i] = p; hoBase[i] = hoUv[i] = HomeUv(p); }
            for (int y = 0; y < ny; y++) for (int x = 0; x < nx; x++) { int a = y * (nx + 1) + x, b = a + nx + 1; tri[q++] = a; tri[q++] = a + 1; tri[q++] = b; tri[q++] = b; tri[q++] = a + 1; tri[q++] = b + 1; }
            float[] at = { 0, 9, 17, 20, 23, 26 }; // the light runs over one button after the other, then over the logo
            for (int i = 0; i < n; i++)
            {
                var p = hoPos[i]; var c = Vector4.zero;
                for (int b = 0; b < 6; b++) { var r0 = HomeBtns[b]; float w = new Part { c = r0.center, h = r0.size / 2 - new Vector2(b == 1 ? 10 : 7, b == 1 ? 10 : 7), soft = 9, box = true, round = b < 2 ? .98f : .55f }.Weight(p); if (w > c.x) { var r = HomeBtns[b]; c.x = w; c.y = at[b] + (p.x - r.x + (p.y - r.y) * .5f) / 100; } }
                float lw = new Part { c = new Vector2(432, 330), h = new Vector2(190, 140), soft = 40 }.Weight(p); if (lw > c.x) { c.x = lw * .75f; c.y = 34 + (p.x - 190 + (p.y - 130) * .5f) / 100; }
                c.z = Mathf.Max(Soft(Mathf.Abs(p.x - 81), 10, 14) * Soft(Mathf.Abs(p.y - 605), 50, 30), Mathf.Max(Soft(Mathf.Abs(p.x - 781), 8, 13) * Soft(Mathf.Abs(p.y - 410), 55, 30), Soft(Mathf.Abs(p.x - 797), 5, 12) * Soft(Mathf.Abs(p.y - 680), 24, 20)));
                float[,] li = { { 70, 310, 30, 34, 1 }, { 52, 1035, 34, 44, .8f }, { 100, 1062, 14, 30, .6f }, { 815, 1247, 20, 26, 1 }, { 431, 1016, 16, 22, 1 }, { 431, 190, 14, 20, .8f }, { 382, 860, 40, 34, .3f } };
                for (int l = 0; l < 7; l++) c.w = Mathf.Max(c.w, li[l, 4] * Soft(Vector2.Distance(p, new Vector2(li[l, 0], li[l, 1])), li[l, 2], li[l, 3])); k[i] = c;
            }
            foreach (var pa in hoParts) { var v = new List<int>(); var w = new List<float>(); for (int i = 0; i < n; i++) { float a = pa.Weight(hoPos[i]); if (pa == hLogo) a *= Mathf.Clamp01((hoPos[i].y - 116) / 34); else if (pa != hGold && pa != hBlue) a *= (1 - hGold.Weight(hoPos[i])) * (1 - hBlue.Weight(hoPos[i])); if (a > .002f) { v.Add(i); w.Add(a); } } pa.v = v.ToArray(); pa.w = w.ToArray(); }
            hoMesh = new Mesh(); hoMesh.MarkDynamic(); hoMesh.vertices = pos; hoMesh.uv = hoUv; hoMesh.SetUVs(1, k); hoMesh.triangles = tri; hoMesh.bounds = new Bounds(Vector3.zero, Vector3.one * 9999);
        }
        static Vector2 HomeUv(Vector2 p) { return new Vector2((p.x + 130) / 1124, 1 - (p.y + 80) / 2044); }
        static float Wave(float t, float speed, float off = 0) { return Mathf.Sin(t * speed + off); }
        // short shake every few seconds: for things that wait to be taken
        static float Shake(float t, float every, float off) { t = Mathf.Repeat(t + off, every); return t < .9f ? Mathf.Sin(t * 26) * (1 - t / .9f) : 0; }
        void UpdateHome(float dt)
        {
            if (state != St.Menu || page != "home") { if (hoRT != null) { hoRT.Release(); Destroy(hoRT); hoRT = null; } return; } if (hoParts == null) BuildHome(); float t = clock;
            if (homeGo != null && (homeGoT -= dt) <= 0) { var go = homeGo; homeGo = null; go(); return; }
            hLogo.t = new Vector2(0, 4.5f * Wave(t, 1.3f)); hLogo.sx = hLogo.sy = .012f * Wave(t, 1.3f, 1); hDragon.sy = .013f * Wave(t, 2.2f); hDragon.sx = -.006f * Wave(t, 2.2f); hDragon.rot = .016f * Wave(t, 1.1f); hWing.rot = .075f * Wave(t, 2.2f, 1);
            hLady.sy = .009f * Wave(t, 1.8f, 1); hLady.rot = -.013f * Wave(t, .9f, .5f); hHair.t = new Vector2(5 * Wave(t, 1.5f), 2 * Wave(t, 1.1f)); hLamp.rot = .06f * Wave(t, 1.4f); hTree.t = new Vector2(3.5f * Wave(t, 1.1f), 0); hTree.rot = .012f * Wave(t, .8f);
            hIsleA.t = new Vector2(0, 6 * Wave(t, .8f)); hIsleB.t = new Vector2(0, 5 * Wave(t, .95f, 2)); hBalloon.t = new Vector2(4 * Wave(t, .5f), 6 * Wave(t, .75f, 1)); hGold.t = new Vector2(0, 8 * Wave(t, 1.2f)); hBlue.t = new Vector2(0, 7 * Wave(t, 1.4f, 2));
            hPlantL.rot = .045f * Wave(t, 1.3f); hPlantR.rot = .03f * Wave(t, 1.2f, 1); hLeafL.rot = .05f * Wave(t, 1.1f); hLeafR.rot = -.05f * Wave(t, 1.1f, .6f); hStar.sx = hStar.sy = .10f * Wave(t, 2.6f); float beat = Mathf.Repeat(t, 1.25f); hHeart.sx = hHeart.sy = .09f * Mathf.Exp(-beat * 7) + (beat > .28f ? .06f * Mathf.Exp(-(beat - .28f) * 8) : 0);
            hGift.rot = (GiftReady() ? .11f : .03f) * Shake(t, 2.6f, 0); hGift.sy = GiftReady() ? .05f * Mathf.Abs(Shake(t, 2.6f, 0)) : 0; hShop.sy = .05f * Shake(t, 5.2f, 1.2f); hShirt.rot = .07f * Shake(t, 5.2f, 3.6f);
            for (int i = 0; i < 7; i++)
            {
                hPress[i] = Mathf.MoveTowards(hPress[i], homeDown == i ? 1 : 0, dt * 9); hPop[i] = Mathf.Max(0, hPop[i] - dt); float idle = i == 0 ? .016f * Wave(t, 2.8f) : i == 1 ? .009f * Wave(t, 2.8f, 1.2f) : 0, pop = hPop[i] > 0 ? .07f * Mathf.Sin(hPop[i] * 22) * hPop[i] / .3f : 0;
                float d = hPress[i] * (i < 2 ? .07f : .10f); hBtn[i].sx = idle + pop - d; hBtn[i].sy = idle - pop * .6f - d; if (i == 6) hBtn[i].rot = .0f + .5f * hPress[i];
            }
            Array.Copy(hoBase, hoUv, hoUv.Length); // a point that moves by d shows what was at its place minus d
            foreach (var p in hoParts) { if (p.t == Vector2.zero && p.sx == 0 && p.sy == 0 && p.rot == 0) continue; for (int i = 0; i < p.v.Length; i++) { int v = p.v[i]; var d = p.At(hoPos[v]); float w = p.w[i]; hoUv[v].x -= d.x * w / 1124; hoUv[v].y += d.y * w / 2044; } }
            hoMesh.uv = hoUv; hoMat.mainTexture = Pic("s_home"); hoMat.SetVector("_Fx", new Vector4(Mathf.Repeat(t * 9, 62) - 1, Mathf.Repeat(t, 62.8319f), .16f + .22f * Wave(t, 2.4f) + .06f * Wave(t, 11), 0));
            // only the part of the picture that is on the screen, in screen pixels
            HomeFrameValues(out hoOrg, out hoK); float x0 = Mathf.Max(-130, -hoOrg.x / hoK), y0 = Mathf.Max(-80, -hoOrg.y / hoK), x1 = Mathf.Min(994, (Screen.width - hoOrg.x) / hoK), y1 = Mathf.Min(1964, (Screen.height - hoOrg.y) / hoK); hoView = Rect.MinMaxRect(x0, y0, x1, y1);
            float q = quality == 0 ? .75f : 1; int W = Mathf.Max(16, Mathf.RoundToInt((x1 - x0) * hoK * q)), H = Mathf.Max(16, Mathf.RoundToInt((y1 - y0) * hoK * q));
            if (hoRT == null || hoRT.width != W || hoRT.height != H) { if (hoRT != null) { hoRT.Release(); Destroy(hoRT); } hoRT = new RenderTexture(W, H, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp }; }
            hoCb.Clear(); hoCb.SetRenderTarget(new RenderTargetIdentifier(hoRT), RenderBufferLoadAction.DontCare, RenderBufferStoreAction.Store); hoCb.SetViewProjectionMatrices(Matrix4x4.identity, Matrix4x4.Ortho(x0, x1, y1, y0, -1, 1)); hoCb.DrawMesh(hoMesh, Matrix4x4.identity, hoMat, 0, 0); Graphics.ExecuteCommandBuffer(hoCb); hoFrame = Time.frameCount;
        }
        Vector2 hoOrg; float hoK = 1;
        void HomeFrameValues(out Vector2 o, out float k)
        {
            const float w = 864, h = 1821; float W = Screen.width, H = Screen.height, notch = H - safe.yMax; k = Mathf.Min(W / w, (H - Mathf.Max(0, notch - 44 * W / w)) / h);
            o = new Vector2(Mathf.Round((W - w * k) / 2), Mathf.Round(Mathf.Max((H - h * k) * .35f, notch - 44 * k)));
        }
        void HomeSheet()
        {
            HomeFrameValues(out hoOrg, out hoK); Frame(hoOrg, hoK); if (!Paint) return; var t = Pic("s_home"); float x0 = hoOrg.x / hoK, y0 = hoOrg.y / hoK, bot = Screen.height / hoK - y0;
            if (hoRT != null && Time.frameCount - hoFrame < 3) Img(hoView, hoRT); else Img(new Rect(-130, -80, 1124, 2044), t);
            if (y0 > 80) Part2D(new Rect(-130, -y0, 1124, y0 - 79), t, new Rect(0, .998f, 1, .001f)); if (bot > 1963) Part2D(new Rect(-130, 1963, 1124, bot - 1962), t, new Rect(0, .001f, 1, .001f));
            if (x0 > 130) { float m = x0 - 130, u = Mathf.Min(m / 1124, .11f); Part2D(new Rect(-x0, -80, m + 1, 2044), t, new Rect(u, 0, -u, 1)); Part2D(new Rect(993, -80, m + 1, 2044), t, new Rect(1, 0, -u, 1)); } // tablets: the soft edge again, mirrored
            if (hoParts == null) return; HomeExtras();
        }
        Vector2 Moved(Part p, float x, float y) { return new Vector2(x, y) + p.At(new Vector2(x, y)); }
        void Lid(Part p, string n, float x, float y, float w, float h) { var c = Moved(p, x + w / 2, y + h / 2); Img(new Rect(c.x - w / 2, c.y - h / 2, w, h), Pic(n)); }
        struct Bit2 { public Vector2 p, v; public float t, life, size; } readonly List<Bit2> hoBits = new List<Bit2>();
        void HomeExtras()
        {
            float t = clock; var lamp = Moved(hLamp, 70, 318); float g = 250 + 26 * Wave(t, 2.4f) + 8 * Wave(t, 11); Img(new Rect(lamp.x - g / 2, lamp.y - g / 2, g, g), Pic("fx_glow"), new Color(1, 1, 1, .34f + .08f * Wave(t, 2.4f)));
            // blinking: the dragon and the princess, each in its own rhythm, sometimes twice
            float b = Mathf.Repeat(t, 4.3f); if (b < .13f || b > .32f && b < .43f) { Lid(hDragon, "fx_lid0", LX[0], LY[0], LW[0], LH[0]); Lid(hDragon, "fx_lid1", LX[1], LY[1], LW[1], LH[1]); }
            b = Mathf.Repeat(t + 2, 5.1f); if (b < .14f) { Lid(hLady, "fx_lid2", LX[2], LY[2], LW[2], LH[2]); Lid(hLady, "fx_lid3", LX[3], LY[3], LW[3], LH[3]); }
            // soap bubbles rise at both sides and fade before they reach the top row
            var soap = Pic("fx_soap"); for (int i = 0; i < 12; i++)
            {
                float sp = 58 + i * 17 % 41, y = 1010 - Mathf.Repeat(t * sp + i * 337, 900), s = 30 + i * 23 % 42, x = (i % 2 == 0 ? 24 + i * 15 : 846 - i * 12) + 16 * Wave(t, .9f + i * .07f, i); float a = Mathf.Clamp01((1010 - y) / 120) * Mathf.Clamp01((y - 135) / 130) * .8f; if (a > .02f) Img(new Rect(x - s / 2, y - s / 2, s, s), soap, new Color(1, 1, 1, a));
            }
            // twinkles
            for (int i = 0; i < SP.Length; i++) { float c = Mathf.Repeat(t * .55f + i * .37f, 2.2f); if (c > 1) continue; float s = SP[i].z * 1.45f * Mathf.Sin(c * Mathf.PI); Spark(SP[i].x, SP[i].y, s, t * 40 + i * 30); }
            // the wheel turns slowly, and quickly while it is pressed
            var wp = hBtn[4]; float k = 1 + wp.sx; var wc = Moved(wp, 538.5f, 1559.2f); Turned(wc, (SpinFree() ? 70 : 24) * t, () => Img(new Rect(wc.x - 44 * k, wc.y - 44 * k, 88 * k, 88 * k), Pic("fx_wheel")));
            float dt = Time.unscaledDeltaTime; for (int i = hoBits.Count - 1; i >= 0; i--) { var q = hoBits[i]; q.t += dt; if (q.t > q.life) { hoBits.RemoveAt(i); continue; } q.p += q.v * dt; q.v *= Mathf.Exp(-3.2f * dt); hoBits[i] = q; Spark(q.p.x, q.p.y, q.size * (1 - q.t / q.life), q.t * 300 + i * 40); }
        }
        static readonly float[] LX = { 202, 316, 452, 545 }, LY = { 680, 645, 704, 666 }, LW = { 108, 84, 96, 92 }, LH = { 96, 88, 72, 84 };
        static readonly Vector3[] SP = { new Vector3(262, 235, 62), new Vector3(604, 262, 56), new Vector3(431, 172, 70), new Vector3(208, 452, 50), new Vector3(655, 446, 52), new Vector3(330, 300, 44), new Vector3(560, 380, 46), new Vector3(52, 1006, 60), new Vector3(110, 1050, 40), new Vector3(815, 1236, 54), new Vector3(431, 1014, 66), new Vector3(180, 1070, 48), new Vector3(690, 1165, 50), new Vector3(660, 1052, 40), new Vector3(214, 1262, 40), new Vector3(652, 1346, 44), new Vector3(512, 566, 48), new Vector3(664, 745, 34), new Vector3(790, 215, 38), new Vector3(150, 640, 34), new Vector3(348, 1412, 30), new Vector3(516, 1412, 30), new Vector3(432, 1404, 56) };
        void Spark(float x, float y, float s, float a) { if (s > 1) Turned(new Vector2(x, y), a, () => Img(new Rect(x - s / 2, y - s / 2, s, s), Pic("fx_spark"))); }
        void Turned(Vector2 c, float a, Action draw) { var m = GUI.matrix; GUI.matrix = m * Matrix4x4.TRS(c, Quaternion.Euler(0, 0, a), Vector3.one) * Matrix4x4.Translate(-c); draw(); GUI.matrix = m; }
        // a home button: sinks while pressed, jumps and throws sparks when released, then its page opens
        int homeDown = -1; Action homeGo; float homeGoT;
        void HomeBtn(int i, Action go)
        {
            var r = HomeBtns[i]; if (Paint && GUI.enabled && Pressed(r) && homeGo == null) homeDown = i; if (!GUI.Button(r, GUIContent.none, GUIStyle.none) || homeGo != null) return;
            sfx.Play("click"); hPop[i] = .3f; homeGo = go; homeGoT = .16f; for (int j = 0; j < 16; j++) { float a = j * Mathf.PI / 8 + UnityEngine.Random.value * .3f; var u = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); hoBits.Add(new Bit2 { p = r.center + new Vector2(u.x * r.width * .42f, u.y * r.height * .4f), v = u * UnityEngine.Random.Range(160f, 420f), life = UnityEngine.Random.Range(.3f, .55f), size = UnityEngine.Random.Range(34f, 70f) }); }
        }
    }
}
