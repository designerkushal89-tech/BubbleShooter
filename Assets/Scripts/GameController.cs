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

        enum St { Menu, Play, Paused, Won, Over }
        class Cell { public int ci; public string kind; public int hp; public GameObject go; public GameObject shell; public Vector2 off, vel; public float sq, sv; public bool live; public string item; public GameObject tag; }
        class Ammo { public int ci; public string kind = "normal"; public GameObject go; public float vx, vy, x, y; public int burned; }
        class Fx { public GameObject go; public float t; public string type; public Vector3 v; public float size, life = .5f; public Color col; }

        // ---------- state ----------
        St state = St.Menu;
        Progress prog;
        Sfx sfx;
        Camera cam;
        ThemeData theme; 
        Cell[][] grid;
        Ammo cur, next, moving;
        readonly List<Fx> fx = new List<Fx>();
        int level = 1, nColors, moves, movesMax, every = 7, shots, drop, combo, charge, score;
        int iceShots, aimShots; bool homing; float angle = Mathf.PI / 2, shake, clock, camD = 40, camTy = 0.6f;
        int popIdx;
        string toastText = ""; float toastT;
        string hintText = ""; float hintT;
        HandLevel curLevel;

        // scene objects
        Transform sceneRoot, dynRoot;
        Material[] mats;
        Material boltTag, ghostMat; GameObject ghost; Material matStone, matStoneCr, matIce, matBomb, matRainbow, matFire;
        GameObject ceilGo, deadGo, bgQuad, barrelPivot;
        Material deadMat;
        readonly List<GameObject> dots = new List<GameObject>();
        Mesh bgMesh;
        // referenced so that code stripping keeps what CreatePrimitive needs on phones
        [NonSerialized] public BoxCollider keepBox;

        // ---------- setup ----------
        void Awake()
        {
            Application.targetFrameRate = 60; Screen.orientation = ScreenOrientation.Portrait;
            prog = Progress.Load(); CheckDay(); cam = Camera.main;
            if (cam == null) { var cg = new GameObject("Main Camera"); cg.tag = "MainCamera"; cam = cg.AddComponent<Camera>(); cg.AddComponent<AudioListener>(); }
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.03f, .05f, .16f); SetQuality(PlayerPrefs.GetInt("bubble3d-quality", SystemInfo.systemMemorySize < 3500 ? 1 : 2));
            StartCoroutine(Boot());
        }
        // the loading picture is on screen while everything is prepared, one step per frame
        IEnumerator Boot()
        {
            yield return null; bootP = .1f; yield return null;
            sfx = gameObject.AddComponent<Sfx>(); sfx.muted = PlayerPrefs.GetInt("bubble3d-mute", 0) == 1; bootP = .3f; yield return null;
            BuildScene(); bootP = .6f; yield return null;
            StartLevel(Mathf.Min(prog.unlocked, Levels.TOTAL)); bootP = .8f; yield return null;
            foreach (var n in new[] { "s_home", "hud_top", "hud_boost", "s_levels" }) { var r = Resources.LoadAsync<Texture2D>("UI/" + n); yield return r; pics[n] = r.asset as Texture2D; bootP += .05f; }
            bootP = 1; yield return null; ready = true; fade = 1; sfx.Music(); Home(); Drop("s_loading");
        }
        int quality;
        public static readonly string[] QNames = { "Low", "Medium", "High" };
        void SetQuality(int q)
        {
            quality = Mathf.Clamp(q, 0, 2); PlayerPrefs.SetInt("bubble3d-quality", quality);
#if !UNITY_EDITOR
            var rp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
            if (rp != null) rp.renderScale = quality == 0 ? .65f : quality == 1 ? .85f : 1f;
#endif
        }
        void Buzz()
        {
#if UNITY_ANDROID || UNITY_IOS
            if (PlayerPrefs.GetInt("bubble3d-buzz", 1) == 1) Handheld.Vibrate();
#endif
        }

        void BuildScene()
        {
            sceneRoot = new GameObject("Scene").transform;
            dynRoot = new GameObject("Dynamic").transform;

            cam.fieldOfView = 50; cam.nearClipPlane = 0.1f; cam.farClipPlane = 500;
            cam.orthographic = false;
            // no tonemapping/vignette: keeps the candy colours true and saves battery on phones
            UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam).renderPostProcessing = false;

            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) l.gameObject.SetActive(false); // nothing here needs lights
            matStone = GlowMat(Pic("stone"), Color.white, 2975); matStoneCr = GlowMat(Pic("stone_cr"), Color.white, 2975); matIce = Visuals.Ice();
            matBomb = GlowMat(Pic("ball_bomb"), Color.white, 2975); matRainbow = GlowMat(Pic("ball_rainbow"), Color.white, 2975); matFire = Visuals.Ball(new Color(.1f, .2f, 1f));

            BuildArt();

            // ceiling and danger line; the screen edge is the wall
            ceilGo = Glow("Ceiling", GlowMat(Pic("ceil"), Color.white, 2950), sceneRoot); ceilGo.transform.localScale = new Vector3(18.6f, .93f, 1);
            deadMat = Visuals.Unlit(new Color(1f, 0.43f, 0.35f));
            deadGo = Prim(PrimitiveType.Cube, deadMat, new Vector3(0, DEAD_Y, 0), new Vector3(18f, 0.12f, 0.12f), sceneRoot);

            BuildCannon();

            // aiming line: glowing dots joined by a thin light
            var dotPic = GlowMat(Pic("aim_dot"), Color.white, 2956);
            for (int i = 0; i < 90; i++) { var d = Glow("aim", dotPic, sceneRoot); d.transform.localScale = Vector3.one * 1.2f; d.SetActive(false); dots.Add(d); }
            aimLine = new GameObject("AimLine").AddComponent<LineRenderer>(); aimLine.transform.SetParent(sceneRoot, false); aimLine.sharedMaterial = GlowMat(Pic("aim_line"), Color.white, 2955); aimLine.widthMultiplier = .4f;
            aimLine.textureMode = LineTextureMode.Stretch; aimLine.numCornerVertices = 3; aimLine.useWorldSpace = true; aimLine.enabled = false; aimLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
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
            if (theme == t) { ThemeArt(t); return; } theme = t;
            cam.backgroundColor = t.bg;
            ThemeArt(t);
            if (mats != null) foreach (var m in mats) Destroy(m);
            mats = new Material[t.pal.Length]; for (int i = 0; i < mats.Length; i++) mats[i] = Visuals.Ball(t.pal[i]);
        }

        // ---------- bubbles ----------
        GameObject MakeBubble(int ci, string kind)
        {
            if (kind == null || kind == "normal") return Visuals.MeshObject("ball", mats[ci], dynRoot);
            var go = Visuals.MeshObject("ball", kind == "bomb" ? matBomb : kind == "fire" ? matFire : matRainbow, dynRoot);
            if (kind == "fire") { if (boltTag == null) boltTag = GlowMat(Pic("i_bolt"), Color.white, 2990); Glow("Bolt", boltTag, go.transform).transform.localScale = Vector3.one * 1.4f; }
            return go;
        }

        Cell MakeCell(int ci, string kind)
        {
            if (kind == "stone") return new Cell { ci = -1, kind = "stone", hp = 2, go = Visuals.MeshObject("ball", matStone, dynRoot) };
            var b = MakeBubble(ci, null);
            var cell = new Cell { ci = ci, kind = null, go = b };
            if (kind == "ice")
            {
                var sh = Visuals.MeshObject("ball", matIce, b.transform);
                sh.transform.localScale = Vector3.one * (1.07f / b.transform.localScale.x);
                sh.transform.localRotation = Quaternion.Euler(0, 0, UnityEngine.Random.Range(-14f, 14f));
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
            ceilGo.transform.position = new Vector3(0, TopY() + R + 0.5f, 0);
        }
        List<int> BoardColors() { var s = new HashSet<int>(); EachCell((r, c, b) => { if (b.kind != "stone") s.Add(b.ci); }); return new List<int>(s); }
        int CountCells() { int n = 0; EachCell((r, c, b) => n++); return n; }
        int RandColor() { var s = BoardColors(); return s.Count > 0 ? s[UnityEngine.Random.Range(0, s.Count)] : 0; }

        void PositionAmmo()
        {
            if (cur != null) { cur.go.transform.position = new Vector3(0, SHOOT_Y, 0); cur.go.transform.localScale = Vector3.one * ScaleOfGo(cur.go, 1.3f); }
            if (next != null) { next.go.transform.position = new Vector3(0, SHOOT_Y - 3.1f, 0); next.go.transform.localScale = Vector3.one * ScaleOfGo(next.go, 1.07f); }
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
            foreach (Transform t in dynRoot) Destroy(t.gameObject); // chest, item badges
        }

        // ---------- level flow ----------
        void StartLevel(int lv)
        {
            ClearAll();
            level = lv; drop = 0; shots = 0; combo = 0; charge = 0; score = 0;
            angle = Mathf.PI / 2; homing = false; cardUp = false; aiming = false; hintT = 0; iceShots = aimShots = 0;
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
            PlaceMeshes(); PlaceItems(lv);
            cur = NewLoaded(RandColor()); next = NewLoaded(RandColor()); PositionAmmo();
            total = CountCells(); FitCamera();
        }

        void PlayLevel(int lv)
        {
            StartLevel(lv); state = St.Play; fade = 1; counted = false; UpdateGuide();
            Toast("Level " + lv + ": " + curLevel.name);
            if (!string.IsNullOrEmpty(curLevel.hint)) Hint(curLevel.hint);
            else if (lv == 3) Hint("Pop bubbles with gems: 15 gems buy a key for the Mystic Chest.");
            else if (lv == 22) Hint("Pop a lightning bubble to clear its whole row!");
            else if (lv > 1 && lv <= 200 && lv % 20 == 1) Hint("Welcome to a new world: " + theme.name + "!");
        }

        int StarsFor() { float f = (float)moves / movesMax; return f >= 0.4f ? 3 : f >= 0.2f ? 2 : 1; }

        int cardStars = -1; string whyText = ""; bool counted;

        void LevelWon()
        {
            int bonus = moves * 50; score += 500 + bonus;
            int st = StarsFor();
            bool first = prog.stars[level] == 0; int coins = WinRewards(st, first);
            wonBest = !first && score > prog.best[level]; prog.stars[level] = Mathf.Max(prog.stars[level], st);
            prog.best[level] = Mathf.Max(prog.best[level], score);
            prog.unlocked = Mathf.Max(prog.unlocked, Mathf.Min(Levels.TOTAL, level + 1)); prog.Save();
            sfx.Play("win"); Toast("Level clear!"); state = St.Won; Confetti(); UpdateGuide(); Buzz();
            wonCoins = coins; cardStars = st; StartCoroutine(ChestRun()); StartCoroutine(Delay(2.7f, () => { if (state == St.Won) { cardUp = true; fade = 1; toastT = 0; } }));
        }
        void GameOver(string why)
        {
            state = St.Over; LoseLife(); prog.Save(); sfx.Play("lose"); UpdateGuide(); whyText = why;
            StartCoroutine(Delay(1.4f, () => { if (state == St.Over) { cardUp = true; fade = 1; toastT = 0; } }));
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
        LineRenderer aimLine; readonly List<Vector3> aimPath = new List<Vector3>(); // start, wall hits, end
        const float DOT_FIRST = 2.2f, DOT_GAP = .95f;
        List<Vector2> Trace(float a)
        {
            float x = 0, y = SHOOT_Y, dx = Mathf.Cos(a), dy = Mathf.Sin(a), gone = 0, at = DOT_FIRST; var pts = new List<Vector2>();
            aimPath.Clear(); aimPath.Add(new Vector3(dx * 1.6f, y + dy * 1.6f, 0));
            for (int i = 0; i < 500; i++)
            {
                x += dx * 0.3f; y += dy * 0.3f; gone += 0.3f; float bx = dx;
                if (x < LEFT + R) { x = LEFT + R; dx = -dx; }
                if (x > RIGHT - R) { x = RIGHT - R; dx = -dx; }
                if (bx != dx) aimPath.Add(new Vector3(x, y, 0));
                if (cur != null && cur.kind == "fire" ? y >= TopY() : HitsGrid(x, y)) break;
                if (gone >= at) { float back = gone - at; pts.Add(new Vector2(Mathf.Clamp(x - bx * back, LEFT + R, RIGHT - R), y - dy * back)); at += DOT_GAP; }
            }
            aimPath.Add(new Vector3(x, y, 0)); hitX = x; hitY = y; return pts;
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
            aimLine.enabled = pts.Count > 0; if (pts.Count > 0) { aimPath[aimPath.Count - 1] = pts[pts.Count - 1]; aimLine.positionCount = aimPath.Count; for (int i = 0; i < aimPath.Count; i++) aimLine.SetPosition(i, aimPath[i]); }
            Ghost();
        }
        // Aim Helper: a ring where the bubble will land, green when it makes a match
        void Ghost()
        {
            if (ghost == null) { ghostMat = GlowMat(Pic("ring_a"), Color.white, 2995); ghost = Glow("Ghost", ghostMat, sceneRoot); ghost.transform.localScale = Vector3.one * 2.9f; }
            ghost.SetActive(false); if (aimShots <= 0 || state != St.Play || moving != null || cur == null || cur.kind != "normal") return; var at = FindCell(hitX, hitY); if (at == null) return;
            grid[at[0]][at[1]] = new Cell { ci = cur.ci }; bool match = GroupOf(at[0], at[1]).Count >= 3; grid[at[0]][at[1]] = null; var p = CellPos(at[0], at[1]);
            ghost.transform.position = new Vector3(p.x, p.y, -.05f); ghostMat.color = match ? new Color(.45f, 1, .35f) : new Color(1, 1, 1, .8f); ghost.SetActive(true);
        }
        float hitX, hitY;
        void AimAt(Vector2 screen) // screen in pixels, origin bottom-left
        {
            var ray = cam.ScreenPointToRay(screen);
            if (Mathf.Abs(ray.direction.z) < 1e-5f) return;
            float t = -ray.origin.z / ray.direction.z; var hit = ray.origin + ray.direction * t;
            angle = ClampA(Mathf.Atan2(Mathf.Max(hit.y - SHOOT_Y, 0.3f), hit.x)); homing = false; UpdateGuide();
        }

        // ---------- shooting ----------
        void Shoot()
        {
            if (state != St.Play || moving != null || cur == null) return;
            moving = new Ammo { ci = cur.ci, kind = cur.kind, go = cur.go, vx = Mathf.Cos(angle) * 42f, vy = Mathf.Sin(angle) * 42f, x = 0, y = SHOOT_Y };
            moving.go.transform.localScale = Vector3.one * ScaleOfGo(moving.go, 1.12f); ShotFx();
            moves--; if (!counted) { counted = true; prog.plays++; } if (aimShots > 0) aimShots--;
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
        bool PopCell(int r, int c)
        {
            var b = grid[r][c]; if (b == null) return false; // already gone, for example by a bolt
            grid[r][c] = null; PopFx(b); sfx.Pop(popIdx++); Track("pop"); TakeItem(b, r); return true;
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
            Impact(p.x, p.y, 5.2f, 7f); nc.live = true; nc.sv = 7f;
            var group = GroupOf(r, c);
            if (group.Count >= 3)
            {
                int popped = 0; foreach (var g in group) if (PopCell(g[0], g[1])) popped++;
                FinishShot(popped + DamageAround(group));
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
                    if (g.kind == "ice") { Kill(g.shell); g.kind = null; Track("ice"); Burst(g.go.transform.position, 10, 8f, new Color(0.85f, 0.97f, 1f)); sfx.Play("ice"); }
                    else if (--g.hp <= 0) { Burst(g.go.transform.position, 12, 9f, new Color(0.64f, 0.67f, 0.71f)); PopCell(a, b); broke++; sfx.Play("stone"); shake = Mathf.Max(shake, 0.2f); }
                    else { g.go.GetComponent<Renderer>().sharedMaterial = matStoneCr; Burst(g.go.transform.position, 5, 6f, new Color(0.64f, 0.67f, 0.71f)); sfx.Play("stone"); }
                }
            return broke;
        }
        void Explode(float x, float y)
        {
            sfx.Play("bomb"); Boom(new Vector3(x, y, 0)); Burst(new Vector3(x, y, 0), 26, 16f, new Color(1f, 0.3f, 0.24f)); shake = 0.5f; Buzz(); int n = 0;
            foreach (var cc in AllCells()) { var p = CellPos(cc[0], cc[1]); if ((p.x - x) * (p.x - x) + (p.y - y) * (p.y - y) < 4.4f * 4.4f) { if (PopCell(cc[0], cc[1])) n++; } }
            Impact(x, y, 11f, 20f); FinishShot(n);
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
                if (!conn.Contains(cc[0] * 100 + cc[1])) { var b = grid[cc[0]][cc[1]]; if (b.item == "gem") TakeItem(b, cc[0]); else Kill(b.tag); FallFx(b); grid[cc[0]][cc[1]] = null; fell++; }
            return fell;
        }
        void FinishShot(int cleared)
        {
            bool ice = iceShots > 0; if (ice) iceShots--; else shots++; bool wasReady = charge >= POWER_NEED; cleared += boltPops; boltPops = 0;
            if (cleared > 0)
            {
                combo++; prog.bestCombo = Mathf.Max(prog.bestCombo, combo);
                int fell = DropFloating();
                int gained = (cleared * 10 + fell * 20 * (fell > 3 ? 2 : 1)) * combo;
                score += gained; charge += cleared + fell;
                if (fell > 0) sfx.Play("fall"); Track("fall", fell); if (combo == 3) Track("combo");
                if (combo == 5) { int k = UnityEngine.Random.Range(0, B_N); prog.inv[k]++; StartCoroutine(Delay(.9f, () => Toast("Combo x5! Free " + BN[k]))); }
                if (combo > 1) { cheerT = 0.6f; sfx.Combo(combo); Toast("Combo x" + combo + "! +" + gained); }
                else Toast(fell > 3 ? "Awesome! +" + gained : "+" + gained);
            }
            else combo = 0;
            if (!wasReady && charge >= POWER_NEED) StartCoroutine(Delay(0.5f, () => { sfx.Play("power"); Toast("Power full! Pick a booster"); }));
            if (BoardColors().Count == 0) foreach (var cc in AllCells()) { FallFx(grid[cc[0]][cc[1]]); grid[cc[0]][cc[1]] = null; sfx.Play("stone"); } // only stones left: they crumble
            if (CountCells() == 0) { LevelWon(); return; }
            if (!ice && shots % every == 0) { drop++; EachCell((a, q, z) => { z.off.y += ROWH; z.live = true; }); PlaceMeshes(); sfx.Play("drop"); shake = 0.3f; }
            var cs = BoardColors();
            foreach (var a in new[] { cur, next })
                if (a != null && a.kind == "normal" && cs.Count > 0 && !cs.Contains(a.ci)) { a.ci = cs[UnityEngine.Random.Range(0, cs.Count)]; Kill(a.go); a.go = MakeBubble(a.ci, null); }
            PositionAmmo(); homing = true;
            bool lost = false; EachCell((a, b, c) => { if (CellPos(a, b).y - R < DEAD_Y) lost = true; });
            if (lost) GameOver("The bubbles reached the red line.");
            else if (moves <= 0) GameOver("You ran out of shots.");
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
            var bit = b.kind == "stone" ? matStone : mats[Mathf.Clamp(b.ci, 0, mats.Length - 1)]; Ring(b.go.transform.position, 3.4f, .3f, Color.Lerp(c, Color.white, .6f));
            for (int i = 0; i < 7; i++) Bit(bit, b.go.transform.position, 9f);
            for (int i = 0; i < 2; i++)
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
            if (state != St.Play || moving != null || cur == null || cur.kind != "normal") return;
            int slot = Array.IndexOf(BK, k); if (charge >= POWER_NEED) charge -= POWER_NEED; else if (prog.inv[slot] > 0) { prog.inv[slot]--; prog.Save(); } else return;
            Track("boost");
            if (k == "freeze") { iceShots += 5; sfx.Play("ice"); Toast("Frozen for 5 shots!"); for (int i = 0; i < 9; i++) Soft("puff", new Vector3(LEFT + 2 * i + 1, TopY(), 0), 5, .7f, new Color(.7f, .95f, 1, .8f), Vector3.down * 3, -1.6f); return; }
            if (k == "aim") { aimShots += 10; sfx.Play("power"); Toast("Aim Helper: 10 shots"); UpdateGuide(); return; }
            var old = cur; Kill(next.go); next = old; cur = NewLoaded(old.ci, k); PositionAmmo();
            sfx.Play("power"); Toast(BN[slot] + " ready!"); UpdateGuide();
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
            float wantT = safe.yMax - (TOPBAR + 4) * S, wantB = safe.yMin + (TRAY + 6) * S, d = 45, ty = 0.6f;
            cam.aspect = Screen.width / (float)Mathf.Max(1, Screen.height);
            for (int i = 0; i < 24; i++)
            {
                SetCam(d, ty);
                float yt = Px(0, 13.1f).y, yb = Px(0, -15.8f).y, xw = Px(9.35f, -4).x - Px(-9.35f, -4).x;
                d *= Mathf.Clamp(Mathf.Max((yt - yb) / Mathf.Max(40, wantT - wantB), xw / (safe.width - 2)), 0.6f, 1.6f);
                SetCam(d, ty); yt = Px(0, 13.1f).y; yb = Px(0, -15.8f).y;
                ty += ((yt - wantT) + (yb - wantB)) / 2 / Mathf.Max(1, (yt - yb) / 28.9f);
            }
            SetCam(d, ty); FitBackground();
        }
        Vector3 Px(float x, float y) { return cam.WorldToScreenPoint(new Vector3(x, y, 0)); }

        // ---------- update ----------
        void Update()
        {
            if (!ready) return; float dt = Mathf.Min(0.05f, Time.deltaTime); clock += dt; prog.playSec += Time.unscaledDeltaTime; fade = Mathf.MoveTowards(fade, 0, Time.unscaledDeltaTime * 5); UpdateSpin(dt); PollName();
            if (Screen.width != lastW || Screen.height != lastH || Screen.safeArea != lastSafe) FitCamera();
            HandleInput(dt);
            // after a shot the aim swings back to the middle, until the player aims again
            if (homing && state == St.Play && !aiming && moving == null) { angle = Mathf.Lerp(angle, Mathf.PI / 2, 1 - Mathf.Exp(-14 * dt)); if (Mathf.Abs(angle - Mathf.PI / 2) < .004f) { angle = Mathf.PI / 2; homing = false; } UpdateGuide(); }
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
                            if ((p.x - moving.x) * (p.x - moving.x) + (p.y - moving.y) * (p.y - moving.y) < (1.8f * R) * (1.8f * R)) { if (PopCell(cc[0], cc[1])) moving.burned++; }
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
                if (e.type == "star" || e.type == "glow" || e.type == "ring" || e.type == "puff" || e.type == "bit") { if (QuadFx(e, dt)) { Destroy(e.go); fx.RemoveAt(i); } }
                else if (e.type == "pop")
                {
                    float s = e.t < 0.08f ? 1 + e.t * 4 : Mathf.Max(0, 1.3f - (e.t - 0.08f) * 7);
                    tr.localScale = Vector3.one * Visuals.ScaleOf(e.go.name) * s;
                    if (e.t > 0.3f) { Destroy(e.go); fx.RemoveAt(i); }
                }
                else
                {
                    e.v.y -= 30 * dt; tr.position += e.v * dt;
                    if (e.type == "spark") tr.localScale = Vector3.one * 0.13f * Mathf.Max(0, 2 - e.t * 4);
                    if (e.t > (e.type == "spark" ? 0.5f : 1.6f)) { Destroy(e.go); fx.RemoveAt(i); }
                }
            }

            if (cur != null && cur.kind == "rainbow") cur.go.transform.Rotate(0, 0, dt * -60f);
            shake = Mathf.Max(0, shake - dt); int mask = Covered ? 0 : -1; if (cam.cullingMask != mask) cam.cullingMask = mask; if (Covered) return; // pages cover the whole screen
            cam.transform.position = new Vector3((UnityEngine.Random.value - 0.5f) * shake * 1.2f, camTy - camD * 0.16f, -camD * 0.987f);
            cam.transform.LookAt(new Vector3(0, camTy, 0));
            UpdateArt(dt); UpdateMascot(dt); UpdateBubbles(dt); UpdateFx(dt);
            deadMat.color = new Color(1f, 0.43f, 0.35f, 1f);
            if (deadMat.HasProperty("_BaseColor")) deadMat.SetColor("_BaseColor", Color.Lerp(new Color(1f, 0.43f, 0.35f), Color.white, 0.2f + 0.2f * Mathf.Sin(clock * 4)));
        }

    }
}
