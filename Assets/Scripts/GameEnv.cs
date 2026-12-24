using System.Collections.Generic;
using UnityEngine;

namespace Bubble3D
{
    // Dragon, rock, wooden board and launcher rings around the board, bubble shadows and the springy bubble movement.
    public partial class GameController
    {
        Transform dragonT, ringA, ringB; float sadT;
        Transform Pict(string n, float x, float y, float w, float z, int queue, bool foot = false) // flat picture in the scene; foot: scales from its lower edge
        {
            var t = Pic(n); float h = w * t.height / t.width; var pivot = new GameObject(n).transform; pivot.SetParent(sceneRoot, false); pivot.position = new Vector3(x, SHOOT_Y + y - (foot ? h / 2 : 0), z);
            var g = Glow("Picture", GlowMat(t, Color.white, queue), pivot); g.transform.localPosition = new Vector3(0, foot ? h / 2 : 0, 0); g.transform.localScale = new Vector3(w, h, 1); return pivot;
        }
        void BuildMascot()
        {
            Pict("rock", -6.1f, -3.75f, 6.75f, 1.1f, 2905); dragonT = Pict("dragon", -6.25f, -.32f, 6.15f, 1, 2910, true); Pict("sign", 6.2f, -1.85f, 4.5f, 1, 2906);
            ringB = Pict("ring_b", 0, -2.12f, 5.9f, .95f, 2912); ringA = Pict("ring_a", 0, 0, 4.25f, .9f, 2914);
        }
        void UpdateMascot(float dt)
        {
            cheerT = Mathf.Max(0, cheerT - dt); sadT = Mathf.MoveTowards(sadT, state == St.Over ? 1 : 0, dt * 3); bool won = state == St.Won;
            float c = Mathf.Clamp01(cheerT / .6f), hop = won ? Mathf.Abs(Mathf.Sin(clock * 6)) : Mathf.Sin(c * Mathf.PI), idle = Mathf.Sin(clock * 2.4f), look = state == St.Play ? Mathf.Cos(angle) * -4 : 0;
            var p = dragonT.position; p.y = SHOOT_Y - 3.05f + hop * 1.2f; dragonT.position = p;
            dragonT.localScale = new Vector3(1 + .012f * idle - .05f * hop, 1 - .016f * idle + .07f * hop - .1f * sadT, 1); dragonT.localRotation = Quaternion.Euler(0, 0, look + (won ? 6 * Mathf.Sin(clock * 6) : 0) + sadT * 5);
            float k = 1 + .02f * Mathf.Sin(clock * 3) + .1f * recoil; ringA.localScale = new Vector3(k, k, 1); if (gunT != null) gunT.localScale = new Vector3(1 + .05f * recoil, 1 - .07f * recoil, 1);
        }

        // ---------- soft shadow under every bubble: one mesh, one draw call ----------
        Mesh shMesh; readonly List<Vector3> shV = new List<Vector3>(); readonly List<Vector2> shU = new List<Vector2>(); readonly List<Color> shC = new List<Color>(); readonly List<int> shT = new List<int>();
        void BuildShadows()
        { shMesh = new Mesh(); shMesh.MarkDynamic(); var g = new GameObject("BubbleShadows"); g.transform.SetParent(sceneRoot, false); g.AddComponent<MeshFilter>().sharedMesh = shMesh; g.AddComponent<MeshRenderer>().sharedMaterial = GlowMat(Art.Dot(), Color.white, 2932); }
        void AddShadow(Vector3 p, float r)
        { int b = shV.Count; p += new Vector3(.32f, -.42f, 1.1f); var c = new Color(0, .02f, .1f, .5f); for (int i = 0; i < 4; i++) { float x = i < 2 ? 0 : 1, y = i == 1 || i == 2 ? 1 : 0; shV.Add(p + new Vector3((x * 2 - 1) * r, (y * 2 - 1) * r)); shU.Add(new Vector2(x, y)); shC.Add(c); } shT.Add(b); shT.Add(b + 1); shT.Add(b + 2); shT.Add(b); shT.Add(b + 2); shT.Add(b + 3); }
        void UpdateBubbles(float dt)
        {
            shV.Clear(); shU.Clear(); shC.Clear(); shT.Clear(); int n = Mathf.Max(1, Mathf.CeilToInt(dt / .012f)); float h = dt / n;
            for (int r = 0; r < MAXR; r++) for (int c = 0; c < ColsIn(r); c++)
                {
                    var b = grid[r][c]; if (b == null) continue; var p = CellPos(r, c);
                    if (b.live)
                    {
                        for (int i = 0; i < n; i++) { b.vel += (-240 * b.off - 15 * b.vel) * h; b.off += b.vel * h; b.sv += (-420 * b.sq - 17 * b.sv) * h; b.sq += b.sv * h; }
                        float bs = Visuals.ScaleOf(b.go.name); if (b.off.sqrMagnitude < 1e-5f && b.vel.sqrMagnitude < 1e-3f && Mathf.Abs(b.sq) < .003f && Mathf.Abs(b.sv) < .05f) { b.live = false; b.off = b.vel = Vector2.zero; b.sq = b.sv = 0; }
                        b.go.transform.localScale = new Vector3(bs * (1 + b.sq), bs * (1 - b.sq), bs); b.go.transform.position = new Vector3(p.x + b.off.x, p.y + b.off.y, 0);
                    }
                    if (b.tag != null) b.tag.transform.position = new Vector3(p.x + b.off.x, p.y + b.off.y, -.05f);
                    AddShadow(new Vector3(p.x + b.off.x, p.y + b.off.y, 0), 1.42f);
                }
            if (moving != null) AddShadow(new Vector3(moving.x, moving.y, 0), 1.6f);
            shMesh.Clear(); shMesh.SetVertices(shV); shMesh.SetUVs(0, shU); shMesh.SetColors(shC); shMesh.SetTriangles(shT, 0); shMesh.bounds = new Bounds(Vector3.zero, Vector3.one * 200);
        }
        // pushes bubbles away from a hit; the closest ones move and squash most
        void Impact(float x, float y, float range, float power)
        {
            EachCell((r, c, b) =>
            {
                var d = CellPos(r, c) - new Vector2(x, y); float m = d.magnitude; if (m > range) return; float k = 1 - m / range; b.live = true;
                if (m > .05f) b.vel += d / m * power * k; b.sv += power * .55f * k;
            });
        }
    }
}
