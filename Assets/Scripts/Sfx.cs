using System;
using UnityEngine;

// Tiny procedural sound effects (no audio files in the project).
public static class Sfx
{
    static AudioSource src;
    static AudioClip fall, boom, chime, whoosh, tick;

    public static void Init(GameObject host)
    {
        if (src != null) return;
        src = host.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.spatialBlend = 0f;
    }

    static AudioClip Make(string name, float dur, Func<int, int, float, float> gen)
    {
        int sr = 44100, n = (int)(sr * dur);
        var d = new float[n];
        for (int i = 0; i < n; i++) d[i] = Mathf.Clamp(gen(i, sr, dur), -1f, 1f);
        var c = AudioClip.Create(name, n, 1, sr, false);
        c.SetData(d, 0);
        return c;
    }

    static void Play(AudioClip c, float vol) { if (src != null && c != null) src.PlayOneShot(c, vol); }

    public static void Fall()
    {
        if (fall == null)
        {
            float ph = 0f, ph2 = 0f;
            var rnd = new System.Random(3);
            fall = Make("fall", 1.1f, (i, sr, dur) =>
            {
                float t = i / (float)sr, u = t / dur;
                float f = 3200f * Mathf.Pow(0.07f, u) + 220f;
                ph += 2f * Mathf.PI * f / sr; ph2 += 2f * Mathf.PI * f * 1.5f / sr;
                float env = Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp01(u * 0.92f)), 1.4f);
                float noise = ((float)rnd.NextDouble() * 2f - 1f) * 0.12f;
                return (Mathf.Sin(ph) * 0.22f + Mathf.Sin(ph2) * 0.10f + noise) * env;
            });
        }
        Play(fall, 0.8f);
    }

    public static void Boom()
    {
        if (boom == null)
        {
            float ph = 0f;
            var rnd = new System.Random(5);
            boom = Make("boom", 1.0f, (i, sr, dur) =>
            {
                float t = i / (float)sr;
                float f = 45f + 90f * Mathf.Exp(-t * 7f);
                ph += 2f * Mathf.PI * f / sr;
                float body = Mathf.Sin(ph) * Mathf.Exp(-t * 4.5f) * 0.9f;
                float burst = ((float)rnd.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 20f) * 0.4f;
                return body + burst;
            });
        }
        Play(boom, 0.9f);
    }

    public static void Chime()
    {
        if (chime == null)
        {
            float[] mult = { 1f, 1.5f, 2f, 3f };
            float[] amp = { 1f, 0.5f, 0.38f, 0.22f };
            float[] dec = { 2.0f, 2.6f, 3.2f, 4.2f };
            chime = Make("chime", 2.4f, (i, sr, dur) =>
            {
                float t = i / (float)sr, s = 0f;
                for (int k = 0; k < 4; k++) s += Mathf.Sin(2f * Mathf.PI * 784f * mult[k] * t) * amp[k] * Mathf.Exp(-t * dec[k]);
                return s * Mathf.Clamp01(t * 80f) * 0.22f;
            });
        }
        Play(chime, 0.8f);
    }

    public static void Whoosh()
    {
        if (whoosh == null)
        {
            float y = 0f;
            var rnd = new System.Random(9);
            whoosh = Make("whoosh", 0.9f, (i, sr, dur) =>
            {
                float u = i / (float)sr / dur;
                float a = 0.02f + 0.5f * u * u;
                float n = (float)rnd.NextDouble() * 2f - 1f;
                y += a * (n - y);
                float env = u * u * Mathf.Sqrt(Mathf.Clamp01(1f - u)) * 4f;
                return y * env * 1.4f;
            });
        }
        Play(whoosh, 0.6f);
    }

    public static void Tick()
    {
        if (tick == null)
            tick = Make("tick", 0.05f, (i, sr, dur) =>
            {
                float t = i / (float)sr;
                return Mathf.Sin(2f * Mathf.PI * 1400f * t) * Mathf.Exp(-t * 90f) * 0.25f;
            });
        Play(tick, 0.5f);
    }
}
