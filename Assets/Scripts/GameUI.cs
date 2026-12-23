using System.Collections.Generic;
using UnityEngine;

namespace Bubble3D
{
    // Mobile UI and touch input. Everything is laid out in virtual units inside the phone's safe area.
    public partial class GameController
    {
        const float TOPBAR = 70f, TRAY = 124f;
        float S = 1, vw = 440, vh = 800; Rect safe;     // pixels per unit, safe area size in units
        float insL, insT, insR, insB;                    // notch / gesture bar insets in units
        static readonly Color Cream = new Color(1f, 0.957f, 0.863f), Gold = new Color(1f, 0.79f, 0.24f), Dark = new Color(0.16f, 0.09f, 0.03f);

        void Layout()
        {
            safe = Screen.safeArea; if (safe.width < 1 || safe.height < 1) safe = new Rect(0, 0, Screen.width, Screen.height);
            S = Mathf.Min(safe.width / 440f, safe.height / 760f); vw = safe.width / S; vh = safe.height / S;
            insL = safe.xMin / S; insR = (Screen.width - safe.xMax) / S; insB = safe.yMin / S; insT = (Screen.height - safe.yMax) / S;
        }
        Vector2 ToUI(Vector2 px) { return new Vector2((px.x - safe.xMin) / S, (safe.yMax - px.y) / S); }
        Vector2 WorldUI(float x, float y, float z) { return ToUI(cam.WorldToScreenPoint(new Vector3(x, y, z))); }

        // ---------- touch / mouse / keys (called from Update) ----------
        bool aiming, mapDrag; Vector2 lastPtr, downPos; float mapScroll, mapVel, dragDist; Rect swapRect;
        void HandleInput(float dt) { Pointer(Input.mousePosition, Input.GetMouseButtonDown(0), Input.GetMouseButton(0), Input.GetMouseButtonUp(0), dt); }
        void Pointer(Vector2 px, bool down, bool held, bool up, float dt)
        {
            var p = ToUI(px);
            if (Input.touchCount > 1) { aiming = false; down = false; } // second finger cancels the shot
            if (down) { downPos = p; dragDist = 0; }
            if (held) dragDist = Mathf.Max(dragDist, (p - downPos).magnitude);

            if (state == St.Play)
            {
                bool area = p.y > TOPBAR && p.y < vh - TRAY && !swapRect.Contains(p);
                if (down && area) aiming = true;
                if (aiming || (Input.mousePresent && Input.touchCount == 0 && area && (px - lastPtr).sqrMagnitude > 0.5f)) AimAt(px);
                if (up && aiming) { aiming = false; if (p.y < vh - TRAY) Shoot(); } // slide down to the tray to cancel
                float turn = (Input.GetKey(KeyCode.LeftArrow) ? 1 : 0) - (Input.GetKey(KeyCode.RightArrow) ? 1 : 0);
                if (turn != 0) { angle = ClampA(angle + turn * 1.5f * dt); UpdateGuide(); }
                if (Input.GetKeyDown(KeyCode.Space)) Shoot();
            }
            else aiming = false;

            if (state == St.Map)
            {
                if (down) { mapDrag = p.y > TOPBAR; mapVel = 0; }
                if (mapDrag && held && !down) { float dy = (px.y - lastPtr.y) / S; mapScroll += dy; mapVel = Mathf.Lerp(mapVel, dy / Mathf.Max(dt, 0.001f), 0.4f); }
                else { mapScroll += mapVel * dt; mapVel *= Mathf.Exp(-4f * dt); }
                if (up) mapDrag = false;
                mapScroll -= Input.mouseScrollDelta.y * 60f;
                mapScroll = Mathf.Clamp(mapScroll, 0, MapMax());
            }
            // Escape is also the Android back button
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
            {
                if (state == St.Play) PauseGame(); else if (state == St.Paused) Resume(); else if (state == St.Map) CloseMap();
                else if (state == St.Menu && Input.GetKeyDown(KeyCode.Escape)) Application.Quit();
            }
            lastPtr = px;
        }
        void PauseGame() { if (state != St.Play || moving != null) return; aiming = false; state = St.Paused; UpdateGuide(); }
        void Resume() { state = St.Play; UpdateGuide(); }
        void OnApplicationPause(bool p) { if (p && prog != null) PauseGame(); }
        void CloseMap() { if (mapFrom == St.Paused) state = St.Paused; else ShowStart(); }

        // ---------- drawing helpers ----------
        static GUIStyle st; readonly GUIContent gc = new GUIContent();
        void Img(Rect r, Texture t) { Img(r, t, Color.white); }
        void Img(Rect r, Texture t, Color c) { if (Event.current.type != EventType.Repaint) return; var o = GUI.color; GUI.color = c; GUI.DrawTexture(r, t, ScaleMode.StretchToFill, true); GUI.color = o; }
        void Box(Rect r, Color c) { Img(r, Texture2D.whiteTexture, c); }
        // nine-slice; b = border in units, all sliced textures have 2 px per unit
        void Nine(Rect r, Texture2D t, float b, Color c)
        {
            if (Event.current.type != EventType.Repaint) return;
            float k = Mathf.Min(1, Mathf.Min(r.width, r.height) / (2 * b)), q = b * k, u = b * 2 / t.width, v = b * 2 / t.height; var o = GUI.color; GUI.color = c;
            float[] xs = { r.x, r.x + q, r.xMax - q, r.xMax }, ys = { r.y, r.y + q, r.yMax - q, r.yMax };
            for (int i = 0; i < 4; i++) { xs[i] = Mathf.Round(xs[i] * S) / S; ys[i] = Mathf.Round(ys[i] * S) / S; } // whole pixels, no seams
            float[] us = { 0, u, 1 - u, 1 }, vs = { 1, 1 - v, v, 0 };
            for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++)
                    GUI.DrawTextureWithTexCoords(new Rect(xs[i], ys[j], xs[i + 1] - xs[i], ys[j + 1] - ys[j]), t, new Rect(us[i], vs[j + 1], us[i + 1] - us[i], vs[j] - vs[j + 1]), true);
            GUI.color = o;
        }
        // text is drawn at real pixel size so it stays sharp on every phone; single lines shrink to fit
        void Txt(Rect r, string s, float size, Color c, TextAnchor al = TextAnchor.MiddleCenter, bool wrap = false, bool shadow = true)
        {
            if (Event.current.type != EventType.Repaint || string.IsNullOrEmpty(s)) return;
            if (st == null) { var f = Resources.Load<Font>("Fonts/LilitaOne"); st = new GUIStyle { font = f != null ? f : GUI.skin.font, fontStyle = f != null ? FontStyle.Normal : FontStyle.Bold }; }
            gc.text = s; st.wordWrap = wrap; st.alignment = al; st.fontSize = Mathf.Max(6, Mathf.RoundToInt(size * S));
            var m = GUI.matrix; GUI.matrix = Matrix4x4.identity;
            var p = new Rect((r.x + insL) * S, (r.y + insT) * S, r.width * S, r.height * S);
            if (!wrap) { float w = st.CalcSize(gc).x; if (w > p.width) st.fontSize = Mathf.Max(6, (int)(st.fontSize * p.width / w)); }
            else for (int i = 0; i < 12 && st.CalcHeight(gc, p.width) > p.height; i++) st.fontSize = Mathf.Max(6, st.fontSize - Mathf.Max(1, st.fontSize / 14));
            if (shadow) { float o = Mathf.Max(1, size * S * 0.07f); st.normal.textColor = new Color(0.1f, 0.05f, 0, 0.6f * c.a); GUI.Label(new Rect(p.x, p.y + o, p.width, p.height), gc, st); }
            st.normal.textColor = c; GUI.Label(p, gc, st); GUI.matrix = m;
        }
        static Texture2D Green { get { return Art.Button("green", 0x7bea6a, 0x2fb544, 0x17782a); } }
        static Texture2D Blue { get { return Art.Button("blue", 0x6fd3ff, 0x2a8fe0, 0x16538f); } }
        static Texture2D Orange { get { return Art.Button("orange", 0xffc56a, 0xff8a1f, 0xb04e00); } }
        static Texture2D Pink { get { return Art.Button("pink", 0xff8fb6, 0xff3f7f, 0xa3184a); } }
        static Texture2D Gray { get { return Art.Button("gray", 0xc3cfdb, 0x7d8ea1, 0x46525f); } }

        bool Btn(Rect r, string label, Texture2D tex, bool on = true, float fs = 21, string icon = null)
        {
            bool hit = on && GUI.Button(r, GUIContent.none, GUIStyle.none);
            var e = Event.current;
            if (e.type == EventType.Repaint)
            {
                if (on && Input.GetMouseButton(0) && r.Contains(e.mousePosition) && r.Contains(downPos)) r.y += 3;
                Nine(r, tex, 21, on ? Color.white : new Color(0.55f, 0.55f, 0.6f, 1));
                var c = on ? Color.white : new Color(1, 1, 1, 0.55f);
                if (icon != null && label == null) { float q = Mathf.Min(r.width, r.height) * 0.56f; Img(new Rect(r.center.x - q / 2, r.center.y - q / 2 - 2, q, q), Art.Icon(icon), c); }
                else if (icon != null) { float q = r.height * 0.52f; Img(new Rect(r.center.x - q / 2, r.y + 5, q, q), Art.Icon(icon), c); Txt(new Rect(r.x + 4, r.yMax - 28, r.width - 8, 20), label, fs, c); }
                else Txt(new Rect(r.x + 8, r.y, r.width - 16, r.height - 5), label, fs, c);
            }
            return hit;
        }
        void StarRow(float cx, float y, float size, float gap, int n)
        { for (int i = 0; i < 3; i++) Img(new Rect(cx + (i - 1) * gap - size / 2, y, size, size), Art.Icon("star"), i < n ? Color.white : new Color(0.22f, 0.2f, 0.22f, 0.9f)); }

        // ---------- screens ----------
        void OnGUI()
        {
            if (cam == null || theme == null) return;
            Layout();
            var old = GUI.matrix; GUI.matrix = Matrix4x4.TRS(new Vector3(Mathf.Round(safe.xMin), Mathf.Round(Screen.height - safe.yMax), 0), Quaternion.identity, new Vector3(S, S, 1));
            if (state == St.Map) DrawMap();
            else
            {
                DrawHud();
                if (toastT > 0) Txt(new Rect(10, vh * 0.3f, vw - 20, 60), toastText, 32, new Color(1f, 0.89f, 0.48f, Mathf.Clamp01(toastT * 4)));
                if (hintT > 0 && state == St.Play)
                {
                    float w = Mathf.Min(400, vw - 40); var r = new Rect(vw / 2 - w / 2, WorldUI(0, DEAD_Y, 0).y - 78, w, 62);
                    Nine(r, Art.WoodCard(), 26, Color.white); Txt(new Rect(r.x + 18, r.y + 6, w - 36, 46), hintText, 15, Cream, TextAnchor.MiddleCenter, true);
                }
                if (state == St.Paused) DrawPause();
                else if (state != St.Play && cardTitle != null) DrawCard();
            }
            GUI.matrix = old;
        }

        void DrawHud()
        {
            bool play = state == St.Play;
            // top plank (extends under the notch)
            Img(new Rect(-insL, -insT, vw + insL + insR, TOPBAR + insT), Art.WoodBar()); Box(new Rect(-insL, TOPBAR - 5, vw + insL + insR, 5), Dark);
            if (Btn(new Rect(8, 8, 50, 50), null, Blue, play, 20, "pause")) PauseGame();
            Txt(new Rect(62, 4, 88, 34), score.ToString(), 27, Color.white);
            Txt(new Rect(62, 38, 88, 20), "Level " + level, 13, Cream);
            float fr = movesMax > 0 ? Mathf.Max(0, moves) / (float)movesMax : 0;
            float p = fr < .2f ? fr / .2f * .33f : fr < .4f ? .33f + (fr - .2f) / .2f * .33f : .66f + (fr - .4f) / .6f * .34f;
            float bx = 158, bw = vw - bx - 62;
            Nine(new Rect(bx, 20, bw, 26), Art.Pill(), 13, Color.white);
            Color[] seg = { new Color(1, .35f, .3f), Gold, new Color(.3f, .86f, .42f) };
            for (int i = 0; i < 3; i++) { float a = i / 3f, b = Mathf.Min(p, (i + 1) / 3f); if (b > a) { var r = new Rect(bx + 5 + (bw - 10) * a, 26, (bw - 10) * (b - a), 14); Box(r, seg[i]); Box(new Rect(r.x, r.y, r.width, 5), new Color(1, 1, 1, .3f)); } }
            float[] at = { .17f, .5f, .83f }, th = { 0, .33f, .66f };
            for (int i = 0; i < 3; i++) Img(new Rect(bx + bw * at[i] - 15, 17, 30, 30), Art.Icon("star"), i == 0 || p >= th[i] ? Color.white : new Color(.28f, .24f, .24f, 1));
            Img(new Rect(vw - 45, 6, 28, 28), Art.Icon("bub")); Txt(new Rect(vw - 58, 36, 54, 24), CountCells().ToString(), 18, Color.white);

            // hanging tags
            Tag(new Rect(12, TOPBAR + 8, 108, 34), "down", (every - shots % every) + " shot", Color.white);
            Tag(new Rect(vw - 86, TOPBAR + 8, 74, 34), "flame", "x" + Mathf.Max(1, combo), combo > 1 ? Gold : Color.white);

            // basket with remaining shots, swap button
            float u = Mathf.Abs(WorldUI(MX + 1, SHOOT_Y, 0).x - WorldUI(MX, SHOOT_Y, 0).x);
            var bp = WorldUI(5.7f, SHOOT_Y - 0.2f, 0); float q = 3.7f * u; var br = new Rect(bp.x - q / 2, bp.y - q * .45f, q, q * .95f);
            Img(br, Art.Basket()); Txt(new Rect(br.x, br.y + q * .24f, q, q * .6f), Mathf.Max(0, moves).ToString(), q * .42f, moves <= 5 ? new Color(1, .54f, .48f) : Color.white);
            var sp = WorldUI(-8.2f, SHOOT_Y - 2.7f, 0); swapRect = new Rect(Mathf.Max(8, sp.x - 25), sp.y - 25, 50, 50);
            if (Btn(swapRect, null, Blue, play && moving == null, 16, "swap")) { Swap(); sfx.Play("swap"); }

            // bottom tray (extends under the gesture bar)
            float ty = vh - TRAY;
            Img(new Rect(-insL, ty, vw + insL + insR, TRAY + insB), Art.WoodBar()); Box(new Rect(-insL, ty, vw + insL + insR, 5), new Color(.88f, .7f, .43f));
            int stored = charge / POWER_NEED, lit = stored > 0 ? 5 : charge * 5 / POWER_NEED; float pulse = stored > 0 ? 1 + .06f * Mathf.Sin(clock * 7) : 1;
            for (int i = 0; i < 5; i++) { float w = 46 * pulse, h = 22 * pulse; Img(new Rect(vw / 2 + (i - 2) * 56 - w / 2, ty + 23 - h / 2, w, h), Art.Slot(i < lit)); }
            if (stored > 1) Txt(new Rect(vw / 2 + 142, ty + 11, 40, 24), "x" + stored, 17, Gold);
            bool can = play && moving == null && cur != null && cur.kind == "normal" && charge >= POWER_NEED;
            string[] ks = { "bomb", "rainbow", "fire" }, ns = { "Bomb", "Rainbow", "Fire" };
            for (int i = 0; i < 3; i++) if (Btn(new Rect(vw / 2 + (i - 1) * 112 - 50, ty + 42, 100, 74), ns[i], Blue, can, 14, ks[i])) UseBooster(ks[i]);
        }
        void Tag(Rect r, string icon, string s, Color c)
        {
            Box(new Rect(r.x + 16, r.y - 12, 3, 15), new Color(.91f, .82f, .6f)); Box(new Rect(r.xMax - 19, r.y - 12, 3, 15), new Color(.91f, .82f, .6f));
            Nine(r, Art.WoodCard(), 17, Color.white); Img(new Rect(r.x + 8, r.y + 5, 22, 22), Art.Icon(icon)); Txt(new Rect(r.x + 31, r.y, r.width - 38, r.height - 2), s, 16, c);
        }

        void Dim() { Box(new Rect(-insL, -insT, vw + insL + insR, vh + insT + insB), new Color(0, 0, 0, .5f)); }
        Rect Card(float h, string title)
        {
            Dim(); float w = Mathf.Min(400, vw - 32); var r = new Rect(vw / 2 - w / 2, Mathf.Max(96, vh / 2 - h / 2 + 30), w, h);
            if (Event.current.type == EventType.Repaint) // mascot peeking over the card
            { var m = Art.Mascot(); GUI.DrawTextureWithTexCoords(new Rect(vw / 2 - 58, r.y - 98, 116, 106), m, new Rect(0, 1 - 183f / 230f, 1, 183f / 230f), true); }
            Nine(r, Art.WoodCard(), 26, Color.white);
            Img(new Rect(r.x - 8, r.y - 24, w + 16, 60), Art.Ribbon()); Txt(new Rect(r.x + 26, r.y - 24, w - 52, 52), title, 27, Color.white);
            return r;
        }
        void DrawCard()
        {
            bool menu = state == St.Menu; var r = Card(menu ? 372 : 330, cardTitle); float y = r.y + 46;
            if (menu)
            {
                Txt(new Rect(r.x + 16, y, r.width - 32, 48), "Bubble", 44, new Color(.62f, .92f, 1f)); Txt(new Rect(r.x + 16, y + 46, r.width - 32, 48), "Shooter 3D", 44, Gold); y += 104;
            }
            else if (cardStars >= 0) { StarRow(r.center.x, y, 76, 88, cardStars); y += 88; } else y += 20;
            float n = cardButtons.Count, bw = n < 2 ? 200 : (r.width - 40 - (n - 1) * 8) / n, by = r.yMax - 84;
            Txt(new Rect(r.x + 22, y, r.width - 44, by - y - 8), cardText, 17, Cream, TextAnchor.MiddleCenter, true);
            for (int i = 0; i < n; i++)
                if (Btn(new Rect(r.center.x - (n * bw + (n - 1) * 8) / 2 + i * (bw + 8), by, bw, 60), cardButtons[i].Key, i == 0 ? Green : cardButtons[i].Key == "Map" ? Orange : Blue, true, n < 2 ? 26 : 19))
                { sfx.Play("click"); cardButtons[i].Value(); break; }
        }
        void DrawPause()
        {
            var r = Card(346, "Ruko zara"); float x = r.x + 34, w = r.width - 68, y = r.y + 50;
            if (Btn(new Rect(x, y, w, 58), "Aage khelo", Green)) Resume();
            else if (Btn(new Rect(x, y + 68, w, 58), "Phir se shuru", Blue)) PlayLevel(level);
            else if (Btn(new Rect(x, y + 136, w, 58), "Level map", Orange)) ShowMap();
            else if (Btn(new Rect(x, y + 204, w, 58), "Awaaz: " + (sfx.muted ? "band" : "chalu"), Pink)) { sfx.muted = !sfx.muted; PlayerPrefs.SetInt("bubble3d-mute", sfx.muted ? 1 : 0); PlayerPrefs.Save(); }
        }

        // ---------- level map: level 1 at the bottom, scroll up ----------
        const float RESET = 90;
        float MapZoom() { return vw / Art.MW; }
        float MapMax() { return Mathf.Max(0, Themes.All.Length * Art.RH * MapZoom() + RESET - (vh + insB - TOPBAR)); }
        void ScrollToCurrent()
        {
            Layout(); int k = Mathf.Clamp(prog.unlocked, 1, Levels.TOTAL) - 1;
            float y = ((Themes.All.Length - 1 - k / 20) * Art.RH + Art.NodeXY(k % 20).y) * MapZoom();
            mapScroll = Mathf.Clamp(y - (vh - TOPBAR) / 2, 0, MapMax()); mapVel = 0; resetArm = false;
        }
        bool resetArm; float resetT;
        void DrawMap()
        {
            float z = MapZoom(), viewH = vh + insB; int pick = -1, total = 0; bool tap = dragDist < 12;
            // header controls get events first, but are painted last
            bool close = Event.current.type != EventType.Repaint && GUI.Button(new Rect(8, 9, 50, 50), GUIContent.none, GUIStyle.none);
            if (Event.current.type != EventType.Repaint && Event.current.isMouse && Event.current.mousePosition.y < TOPBAR) { if (close) CloseMap(); return; }
            Box(new Rect(-insL, -insT, vw + insL + insR, vh + insT + insB), Art.MapBottom(0));
            for (int i = 1; i <= Levels.TOTAL; i++) total += prog.stars[i];
            for (int t = 0; t < Themes.All.Length; t++)
            {
                float oy = TOPBAR - mapScroll + (Themes.All.Length - 1 - t) * Art.RH * z;
                if (oy > viewH || oy + Art.RH * z < TOPBAR) continue;
                bool locked = Themes.FirstLevel(t) > prog.unlocked; int ss = 0;
                if (Event.current.type == EventType.Repaint) Img(new Rect(0, oy, Art.MW * z, Art.RH * z + 1), Art.MapRegion(t), locked ? new Color(.62f, .62f, .68f) : Color.white);
                for (int k = 0; k < 20; k++)
                {
                    int lv = t * 20 + k + 1, star = prog.stars[lv]; ss += star; var c = Art.NodeXY(k) * z; c.y += oy;
                    if (c.y < TOPBAR - 50 || c.y > viewH + 50) continue;
                    bool open = lv <= prog.unlocked, now = lv == prog.unlocked && star == 0; var r = new Rect(c.x - 38, c.y - 36, 76, 76);
                    if (open && GUI.Button(r, GUIContent.none, GUIStyle.none) && tap) pick = lv;
                    if (Event.current.type != EventType.Repaint) continue;
                    if (now) r.y += Mathf.Sin(clock * 5) * 4;
                    Img(r, !open ? Art.Node("lock", 0xc5ccd5, 0x7c8793, 0x3c444d) : now ? Art.Node("cur", 0xfff1b0, 0xffb400, 0x8a4a00) : lv % 5 == 0 ? Art.Node("red", 0xffc9b2, 0xff5a2e, 0x7a1a08) : Art.Node("blue", 0xaee8ff, 0x2a8fe0, 0x0c3a66));
                    if (open) { Txt(new Rect(r.x + 8, r.y + 6, 60, 50), lv.ToString(), 28, Color.white); StarRow(r.center.x, r.y + 56, 24, 23, star); }
                    else Img(new Rect(r.center.x - 14, r.y + 16, 28, 28), Art.Icon("lock"));
                }
                var rb = new Rect(vw / 2 - 150, oy + 12, 300, 62); Img(rb, Art.Ribbon());
                Txt(new Rect(rb.x + 26, rb.y + 3, 248, 28), Themes.All[t].name, 22, Color.white); Txt(new Rect(rb.x + 26, rb.y + 30, 248, 20), "Level " + (t * 20 + 1) + "-" + (t * 20 + 20) + "   " + ss + "/60 star", 13, Color.white);
            }
            float ry = TOPBAR - mapScroll + Themes.All.Length * Art.RH * z + 14;
            if (resetArm && Time.unscaledTime - resetT > 3) resetArm = false;
            if (ry < viewH && Btn(new Rect(vw / 2 - 130, ry, 260, 54), resetArm ? "Pakka? Dobara dabao" : "Progress mitao", Gray, true, 18) && tap)
            { if (!resetArm) { resetArm = true; resetT = Time.unscaledTime; } else { prog = new Progress(); prog.Save(); ScrollToCurrent(); } }
            // header
            Img(new Rect(-insL, -insT, vw + insL + insR, TOPBAR + insT), Art.WoodBar()); Box(new Rect(-insL, TOPBAR - 5, vw + insL + insR, 5), Dark);
            Btn(new Rect(8, 9, 50, 50), null, Pink, true, 20, "x");
            Txt(new Rect(66, 8, vw - 316, 50), "Level map", 24, Color.white, TextAnchor.MiddleLeft);
            PillBox(new Rect(vw - 244, 14, 116, 38), "star", total + "/" + Levels.TOTAL * 3); PillBox(new Rect(vw - 122, 14, 114, 38), "coin", prog.TotalBest().ToString());
            if (pick > 0) { sfx.Play("click"); PlayLevel(pick); }
        }
        void PillBox(Rect r, string icon, string s) { Nine(r, Art.Pill(), 17, Color.white); Img(new Rect(r.x + 5, r.y + 5, 28, 28), Art.Icon(icon)); Txt(new Rect(r.x + 35, r.y, r.width - 43, r.height), s, 17, Color.white); }

        // ---------- world-space art: background, mascot, drifting motes ----------
        Material bgMat; Transform mascotT; Mesh moteMesh; Vector3[] motePos, moteV; GameObject moteGo; Material moteMat; float cheerT;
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
            var mm = Visuals.Sprite(); mm.mainTexture = Art.Mascot(); mm.renderQueue = 2950;
            mascotT = new GameObject("Mascot").transform; mascotT.SetParent(sceneRoot, false);
            mascotT.gameObject.AddComponent<MeshFilter>().sharedMesh = Quad(); mascotT.gameObject.AddComponent<MeshRenderer>().sharedMaterial = mm;
            const int N = 60; motePos = new Vector3[N]; moteV = new Vector3[N * 4]; var uv = new Vector2[N * 4]; var tr = new int[N * 6]; var col = new Color[N * 4];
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
        void ThemeArt(ThemeData t) { bgMat.mainTexture = Art.Scenery(System.Array.IndexOf(Themes.All, t)); var c = Color.Lerp(t.rail, Color.white, .5f); c.a = .55f; moteMat.color = c; FitBackground(); }
        void FitBackground()
        {
            float D = 90, h = 2 * D * Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad), asp = Screen.width / (float)Mathf.Max(1, Screen.height);
            bgQuad.transform.localPosition = new Vector3(0, 0, D); bgQuad.transform.localRotation = Quaternion.identity; bgQuad.transform.localScale = new Vector3(h * asp * 1.02f, h * 1.02f, 1);
            float u = Mathf.Min(1, asp / .5f) / 2, v = Mathf.Min(1, .5f / asp) / 2; // cover, keep the middle
            bgMesh.uv = new[] { new Vector2(.5f - u, .5f - v), new Vector2(.5f - u, .5f + v), new Vector2(.5f + u, .5f + v), new Vector2(.5f + u, .5f - v) };
        }
        void UpdateArt(float dt)
        {
            cheerT = Mathf.Max(0, cheerT - dt); float hop = Mathf.Sin(Mathf.Clamp01(cheerT / .6f) * Mathf.PI), idle = Mathf.Sin(clock * 2.6f);
            mascotT.rotation = cam.transform.rotation; mascotT.localScale = new Vector3(5.4f * (1 + .012f * idle), 6.2f * (1 - .012f * idle + .05f * hop), 1);
            mascotT.position = new Vector3(MX, SHOOT_Y - .4f, 0) + cam.transform.up * (1.15f + .1f * idle + 1f * hop) + cam.transform.forward * 1.6f;
            int ti = Themes.IndexFor(level); Vector3 v = ti == 5 ? new Vector3(0, -2, 0) : ti == 8 ? new Vector3(0, -7, 0) : ti == 4 ? new Vector3(4, 0, 0) : ti == 2 ? Vector3.zero : new Vector3(0, 1.4f, 0);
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
