using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Launch animation: a star falls from the sky and lands, shockwave and sparks, STARFALL spells itself out,
// then the sky warps and the launcher appears. Tap to skip.
public class IntroSequence : MonoBehaviour
{
    class Spark
    {
        public RectTransform rt; public Image img;
        public Vector2 pos, vel; public float age, life, size; public Color col; public bool on;
    }

    RectTransform root;
    CanvasGroup group;
    GameObject canvasGo;
    Starfield sky;
    LauncherApp app;

    Image flash, trail, headGlow, headSpark, coreGlow, coreSpark, coreDot, shock1, shock2, glint;
    Spaced title;
    Text sub;
    readonly Spark[] sparks = new Spark[52];
    bool skip, coreOn;
    float elapsed;

    static readonly Vector2 CorePos = new Vector2(0f, 150f);
    const float TitleY = -70f;

    public static IntroSequence Create(Canvas canvas, Starfield sky, LauncherApp app)
    {
        var r = Gfx.Stretch("Intro", canvas.transform);
        var it = r.gameObject.AddComponent<IntroSequence>();
        it.root = r; it.canvasGo = canvas.gameObject; it.sky = sky; it.app = app;
        it.Build();
        it.StartCoroutine(it.Run());
        return it;
    }

    Image Make(string name, Sprite s, Vector2 size, Color c, Vector2 pivot)
    {
        var rt = Gfx.RT(name, root, Gfx.Mid, pivot, Vector2.zero, size);
        return Gfx.Img(rt, s, c);
    }

    void Build()
    {
        group = root.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        sky.fade = 0f;

        for (int i = 0; i < sparks.Length; i++)
        {
            var sp = new Spark();
            sp.img = Make("spark" + i, Gfx.Disc, new Vector2(10f, 10f), Color.white, Gfx.Mid);
            sp.rt = sp.img.rectTransform;
            sp.img.canvasRenderer.SetColor(Color.clear);
            sp.rt.gameObject.SetActive(false);
            sparks[i] = sp;
        }

        shock1 = Make("shock1", Gfx.Ring, new Vector2(200f, 200f), Color.clear, Gfx.Mid);
        shock2 = Make("shock2", Gfx.Ring, new Vector2(200f, 200f), Color.clear, Gfx.Mid);
        coreGlow = Make("coreGlow", Gfx.Glow, new Vector2(640f, 640f), new Color(1f, 0.72f, 0.28f, 0f), Gfx.Mid);
        coreSpark = Make("coreSpark", Gfx.Sparkle, new Vector2(340f, 340f), new Color(1f, 0.93f, 0.72f, 0f), Gfx.Mid);
        coreDot = Make("coreDot", Gfx.Glow, new Vector2(120f, 120f), new Color(1f, 1f, 1f, 0f), Gfx.Mid);
        foreach (var c in new[] { coreGlow, coreSpark, coreDot }) c.rectTransform.anchoredPosition = CorePos;

        trail = Make("trail", Gfx.Streak, new Vector2(300f, 38f), Color.clear, new Vector2(1f, 0.5f));
        headGlow = Make("headGlow", Gfx.Glow, new Vector2(180f, 180f), Color.clear, Gfx.Mid);
        headSpark = Make("headSpark", Gfx.Sparkle, new Vector2(100f, 100f), Color.clear, Gfx.Mid);

        title = Gfx.SpacedText(root, "Title", "STARFALL", 118, 18f, Color.white, Gfx.Mid, new Vector2(0f, TitleY), 0.5f);
        foreach (var l in title.letters) l.color = Color.clear;
        sub = Gfx.Txt(root, "By", "by TheFallenStar", 38, TextAnchor.MiddleCenter, Gfx.Mid, Gfx.Mid,
                      new Vector2(0f, TitleY - 105f), new Vector2(900f, 60f), false, false, new Color(Gfx.Ice.r, Gfx.Ice.g, Gfx.Ice.b, 0f));
        glint = Make("glint", Gfx.Sparkle, new Vector2(260f, 260f), Color.clear, Gfx.Mid);
        flash = Make("flash", Gfx.White, new Vector2(10f, 10f), Color.clear, Gfx.Mid);
        flash.rectTransform.anchorMin = Vector2.zero; flash.rectTransform.anchorMax = Vector2.one;
        flash.rectTransform.offsetMin = Vector2.zero; flash.rectTransform.offsetMax = Vector2.zero;
    }

    static float Dt() { return Mathf.Min(Time.unscaledDeltaTime, 0.05f); }

    IEnumerator Tween(float dur, Action<float> f)
    {
        float e = 0f;
        while (e < dur && !skip) { e += Dt(); f(Mathf.Clamp01(e / dur)); yield return null; }
        f(1f);
    }

    IEnumerator Wait(float s)
    {
        float e = 0f;
        while (e < s && !skip) { e += Dt(); yield return null; }
    }

    IEnumerator WaitRaw(float s)
    {
        float e = 0f;
        while (e < s) { e += Dt(); yield return null; }
    }

    static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        float u = t - 1f;
        return 1f + c3 * u * u * u + c1 * u * u;
    }

    void Update()
    {
        float dt = Dt();
        elapsed += dt;
        if (!skip && elapsed > 0.5f && Input.GetMouseButtonDown(0)) skip = true;

        foreach (var s in sparks)
        {
            if (!s.on) continue;
            s.age += dt;
            if (s.age >= s.life) { s.on = false; s.rt.gameObject.SetActive(false); continue; }
            float u = s.age / s.life;
            s.vel *= Mathf.Max(0f, 1f - 1.6f * dt);
            s.vel.y -= 240f * dt;
            s.pos += s.vel * dt;
            float a = Mathf.Pow(1f - u, 1.5f) * (0.75f + 0.25f * Mathf.Sin(s.age * 30f));
            float size = s.size * (1f - 0.5f * u);
            s.rt.anchoredPosition = s.pos;
            s.rt.sizeDelta = new Vector2(size, size);
            s.img.canvasRenderer.SetColor(new Color(s.col.r, s.col.g, s.col.b, a));
        }

        if (coreOn)
        {
            float t = Time.unscaledTime;
            coreSpark.rectTransform.localRotation = Quaternion.Euler(0f, 0f, t * 10f);
            float pulse = 0.85f + 0.15f * Mathf.Sin(t * 3f);
            coreGlow.color = new Color(1f, 0.72f, 0.28f, 0.55f * pulse);
        }
    }

    // ------------------------------------------------------------------ timeline
    IEnumerator Run()
    {
        yield return null;
        yield return null;
        StartCoroutine(Tween(0.9f, p => sky.fade = p));
        yield return Wait(0.25f);
        Sfx.Fall();

        Rect r = root.rect;
        Vector2 start = new Vector2(r.width * 0.5f + 260f, r.height * 0.5f + 260f);
        Vector2 dir = (CorePos - start).normalized;
        float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        trail.rectTransform.localRotation = Quaternion.Euler(0f, 0f, ang);
        headSpark.rectTransform.localRotation = Quaternion.Euler(0f, 0f, ang);

        float fallDur = 0.95f, e = 0f;
        while (e < fallDur && !skip)
        {
            e += Dt();
            float p = Mathf.Clamp01(e / fallDur);
            Vector2 pos = Vector2.Lerp(start, CorePos, Mathf.Pow(p, 2.1f));
            trail.rectTransform.anchoredPosition = pos;
            trail.rectTransform.sizeDelta = new Vector2(Mathf.Lerp(140f, 640f, p), 38f);
            trail.color = new Color(1f, 0.90f, 0.70f, Mathf.Min(1f, p * 3f));
            headGlow.rectTransform.anchoredPosition = pos;
            headGlow.rectTransform.sizeDelta = Vector2.one * (150f + 70f * p);
            headGlow.color = new Color(1f, 0.82f, 0.45f, 0.9f);
            headSpark.rectTransform.anchoredPosition = pos;
            headSpark.color = new Color(1f, 1f, 1f, 1f);
            yield return null;
        }

        // impact
        trail.color = Color.clear; headGlow.color = Color.clear; headSpark.color = Color.clear;
        Sfx.Boom(); Sfx.Chime();
        coreOn = true;
        StartCoroutine(Tween(0.5f, p => flash.color = new Color(1f, 0.95f, 0.8f, 0.7f * (1f - p))));
        StartCoroutine(Shock(shock1, 0f, new Color(1f, 0.80f, 0.40f), 1f));
        StartCoroutine(Shock(shock2, 0.12f, Color.white, 1.3f));
        Emit();
        StartCoroutine(Shake());
        StartCoroutine(Tween(0.6f, p =>
        {
            float s = EaseOutBack(p);
            coreSpark.rectTransform.localScale = Vector3.one * s;
            coreDot.rectTransform.localScale = Vector3.one * s;
            coreGlow.rectTransform.localScale = Vector3.one * s;
            coreSpark.color = new Color(1f, 0.93f, 0.72f, p);
            coreDot.color = new Color(1f, 1f, 1f, p);
        }));

        yield return Wait(0.30f);
        StartCoroutine(TitleAnim());
        yield return Wait(1.45f);

        // outro: warp out, launcher appears
        float f = skip ? 0.5f : 1f;
        Sfx.Whoosh();
        sky.warpRate = skip ? 5f : 2.2f;
        sky.warpTarget = 1f;
        StartCoroutine(FadeOut(0.7f * f));
        yield return WaitRaw(0.45f * f);
        app.Reveal(0.6f);
        yield return WaitRaw(0.35f);
        sky.warpRate = 1.8f;
        sky.warpTarget = 0f;
        yield return WaitRaw(0.8f);
        Destroy(canvasGo);
    }

    IEnumerator FadeOut(float dur)
    {
        float e = 0f;
        while (e < dur)
        {
            e += Dt();
            float p = Mathf.Clamp01(e / dur);
            root.localScale = Vector3.one * (1f + 0.4f * p * p);
            group.alpha = 1f - p;
            yield return null;
        }
        group.alpha = 0f;
    }

    IEnumerator Shock(Image img, float delay, Color col, float maxScale)
    {
        yield return WaitRaw(delay);
        yield return Tween(0.95f, p =>
        {
            float ease = 1f - Mathf.Pow(1f - p, 2.5f);
            img.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.15f, 9f * maxScale, ease);
            img.color = new Color(col.r, col.g, col.b, Mathf.Pow(1f - p, 1.4f) * 0.9f);
        });
        img.color = Color.clear;
    }

    IEnumerator Shake()
    {
        float e = 0f;
        while (e < 0.4f)
        {
            e += Dt();
            float p = e / 0.4f;
            root.anchoredPosition = UnityEngine.Random.insideUnitCircle * (22f * (1f - p) * (1f - p));
            yield return null;
        }
        root.anchoredPosition = Vector2.zero;
    }

    void Emit()
    {
        Color[] cols = { new Color(1f, 0.82f, 0.42f), Color.white, new Color(0.70f, 0.84f, 1f) };
        foreach (var s in sparks)
        {
            float a = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            float sp = UnityEngine.Random.Range(260f, 1000f);
            bool star = UnityEngine.Random.value < 0.3f;
            s.pos = CorePos;
            s.vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * sp;
            s.age = 0f; s.life = UnityEngine.Random.Range(0.8f, 1.7f);
            s.size = UnityEngine.Random.Range(8f, 30f) * (star ? 1.7f : 1f);
            s.col = cols[UnityEngine.Random.Range(0, cols.Length)];
            s.img.sprite = star ? Gfx.Sparkle : Gfx.Disc;
            s.on = true;
            s.rt.gameObject.SetActive(true);
        }
    }

    static Color LetterColor(int i, int n)
    {
        float t = n <= 1 ? 0f : i / (float)(n - 1);
        return t < 0.5f ? Color.Lerp(Gfx.Gold, Color.white, t * 2f) : Color.Lerp(Color.white, Gfx.Ice, (t - 0.5f) * 2f);
    }

    IEnumerator TitleAnim()
    {
        int n = title.letters.Length;
        float stagger = 0.075f, dur = 0.38f, total = stagger * (n - 1) + dur, e = 0f;
        while (e < total && !skip)
        {
            e += Dt();
            SetLetters(e, stagger, dur);
            yield return null;
        }
        SetLetters(total + 1f, stagger, dur);
        StartCoroutine(Tween(0.6f, p => sub.color = new Color(Gfx.Ice.r, Gfx.Ice.g, Gfx.Ice.b, 0.9f * p)));
        float half = title.width * 0.5f + 140f;
        yield return Tween(0.7f, p =>
        {
            glint.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(-half, half, p), TitleY);
            glint.rectTransform.localRotation = Quaternion.Euler(0f, 0f, p * 90f);
            glint.color = new Color(1f, 1f, 1f, Mathf.Sin(p * Mathf.PI) * 0.9f);
        });
        glint.color = Color.clear;
    }

    void SetLetters(float e, float stagger, float dur)
    {
        int n = title.letters.Length;
        for (int i = 0; i < n; i++)
        {
            float p = Mathf.Clamp01((e - i * stagger) / dur);
            float ease = 1f - Mathf.Pow(1f - p, 3f);
            Color c = LetterColor(i, n);
            c.a = ease;
            title.letters[i].color = c;
            title.rts[i].localScale = Vector3.one * Mathf.Lerp(1.6f, 1f, ease);
            title.rts[i].anchoredPosition = new Vector2(title.xs[i], Mathf.Lerp(46f, 0f, ease));
        }
    }
}
