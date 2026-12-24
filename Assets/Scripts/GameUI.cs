using System.Collections.Generic;
using UnityEngine;

namespace Bubble3D
{
    // Touch input, drawing helpers and the in-game HUD. One UI unit is one pixel of the 940 x 1672 design pictures.
    public partial class GameController
    {
        const float DW = 940, DH = 1672, TOPBAR = 202, TRAY = 208;
        float S = 1, vw = DW, vh = DH, cx; Rect safe;     // pixels per unit, safe area in units, left edge of the 940 wide HUD
        static readonly Color White = Color.white, Gold = ThemeData.Hex(0xffe02a), Ink = ThemeData.Hex(0x2a1158), Violet = ThemeData.Hex(0x5a1fae), Brown = ThemeData.Hex(0x45160c);

        void Layout()
        {
            safe = Screen.safeArea; if (safe.width < 1 || safe.height < 1) safe = new Rect(0, 0, Screen.width, Screen.height);
            S = Mathf.Min(safe.width / DW, safe.height / DH); vw = safe.width / S; vh = safe.height / S; cx = (vw - DW) / 2;
        }
        Vector2 ToUI(Vector2 px) { return new Vector2((px.x - safe.xMin) / S, (safe.yMax - px.y) / S); }
        Vector2 WorldUI(float x, float y, float z) { return ToUI(cam.WorldToScreenPoint(new Vector3(x, y, z))); }

        // ---------- touch / mouse / keys (called from Update) ----------
        bool aiming, hover = !Application.isMobilePlatform; Vector2 lastPtr, downPos, downPx; Rect swapRect;
        void HandleInput(float dt) { Pointer(Input.mousePosition, Input.GetMouseButtonDown(0), Input.GetMouseButton(0), Input.GetMouseButtonUp(0), dt); }
        void Pointer(Vector2 px, bool down, bool held, bool up, float dt)
        {
            var p = ToUI(px);
            if (Input.touchCount > 1) { aiming = false; down = false; } // second finger cancels the shot
            if (down) { downPos = p; downPx = new Vector2(px.x, Screen.height - px.y); }
            if (state == St.Play)
            {
                bool area = p.y > TOPBAR && p.y < vh - TRAY && !swapRect.Contains(p);
                if (down && area) aiming = true;
                if (aiming || (hover && Input.mousePresent && Input.touchCount == 0 && area && (px - lastPtr).sqrMagnitude > 0.5f)) AimAt(px);
                if (up && aiming) { aiming = false; if (p.y < vh - TRAY) Shoot(); else homing = true; } // slide down to the boosters to cancel
                float turn = (Input.GetKey(KeyCode.LeftArrow) ? 1 : 0) - (Input.GetKey(KeyCode.RightArrow) ? 1 : 0);
                if (turn != 0) { homing = false; angle = ClampA(angle + turn * 1.5f * dt); UpdateGuide(); }
                if (Input.GetKeyDown(KeyCode.Space)) Shoot();
            }
            else aiming = false;
            // Escape is also the Android back button
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (state == St.Play) PauseGame(); else if (state == St.Paused) Resume(); else if (cardUp) Go("levels");
                else if (state == St.Menu) { if (page == "home") Application.Quit(); else Back(); }
            }
            lastPtr = px;
        }
        void PauseGame() { if (state != St.Play || moving != null) return; aiming = false; state = St.Paused; fade = 1; toastT = 0; prog.Save(); UpdateGuide(); }
        void Resume() { state = St.Play; UpdateGuide(); }
        void OnApplicationPause(bool p) { if (p && ready) { PauseGame(); prog.Save(); } }

        // ---------- drawing helpers ----------
        // GUI space of the moment: pixel position = org + unit * sc
        Vector2 org; float sc = 1; static GUIStyle st; readonly GUIContent gc = new GUIContent(); static readonly Dictionary<string, Texture2D> pics = new Dictionary<string, Texture2D>();
        static Texture2D Pic(string n) { Texture2D t; if (!pics.TryGetValue(n, out t) || t == null) pics[n] = t = Resources.Load<Texture2D>("UI/" + n); return t != null ? t : Texture2D.whiteTexture; }
        void Frame(Vector2 o, float s) { org = new Vector2(Mathf.Round(o.x), Mathf.Round(o.y)); sc = s; GUI.matrix = Matrix4x4.TRS(org, Quaternion.identity, new Vector3(s, s, 1)); }
        static bool Paint { get { return Event.current.type == EventType.Repaint; } }
        // Some phones show GUI.color too bright on pictures, so plain shapes get their colour from the texture itself; only alpha is tinted.
        static readonly Dictionary<int, Texture2D> dyed = new Dictionary<int, Texture2D>();
        static Texture2D Dye(Color c, bool round)
        {
            Color32 k = c; int key = k.r | k.g << 8 | k.b << 16 | (round ? 1 << 24 : 0); Texture2D t; if (dyed.TryGetValue(key, out t) && t != null) return t;
            int n = round ? 64 : 4; t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; var px = new Color32[n * n];
            for (int i = 0; i < px.Length; i++) { float x = i % n - 31.5f, y = i / n - 31.5f; k.a = round ? (byte)(255 * Mathf.Clamp01(32 - Mathf.Sqrt(x * x + y * y))) : (byte)255; px[i] = k; }
            t.SetPixels32(px); t.Apply(false, true); dyed[key] = t; return t;
        }
        void Img(Rect r, Texture t) { Img(r, t, Color.white); }
        void Img(Rect r, Texture t, Color c) { if (!Paint) return; var o = GUI.color; GUI.color = c; GUI.DrawTexture(r, t, ScaleMode.StretchToFill, true); GUI.color = o; }
        void Part2D(Rect r, Texture t, Rect uv) { if (Paint) GUI.DrawTextureWithTexCoords(r, t, uv, true); }
        void Box(Rect r, Color c) { if (Paint) Img(r, Dye(c, false), new Color(1, 1, 1, c.a)); }
        // picture inside a square around a point, keeps its shape
        void Icon(float x, float y, float size, string n) { Icon(x, y, size, n, Color.white); }
        void Icon(float x, float y, float size, string n, Color c) { if (!Paint) return; Texture2D t; if (n == "white") { t = Dye(c, true); c = new Color(1, 1, 1, c.a); } else t = Pic(n); float k = size / Mathf.Max(t.width, t.height), w = t.width * k, h = t.height * k; Img(new Rect(x - w / 2, y - h / 2, w, h), t, c); }
        // rounded button: both ends keep their shape, the middle stretches
        void Pill(Rect r, string n) { Pill(r, n, Color.white); }
        void Pill(Rect r, string n, Color c)
        {
            if (!Paint || r.width < 2) return; var t = Pic(n); float cap = (t.width - 8) / 2f, d = cap * r.height / t.height, u = cap / t.width; if (2 * d > r.width) { u *= r.width / (2 * d); d = r.width / 2; }
            float a = Snap1(r.x + d, org.x), b = Snap1(r.xMax - d, org.x); var o = GUI.color; GUI.color = c;
            if (b > a) Part2D(new Rect(a - .8f, r.y, b - a + 1.6f, r.height), t, new Rect(.5f, 0, .002f, 1)); Part2D(new Rect(r.x, r.y, a - r.x, r.height), t, new Rect(0, 0, u, 1)); Part2D(new Rect(b, r.y, r.xMax - b, r.height), t, new Rect(1 - u, 0, u, 1)); GUI.color = o;
        }
        float Snap1(float v, float o) { return (Mathf.Round(v * sc + o) - o) / sc; } // whole pixels, no seams
        // nine-slice: b = border in units, sb = border in the picture's pixels
        void Nine(Rect r, string n, float b, float sb, Color c)
        {
            if (!Paint) return; Texture2D t; if (n == "white") { t = Dye(c, true); c = new Color(1, 1, 1, c.a); } else t = Pic(n); b = Mathf.Min(b, Mathf.Min(r.width, r.height) / 2); float u = sb / t.width, v = sb / t.height; var o = GUI.color; GUI.color = c;
            float[] xs = { r.x, r.x + b, r.xMax - b, r.xMax }, ys = { r.y, r.y + b, r.yMax - b, r.yMax }, us = { 0, u, 1 - u, 1 }, vs = { 1, 1 - v, v, 0 };
            for (int i = 0; i < 4; i++) { xs[i] = Snap1(xs[i], org.x); ys[i] = Snap1(ys[i], org.y); }
            for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) if (xs[i + 1] > xs[i] && ys[j + 1] > ys[j]) Part2D(new Rect(xs[i], ys[j], xs[i + 1] - xs[i], ys[j + 1] - ys[j]), t, new Rect(us[i], vs[j + 1], us[i + 1] - us[i], vs[j] - vs[j + 1]));
            GUI.color = o;
        }
        // text is drawn at real pixel size so it stays sharp; single lines shrink to fit. line = colour of the outline, clear for none
        void Txt(Rect r, string s, float size, Color c, Color line, TextAnchor al = TextAnchor.MiddleCenter, bool wrap = false)
        {
            if (!Paint || string.IsNullOrEmpty(s)) return;
            if (st == null) { var f = Resources.Load<Font>("Fonts/Baloo2-ExtraBold"); st = new GUIStyle { font = f != null ? f : GUI.skin.font }; }
            gc.text = s; st.wordWrap = wrap; st.alignment = al; st.fontSize = Mathf.Max(6, Mathf.RoundToInt(size * sc));
            var m = GUI.matrix; GUI.matrix = Matrix4x4.identity; var p = new Rect(org.x + r.x * sc, org.y + (r.y + size * .07f) * sc, r.width * sc, r.height * sc);
            if (!wrap) { float w = st.CalcSize(gc).x; if (w > p.width) st.fontSize = Mathf.Max(6, (int)(st.fontSize * p.width / w)); }
            else for (int i = 0; i < 12 && st.CalcHeight(gc, p.width) > p.height * 1.15f; i++) st.fontSize = Mathf.Max(6, st.fontSize - Mathf.Max(1, st.fontSize / 14));
            if (line.a > 0)
            {
                float o = Mathf.Max(1, size * sc * .055f); st.normal.textColor = line;
                for (int i = 0; i < 4; i++) GUI.Label(new Rect(p.x + (i % 2 == 0 ? -o : o), p.y + (i < 2 ? -o : o), p.width, p.height), gc, st);
                GUI.Label(new Rect(p.x, p.y + o * 2.2f, p.width, p.height), gc, st);
            }
            st.normal.textColor = c; GUI.Label(p, gc, st); GUI.matrix = m;
        }
        void TC(float x, float y, float w, float size, string s, Color c, Color line) { Txt(new Rect(x - w / 2, y - size, w, size * 2), s, size, c, line); } // centred on a point
        void TL(float x, float y, float w, float size, string s, Color c, Color line) { Txt(new Rect(x, y - size, w, size * 2), s, size, c, line, TextAnchor.MiddleLeft); }
        void Two(float x, float y, float w, float size, string a, string b, Color c) { TC(x, y - size * .48f, w, size, a, c, None); TC(x, y + size * .48f, w, size, b, c, None); } // two close lines
        static readonly Color None = new Color(0, 0, 0, 0), Line = ThemeData.Hex(0x1c0f4a), LineP = ThemeData.Hex(0x3b0f7c), LineG = ThemeData.Hex(0x0c5a14), LineB = ThemeData.Hex(0x7a3306);
        static string N(int n) { return n.ToString("N0", System.Globalization.CultureInfo.InvariantCulture); }

        bool Pressed(Rect r) { if (!Input.GetMouseButton(0)) return false; var e = Event.current.mousePosition; return r.Contains(e) && r.Contains((downPx - org) / sc); }
        // touch area over a button that is already part of the picture
        bool Hot(Rect r, bool on = true, float round = -1)
        {
            bool hit = on && GUI.Button(r, GUIContent.none, GUIStyle.none);
            if (Paint && on && Pressed(r)) Nine(r, "white", round < 0 ? r.height / 2 : round, 31, new Color(0, 0, .1f, .28f));
            if (hit) sfx.Play("click"); return hit;
        }
        bool Btn(Rect r, string label, string tex, bool on = true, float fs = 34)
        {
            bool hit = on && GUI.Button(r, GUIContent.none, GUIStyle.none);
            if (Paint)
            {
                bool dn = on && Pressed(r); if (dn) r.y += 4;
                Pill(r, on ? tex : "b_gray", dn ? new Color(.82f, .82f, .82f) : Color.white); bool dark = on && (tex == "b_yellow" || tex == "t_on");
                Txt(new Rect(r.x + r.height * .22f, r.y, r.width - r.height * .44f, r.height * .96f), label, fs, dark ? ThemeData.Hex(0x4a1a10) : Color.white, dark ? None : tex == "b_green" && on ? LineG : Line);
            }
            if (hit) sfx.Play("click"); return hit;
        }

        // ---------- screens ----------
        float fade, bootP; bool ready, cardUp;
        // draws a whole design picture; long phones see its extra rows above and below
        void Sheet(string n)
        {
            var t = Pic(n); float W = Screen.width, H = Screen.height, k = Mathf.Min(W / DW, H / DH), extra = H / k - DH, notch = (H - safe.yMax) / k;
            float y0 = Mathf.Clamp(Mathf.Max(notch * .9f, extra * .32f), 0, Mathf.Min(90, extra)), x0 = (W / k - DW) / 2; Frame(new Vector2(x0 * k, y0 * k), k); if (!Paint) return;
            float top = -y0, bot = H / k - y0, end = Mathf.Min(bot, 2044 - 90), v0 = 1 - (90 + end) / 2044, v1 = 1 - (90 + top) / 2044;
            Part2D(new Rect(0, top, DW, end - top), t, new Rect(0, v0, 1, v1 - v0));
            if (bot > end) Part2D(new Rect(0, end - 1, DW, bot - end + 2), t, new Rect(0, .0005f, 1, .0005f));
            if (x0 > .5f) { Part2D(new Rect(-x0, top, x0 + 1, bot - top), t, new Rect(.001f, v0, .001f, v1 - v0)); Part2D(new Rect(DW - 1, top, x0 + 1, bot - top), t, new Rect(.998f, v0, .001f, v1 - v0)); }
        }
        bool Covered { get { return state == St.Menu || state == St.Paused || cardUp; } } // the 3D board is not visible
        void OnGUI()
        {
            if (cam == null || prog == null) return;
            Layout(); var old = GUI.matrix;
            if (!ready) { Sheet("s_loading"); Pill(new Rect(158, 1492, Mathf.Max(52, 634 * bootP), 50), "loadfill"); TC(470, 1444, 600, 46, "Loading...  " + (int)(bootP * 100) + "%", White, Line); GUI.matrix = old; return; }
            if (state == St.Menu) DrawPage();
            else if (state == St.Paused) DrawPause();
            else if (cardUp) { if (state == St.Won) DrawWon(); else DrawLost(); }
            else { Frame(new Vector2(safe.xMin, Screen.height - safe.yMax), S); DrawHud(); }
            if (popup != null) DrawPopup();
            if (toastT > 0)
            {
                float a = Mathf.Clamp01(toastT * 4);
                if (Covered) { var r = new Rect(120, 780, 700, 100); Nine(r, "white", 50, 31, new Color(.13f, .05f, .33f, .94f * a)); Txt(new Rect(r.x + 30, r.y, 640, 96), toastText, 40, new Color(1, .9f, .4f, a), None); }
                else TC(vw / 2, vh * .3f, vw - 40, 66, toastText, new Color(1f, .9f, .3f, a), new Color(.23f, .06f, .5f, a));
            }
            if (fade > 0 && Paint) { GUI.matrix = Matrix4x4.identity; org = Vector2.zero; sc = 1; Box(new Rect(0, 0, Screen.width, Screen.height), new Color(.03f, .02f, .12f, fade * .8f)); }
            GUI.matrix = old;
        }

        // currency numbers; y = middle of the row
        void Wallet(float y, bool home = false)
        {
            int l = Lives(); TC(home ? 62 : 65, y, 60, 34, l.ToString(), White, ThemeData.Hex(0x9c0f14));
            TC(home ? 156 : 152, y, 92, 31, l >= MAXL ? "Full" : LifeClock(), White, Line); TC(home ? 431 : 428, y, 108, 32, N(prog.coins), White, Line); TC(home ? 693 : 704, y, 84, 32, N(prog.gems), White, Line);
        }

        void DrawHud()
        {
            bool play = state == St.Play; var top = Pic("hud_top"); float notch = (Screen.height - safe.yMax) / S + 1;
            Part2D(new Rect(-30, -notch, vw + 60, notch + 1), top, new Rect(.5f, .994f, .001f, .002f)); if (cx > 1) Part2D(new Rect(-30, 0, vw + 60, 196), top, new Rect(.002f, .04f, .001f, .96f));
            Img(new Rect(cx, 0, 940, 204), top); Wallet2();
            if (Hot(new Rect(cx + 836, 0, 94, 94), play, 47)) PauseGame();
            TC(cx + 133, 150, 190, 36, "Level " + level, White, Line);
            // progress to the stars: shots that are left
            float fr = movesMax > 0 ? Mathf.Clamp01(moves / (float)movesMax) : 0, bx = fr < .2f ? Mathf.Lerp(279, 470, fr / .2f) : fr < .4f ? Mathf.Lerp(470, 564, (fr - .2f) / .2f) : Mathf.Lerp(564, 634, (fr - .4f) / .6f);
            Pill(new Rect(cx + 277, 141, Mathf.Max(26, bx - 275), 27), "loadfill"); float[] at = { 379, 470, 564 }; int have = StarsFor();
            for (int i = 0; i < 3; i++) Icon(cx + at[i], 138, 52, i < have ? "i_star" : "star_empty");
            TC(cx + 830, 150, 142, 33, Mathf.Max(0, total - CountCells()) + "/" + total, White, Line);

            // moves on the wooden board
            var a = WorldUI(6.2f, SHOOT_Y - 1.75f, 1); float u = Mathf.Abs(WorldUI(MX + 1, SHOOT_Y, 1).x - WorldUI(MX, SHOOT_Y, 1).x) / 49.5f; TC(a.x, a.y, 150 * u, 78 * u, Mathf.Max(0, moves).ToString(), moves <= 5 ? new Color(1, .5f, .4f) : White, ThemeData.Hex(0x3d1208));
            // next drop and score
            float cy = WorldUI(0, DEAD_Y - 1.35f, 0).y, lx = Mathf.Max(8, WorldUI(-9, 0, 0).x), rx = Mathf.Min(vw - 8, WorldUI(9, 0, 0).x);
            Chip(new Rect(lx, cy - 27, 226, 54), iceShots > 0 ? "i_ice" : "i_time", iceShots > 0 ? "Frozen: " + iceShots : (every - shots % every) + (every - shots % every == 1 ? " shot" : " shots"));
            Chip(new Rect(rx - 226, cy - 27, 226, 54), "i_trophy", N(score));
            var sp = WorldUI(2.9f, SHOOT_Y - 3.4f, 0); swapRect = new Rect(sp.x - 42, sp.y - 42, 84, 84); Img(swapRect, Pic("swap"));
            if (Hot(swapRect, play && moving == null)) { Swap(); sfx.Play("swap"); }

            // boosters
            float ty = vh - 198, px = cx + 15; Img(new Rect(px, ty, 910, 188), Pic("hud_boost"));
            bool full = charge >= POWER_NEED; float q = full ? 1 : charge / (float)POWER_NEED; Nine(new Rect(px + 255, ty - 9, 400, 20), "white", 10, 31, new Color(.1f, .04f, .3f, .95f)); if (q > 0) Pill(new Rect(px + 258, ty - 6, Mathf.Max(14, 394 * q), 14), "loadfill");
            bool can = play && moving == null && cur != null && cur.kind == "normal";
            for (int i = 0; i < 5; i++)
            {
                bool on = can && (full || prog.inv[i] > 0); float x = px + 123 + i * 166.3f, y = ty + 94, s = 142 * (full && on ? 1 + .04f * Mathf.Sin(clock * 7 + i) : 1); Img(new Rect(x - s / 2, y - s / 2, s, s), Pic("b" + i), on || !play ? White : new Color(.35f, .35f, .42f));
                if (Hot(new Rect(x - 71, y - 71, 142, 142), can)) { if (on) UseBooster(BK[i]); else Toast("Get more " + BN[i] + " in the Store"); }
                Img(new Rect(x + 24, y + 12, 58, 58), Pic("badge")); TC(x + 53, y + 41, 52, full ? 22 : 34, full ? "FREE" : prog.inv[i].ToString(), White, ThemeData.Hex(0x8e0f12));
            }
            if (hintT > 0 && play) { var r = new Rect(vw / 2 - 330, WorldUI(0, DEAD_Y, 0).y - 150, 660, 116); Nine(r, "white", 40, 31, new Color(.2f, .07f, .45f, .93f)); Txt(new Rect(r.x + 30, r.y + 4, 600, 106), hintText, 32, White, None, TextAnchor.MiddleCenter, true); }
        }
        void Wallet2() { if (cx > 1) { var o = org; Frame(o + new Vector2(cx * sc, 0), sc); Wallet(46); Frame(o, sc); } else Wallet(46); }
        void Chip(Rect r, string icon, string s) { Nine(r, "white", 27, 31, new Color(.1f, .05f, .34f, .82f)); Icon(r.x + 30, r.center.y, 42, icon); Txt(new Rect(r.x + 56, r.y, r.width - 72, r.height - 2), s, 30, White, None); }

        // ---------- world-space art: background, dragon, wooden board, drifting motes ----------
        Material bgMat; Mesh moteMesh; Vector3[] motePos, moteV; GameObject moteGo; Material moteMat; float cheerT; string bgName;
        static Mesh Quad()
        {
            var m = new Mesh(); m.vertices = new[] { new Vector3(-.5f, -.5f, 0), new Vector3(-.5f, .5f, 0), new Vector3(.5f, .5f, 0), new Vector3(.5f, -.5f, 0) };
            m.uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) }; m.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            m.triangles = new[] { 0, 1, 2, 0, 2, 3 }; m.RecalculateBounds(); return m;
        }
        void BuildArt()
        {
            bgMesh = Quad(); bgMesh.MarkDynamic(); bgMat = Visuals.Sprite(); bgMat.renderQueue = 2900;
            bgQuad = new GameObject("Background"); bgQuad.transform.SetParent(cam.transform, false);
            bgQuad.AddComponent<MeshFilter>().sharedMesh = bgMesh; bgQuad.AddComponent<MeshRenderer>().sharedMaterial = bgMat;
            quad = Quad(); BuildMascot(); BuildShadows();
            const int N = 28; motePos = new Vector3[N]; moteV = new Vector3[N * 4]; var uv = new Vector2[N * 4]; var tr = new int[N * 6]; var col = new Color[N * 4];
            for (int i = 0; i < N; i++)
            {
                motePos[i] = new Vector3(Random.Range(-16f, 16f), Random.Range(-20f, 20f), Random.Range(3f, 12f));
                uv[i * 4 + 1] = Vector2.up; uv[i * 4 + 2] = Vector2.one; uv[i * 4 + 3] = Vector2.right;
                for (int j = 0; j < 4; j++) col[i * 4 + j] = Color.white;
                int[] q = { 0, 1, 2, 0, 2, 3 }; for (int j = 0; j < 6; j++) tr[i * 6 + j] = i * 4 + q[j];
            }
            moteMesh = new Mesh { vertices = moteV, uv = uv, colors = col, triangles = tr }; moteMesh.MarkDynamic(); moteMesh.bounds = new Bounds(Vector3.zero, Vector3.one * 200);
            moteMat = Visuals.Sprite(); moteMat.mainTexture = Art.Dot(); moteMat.renderQueue = 2940;
            moteGo = new GameObject("Motes"); moteGo.transform.SetParent(sceneRoot, false); moteGo.AddComponent<MeshFilter>().sharedMesh = moteMesh; moteGo.AddComponent<MeshRenderer>().sharedMaterial = moteMat;
        }
        void ThemeArt(ThemeData t)
        {
            string n = "bg" + System.Array.IndexOf(Themes.All, t); if (n != bgName) { bgMat.mainTexture = null; if (bgName != null) Drop(bgName); bgName = n; bgMat.mainTexture = Pic(n); }
            var c = Color.Lerp(t.rail, Color.white, .5f); c.a = .5f; moteMat.color = c; Shader.SetGlobalColor("_EnvSky", t.bg); Shader.SetGlobalColor("_EnvGnd", t.gnd); FitBackground();
        }
        static void Drop(string n) { Texture2D t; if (pics.TryGetValue(n, out t) && t != null) { pics.Remove(n); Resources.UnloadAsset(t); } }
        void FitBackground()
        {
            float D = 400, h = 2 * D * Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad), asp = Screen.width / (float)Mathf.Max(1, Screen.height), own = DW / DH;
            bgQuad.transform.localPosition = new Vector3(0, 0, D); bgQuad.transform.localRotation = Quaternion.identity; bgQuad.transform.localScale = new Vector3(h * asp * 1.02f, h * 1.02f, 1);
            float u = Mathf.Min(1, asp / own) / 2, v = Mathf.Min(1, own / asp) / 2; // cover, keep the middle
            bgMesh.uv = new[] { new Vector2(.5f - u, .5f - v), new Vector2(.5f - u, .5f + v), new Vector2(.5f + u, .5f + v), new Vector2(.5f + u, .5f - v) };
        }
        void UpdateArt(float dt)
        {
            int ti = Themes.IndexFor(level); Vector3 v = ti == 1 ? new Vector3(0, -2, 0) : new Vector3(0, 1.4f, 0);
            for (int i = 0; i < motePos.Length; i++)
            {
                var p = motePos[i] + (v * (.5f + (i % 5) * .25f) + new Vector3(Mathf.Sin(clock * .7f + i), Mathf.Cos(clock * .5f + i) * .5f, 0) * .5f) * dt;
                p.x = Mathf.Repeat(p.x + 16, 32) - 16; p.y = Mathf.Repeat(p.y + 20, 40) - 20; motePos[i] = p;
                float s = .16f + (i % 4) * .07f; moteV[i * 4] = p + new Vector3(-s, -s); moteV[i * 4 + 1] = p + new Vector3(-s, s); moteV[i * 4 + 2] = p + new Vector3(s, s); moteV[i * 4 + 3] = p + new Vector3(s, -s);
            }
            moteMesh.vertices = moteV;
        }
    }
}
