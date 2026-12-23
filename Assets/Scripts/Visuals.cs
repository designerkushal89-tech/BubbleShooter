using System.Collections.Generic;
using UnityEngine;

namespace Bubble3D
{
    public class Skin
    {
        public string geo; public float smooth, metal, em, spin; public bool flat; public string extra;
        public Skin(string g, float sm, float me, float e, bool f, float sp, string ex = null) { geo = g; smooth = sm; metal = me; em = e; flat = f; spin = sp; extra = ex; }
    }

    // Procedural meshes + pipeline-agnostic materials (works in Built-in, URP).
    public static class Visuals
    {
        public static readonly Dictionary<string, Skin> Skins = new Dictionary<string, Skin> {
            { "candy",  new Skin("sphere", 0.78f, 0.08f, 0.12f, false, 0f) },
            { "berry",  new Skin("lo",     0.5f,  0f,    0.08f, true,  0.4f) },
            { "planet", new Skin("sphere", 0.4f,  0.1f,  0.15f, false, 0.6f, "ring") },
            { "lamp",   new Skin("sphere", 0.7f,  0f,    0.7f,  false, 0f) },
            { "dodeca", new Skin("dodeca", 0.2f,  0f,    0.06f, true,  0.25f) },
            { "gem",    new Skin("gem",    0.95f, 0.3f,  0.25f, true,  0.8f, "core") },
            { "donut",  new Skin("donut",  0.65f, 0f,    0.1f,  false, 0.9f) },
            { "lava",   new Skin("lo",     0.1f,  0f,    0.55f, true,  0.3f) },
            { "cube",   new Skin("cube",   0.7f,  0.2f,  0.6f,  true,  0.7f) },
            { "pearl",  new Skin("sphere", 0.82f, 0.65f, 0.1f,  false, 0f) },
        };

        static Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        static Dictionary<string, float> scales = new Dictionary<string, float>();

        // ---------- shaders / materials ----------
        // Templates live in Resources/ShaderKeep so builds keep the shaders and the variants we need.
        static Material New(string template, params string[] shaders)
        {
            var t = Resources.Load<Material>("ShaderKeep/" + template); if (t != null) return new Material(t);
            foreach (var n in shaders) { var sh = Shader.Find(n); if (sh != null) return new Material(sh); }
            throw new System.Exception("Shader nahi mila: " + template);
        }
        public static Material Sprite() { return New("KeepSprite", "Sprites/Default"); }
        public static Material Ice()
        {
            var m = New("KeepIce", "Sprites/Default"); var c = new Color(0.85f, 0.97f, 1f, 0.5f);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c); if (m.HasProperty("_Color")) m.SetColor("_Color", c); return m;
        }
        static readonly Dictionary<Color, Material> sparks = new Dictionary<Color, Material>();
        public static Material SparkMat(Color c) { Material m; if (!sparks.TryGetValue(c, out m) || m == null) sparks[c] = m = Unlit(c); return m; }

        static Shader gloss;
        // glossy candy ball (gloss 1) or shaded metal/wood/facets (gloss 0)
        public static Material Gloss(Color c, float ball, Texture tex = null)
        {
            if (gloss == null) gloss = Resources.Load<Shader>("Shaders/BubbleGloss");
            if (gloss == null) return Lit(c, 0.7f, 0f, Color.black);
            var m = new Material(gloss); m.SetColor("_BaseColor", c); m.SetFloat("_Gloss", ball); if (tex != null) m.SetTexture("_BaseMap", tex); return m;
        }
        // surface of revolution around y from (radius, y) pairs, bottom to top
        public static Mesh Lathe(float[] ry)
        {
            const int N = 36; int k = ry.Length / 2; var v = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i < k; i++) for (int j = 0; j <= N; j++) { float a = j * Mathf.PI * 2 / N; v.Add(new Vector3(Mathf.Cos(a) * ry[i * 2], ry[i * 2 + 1], Mathf.Sin(a) * ry[i * 2])); }
            for (int i = 0; i < k - 1; i++) for (int j = 0; j < N; j++) { int a = i * (N + 1) + j, b = a + N + 1; t.Add(a); t.Add(b); t.Add(a + 1); t.Add(a + 1); t.Add(b); t.Add(b + 1); }
            var m = new Mesh(); m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds(); return m;
        }

        public static Material Lit(Color c, float smooth, float metal, Color emission)
        {
            var m = New(emission.maxColorComponent > 0.001f ? "KeepLitEmission" : "KeepLit", "Universal Render Pipeline/Lit", "Standard");
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
            if (emission.maxColorComponent > 0.001f)
            {
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", emission);
            }
            return m;
        }
        public static Material Unlit(Color c)
        {
            var m = New("KeepUnlit", "Universal Render Pipeline/Unlit", "Unlit/Color", "Sprites/Default");
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            return m;
        }

        // ---------- meshes ----------
        public static Mesh Get(string key)
        {
            Mesh m;
            if (meshes.TryGetValue(key, out m)) return m;
            switch (key)
            {
                case "sphere": m = Icosphere(3, false); break;
                case "lo": m = Icosphere(1, true); break;
                case "dodeca": m = Icosphere(0, true); break;
                case "gem": m = Octahedron(); break;
                case "cube": m = Box(); break;
                case "donut": m = Torus(0.6f, 0.34f, 26, 12); break;
                case "ring": m = Torus(1.2f, 0.09f, 32, 6); break;
                case "wheel": m = Torus(1.15f, 0.2f, 40, 12); break;
                case "tyre": m = Torus(1.36f, 0.1f, 40, 8); break;
                case "port": m = Torus(1.02f, 0.2f, 40, 12); break;
                case "core": m = Icosphere(2, false); break;
                case "spark": m = Icosphere(1, false); break;
                default: m = Icosphere(2, false); break;
            }
            meshes[key] = m; return m;
        }
        // uniform scale that gives each mesh the same on-screen bubble size as the web version
        public static float ScaleOf(string key)
        {
            switch (key)
            {
                case "sphere": case "lo": return 0.96f;
                case "dodeca": return 0.98f;
                case "gem": return 1.08f;
                case "cube": return 1.45f;
                case "donut": case "ring": return 1f;
                case "core": return 0.45f;
                case "spark": return 0.13f;
                default: return 1f;
            }
        }

        static Mesh Icosphere(int subdiv, bool flat)
        {
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            var v = new List<Vector3> {
                new Vector3(-1,t,0), new Vector3(1,t,0), new Vector3(-1,-t,0), new Vector3(1,-t,0),
                new Vector3(0,-1,t), new Vector3(0,1,t), new Vector3(0,-1,-t), new Vector3(0,1,-t),
                new Vector3(t,0,-1), new Vector3(t,0,1), new Vector3(-t,0,-1), new Vector3(-t,0,1) };
            for (int i = 0; i < v.Count; i++) v[i] = v[i].normalized;
            var f = new List<int[]> {
                new[]{0,11,5}, new[]{0,5,1}, new[]{0,1,7}, new[]{0,7,10}, new[]{0,10,11},
                new[]{1,5,9}, new[]{5,11,4}, new[]{11,10,2}, new[]{10,7,6}, new[]{7,1,8},
                new[]{3,9,4}, new[]{3,4,2}, new[]{3,2,6}, new[]{3,6,8}, new[]{3,8,9},
                new[]{4,9,5}, new[]{2,4,11}, new[]{6,2,10}, new[]{8,6,7}, new[]{9,8,1} };
            for (int s = 0; s < subdiv; s++)
            {
                var cache = new Dictionary<long, int>(); var nf = new List<int[]>();
                System.Func<int, int, int> mid = (a, b) =>
                {
                    long key = a < b ? ((long)a << 32) + b : ((long)b << 32) + a;
                    int idx; if (cache.TryGetValue(key, out idx)) return idx;
                    v.Add(((v[a] + v[b]) * 0.5f).normalized); idx = v.Count - 1; cache[key] = idx; return idx;
                };
                foreach (var tri in f)
                {
                    int a = mid(tri[0], tri[1]), b = mid(tri[1], tri[2]), c = mid(tri[2], tri[0]);
                    nf.Add(new[] { tri[0], a, c }); nf.Add(new[] { tri[1], b, a }); nf.Add(new[] { tri[2], c, b }); nf.Add(new[] { a, b, c });
                }
                f = nf;
            }
            var mesh = new Mesh();
            if (!flat)
            {
                var tris = new List<int>();
                foreach (var tri in f) { tris.Add(tri[0]); tris.Add(tri[1]); tris.Add(tri[2]); }
                var uv = new List<Vector2>(); foreach (var q in v) uv.Add(new Vector2(q.x * 0.5f + 0.5f, q.y * 0.5f + 0.5f));
                mesh.SetVertices(v); mesh.SetNormals(v); mesh.SetUVs(0, uv); mesh.SetTriangles(tris, 0);
            }
            else
            {
                var verts = new List<Vector3>(); var tris = new List<int>();
                foreach (var tri in f)
                {
                    int b = verts.Count;
                    verts.Add(v[tri[0]]); verts.Add(v[tri[1]]); verts.Add(v[tri[2]]);
                    tris.Add(b); tris.Add(b + 1); tris.Add(b + 2);
                }
                mesh.SetVertices(verts); mesh.SetTriangles(tris, 0); mesh.RecalculateNormals();
            }
            mesh.RecalculateBounds(); return mesh;
        }

        static Mesh Octahedron()
        {
            Vector3[] p = { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back };
            int[][] f = { new[]{0,4,3}, new[]{0,3,5}, new[]{0,5,2}, new[]{0,2,4}, new[]{1,3,4}, new[]{1,5,3}, new[]{1,2,5}, new[]{1,4,2} };
            var verts = new List<Vector3>(); var tris = new List<int>();
            foreach (var t in f) { int b = verts.Count; verts.Add(p[t[0]]); verts.Add(p[t[1]]); verts.Add(p[t[2]]); tris.Add(b); tris.Add(b + 1); tris.Add(b + 2); }
            var m = new Mesh(); m.SetVertices(verts); m.SetTriangles(tris, 0); m.RecalculateNormals(); m.RecalculateBounds(); return m;
        }

        static Mesh Box()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var m = go.GetComponent<MeshFilter>().sharedMesh; Object.Destroy(go); return m; // 1x1x1
        }

        static Mesh Torus(float major, float minor, int seg, int side)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i <= seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2; Vector3 c = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * major;
                for (int j = 0; j <= side; j++)
                {
                    float b = j / (float)side * Mathf.PI * 2;
                    Vector3 dir = new Vector3(Mathf.Cos(a) * Mathf.Cos(b), Mathf.Sin(a) * Mathf.Cos(b), Mathf.Sin(b));
                    v.Add(c + dir * minor); n.Add(dir);
                }
            }
            for (int i = 0; i < seg; i++)
                for (int j = 0; j < side; j++)
                {
                    int a = i * (side + 1) + j, b = (i + 1) * (side + 1) + j;
                    t.Add(a); t.Add(b); t.Add(a + 1); t.Add(b); t.Add(b + 1); t.Add(a + 1);
                }
            var m = new Mesh(); m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0); m.RecalculateBounds(); return m;
        }

        public static GameObject MeshObject(string key, Material mat, Transform parent = null)
        {
            var go = new GameObject(key);
            if (parent != null) go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = Get(key);
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            go.transform.localScale = Vector3.one * ScaleOf(key);
            return go;
        }

        public static Texture2D RainbowTex(Color[] pal)
        {
            var t = new Texture2D(1, pal.Length, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            for (int i = 0; i < pal.Length; i++) t.SetPixel(0, i, pal[i]);
            t.Apply(); return t;
        }
    }
}
