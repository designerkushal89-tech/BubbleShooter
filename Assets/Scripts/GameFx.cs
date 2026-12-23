using System.Collections.Generic;
using UnityEngine;

namespace Bubble3D
{
    // 3D cannon, light beam behind the shot, stars and glows.
    public partial class GameController
    {
        static readonly Color CRed = ThemeData.Hex(0xc4202e), CGold = ThemeData.Hex(0xffb914), COrange = ThemeData.Hex(0xff8f12), CWood = ThemeData.Hex(0xa8562c), CGrey = ThemeData.Hex(0xb9bec8);
        LineRenderer beam; float beamA, recoil, flashT, starT; Color beamCol = Color.white; readonly List<Vector3> beamPts = new List<Vector3>();
        Transform halo, flash; Material haloMat, flashMat; Mesh quad; readonly Dictionary<Color, Material> starMats = new Dictionary<Color, Material>(); Material glowMat;

        GameObject Lathe(string n, Material m, Transform p, params float[] ry)
        { var g = new GameObject(n); g.transform.SetParent(p, false); g.AddComponent<MeshFilter>().sharedMesh = Visuals.Lathe(ry); g.AddComponent<MeshRenderer>().sharedMaterial = m; return g; }
        GameObject Ball(Material m, Transform p, Vector3 pos, float r) { var b = Visuals.MeshObject("core", m, p); b.transform.localPosition = pos; b.transform.localScale = Vector3.one * r; return b; }
        GameObject Glow(string n, Material m, Transform p) { var g = new GameObject(n); g.transform.SetParent(p, false); g.AddComponent<MeshFilter>().sharedMesh = quad; g.AddComponent<MeshRenderer>().sharedMaterial = m; return g; }
        static Material GlowMat(Texture t, Color c, int queue) { var m = Visuals.Sprite(); m.mainTexture = t; m.color = c; m.renderQueue = queue; return m; }

        void BuildCannon()
        {
            quad = Quad();
            Material red = Visuals.Gloss(CRed, 0), gold = Visuals.Gloss(CGold, 0), orange = Visuals.Gloss(COrange, 0), wood = Visuals.Gloss(CWood, 0), grey = Visuals.Gloss(CGrey, 0), dark = Visuals.Gloss(new Color(.1f, .06f, .05f), 0);
            var c = new GameObject("Cannon").transform; c.SetParent(sceneRoot, false); c.position = new Vector3(0, SHOOT_Y, 0);
            var sh = Glow("Shadow", GlowMat(Art.Dot(), new Color(0, 0, 0, .55f), 2930), c); sh.transform.localPosition = new Vector3(0, -3.35f, 1.2f); sh.transform.localScale = new Vector3(8.6f, 1.5f, 1);
            // cart
            Prim(PrimitiveType.Cube, wood, new Vector3(0, -2.05f, .2f), new Vector3(4.3f, 1f, 1.9f), c);
            for (int i = -1; i <= 1; i++) Prim(PrimitiveType.Cube, dark, new Vector3(0, -2.05f + i * .33f, -.77f), new Vector3(4.1f, .04f, .03f), c);
            for (int k = 0; k < 4; k++) Ball(grey, c, new Vector3(k % 2 == 0 ? -1.75f : 1.75f, k < 2 ? -1.78f : -2.32f, -.8f), .15f);
            for (int k = -1; k <= 1; k += 2)
            {
                var w = new GameObject("Wheel").transform; w.SetParent(c, false); w.localPosition = new Vector3(k * 2.6f, -2f, -.2f); w.localRotation = Quaternion.Euler(0, k * 48, 0);
                Visuals.MeshObject("wheel", orange, w); Visuals.MeshObject("tyre", wood, w);
                for (int s = 0; s < 3; s++) Prim(PrimitiveType.Cube, orange, Vector3.zero, new Vector3(2.3f, .2f, .16f), w).transform.localRotation = Quaternion.Euler(0, 0, s * 60 + 15);
                var hub = Ball(grey, w, Vector3.zero, .42f); hub.transform.localScale = new Vector3(.42f, .42f, .34f);
            }
            // barrel, points up along local y
            barrelPivot = new GameObject("Barrel"); barrelPivot.transform.SetParent(c, false); var b = barrelPivot.transform;
            Lathe("Bowl", gold, b, 0, -1.95f, .55f, -1.88f, 1.05f, -1.62f, 1.42f, -1.2f, 1.5f, -.9f);
            Lathe("Body", red, b, 1.46f, -1f, 1.5f, -.4f, 1.42f, .8f, 1.22f, 2f);
            Lathe("BandLow", gold, b, 1.44f, -1.25f, 1.64f, -1.2f, 1.68f, -.98f, 1.64f, -.76f, 1.46f, -.72f);
            Lathe("BandTop", gold, b, 1.2f, 1.72f, 1.42f, 1.76f, 1.46f, 2f, 1.42f, 2.24f, 1.36f, 2.28f);
            Lathe("Muzzle", gold, b, 1.36f, 2.26f, 1.62f, 2.34f, 1.7f, 2.66f, 1.66f, 2.96f, 1.52f, 3.04f, 1.2f, 3.02f, 1.1f, 2.7f);
            foreach (float a in new[] { -52f, 0f, 52f })
            { var d = new Vector3(Mathf.Sin(a * Mathf.Deg2Rad), 0, -Mathf.Cos(a * Mathf.Deg2Rad)); Ball(gold, b, d * 1.68f + Vector3.up * -.98f, .17f); Ball(gold, b, d * 1.7f + Vector3.up * 2.66f, .19f); }
            var port = Visuals.MeshObject("port", gold, c); port.transform.localPosition = new Vector3(0, 0, -1.5f); // window that holds the loaded bubble
            var back = Ball(dark, c, new Vector3(0, 0, -1.25f), 1f); back.transform.localScale = new Vector3(1.02f, 1.02f, .3f);

            beam = new GameObject("Beam").AddComponent<LineRenderer>(); beam.transform.SetParent(sceneRoot, false); beam.sharedMaterial = GlowMat(Art.Beam(), Color.white, 2960);
            beam.textureMode = LineTextureMode.Stretch; beam.numCornerVertices = 3; beam.useWorldSpace = true; beam.enabled = false; beam.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            beam.widthCurve = new AnimationCurve(new Keyframe(0, 1.5f), new Keyframe(1, 2.05f));
            haloMat = GlowMat(Art.Dot(), new Color(1, .95f, .55f, .95f), 2965); halo = Glow("Halo", haloMat, sceneRoot).transform; halo.gameObject.SetActive(false);
            flashMat = GlowMat(Art.Dot(), new Color(1, .97f, .7f, 1), 3010); flash = Glow("Flash", flashMat, b).transform; flash.localPosition = new Vector3(0, 3.1f, -.4f); flash.gameObject.SetActive(false);
            glowMat = GlowMat(Art.Dot(), new Color(1, .93f, .45f, .9f), 2970);
        }

        void ShotFx()
        {
            beamCol = moving.kind == "bomb" ? new Color(1, .8f, .2f) : moving.kind == "fire" ? new Color(1, .5f, .1f) : moving.kind == "rainbow" ? new Color(1, .55f, .85f) : theme.pal[Mathf.Clamp(moving.ci, 0, theme.pal.Length - 1)];
            beamPts.Clear(); beamPts.Add(new Vector3(Mathf.Cos(angle) * 3.1f, SHOOT_Y + Mathf.Sin(angle) * 3.1f, .8f)); beamPts.Add(beamPts[0]); beamA = 1; recoil = 1; flashT = 1; starT = 0;
            for (int i = 0; i < 10; i++) { float a = angle + Random.Range(-.9f, .9f), s = Random.Range(5f, 12f); Star(beamPts[0], new Vector3(Mathf.Cos(a) * s, Mathf.Sin(a) * s, 0), Random.Range(.35f, .7f), i % 2 == 0 ? Color.white : CGold); }
        }
        void BouncePoint() { if (beamPts.Count > 0 && moving != null) { beamPts[beamPts.Count - 1] = new Vector3(moving.x, moving.y, .8f); beamPts.Add(beamPts[beamPts.Count - 1]); } }

        void Star(Vector3 p, Vector3 v, float size, Color c)
        {
            Material m; if (!starMats.TryGetValue(c, out m)) starMats[c] = m = GlowMat(Art.Sparkle(), c, 3005);
            var g = Glow("star", m, dynRoot); p.z = -1.4f; g.transform.position = p; g.transform.localScale = Vector3.one * size; g.transform.rotation = Quaternion.Euler(0, 0, Random.value * 90);
            fx.Add(new Fx { go = g, type = "star", v = v, size = size });
        }
        void PopGlow(Vector3 p)
        {
            var g = Glow("glow", glowMat, dynRoot); p.z = .9f; g.transform.position = p; g.transform.localScale = Vector3.one * 2.6f; fx.Add(new Fx { go = g, type = "glow", size = 3.6f });
            for (int i = 0; i < 2; i++) { float a = Random.value * 6.28f; Star(p + new Vector3(Mathf.Cos(a), Mathf.Sin(a)) * .5f, new Vector3(Mathf.Cos(a), Mathf.Sin(a)) * 4, Random.Range(.5f, 1.1f), i == 0 ? Color.white : CGold); }
        }
        // returns true when the effect is over
        bool QuadFx(Fx e, float dt)
        {
            float life = e.type == "glow" ? .32f : .55f, k = e.t / life; if (k >= 1) return true; var t = e.go.transform;
            if (e.type == "glow") t.localScale = Vector3.one * e.size * Mathf.Sin(Mathf.PI * (.35f + .65f * k));
            else { t.position += e.v * dt; e.v *= Mathf.Exp(-3 * dt); t.Rotate(0, 0, 160 * dt); t.localScale = Vector3.one * e.size * Mathf.Sin(Mathf.PI * Mathf.Sqrt(k)); }
            return false;
        }
        void UpdateFx(float dt)
        {
            recoil = Mathf.MoveTowards(recoil, 0, dt * 5); barrelPivot.transform.localScale = new Vector3(1 + .06f * recoil, 1 - .13f * recoil, 1 + .06f * recoil);
            flashT = Mathf.MoveTowards(flashT, 0, dt * 4.5f); flash.gameObject.SetActive(flashT > 0); if (flashT > 0) { flash.rotation = cam.transform.rotation; flash.localScale = Vector3.one * (2f + 3f * flashT); flashMat.color = new Color(1, .97f, .7f, flashT); }
            bool fly = moving != null; halo.gameObject.SetActive(fly);
            if (fly)
            {
                var p = new Vector3(moving.x, moving.y, .8f); beamPts[beamPts.Count - 1] = p; halo.position = p + Vector3.back * .1f; halo.localScale = Vector3.one * (moving.kind == "normal" ? 4.8f : 6.2f + .5f * Mathf.Sin(clock * 40)); beamA = 1;
                starT -= dt; if (starT <= 0) { starT = .022f; Star(p + new Vector3(Random.Range(-.9f, .9f), Random.Range(-1.6f, -.4f)), new Vector3(Random.Range(-1f, 1f), Random.Range(-3f, 0f)), Random.Range(.4f, .95f), Random.value < .6f ? Color.white : CGold); }
            }
            else beamA = Mathf.MoveTowards(beamA, 0, dt * 4);
            beam.enabled = beamA > 0 && beamPts.Count > 1;
            if (beam.enabled)
            {
                beam.positionCount = beamPts.Count; for (int i = 0; i < beamPts.Count; i++) beam.SetPosition(i, beamPts[i]);
                var w = Color.Lerp(beamCol, Color.white, .35f); beam.startColor = new Color(w.r, w.g, w.b, .6f * beamA); beam.endColor = new Color(w.r, w.g, w.b, 1f * beamA);
            }
        }
    }
}
