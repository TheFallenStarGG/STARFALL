using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Spaced
{
    public RectTransform root;
    public RectTransform[] rts;
    public Text[] letters;
    public float[] xs;
    public float width;
}

public static class Gfx
{
    public static readonly Color Space0 = new Color(0.016f, 0.020f, 0.063f, 1f);
    public static readonly Color Gold = new Color(1f, 0.79f, 0.34f, 1f);
    public static readonly Color GoldInk = new Color(0.10f, 0.07f, 0.02f, 1f);
    public static readonly Color Ice = new Color(0.68f, 0.82f, 1f, 1f);
    public static readonly Color Dim = new Color(0.60f, 0.65f, 0.82f, 1f);
    public static readonly Color Violet = new Color(0.52f, 0.42f, 1f, 1f);
    public static readonly Color Good = new Color(0.42f, 0.96f, 0.72f, 1f);
    public static readonly Color Bad = new Color(1f, 0.50f, 0.54f, 1f);
    public static readonly Color PanelCol = new Color(0.050f, 0.060f, 0.140f, 0.92f);
    public static readonly Color PanelLight = new Color(0.10f, 0.12f, 0.25f, 0.95f);
    public static readonly Vector2 Mid = new Vector2(0.5f, 0.5f);
    public static readonly Vector2 TL = new Vector2(0f, 1f);
    public static readonly Vector2 TR = new Vector2(1f, 1f);

    static Font font;
    public static Font Font
    {
        get { if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); return font; }
    }

    // ------------------------------------------------------------------ sprites
    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    static Sprite Cached(string key, Func<Sprite> make)
    {
        Sprite s;
        if (cache.TryGetValue(key, out s) && s != null) return s;
        s = make();
        cache[key] = s;
        return s;
    }

    public static Sprite White { get { return Cached("white", () => Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 4f, 4f), Mid, 100f)); } }
    public static Sprite Disc { get { return Cached("disc", () => MakeRing(128, 0f)); } }
    public static Sprite Ring { get { return Cached("ring", () => MakeRing(256, 0.965f)); } }
    public static Sprite Glow { get { return Cached("glow", MakeGlow); } }
    public static Sprite Sparkle { get { return Cached("sparkle", MakeSparkle); } }
    public static Sprite Streak { get { return Cached("streak", MakeStreak); } }
    public static Sprite Sky { get { return Cached("sky", MakeSky); } }
    public static Sprite RRect(int r) { return Rounded(r, false, 0f); }
    public static Sprite RRectOutline(int r, float w) { return Rounded(r, true, w); }

    static Sprite Finish(Color32[] px, int w, int h, Vector4 border, bool sliced)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        tex.SetPixels32(px);
        tex.Apply();
        if (sliced) return Sprite.Create(tex, new Rect(0f, 0f, w, h), Mid, 100f, 0, SpriteMeshType.FullRect, border);
        return Sprite.Create(tex, new Rect(0f, 0f, w, h), Mid, 100f);
    }

    static Sprite MakeRing(int size, float innerFrac)
    {
        var px = new Color32[size * size];
        float r = size / 2f, inner = r * innerFrac;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = x + 0.5f - r, dy = y + 0.5f - r;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(r - d);
                if (innerFrac > 0f) a *= Mathf.Clamp01(d - inner);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        return Finish(px, size, size, Vector4.zero, false);
    }

    static Sprite MakeGlow()
    {
        const int S = 128;
        var px = new Color32[S * S];
        float r = S / 2f;
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float dx = (x + 0.5f - r) / r, dy = (y + 0.5f - r) / r;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Pow(Mathf.Clamp01(1f - d), 2.4f);
                px[y * S + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        return Finish(px, S, S, Vector4.zero, false);
    }

    static Sprite MakeSparkle()
    {
        const int S = 256;
        var px = new Color32[S * S];
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float u = (x + 0.5f) / S * 2f - 1f, v = (y + 0.5f) / S * 2f - 1f;
                float d = Mathf.Sqrt(u * u + v * v);
                float shape = Mathf.Sqrt(Mathf.Abs(u)) + Mathf.Sqrt(Mathf.Abs(v));
                float star = Mathf.Clamp01((1f - shape) * 2.6f);
                float core = Mathf.Pow(Mathf.Clamp01(1f - d * 2.2f), 2f);
                float halo = Mathf.Pow(Mathf.Clamp01(1f - d), 3f) * 0.35f;
                float a = Mathf.Clamp01(Mathf.Max(star, core) + halo);
                px[y * S + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        return Finish(px, S, S, Vector4.zero, false);
    }

    // horizontal comet tail: transparent on the left, bright on the right (the head)
    static Sprite MakeStreak()
    {
        const int W = 256, H = 32;
        var px = new Color32[W * H];
        for (int y = 0; y < H; y++)
        {
            float v = Mathf.Abs((y + 0.5f) / H * 2f - 1f);
            float ay = Mathf.Pow(1f - v, 1.8f);
            for (int x = 0; x < W; x++)
            {
                float t = (x + 0.5f) / W;
                float a = Mathf.Pow(t, 2f) * ay;
                px[y * W + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255f));
            }
        }
        return Finish(px, W, H, Vector4.zero, false);
    }

    static Sprite MakeSky()
    {
        const int H = 256;
        var px = new Color32[4 * H];
        Color bottom = new Color(0.100f, 0.040f, 0.140f);
        Color mid = new Color(0.040f, 0.045f, 0.165f);
        Color top = new Color(0.016f, 0.020f, 0.075f);
        for (int y = 0; y < H; y++)
        {
            float t = y / (H - 1f);
            Color c = t < 0.5f ? Color.Lerp(bottom, mid, t * 2f) : Color.Lerp(mid, top, (t - 0.5f) * 2f);
            for (int x = 0; x < 4; x++) px[y * 4 + x] = c;
        }
        return Finish(px, 4, H, Vector4.zero, false);
    }

    static Sprite Rounded(int r, bool outline, float w)
    {
        string key = (outline ? "o" : "f") + r + "_" + w;
        return Cached(key, () =>
        {
            int size = r * 2 + 2;
            var px = new Color32[size * size];
            float half = size / 2f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float px0 = Mathf.Abs(x + 0.5f - half) - (half - r);
                    float py0 = Mathf.Abs(y + 0.5f - half) - (half - r);
                    float d = new Vector2(Mathf.Max(px0, 0f), Mathf.Max(py0, 0f)).magnitude + Mathf.Min(Mathf.Max(px0, py0), 0f) - r;
                    float a = Mathf.Clamp01(0.5f - d);
                    if (outline) a *= Mathf.Clamp01(d + w + 0.5f);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            return Finish(px, size, size, new Vector4(r, r, r, r), true);
        });
    }

    // ------------------------------------------------------------------ icons
    const float PX = 64f;
    static float Cov(float d, float w) { return Mathf.Clamp01((w - d) * PX + 0.5f); }
    static Vector2 V(float x, float y) { return new Vector2(x, y); }
    static float Seg(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(0.00001f, ab.sqrMagnitude));
        return (p - (a + ab * t)).magnitude;
    }
    static float Line(Vector2 p, float w, params Vector2[] pts)
    {
        float d = 1e9f;
        for (int i = 0; i < pts.Length - 1; i++) d = Mathf.Min(d, Seg(p, pts[i], pts[i + 1]));
        return Cov(d, w);
    }
    static float RingC(Vector2 p, float r, float w) { return Cov(Mathf.Abs(p.magnitude - r), w); }
    static float Poly(Vector2 p, params Vector2[] v)
    {
        float sd = 1e9f;
        for (int i = 0; i < v.Length; i++)
        {
            Vector2 a = v[i], b = v[(i + 1) % v.Length];
            Vector2 e = b - a;
            float cross = e.x * (p.y - a.y) - e.y * (p.x - a.x);
            sd = Mathf.Min(sd, cross / e.magnitude);
        }
        return Mathf.Clamp01(sd * PX + 0.5f);
    }

    public static Sprite Icon(string id)
    {
        return Cached("i_" + id, () =>
        {
            Func<Vector2, float> f;
            switch (id)
            {
                case "play": f = IcoPlay; break;
                case "download": f = IcoDownload; break;
                case "up": f = IcoUp; break;
                case "refresh": f = IcoRefresh; break;
                case "trash": f = IcoTrash; break;
                case "close": f = IcoClose; break;
                default: f = q => 0f; break;
            }
            const int S = 128;
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    var pt = new Vector2((x + 0.5f) / S * 2f - 1f, (y + 0.5f) / S * 2f - 1f);
                    px[y * S + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(f(pt)) * 255f));
                }
            return Finish(px, S, S, Vector4.zero, false);
        });
    }

    static float IcoPlay(Vector2 p) { return Poly(p, V(-0.36f, 0.56f), V(-0.36f, -0.56f), V(0.60f, 0f)); }
    static float IcoDownload(Vector2 p)
    {
        float a = Line(p, 0.09f, V(0f, 0.62f), V(0f, -0.28f));
        a = Mathf.Max(a, Line(p, 0.09f, V(-0.36f, 0.02f), V(0f, -0.34f), V(0.36f, 0.02f)));
        a = Mathf.Max(a, Line(p, 0.09f, V(-0.62f, -0.30f), V(-0.62f, -0.66f), V(0.62f, -0.66f), V(0.62f, -0.30f)));
        return a;
    }
    static float IcoUp(Vector2 p)
    {
        float a = Line(p, 0.09f, V(0f, -0.62f), V(0f, 0.5f));
        a = Mathf.Max(a, Line(p, 0.09f, V(-0.38f, 0.12f), V(0f, 0.52f), V(0.38f, 0.12f)));
        return a;
    }
    static float IcoClose(Vector2 p)
    {
        return Mathf.Max(Line(p, 0.09f, V(-0.46f, 0.46f), V(0.46f, -0.46f)), Line(p, 0.09f, V(-0.46f, -0.46f), V(0.46f, 0.46f)));
    }
    static float IcoTrash(Vector2 p)
    {
        float a = Line(p, 0.08f, V(-0.62f, 0.38f), V(0.62f, 0.38f));
        a = Mathf.Max(a, Line(p, 0.08f, V(-0.18f, 0.38f), V(-0.18f, 0.6f), V(0.18f, 0.6f), V(0.18f, 0.38f)));
        a = Mathf.Max(a, Line(p, 0.08f, V(-0.46f, 0.38f), V(-0.38f, -0.62f), V(0.38f, -0.62f), V(0.46f, 0.38f)));
        a = Mathf.Max(a, Line(p, 0.06f, V(-0.14f, 0.12f), V(-0.14f, -0.38f)));
        a = Mathf.Max(a, Line(p, 0.06f, V(0.14f, 0.12f), V(0.14f, -0.38f)));
        return a;
    }
    static float IcoRefresh(Vector2 p)
    {
        float ang = Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg;
        float a = (ang > 20f && ang < 75f) ? 0f : RingC(p, 0.5f, 0.09f);
        Vector2 t = V(-Mathf.Sin(20f * Mathf.Deg2Rad), Mathf.Cos(20f * Mathf.Deg2Rad));
        Vector2 e = V(Mathf.Cos(20f * Mathf.Deg2Rad), Mathf.Sin(20f * Mathf.Deg2Rad)) * 0.5f;
        Vector2 tip = e + t * 0.2f;
        Vector2 w1 = tip - (Vector2)(Quaternion.Euler(0f, 0f, 38f) * (Vector3)t) * 0.28f;
        Vector2 w2 = tip - (Vector2)(Quaternion.Euler(0f, 0f, -38f) * (Vector3)t) * 0.28f;
        return Mathf.Max(a, Line(p, 0.08f, w1, tip, w2));
    }

    // ------------------------------------------------------------------ builders
    public static RectTransform RT(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = anchor; rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    public static RectTransform Stretch(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        return rt;
    }

    public static Image Img(RectTransform rt, Sprite s, Color c, bool sliced = false, bool raycast = false)
    {
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = s; img.color = c; img.raycastTarget = raycast;
        if (sliced) img.type = Image.Type.Sliced;
        return img;
    }

    public static Text Txt(Transform parent, string name, string text, int size, TextAnchor align, Vector2 anchor, Vector2 pivot,
                           Vector2 pos, Vector2 box, bool bold, bool wrap, Color col)
    {
        var rt = RT(name, parent, anchor, pivot, pos, box);
        var t = rt.gameObject.AddComponent<Text>();
        t.font = Font; t.fontSize = size; t.alignment = align; t.color = col; t.text = text;
        t.raycastTarget = false; t.supportRichText = true;
        t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        t.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }

    public static Text Label(Transform parent, string name, int size, TextAnchor align, Color col, bool bold)
    {
        var rt = Stretch(name, parent);
        var t = rt.gameObject.AddComponent<Text>();
        t.font = Font; t.fontSize = size; t.alignment = align; t.color = col; t.text = "";
        t.raycastTarget = false; t.supportRichText = true;
        t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }

    // Approximate bold capital widths (em fractions) so letter-spaced titles do not need text measuring.
    static readonly float[] CapW =
    {
        0.72f, 0.72f, 0.72f, 0.72f, 0.67f, 0.61f, 0.78f, 0.72f, 0.28f, 0.56f, 0.72f, 0.61f, 0.83f,
        0.72f, 0.78f, 0.67f, 0.78f, 0.72f, 0.67f, 0.61f, 0.72f, 0.67f, 0.94f, 0.67f, 0.67f, 0.61f
    };

    // One Text per letter so a title can be animated letter by letter. Uppercase A-Z works best.
    public static Spaced SpacedText(Transform parent, string name, string s, int size, float spacing, Color col,
                                    Vector2 anchor, Vector2 pos, float pivotX)
    {
        var sp = new Spaced();
        int n = s.Length;
        sp.letters = new Text[n]; sp.rts = new RectTransform[n]; sp.xs = new float[n];
        var widths = new float[n];
        float total = 0f;
        for (int i = 0; i < n; i++)
        {
            char c = s[i];
            float em = (c >= 'A' && c <= 'Z') ? CapW[c - 'A'] : 0.6f;
            widths[i] = em * size;
            total += widths[i] + (i < n - 1 ? spacing : 0f);
        }
        sp.width = total;
        sp.root = RT(name, parent, anchor, new Vector2(pivotX, 0.5f), pos, new Vector2(total, size * 1.3f));
        float cum = 0f;
        for (int i = 0; i < n; i++)
        {
            var rt = RT("L" + i, sp.root, new Vector2(0f, 0.5f), Mid, Vector2.zero, new Vector2(widths[i] + 8f, size * 1.3f));
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font; t.fontSize = size; t.fontStyle = FontStyle.Bold; t.alignment = TextAnchor.MiddleCenter;
            t.color = col; t.text = s[i].ToString(); t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            sp.xs[i] = cum + widths[i] / 2f;
            rt.anchoredPosition = new Vector2(sp.xs[i], 0f);
            sp.rts[i] = rt; sp.letters[i] = t;
            cum += widths[i] + spacing;
        }
        return sp;
    }
}
