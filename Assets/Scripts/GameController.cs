using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Bubble3D
{
    // Game logic and 3D scene. UI and touch input are in GameUI.cs, 2D art in Art.cs.
    public partial class GameController : MonoBehaviour
    {
        // ---------- constants (same numbers as the web version) ----------
        const float R = 1f, ROWH = 1.7320508f;
        const int COLS = 9, MAXR = 24;
        const float LEFT = -9f, RIGHT = 9f, TOP = 13f, SHOOT_Y = -11.5f, DEAD_Y = -7.6f, MX = -5.6f;
        const int POWER_NEED = 18;
        const float VH = 800f; // virtual UI height

        enum St { Menu, Map, Play, Paused, Won, Over }
        class Cell { public int ci; public string kind; public int hp; public GameObject go; public GameObject shell; }
        class Ammo { public int ci; public string kind = "normal"; public GameObject go; public float vx, vy, x, y; public int burned; }
        class Fx { public GameObject go; public float t; public string type; public Vector3 v; public float size; }

        // ---------- state ----------
        St state = St.Menu, mapFrom = St.Menu;
        Progress prog;
        Sfx sfx;
        Camera cam;
        ThemeData theme; Skin skin;
        Cell[][] grid;
        Ammo cur, next, moving;
        readonly List<Fx> fx = new List<Fx>();
        int level = 1, nColors, moves, movesMax, every = 7, shots, drop, combo, charge, score;
        float angle = Mathf.PI / 2, shake, clock, camD = 40, camTy = 0.6f;
        int popIdx;
        string toastText = ""; float toastT;
        string hintText = ""; float hintT;
        HandLevel curLevel;

        // scene objects
        Transform sceneRoot, dynRoot;
        Material[] mats, coreMats;
        Material matStone, matStoneCr, matIce, matBomb, matRainbow, matFire, matWhite, matSpark;
        GameObject ceilGo, deadGo, railL, railR, bgQuad, barrelPivot;
        Material ceilMat, railMat, deadMat;
        readonly List<GameObject> dots = new List<GameObject>();
        Mesh bgMesh;
        // referenced so that code stripping keeps what CreatePrimitive needs on phones
        [NonSerialized] public BoxCollider keepBox; [NonSerialized] public CapsuleCollider keepCapsule;

        // ---------- setup ----------
        void Awake()
        {
            Application.targetFrameRate = 60;
            prog = Progress.Load();
            sfx = gameObject.AddComponent<Sfx>(); sfx.muted = PlayerPrefs.GetInt("bubble3d-mute", 0) == 1;
            Screen.orientation = ScreenOrientation.Portrait;
            BuildScene();
            level = Mathf.Min(prog.unlocked, Levels.TOTAL);
            StartLevel(level); // demo board behind the start card
            ShowStart();
        }

        void BuildScene()
        {
            sceneRoot = new GameObject("Scene").transform;
            dynRoot = new GameObject("Dynamic").transform;

            cam = Camera.main;
            if (cam == null) { var cg = new GameObject("Main Camera"); cg.tag = "MainCamera"; cam = cg.AddComponent<Camera>(); cg.AddComponent<AudioListener>(); }
            cam.clearFlags = CameraClearFlags.SolidColor; cam.fieldOfView = 50; cam.nearClipPlane = 0.1f; cam.farClipPlane = 200;
            cam.orthographic = false;
            // no tonemapping/vignette: keeps the candy colours true and saves battery on phones
            UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam).renderPostProcessing = false;

            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) l.gameObject.SetActive(false);
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional; sun.intensity = 1.05f; sun.color = Color.white;
            sun.transform.rotation = Quaternion.Euler(35, 25, 0); sun.transform.SetParent(sceneRoot);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.62f, 0.66f, 0.66f);

            matWhite = Visuals.Unlit(Color.white);
            matSpark = Visuals.Unlit(Color.white);
            matStone = Visuals.Lit(new Color(0.64f, 0.67f, 0.71f), 0.1f, 0f, Color.black);
            matStoneCr = Visuals.Lit(new Color(0.45f, 0.47f, 0.5f), 0.05f, 0f, Color.black);
            matIce = Visuals.Ice();
            matBomb = Visuals.Gloss(Color.white, 0.8f, Art.BombSkin());
            matFire = Visuals.Gloss(new Color(1f, 0.42f, 0.06f), 1f); matFire.SetColor("_EmissionColor", new Color(0.35f, 0.12f, 0f));
            matRainbow = Visuals.Gloss(Color.white, 1f, Art.RainbowSkin());

            BuildArt();

            // rails, ceiling, danger line
            railMat = Visuals.Lit(Color.white, 0.5f, 0.3f, Color.black);
            railL = Prim(PrimitiveType.Cylinder, railMat, new Vector3(LEFT - 0.1f, -1f, 0), new Vector3(0.4f, 14.5f, 0.4f), sceneRoot);
            railR = Prim(PrimitiveType.Cylinder, railMat, new Vector3(RIGHT + 0.1f, -1f, 0), new Vector3(0.4f, 14.5f, 0.4f), sceneRoot);
            railL.SetActive(false); railR.SetActive(false); // the screen edge is the wall now
            ceilMat = Visuals.Lit(Color.white, 0.4f, 0f, Color.black);
            ceilGo = Prim(PrimitiveType.Cube, ceilMat, new Vector3(0, TOP, 0.4f), new Vector3(19.6f, 1.2f, 1.8f), sceneRoot);
            deadMat = Visuals.Unlit(new Color(1f, 0.43f, 0.35f));
            deadGo = Prim(PrimitiveType.Cube, deadMat, new Vector3(0, DEAD_Y, 0), new Vector3(18f, 0.12f, 0.12f), sceneRoot);

            BuildCannon();

            // aim dots
            for (int i = 0; i < 46; i++)
            {
                var d = Visuals.MeshObject("spark", matWhite, sceneRoot); d.transform.localScale = Vector3.one * 0.13f; d.SetActive(false); dots.Add(d);
            }
        }

        GameObject Prim(PrimitiveType t, Material m, Vector3 pos, Vector3 scale, Transform parent)
        {
            var g = GameObject.CreatePrimitive(t);
            var c = g.GetComponent<Collider>(); if (c != null) Destroy(c);
            g.GetComponent<Renderer>().sharedMaterial = m;
            g.transform.SetParent(parent, false); g.transform.localPosition = pos; g.transform.localScale = scale;
            return g;
        }

        void ApplyTheme(ThemeData t)
        {
            theme = t; skin = Visuals.Skins[t.skin];
            cam.backgroundColor = t.bg;
            ThemeArt(t);
            railMat.color = t.rail;
            ceilMat.color = t.ceil;
            if (mats != null) foreach (var m in mats) Destroy(m);
            if (coreMats != null) foreach (var m in coreMats) Destroy(m);
            mats = new Material[t.pal.Length]; coreMats = new Material[t.pal.Length];
            for (int i = 0; i < t.pal.Length; i++)
            {
                mats[i] = Visuals.Gloss(t.pal[i], skin.flat || skin.geo == "donut" ? 0f : 1f); mats[i].SetColor("_EmissionColor", t.pal[i] * (skin.em > 0.4f ? 0.22f : 0f));
                coreMats[i] = Visuals.Unlit(t.pal[i]);
            }
        }

        // ---------- bubbles ----------
        GameObject MakeBubble(int ci, string kind)
        {
            GameObject go;
            if (kind != null && kind != "normal")
            {
                var m = kind == "bomb" ? matBomb : kind == "fire" ? matFire : matRainbow;
                go = Visuals.MeshObject("sphere", m, dynRoot);
                return go;
            }
            go = Visuals.MeshObject(skin.geo, mats[ci], dynRoot);
            if (skin.geo == "donut" || skin.geo == "cube" || skin.geo == "gem")
                go.transform.rotation = Quaternion.Euler(UnityEngine.Random.value * 35f, UnityEngine.Random.value * 360f, UnityEngine.Random.value * 35f);
            if (skin.extra == "ring")
            {
                var r = Visuals.MeshObject("ring", mats[ci], go.transform); r.transform.localScale = Vector3.one * 1f;
                r.transform.localRotation = Quaternion.Euler(70, 17, 0);
            }
            if (skin.extra == "core") Visuals.MeshObject("core", coreMats[ci], go.transform);
            return go;
        }

        Cell MakeCell(int ci, string kind)
        {
            if (kind == "stone")
            {
                var go = Visuals.MeshObject("lo", matStone, dynRoot); go.transform.localScale = Vector3.one * 0.98f;
                go.transform.rotation = UnityEngine.Random.rotation;
                return new Cell { ci = -1, kind = "stone", hp = 2, go = go };
            }
            var b = MakeBubble(ci, null);
            var cell = new Cell { ci = ci, kind = null, go = b };
            if (kind == "ice")
            {
                var sh = Visuals.MeshObject("dodeca", matIce, b.transform);
                sh.transform.localScale = Vector3.one * (1.13f / b.transform.localScale.x);
                sh.transform.rotation = UnityEngine.Random.rotation;
                cell.kind = "ice"; cell.shell = sh;
            }
            return cell;
        }

        Ammo NewLoaded(int ci, string kind = "normal") { return new Ammo { ci = ci, kind = kind, go = MakeBubble(ci, kind) }; }
        void Kill(GameObject g) { if (g != null) Destroy(g); }

        // ---------- grid helpers ----------
        int ColsIn(int r) { return r % 2 == 1 ? COLS - 1 : COLS; }
        float TopY() { return TOP - R - drop * ROWH; }
        Vector2 CellPos(int r, int c) { return new Vector2(LEFT + R + c * 2 * R + (r % 2 == 1 ? R : 0), TopY() - r * ROWH); }
        static readonly int[,] NOdd = { { 0, -1 }, { 0, 1 }, { -1, 0 }, { -1, 1 }, { 1, 0 }, { 1, 1 } };
        static readonly int[,] NEven = { { 0, -1 }, { 0, 1 }, { -1, -1 }, { -1, 0 }, { 1, -1 }, { 1, 0 } };
        List<int[]> Neighbors(int r, int c)
        {
            var o = r % 2 == 1 ? NOdd : NEven; var l = new List<int[]>(6);
            for (int i = 0; i < 6; i++)
            {
                int a = r + o[i, 0], b = c + o[i, 1];
                if (a >= 0 && a < MAXR && b >= 0 && b < ColsIn(a)) l.Add(new[] { a, b });
            }
            return l;
        }
        void EachCell(Action<int, int, Cell> f)
        {
            for (int r = 0; r < MAXR; r++) for (int c = 0; c < ColsIn(r); c++) if (grid[r][c] != null) f(r, c, grid[r][c]);
        }
        List<int[]> AllCells() { var l = new List<int[]>(); EachCell((r, c, b) => l.Add(new[] { r, c })); return l; }
        void PlaceMeshes()
        {
            EachCell((r, c, b) => { var p = CellPos(r, c); b.go.transform.position = new Vector3(p.x, p.y, 0); });
            ceilGo.transform.position = new Vector3(0, TopY() + R + 0.6f, 0.4f);
        }
        List<int> BoardColors() { var s = new HashSet<int>(); EachCell((r, c, b) => { if (b.kind != "stone") s.Add(b.ci); }); return new List<int>(s); }
        int CountCells() { int n = 0; EachCell((r, c, b) => n++); return n; }
        int RandColor() { var s = BoardColors(); return s.Count > 0 ? s[UnityEngine.Random.Range(0, s.Count)] : 0; }

        void PositionAmmo()
        {
            if (cur != null) { cur.go.transform.position = new Vector3(0, SHOOT_Y, -1.6f); cur.go.transform.localScale = Vector3.one * ScaleOfGo(cur.go, 0.88f); }
            if (next != null) { next.go.transform.position = new Vector3(MX, SHOOT_Y - 0.4f, -0.3f); next.go.transform.localScale = Vector3.one * ScaleOfGo(next.go, 0.9f); }
        }
        float ScaleOfGo(GameObject g, float k)
        {
            var mf = g.GetComponent<MeshFilter>(); string key = g.name; return Visuals.ScaleOf(key) * k;
        }

        void ClearAll()
        {
            if (grid != null) EachCell((r, c, b) => Kill(b.go));
            if (cur != null) Kill(cur.go); if (next != null) Kill(next.go); if (moving != null) Kill(moving.go);
            cur = next = moving = null;
            foreach (var f in fx) Kill(f.go); fx.Clear();
        }

        // ---------- level flow ----------
        void StartLevel(int lv)
        {
            ClearAll();
            level = lv; drop = 0; shots = 0; combo = 0; charge = 0; score = 0;
            cardTitle = null; aiming = false; hintT = 0;
            curLevel = Levels.Get(lv);
            ApplyTheme(Themes.For(lv));
            nColors = curLevel.colors; moves = movesMax = curLevel.moves; every = curLevel.every;
            grid = new Cell[MAXR][];
            for (int r = 0; r < MAXR; r++) grid[r] = new Cell[ColsIn(r)];
            for (int r = 0; r < curLevel.rows.Length; r++)
            {
                string row = curLevel.rows[r];
                for (int c = 0; c < row.Length && c < ColsIn(r); c++)
                {
                    char ch = row[c];
                    if (ch == '.') continue;
                    if (ch == 's') { grid[r][c] = MakeCell(0, "stone"); continue; }
                    int ci; string kind = null;
                    if (ch == 'x' || ch == 'i')
                    {
                        ci = UnityEngine.Random.Range(0, nColors);
                        if (UnityEngine.Random.value < 0.45f && c > 0 && grid[r][c - 1] != null && grid[r][c - 1].kind != "stone") ci = grid[r][c - 1].ci;
                        else if (UnityEngine.Random.value < 0.35f && r > 0)
                        {
                            foreach (var n in Neighbors(r, c))
                                if (n[0] < r && grid[n[0]][n[1]] != null && grid[n[0]][n[1]].kind != "stone") { ci = grid[n[0]][n[1]].ci; break; }
                        }
                        if (ch == 'i') kind = "ice";
                    }
                    else if (ch >= 'a' && ch <= 'f') { ci = ch - 'a'; kind = "ice"; }
                    else ci = ch - '0';
                    grid[r][c] = MakeCell(ci, kind);
                }
            }
            PlaceMeshes();
            cur = NewLoaded(RandColor()); next = NewLoaded(RandColor()); PositionAmmo();
            FitCamera();
        }

        void PlayLevel(int lv)
        {
            StartLevel(lv); state = St.Play; UpdateGuide();
            Toast(theme.name + " · Level " + lv + ": " + curLevel.name);
            if (!string.IsNullOrEmpty(curLevel.hint)) Hint(curLevel.hint);
            else if (lv == Themes.FirstLevel(Themes.IndexFor(lv)) && lv > 1) Hint("Naya theme: " + theme.name + "! " + theme.intro + ".");
        }

        int StarsFor() { float f = (float)moves / movesMax; return f >= 0.4f ? 3 : f >= 0.2f ? 2 : 1; }

        // card data
        string cardTitle, cardText; int cardStars = -1; List<KeyValuePair<string, Action>> cardButtons = new List<KeyValuePair<string, Action>>();
        void ShowCard(string title, string text, int stars, params KeyValuePair<string, Action>[] btns)
        { cardTitle = title; cardText = text; cardStars = stars; cardButtons = new List<KeyValuePair<string, Action>>(btns); }
        static KeyValuePair<string, Action> B(string s, Action a) { return new KeyValuePair<string, Action>(s, a); }

        void ShowStart()
        {
            state = St.Menu;
            ShowCard("Swagat hai!", "3 ya zyada same rang ke bubble milao aur phodo. Kam shots mein jeeto, zyada star pao. Ungli se nishana lagao, chhodte hi shot.", -1, B("Khelo", ShowMap));
        }
        void ShowMap() { mapFrom = state == St.Paused ? St.Paused : St.Menu; state = St.Map; ScrollToCurrent(); UpdateGuide(); }

        void LevelWon()
        {
            int bonus = moves * 50; score += 500 + bonus;
            int st = StarsFor();
            prog.stars[level] = Mathf.Max(prog.stars[level], st);
            prog.best[level] = Mathf.Max(prog.best[level], score);
            prog.unlocked = Mathf.Max(prog.unlocked, Mathf.Min(Levels.TOTAL, level + 1)); prog.Save();
            sfx.Play("win"); Toast("Level saaf!"); state = St.Won; UpdateGuide();
            bool last = level >= Levels.TOTAL; int lv = level; int total = prog.TotalBest();
            string text = "Score " + score + " (bache " + moves + " shots ka bonus +" + bonus + ") · Is level ka best " + prog.best[lv] + " · Kul score " + total;
            StartCoroutine(Delay(0.9f, () =>
            {
                if (last) ShowCard("Saare level poore!", text, st, B("Map", ShowMap), B("Phir se", () => PlayLevel(lv)));
                else ShowCard("Level " + lv + " jeet liya!", text, st, B("Agla level", () => PlayLevel(lv + 1)), B("Phir se", () => PlayLevel(lv)), B("Map", ShowMap));
            }));
        }
        void GameOver(string why)
        {
            state = St.Over; sfx.Play("lose"); UpdateGuide();
            int lv = level;
            StartCoroutine(Delay(0.6f, () => ShowCard("Haar gaye", why + " Score: " + score, -1, B("Phir se", () => PlayLevel(lv)), B("Map", ShowMap))));
        }
        IEnumerator Delay(float t, Action a) { yield return new WaitForSeconds(t); a(); }

        void Toast(string s) { toastText = s; toastT = 1.1f; }
        void Hint(string s) { hintText = s; hintT = 5f; }

        // ---------- aiming ----------
        float ClampA(float a) { return Mathf.Clamp(a, 0.1f * Mathf.PI, 0.9f * Mathf.PI); }
        bool HitsGrid(float x, float y)
        {
            if (y >= TopY()) return true;
            for (int r = 0; r < MAXR; r++)
                for (int c = 0; c < ColsIn(r); c++)
                {
                    if (grid[r][c] == null) continue;
                    var p = CellPos(r, c); float dx = p.x - x, dy = p.y - y;
                    if (dx * dx + dy * dy < (1.75f * R) * (1.75f * R)) return true;
                }
            return false;
        }
        List<Vector2> Trace(float a)
        {
            float x = 0, y = SHOOT_Y, dx = Mathf.Cos(a), dy = Mathf.Sin(a), d = 0; var pts = new List<Vector2>();
            for (int i = 0; i < 500; i++)
            {
                x += dx * 0.3f; y += dy * 0.3f; d += 0.3f;
                if (x < LEFT + R) { x = LEFT + R; dx = -dx; }
                if (x > RIGHT - R) { x = RIGHT - R; dx = -dx; }
                if (cur != null && cur.kind == "fire" ? y >= TopY() : HitsGrid(x, y)) break;
                if (d >= 0.9f) { pts.Add(new Vector2(x, y)); d = 0; }
            }
            return pts;
        }
        void UpdateGuide()
        {
            barrelPivot.transform.localRotation = Quaternion.Euler(0, 0, (angle - Mathf.PI / 2) * Mathf.Rad2Deg);
            var pts = state == St.Play && moving == null ? Trace(angle) : new List<Vector2>();
            for (int i = 0; i < dots.Count; i++)
            {
                if (i < pts.Count) { dots[i].SetActive(true); dots[i].transform.position = new Vector3(pts[i].x, pts[i].y, 0); }
                else dots[i].SetActive(false);
            }
        }
        void AimAt(Vector2 screen) // screen in pixels, origin bottom-left
        {
            var ray = cam.ScreenPointToRay(screen);
            if (Mathf.Abs(ray.direction.z) < 1e-5f) return;
            float t = -ray.origin.z / ray.direction.z; var hit = ray.origin + ray.direction * t;
            angle = ClampA(Mathf.Atan2(Mathf.Max(hit.y - SHOOT_Y, 0.3f), hit.x)); UpdateGuide();
        }

        // ---------- shooting ----------
        void Shoot()
        {
            if (state != St.Play || moving != null || cur == null) return;
            moving = new Ammo { ci = cur.ci, kind = cur.kind, go = cur.go, vx = Mathf.Cos(angle) * 42f, vy = Mathf.Sin(angle) * 42f, x = 0, y = SHOOT_Y };
            moving.go.transform.localScale = Vector3.one * ScaleOfGo(moving.go, 1.12f); ShotFx();
            moves--;
            sfx.Play(cur.kind == "fire" ? "fire" : "shoot");
            cur = next; next = NewLoaded(RandColor()); PositionAmmo(); UpdateGuide();
        }

        int[] FindCell(float x, float y)
        {
            int rApprox = Mathf.RoundToInt((TopY() - y) / ROWH); int[] best = null; float bd = 1e9f;
            for (int r = Mathf.Max(0, rApprox - 1); r <= Mathf.Min(MAXR - 1, rApprox + 1); r++)
                for (int c = 0; c < ColsIn(r); c++)
                {
                    if (grid[r][c] != null) continue;
                    bool touching = r == 0; if (!touching) foreach (var n in Neighbors(r, c)) if (grid[n[0]][n[1]] != null) { touching = true; break; }
                    if (!touching) continue;
                    var p = CellPos(r, c); float d = (p.x - x) * (p.x - x) + (p.y - y) * (p.y - y);
                    if (d < bd) { bd = d; best = new[] { r, c }; }
                }
            return best;
        }
        List<int[]> GroupOf(int r, int c)
        {
            int ci = grid[r][c].ci; var seen = new HashSet<int> { r * 100 + c }; var q = new Stack<int[]>(); q.Push(new[] { r, c }); var group = new List<int[]>();
            while (q.Count > 0)
            {
                var p = q.Pop(); group.Add(p);
                foreach (var n in Neighbors(p[0], p[1]))
                {
                    int k = n[0] * 100 + n[1]; var g = grid[n[0]][n[1]];
                    if (!seen.Contains(k) && g != null && g.kind == null && g.ci == ci) { seen.Add(k); q.Push(n); }
                }
            }
            return group;
        }
        void PopCell(int r, int c)
        {
            var b = grid[r][c]; PopFx(b); sfx.Pop(popIdx++); grid[r][c] = null;
        }
        void Snap(float x, float y, Ammo b)
        {
            popIdx = 0;
            if (b.kind == "bomb") { Kill(b.go); Explode(x, y); return; }
            var cell = FindCell(x, y);
            if (cell == null) { Kill(b.go); FinishShot(0); return; }
            int r = cell[0], c = cell[1];
            var nc = new Cell { ci = b.ci, go = b.go, kind = null };
            grid[r][c] = nc;
            if (b.kind == "rainbow")
            {
                int bestCi = b.ci, bestN = 0; var tried = new HashSet<int>();
                foreach (var n in Neighbors(r, c))
                {
                    var g = grid[n[0]][n[1]]; if (g == null || g.kind == "stone" || !tried.Add(g.ci)) continue;
                    nc.ci = g.ci; int cnt = GroupOf(r, c).Count; if (cnt > bestN) { bestN = cnt; bestCi = g.ci; }
                }
                nc.ci = bestCi; Kill(nc.go); nc.go = MakeBubble(bestCi, null);
                sfx.Play("rainbow"); Burst(nc.go.transform.position, 12, 10f, Color.white);
            }
            var p = CellPos(r, c); nc.go.transform.position = new Vector3(p.x, p.y, 0);
            nc.go.transform.localScale = Vector3.one * Visuals.ScaleOf(nc.go.name);
            var group = GroupOf(r, c);
            if (group.Count >= 3)
            {
                foreach (var g in group) PopCell(g[0], g[1]);
                FinishShot(group.Count + DamageAround(group));
            }
            else { sfx.Play("stick"); FinishShot(0); }
        }
        int DamageAround(List<int[]> cells)
        {
            var hit = new HashSet<int>(); int broke = 0;
            foreach (var cc in cells)
                foreach (var n in Neighbors(cc[0], cc[1]))
                {
                    int a = n[0], b = n[1]; var g = grid[a][b]; int k = a * 100 + b;
                    if (g == null || g.kind == null || hit.Contains(k)) continue; hit.Add(k);
                    if (g.kind == "ice") { Kill(g.shell); g.kind = null; Burst(g.go.transform.position, 10, 8f, new Color(0.85f, 0.97f, 1f)); sfx.Play("ice"); }
                    else if (--g.hp <= 0) { Burst(g.go.transform.position, 12, 9f, new Color(0.64f, 0.67f, 0.71f)); PopCell(a, b); broke++; sfx.Play("stone"); shake = Mathf.Max(shake, 0.2f); }
                    else { g.go.GetComponent<Renderer>().sharedMaterial = matStoneCr; Burst(g.go.transform.position, 5, 6f, new Color(0.64f, 0.67f, 0.71f)); sfx.Play("stone"); }
                }
            return broke;
        }
        void Explode(float x, float y)
        {
            sfx.Play("bomb"); Burst(new Vector3(x, y, 0), 26, 16f, new Color(1f, 0.3f, 0.24f)); shake = 0.5f; int n = 0;
            foreach (var cc in AllCells()) { var p = CellPos(cc[0], cc[1]); if ((p.x - x) * (p.x - x) + (p.y - y) * (p.y - y) < 4.4f * 4.4f) { PopCell(cc[0], cc[1]); n++; } }
            FinishShot(n);
        }
        int DropFloating()
        {
            var conn = new HashSet<int>(); var st = new Stack<int[]>();
            for (int c = 0; c < ColsIn(0); c++) if (grid[0][c] != null) { conn.Add(c); st.Push(new[] { 0, c }); }
            while (st.Count > 0)
            {
                var p = st.Pop();
                foreach (var n in Neighbors(p[0], p[1])) { int k = n[0] * 100 + n[1]; if (grid[n[0]][n[1]] != null && conn.Add(k)) st.Push(n); }
            }
            int fell = 0;
            foreach (var cc in AllCells())
                if (!conn.Contains(cc[0] * 100 + cc[1])) { FallFx(grid[cc[0]][cc[1]]); grid[cc[0]][cc[1]] = null; fell++; }
            return fell;
        }
        void FinishShot(int cleared)
        {
            shots++; bool wasReady = charge >= POWER_NEED;
            if (cleared > 0)
            {
                combo++;
                int fell = DropFloating();
                int gained = (cleared * 10 + fell * 20 * (fell > 3 ? 2 : 1)) * combo;
                score += gained; charge += cleared + fell;
                if (fell > 0) sfx.Play("fall");
                if (combo > 1) { cheerT = 0.6f; sfx.Combo(combo); Toast("Combo x" + combo + "! +" + gained); }
                else Toast(fell > 3 ? "Zabardast! +" + gained : "+" + gained);
            }
            else combo = 0;
            if (!wasReady && charge >= POWER_NEED) StartCoroutine(Delay(0.5f, () => { sfx.Play("power"); Toast("Power full! Booster chuno"); }));
            if (CountCells() == 0) { LevelWon(); return; }
            if (shots % every == 0) { drop++; PlaceMeshes(); sfx.Play("drop"); shake = 0.3f; }
            var cs = BoardColors();
            foreach (var a in new[] { cur, next })
                if (a != null && a.kind == "normal" && cs.Count > 0 && !cs.Contains(a.ci)) { a.ci = cs[UnityEngine.Random.Range(0, cs.Count)]; Kill(a.go); a.go = MakeBubble(a.ci, null); }
            PositionAmmo();
            bool lost = false; EachCell((a, b, c) => { if (CellPos(a, b).y - R < DEAD_Y) lost = true; });
            if (lost) GameOver("Bubble laal line tak pahunch gaye.");
            else if (moves <= 0) GameOver("Shots khatam ho gaye, par bubble abhi bache hain.");
            UpdateGuide();
        }

        // ---------- effects ----------
        void Burst(Vector3 pos, int n, float speed, Color col)
        {
            for (int i = 0; i < n; i++)
            {
                var m = Visuals.MeshObject("spark", Visuals.SparkMat(col), dynRoot); m.transform.position = pos; m.transform.localScale = Vector3.one * 0.26f;
                float a = UnityEngine.Random.value * Mathf.PI * 2, s = speed * (0.4f + UnityEngine.Random.value * 0.8f);
                fx.Add(new Fx { go = m, type = "spark", v = new Vector3(Mathf.Cos(a) * s, Mathf.Sin(a) * s, -(3 + UnityEngine.Random.value * 6)) });
            }
        }
        void PopFx(Cell b)
        {
            fx.Add(new Fx { go = b.go, type = "pop" }); PopGlow(b.go.transform.position);
            Color c = b.kind == "stone" ? new Color(0.64f, 0.67f, 0.71f) : theme.pal[Mathf.Clamp(b.ci, 0, theme.pal.Length - 1)];
            for (int i = 0; i < 5; i++)
            {
                var m = Visuals.MeshObject("spark", Visuals.SparkMat(c), dynRoot); m.transform.position = b.go.transform.position; m.transform.localScale = Vector3.one * 0.26f;
                float a = UnityEngine.Random.value * Mathf.PI * 2, s = 6 + UnityEngine.Random.value * 6;
                fx.Add(new Fx { go = m, type = "spark", v = new Vector3(Mathf.Cos(a) * s, Mathf.Sin(a) * s, -(4 + UnityEngine.Random.value * 6)) });
            }
        }
        void FallFx(Cell b)
        {
            fx.Add(new Fx { go = b.go, type = "fall", v = new Vector3((UnityEngine.Random.value - 0.5f) * 6, 2 + UnityEngine.Random.value * 4, -(6 + UnityEngine.Random.value * 6)) });
        }

        // ---------- booster ----------
        void UseBooster(string k)
        {
            if (state != St.Play || moving != null || cur == null || cur.kind != "normal" || charge < POWER_NEED) return;
            charge -= POWER_NEED;
            var old = cur; Kill(next.go); next = old; cur = NewLoaded(old.ci, k); PositionAmmo();
            sfx.Play("power"); Toast((k == "bomb" ? "Bomb" : k == "fire" ? "Fire" : "Rainbow") + " tayyar!"); UpdateGuide();
        }
        void Swap() { if (state == St.Play && cur != null && next != null && moving == null) { var t = cur; cur = next; next = t; PositionAmmo(); UpdateGuide(); } }

        // ---------- camera ----------
        void SetCam(float d, float ty)
        {
            camD = d; camTy = ty;
            cam.transform.position = new Vector3(0, ty - d * 0.16f, -d * 0.987f);
            cam.transform.LookAt(new Vector3(0, ty, 0));
        }
        int lastW, lastH; Rect lastSafe;
        // fits the board between the top plank and the bottom tray, on any phone shape
        void FitCamera()
        {
            lastW = Screen.width; lastH = Screen.height; lastSafe = Screen.safeArea; Layout();
            float wantT = safe.yMax - (TOPBAR + 20) * S, wantB = safe.yMin + (TRAY + 4) * S, d = 45, ty = 0.6f;
            cam.aspect = Screen.width / (float)Mathf.Max(1, Screen.height);
            for (int i = 0; i < 24; i++)
            {
                SetCam(d, ty);
                float yt = Px(0, 14.2f).y, yb = Px(0, -15.2f).y, xw = Px(9.5f, -4).x - Px(-9.5f, -4).x;
                d *= Mathf.Clamp(Mathf.Max((yt - yb) / Mathf.Max(40, wantT - wantB), xw / (safe.width - 4)), 0.6f, 1.6f);
                SetCam(d, ty); yt = Px(0, 14.2f).y; yb = Px(0, -15.2f).y;
                ty += ((yt - wantT) + (yb - wantB)) / 2 / Mathf.Max(1, (yt - yb) / 29.4f);
            }
            SetCam(d, ty); FitBackground();
        }
        Vector3 Px(float x, float y) { return cam.WorldToScreenPoint(new Vector3(x, y, 0)); }

        // ---------- update ----------
        void Update()
        {
            float dt = Mathf.Min(0.05f, Time.deltaTime); clock += dt;
            if (Screen.width != lastW || Screen.height != lastH || Screen.safeArea != lastSafe) FitCamera();
            HandleInput(dt);
            if (toastT > 0) toastT -= dt; if (hintT > 0) hintT -= dt;

            if (moving != null)
            {
                int steps = Mathf.CeilToInt(Mathf.Sqrt(moving.vx * moving.vx + moving.vy * moving.vy) * dt / 0.25f);
                for (int i = 0; i < steps && moving != null; i++)
                {
                    moving.x += moving.vx * dt / steps; moving.y += moving.vy * dt / steps;
                    if (moving.x < LEFT + R) { moving.x = LEFT + R; moving.vx *= -1; BouncePoint(); sfx.Play("bounce"); }
                    if (moving.x > RIGHT - R) { moving.x = RIGHT - R; moving.vx *= -1; BouncePoint(); sfx.Play("bounce"); }
                    moving.go.transform.position = new Vector3(moving.x, moving.y, 0);
                    if (moving.kind == "fire")
                    {
                        if (i == 0) popIdx = 0;
                        foreach (var cc in AllCells())
                        {
                            var p = CellPos(cc[0], cc[1]);
                            if ((p.x - moving.x) * (p.x - moving.x) + (p.y - moving.y) * (p.y - moving.y) < (1.8f * R) * (1.8f * R)) { PopCell(cc[0], cc[1]); moving.burned++; }
                        }
                        if (moving.y >= TopY()) { var m = moving; moving = null; Burst(m.go.transform.position, 14, 10f, new Color(1f, 0.7f, 0.28f)); Kill(m.go); FinishShot(m.burned); UpdateGuide(); }
                    }
                    else if (HitsGrid(moving.x, moving.y)) { var m = moving; moving = null; Snap(m.x, m.y, m); UpdateGuide(); }
                }
                if (moving != null && moving.kind == "fire") Burst(moving.go.transform.position, 2, 3f, new Color(1f, 0.7f, 0.28f));
            }

            for (int i = fx.Count - 1; i >= 0; i--)
            {
                var e = fx[i]; e.t += dt;
                if (e.go == null) { fx.RemoveAt(i); continue; }
                var tr = e.go.transform;
                if (e.type == "star" || e.type == "glow") { if (QuadFx(e, dt)) { Destroy(e.go); fx.RemoveAt(i); } }
                else if (e.type == "pop")
                {
                    float s = e.t < 0.08f ? 1 + e.t * 4 : Mathf.Max(0, 1.3f - (e.t - 0.08f) * 7);
                    tr.localScale = Vector3.one * Visuals.ScaleOf(e.go.name) * s;
                    if (e.t > 0.3f) { Destroy(e.go); fx.RemoveAt(i); }
                }
                else
                {
                    e.v.y -= 30 * dt; tr.position += e.v * dt; tr.Rotate(dt * 286f, 0, 0);
                    if (e.type == "spark") tr.localScale = Vector3.one * 0.13f * Mathf.Max(0, 2 - e.t * 4);
                    if (e.t > (e.type == "spark" ? 0.5f : 1.6f)) { Destroy(e.go); fx.RemoveAt(i); }
                }
            }

            if (cur != null && (skin.spin > 0 || cur.kind != "normal")) cur.go.transform.Rotate(0, dt * 86f, 0, Space.World);
            if (skin.spin > 0 && grid != null)
                EachCell((r, c, b) => { if (b.kind != "stone") b.go.transform.Rotate(0, dt * skin.spin * 57.3f, 0, Space.World); });
            matBomb.SetColor("_EmissionColor", new Color(0.5f, 0.12f, 0.02f) * (0.35f + 0.3f * Mathf.Sin(clock * 8)));
            shake = Mathf.Max(0, shake - dt);
            cam.transform.position = new Vector3(Mathf.Cos(angle) * -0.8f + (UnityEngine.Random.value - 0.5f) * shake * 1.2f, camTy - camD * 0.16f, -camD * 0.987f);
            cam.transform.LookAt(new Vector3(0, camTy, 0));
            UpdateArt(dt); UpdateFx(dt);
            deadMat.color = new Color(1f, 0.43f, 0.35f, 1f);
            if (deadMat.HasProperty("_BaseColor")) deadMat.SetColor("_BaseColor", Color.Lerp(new Color(1f, 0.43f, 0.35f), Color.white, 0.2f + 0.2f * Mathf.Sin(clock * 4)));
        }

    }
}
