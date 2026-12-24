using System.Collections.Generic;
using UnityEngine;

namespace Bubble3D
{
    // Light beam behind the shot, stars and glows.
    public partial class GameController
    {
        static readonly Color CGold = ThemeData.Hex(0xffb914);
        LineRenderer beam; float beamA, recoil, flashT, starT; Color beamCol = Color.white; readonly List<Vector3> beamPts = new List<Vector3>();
        Transform halo, flash; Material haloMat, flashMat; Mesh quad; readonly Dictionary<Color, Material> starMats = new Dictionary<Color, Material>(); Material glowMat;

        GameObject Glow(string n, Material m, Transform p) { var g = new GameObject(n); g.transform.SetParent(p, false); g.AddComponent<MeshFilter>().sharedMesh = quad; g.AddComponent<MeshRenderer>().sharedMaterial = m; return g; }
        static Material GlowMat(Texture t, Color c, int queue) { var m = Visuals.Sprite(); m.mainTexture = t; m.color = c; m.renderQueue = queue; return m; }

        void BuildCannon()
        {
            barrelPivot = new GameObject("Barrel"); barrelPivot.transform.SetParent(sceneRoot, false); barrelPivot.transform.position = new Vector3(0, SHOOT_Y, 0); var b = barrelPivot.transform; // turns with the aim
            beam = new GameObject("Beam").AddComponent<LineRenderer>(); beam.transform.SetParent(sceneRoot, false); beam.sharedMaterial = GlowMat(Art.Beam(), Color.white, 2960);
            beam.textureMode = LineTextureMode.Stretch; beam.numCornerVertices = 3; beam.useWorldSpace = true; beam.enabled = false; beam.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            beam.widthCurve = new AnimationCurve(new Keyframe(0, 1.5f), new Keyframe(1, 2.05f));
            haloMat = GlowMat(Art.Dot(), new Color(1, .95f, .55f, .95f), 2965); halo = Glow("Halo", haloMat, sceneRoot).transform; halo.gameObject.SetActive(false);
            flashMat = GlowMat(Art.Dot(), new Color(1, .97f, .7f, 1), 3010); flash = Glow("Flash", flashMat, b).transform; flash.localPosition = new Vector3(0, 1.2f, -.4f); flash.gameObject.SetActive(false);
            glowMat = GlowMat(Art.Dot(), new Color(1, .93f, .45f, .9f), 2972);
        }

        void ShotFx()
        {
            beamCol = moving.kind == "bomb" ? new Color(1, .8f, .2f) : moving.kind == "fire" ? new Color(.35f, .7f, 1) : moving.kind == "rainbow" ? new Color(1, .55f, .85f) : theme.pal[Mathf.Clamp(moving.ci, 0, theme.pal.Length - 1)];
            beamPts.Clear(); beamPts.Add(new Vector3(Mathf.Cos(angle) * 1.2f, SHOOT_Y + Mathf.Sin(angle) * 1.2f, .8f)); beamPts.Add(beamPts[0]); beamA = 1; recoil = 1; flashT = 1; starT = 0;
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
        MaterialPropertyBlock mpb; Material ringMat, dotMat;
        void Tint(GameObject g, Color c) { if (mpb == null) mpb = new MaterialPropertyBlock(); mpb.SetColor("_Color", c); g.GetComponent<Renderer>().SetPropertyBlock(mpb); }
        void Soft(string type, Vector3 p, float size, float life, Color c, Vector3 v, float z)
        {
            if (ringMat == null) { ringMat = GlowMat(Art.RingTex(), Color.white, 3004); dotMat = GlowMat(Art.Dot(), Color.white, 3003); }
            var g = Glow(type, type == "ring" ? ringMat : dotMat, dynRoot); p.z = z; g.transform.position = p; g.transform.localScale = Vector3.zero; Tint(g, c); fx.Add(new Fx { go = g, type = type, size = size, life = life, col = c, v = v });
        }
        void Ring(Vector3 p, float size, float life, Color c) { Soft("ring", p, size, life, c, Vector3.zero, -1.2f); }
        void Bit(Material m, Vector3 p, float speed, int ball = -1)
        { var g = ball >= 0 ? BallGo(ball) : Visuals.MeshObject("ball", m, dynRoot); g.transform.position = p + (Vector3)Random.insideUnitCircle * .5f; float a = Random.value * 6.28f, s = speed * Random.Range(.4f, 1.1f); fx.Add(new Fx { go = g, type = "bit", size = Random.Range(.16f, .34f), life = Random.Range(.45f, .75f), v = new Vector3(Mathf.Cos(a) * s, Mathf.Sin(a) * s + 3, -Random.Range(3f, 9f)) }); }
        void Boom(Vector3 p)
        {
            Soft("puff", p, 15, .22f, new Color(1, 1, .85f, 1), Vector3.zero, -1.8f); Ring(p, 17, .5f, new Color(1, .95f, .7f, 1)); Ring(p, 11, .38f, new Color(1, .55f, .15f, 1));
            for (int i = 0; i < 9; i++) { float a = i * .7f + Random.value; var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a)); Soft("puff", p + d * 1.4f, Random.Range(4f, 6.5f), Random.Range(.35f, .55f), i % 2 == 0 ? new Color(1, .45f, .08f, .95f) : new Color(1, .8f, .2f, .95f), d * 7, -1.6f); }
            for (int i = 0; i < 6; i++) Soft("puff", p + (Vector3)Random.insideUnitCircle * 2, Random.Range(4f, 6f), Random.Range(.8f, 1.2f), new Color(.2f, .17f, .2f, .6f), new Vector3(Random.Range(-1f, 1f), 3), -1.4f);
            for (int i = 0; i < 12; i++) Bit(i % 2 == 0 ? matStone : matFire, p, 20);
        }
        void Confetti() { StartCoroutine(ConfettiRun()); }
        System.Collections.IEnumerator ConfettiRun()
        {
            for (int w = 0; w < 10 && state == St.Won; w++)
            {
                for (int i = 0; i < 12; i++)
                {
                    var g = Visuals.MeshObject("cube", Visuals.SparkMat(theme.pal[Random.Range(0, theme.pal.Length)]), dynRoot); bool left = i % 2 == 0; g.transform.position = new Vector3(left ? -9.5f : 9.5f, -6 + Random.Range(-2f, 2f), -1);
                    fx.Add(new Fx { go = g, type = "bit", size = Random.Range(.3f, .5f), life = Random.Range(1.3f, 2f), v = new Vector3((left ? 1 : -1) * Random.Range(2f, 13f), Random.Range(17f, 29f), -Random.Range(0f, 4f)) });
                }
                if (w % 2 == 0) { var p = new Vector3(Random.Range(-6f, 6f), Random.Range(0f, 9f)); var c = theme.pal[Random.Range(0, theme.pal.Length)]; Ring(p, 8, .5f, c); for (int i = 0; i < 14; i++) { float a = i * .45f; Star(p, new Vector3(Mathf.Cos(a), Mathf.Sin(a)) * 13, 1.2f, i % 2 == 0 ? Color.white : CGold); } }
                yield return new WaitForSeconds(.28f);
            }
        }
        // returns true when the effect is over
        bool QuadFx(Fx e, float dt)
        {
            if (e.type == "ring" || e.type == "puff" || e.type == "bit")
            {
                float q = e.t / e.life; if (q >= 1) return true; var tr = e.go.transform;
                if (e.type == "bit") { e.v.y -= 32 * dt; tr.position += e.v * dt; tr.Rotate(420 * dt, 300 * dt, 0); tr.localScale = new Vector3(1, 1, .1f) * (e.size * (1 - q * q)); return false; }
                tr.position += e.v * dt; tr.localScale = Vector3.one * e.size * (e.type == "ring" ? Mathf.Sqrt(q) : .5f + .7f * q); var cl = e.col; cl.a *= 1 - q; Tint(e.go, cl); return false;
            }
            float life = e.type == "glow" ? .32f : .55f, k = e.t / life; if (k >= 1) return true; var t = e.go.transform;
            if (e.type == "glow") t.localScale = Vector3.one * e.size * Mathf.Sin(Mathf.PI * (.35f + .65f * k));
            else { t.position += e.v * dt; e.v *= Mathf.Exp(-3 * dt); t.Rotate(0, 0, 160 * dt); t.localScale = Vector3.one * e.size * Mathf.Sin(Mathf.PI * Mathf.Sqrt(k)); }
            return false;
        }
        void UpdateFx(float dt)
        {
            recoil = Mathf.MoveTowards(recoil, 0, dt * 5);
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
