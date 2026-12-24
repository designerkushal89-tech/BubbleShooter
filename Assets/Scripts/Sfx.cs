using System.Collections.Generic;
using UnityEngine;

namespace Bubble3D
{
    // Synthesised sound effects, no audio files needed.
    public class Sfx : MonoBehaviour
    {
        public bool muted; AudioSource src, music;
        public bool MusicOn { get { return PlayerPrefs.GetInt("bubble3d-music", 1) == 1; } set { PlayerPrefs.SetInt("bubble3d-music", value ? 1 : 0); PlayerPrefs.Save(); Music(); } }
        public void Music()
        {
            if (music == null) { music = gameObject.AddComponent<AudioSource>(); music.clip = Resources.Load<AudioClip>("Sfx/music"); music.loop = true; music.volume = .35f; }
            if (music.clip == null) return; if (MusicOn && !music.isPlaying) music.Play(); else if (!MusicOn) music.Stop();
        }
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        const int SR = 44100;

        void Awake()
        {
            src = gameObject.AddComponent<AudioSource>();
            Add("shoot", () => Tone(700, 250, 0.10f, 0, 0.35f));
            Add("pop", () => Tone(520, 900, 0.09f, 0, 0.4f));
            Add("stick", () => Tone(180, 120, 0.08f, 1, 0.4f));
            Add("bounce", () => Tone(400, 500, 0.05f, 0, 0.25f));
            Add("drop", () => Tone(160, 70, 0.25f, 1, 0.5f));
            Add("fall", () => Tone(600, 150, 0.30f, 0, 0.3f));
            Add("power", () => Seq(new float[] { 523, 659, 784, 1046 }, 0.08f, 0.35f));
            Add("win", () => Seq(new float[] { 523, 659, 784, 1046, 1318 }, 0.12f, 0.4f));
            Add("lose", () => Seq(new float[] { 392, 330, 262, 196 }, 0.18f, 0.4f));
            Add("click", () => Tone(600, 500, 0.05f, 0, 0.3f));
            Add("swap", () => Tone(400, 700, 0.08f, 0, 0.3f));
            Add("bomb", () => Noise(0.5f, 0.6f));
            Add("fire", () => Tone(300, 900, 0.3f, 2, 0.35f));
            Add("ice", () => Tone(1400, 900, 0.10f, 0, 0.3f));
            Add("stone", () => Noise(0.15f, 0.5f));
            Add("rainbow", () => Seq(new float[] { 800, 1000, 1200, 1600 }, 0.05f, 0.3f));
        }

        // a file in Resources/Sfx with the same name replaces the synthesised sound
        void Add(string k, System.Func<AudioClip> make) { var f = Resources.Load<AudioClip>("Sfx/" + k); clips[k] = f != null ? f : make(); }

        public void Play(string k, float pitch = 1f)
        {
            if (muted || src == null) return;
            AudioClip c; if (!clips.TryGetValue(k, out c)) return;
            src.pitch = pitch; src.PlayOneShot(c, 0.6f);
        }
        public void Pop(int i) { Play("pop", 1f + Mathf.Min(i, 10) * 0.07f); }
        public void Combo(int n) { Play("power", 1f + Mathf.Min(n, 6) * 0.08f); }

        // wave: 0 sine, 1 square, 2 saw
        static AudioClip Tone(float f0, float f1, float dur, int wave, float vol)
        {
            int n = (int)(SR * dur); var d = new float[n]; float ph = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n, f = Mathf.Lerp(f0, f1, t);
                ph += f / SR; float x = ph - Mathf.Floor(ph);
                float s = wave == 0 ? Mathf.Sin(x * Mathf.PI * 2) : wave == 1 ? (x < 0.5f ? 1 : -1) * 0.6f : (x * 2 - 1);
                d[i] = s * vol * (1 - t) * Mathf.Min(1, i / 200f);
            }
            var c = AudioClip.Create("t", n, 1, SR, false); c.SetData(d, 0); return c;
        }
        static AudioClip Seq(float[] f, float step, float vol)
        {
            int ns = (int)(SR * step), n = ns * f.Length; var d = new float[n];
            for (int k = 0; k < f.Length; k++)
                for (int i = 0; i < ns; i++)
                {
                    float t = i / (float)ns;
                    d[k * ns + i] = Mathf.Sin(2 * Mathf.PI * f[k] * i / SR) * vol * (1 - t * 0.7f) * Mathf.Min(1, i / 100f);
                }
            var c = AudioClip.Create("s", n, 1, SR, false); c.SetData(d, 0); return c;
        }
        static AudioClip Noise(float dur, float vol)
        {
            int n = (int)(SR * dur); var d = new float[n]; float lp = 0; var r = new System.Random(5);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n; float w = (float)(r.NextDouble() * 2 - 1);
                lp += (w - lp) * 0.15f; d[i] = lp * vol * (1 - t) * (1 - t) * 3f;
            }
            var c = AudioClip.Create("n", n, 1, SR, false); c.SetData(d, 0); return c;
        }
    }
}
