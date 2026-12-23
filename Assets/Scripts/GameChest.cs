using System.Collections.Generic;
using UnityEngine;

namespace Bubble3D
{
    // The treasure chest that drops in and opens when a level is won.
    public partial class GameController
    {
        Material coinMat, gemBit;
        System.Collections.IEnumerator ChestRun()
        {
            if (coinMat == null) { coinMat = GlowMat(Pic("i_coins"), Color.white, 3002); gemBit = GlowMat(Pic("i_gem"), Color.white, 3002); }
            const float Y = -3.5f, W = 7; var box = new GameObject("Chest").transform; box.SetParent(dynRoot, false); box.position = new Vector3(0, 16, -.5f);
            var a = Picture(box, "chest_a", W, 2998); var b = Picture(box, "chest_b", W * 1.75f, 2998); b.SetActive(false); float t = 0;
            while (t < .45f && box != null) { t += Time.deltaTime; float q = Mathf.Clamp01(t / .45f); box.position = new Vector3(0, Mathf.Lerp(16, Y, q * q), -.5f); yield return null; }
            if (box == null) yield break; sfx.Play("stick"); shake = .25f; Ring(box.position, 10, .4f, Color.white);
            for (t = 0; t < .5f && box != null; t += Time.deltaTime) { float q = Mathf.Sin(Mathf.Min(1, t / .3f) * Mathf.PI) * .14f; box.localScale = new Vector3(1 + q, 1 - q, 1); box.localRotation = Quaternion.Euler(0, 0, 5 * Mathf.Sin(t * 50)); yield return null; }
            if (box == null) yield break; a.SetActive(false); b.SetActive(true); box.localRotation = Quaternion.identity; sfx.Play("power");
            var top = box.position + new Vector3(0, 4, 0); Soft("puff", top, 22, .6f, new Color(1, .9f, .45f, 1), Vector3.zero, -.8f); Ring(top, 14, .6f, CGold);
            for (int i = 0; i < 34; i++) { Bit(i % 4 == 3 ? gemBit : coinMat, top, 9); var e = fx[fx.Count - 1]; e.size = Random.Range(.6f, 1.05f); e.life = Random.Range(1f, 1.6f); e.v = new Vector3(Random.Range(-9f, 9f), Random.Range(12f, 25f), 0); }
            for (t = 0; box != null; t += Time.deltaTime) { float q = Mathf.Exp(-7 * t) * Mathf.Cos(t * 22) * .16f; box.localScale = new Vector3(1 - q, 1 + q + .012f * Mathf.Sin(clock * 3), 1); yield return null; }
        }
        // a picture that stands on its parent's position
        GameObject Picture(Transform p, string n, float w, int queue) { var t = Pic(n); float h = w * t.height / t.width; var g = Glow(n, GlowMat(t, Color.white, queue), p); g.transform.localPosition = new Vector3(0, h / 2, 0); g.transform.localScale = new Vector3(w, h, 1); return g; }
    }
}
