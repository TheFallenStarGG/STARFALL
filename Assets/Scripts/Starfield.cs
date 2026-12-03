using UnityEngine;
using UnityEngine.UI;

// Animated night sky: slowly falling twinkling stars, drifting nebulae, now and then a shooting star.
// warp > 0 stretches the stars away from the centre (used by the intro and when launching a game).
public class Starfield : MonoBehaviour
{
    class Star
    {
        public RectTransform rt; public CanvasRenderer cr;
        public float x, y, depth, phase, speed, tw; public Color col;
    }

    class Meteor
    {
        public RectTransform rt; public CanvasRenderer cr;
        public bool on; public float age, dur, dist; public Vector2 start, dir;
    }

    public float fade = 1f;
    public float warp, warpTarget, warpRate = 2.5f;

    RectTransform area;
    Image bg;
    Star[] stars;
    Meteor[] meteors;
    RectTransform[] neb; Image[] nebImg; Vector2[] nebBase; float[] nebA;
    float nextMeteor = 2.5f;
    bool wasWarping;

    public static Starfield Create(Transform parent, int count)
    {
        var root = Gfx.Stretch("Sky", parent);
        var sf = root.gameObject.AddComponent<Starfield>();
        sf.Build(root, count);
        return sf;
    }

    void Build(RectTransform root, int count)
    {
        area = root;
        bg = Gfx.Img(Gfx.Stretch("Bg", root), Gfx.Sky, Color.white);

        Color[] nc = { new Color(0.45f, 0.30f, 1f), new Color(0.20f, 0.45f, 1f), new Color(1f, 0.35f, 0.65f) };
        float[] ns = { 1500f, 1300f, 1250f };
        nebBase = new[] { new Vector2(-250f, 520f), new Vector2(320f, -120f), new Vector2(-160f, -680f) };
        nebA = new[] { 0.20f, 0.14f, 0.10f };
        neb = new RectTransform[3]; nebImg = new Image[3];
        for (int i = 0; i < 3; i++)
        {
            neb[i] = Gfx.RT("Neb" + i, root, Gfx.Mid, Gfx.Mid, nebBase[i], new Vector2(ns[i], ns[i]));
            nebImg[i] = Gfx.Img(neb[i], Gfx.Glow, new Color(nc[i].r, nc[i].g, nc[i].b, 1f));
        }

        stars = new Star[count];
        for (int i = 0; i < count; i++)
        {
            var s = new Star();
            float kind = Random.value;
            Sprite sp; float size;
            s.depth = Random.Range(0.25f, 1f);
            if (kind < 0.60f) { sp = Gfx.Disc; size = Mathf.Lerp(2.5f, 6f, s.depth); }
            else if (kind < 0.86f) { sp = Gfx.Glow; size = Mathf.Lerp(9f, 20f, s.depth); }
            else { sp = Gfx.Sparkle; size = Mathf.Lerp(20f, 44f, s.depth); }
            s.rt = Gfx.RT("s" + i, root, Gfx.Mid, Gfx.Mid, Vector2.zero, new Vector2(size, size));
            var img = Gfx.Img(s.rt, sp, Color.white);
            s.cr = img.canvasRenderer;
            s.x = Random.value; s.y = Random.value;
            s.speed = 5f + 22f * s.depth;
            s.phase = Random.Range(0f, 6.28f); s.tw = Random.Range(0.6f, 2.4f);
            float c = Random.value;
            s.col = c < 0.80f ? Color.white : (c < 0.92f ? Gfx.Ice : Gfx.Gold);
            stars[i] = s;
        }

        meteors = new Meteor[3];
        for (int i = 0; i < meteors.Length; i++)
        {
            var m = new Meteor();
            m.rt = Gfx.RT("m" + i, root, Gfx.Mid, new Vector2(1f, 0.5f), Vector2.zero, new Vector2(300f, 5f));
            m.cr = Gfx.Img(m.rt, Gfx.Streak, Color.white).canvasRenderer;
            m.cr.SetColor(new Color(1f, 1f, 1f, 0f));
            meteors[i] = m;
        }
    }

    void LaunchMeteor(float W, float H)
    {
        foreach (var m in meteors)
        {
            if (m.on) continue;
            m.on = true; m.age = 0f; m.dur = Random.Range(0.8f, 1.2f);
            m.start = new Vector2(Random.Range(0.0f, 0.6f) * W, Random.Range(0.1f, 0.5f) * H);
            float ang = Random.Range(200f, 228f) * Mathf.Deg2Rad;
            m.dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
            m.dist = Random.Range(800f, 1300f);
            m.rt.sizeDelta = new Vector2(Random.Range(220f, 360f), 5f);
            m.rt.localRotation = Quaternion.Euler(0f, 0f, ang * Mathf.Rad2Deg);
            return;
        }
    }

    void Update()
    {
        if (area == null) return;
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        warp = Mathf.MoveTowards(warp, warpTarget, warpRate * dt);
        float w = warp * warp * (3f - 2f * warp);
        Rect r = area.rect;
        float W = r.width, H = r.height;
        if (W < 2f || H < 2f) return;
        float t = Time.unscaledTime;

        bg.canvasRenderer.SetAlpha(fade);
        for (int i = 0; i < neb.Length; i++)
        {
            neb[i].anchoredPosition = nebBase[i] + new Vector2(Mathf.Sin(t * 0.05f + i) * 60f, Mathf.Cos(t * 0.04f + i * 2f) * 80f);
            float breathe = 0.85f + 0.15f * Mathf.Sin(t * 0.3f + i * 1.7f);
            nebImg[i].canvasRenderer.SetAlpha(nebA[i] * breathe * fade);
        }

        bool warping = w > 0.001f;
        foreach (var s in stars)
        {
            float px = s.x * W;
            float py = Mathf.Repeat(s.y * H - t * s.speed, H);
            float ax = px - W * 0.5f, ay = py - H * 0.5f;
            float edge = Mathf.Clamp01(py / 90f) * Mathf.Clamp01((H - py) / 90f);
            float tw = 0.60f + 0.40f * Mathf.Sin(t * s.tw + s.phase);
            float a = fade * edge * tw * (0.35f + 0.65f * s.depth);
            if (warping)
            {
                float k = 1f + w * (1.5f + 5f * s.depth);
                ax *= k; ay *= k;
                float ang = Mathf.Atan2(ay, ax) * Mathf.Rad2Deg;
                s.rt.localRotation = Quaternion.Euler(0f, 0f, ang);
                s.rt.localScale = new Vector3(1f + w * 14f * s.depth, Mathf.Max(0.15f, 1f - 0.7f * w), 1f);
                a = Mathf.Min(1f, a + w * 0.6f * fade);
            }
            else if (wasWarping)
            {
                s.rt.localRotation = Quaternion.identity;
                s.rt.localScale = Vector3.one;
            }
            s.rt.anchoredPosition = new Vector2(ax, ay);
            s.cr.SetColor(new Color(s.col.r, s.col.g, s.col.b, a));
        }
        wasWarping = warping;

        nextMeteor -= dt;
        if (nextMeteor <= 0f && fade > 0.9f && warp < 0.05f)
        {
            LaunchMeteor(W, H);
            nextMeteor = Random.Range(4f, 9f);
        }
        foreach (var m in meteors)
        {
            if (!m.on) continue;
            m.age += dt;
            float u = m.age / m.dur;
            if (u >= 1f) { m.on = false; m.cr.SetColor(new Color(1f, 1f, 1f, 0f)); continue; }
            m.rt.anchoredPosition = m.start + m.dir * (m.dist * u);
            m.cr.SetColor(new Color(1f, 1f, 1f, Mathf.Sin(u * Mathf.PI) * 0.9f * fade));
        }
    }
}
