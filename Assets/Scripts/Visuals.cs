using System.Collections.Generic;
using UnityEngine;

namespace Bubble3D
{
    // Shared meshes and materials. Bubbles are flat squares; the shader gives them the round glossy look.
    public static class Visuals
    {
        static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        // Templates live in Resources/ShaderKeep so builds keep the shaders and the variants we need.
        static Material New(string template, params string[] shaders)
        {
            var t = Resources.Load<Material>("ShaderKeep/" + template); if (t != null) return new Material(t);
            foreach (var n in shaders) { var sh = Shader.Find(n); if (sh != null) return new Material(sh); }
            throw new System.Exception("Shader not found: " + template);
        }
        public static Material Sprite() { return New("KeepSprite", "Sprites/Default"); }
        public static Material Ice() { return new Material(Resources.Load<Shader>("Shaders/BubbleIce")); }
        public static Material Ball(Color c) { var m = new Material(Resources.Load<Shader>("Shaders/BubbleGloss")); m.SetColor("_BaseColor", c); return m; }
        public static Material Unlit(Color c) { var m = New("KeepUnlit", "Universal Render Pipeline/Unlit"); m.SetColor("_BaseColor", c); return m; }
        static readonly Dictionary<Color, Material> sparks = new Dictionary<Color, Material>();
        public static Material SparkMat(Color c) { Material m; if (!sparks.TryGetValue(c, out m) || m == null) sparks[c] = m = Unlit(c); return m; }

        // "ball": square from -1 to 1, "cube": 1x1x1, "spark": low ball of radius 1
        public static Mesh Get(string key)
        {
            Mesh m; if (meshes.TryGetValue(key, out m) && m != null) return m;
            m = key == "ball" ? Square() : key == "cube" ? Box() : Octa(); meshes[key] = m; return m;
        }
        public static float ScaleOf(string key) { return key == "ball" ? .985f : key == "spark" ? .13f : 1f; }
        static Mesh Square()
        {
            const float k = 1.02f; var m = new Mesh { vertices = new[] { new Vector3(-k, -k), new Vector3(-k, k), new Vector3(k, k), new Vector3(k, -k) }, uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right }, colors = new[] { Color.white, Color.white, Color.white, Color.white }, triangles = new[] { 0, 1, 2, 0, 2, 3 } }; m.RecalculateBounds(); return m;
        }
        static Mesh Octa() { return new Mesh { vertices = new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back }, triangles = new[] { 0, 4, 3, 0, 3, 5, 0, 5, 2, 0, 2, 4, 1, 3, 4, 1, 5, 3, 1, 2, 5, 1, 4, 2 } }; }
        static Mesh Box() { var go = GameObject.CreatePrimitive(PrimitiveType.Cube); var m = go.GetComponent<MeshFilter>().sharedMesh; Object.Destroy(go); return m; }

        public static GameObject MeshObject(string key, Material mat, Transform parent = null)
        {
            var go = new GameObject(key); if (parent != null) go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = Get(key); go.AddComponent<MeshRenderer>().sharedMaterial = mat; go.transform.localScale = Vector3.one * ScaleOf(key); return go;
        }
    }
}
