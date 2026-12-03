using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

// The launcher screen: one card per game (install / update / play / uninstall) plus a launcher self-update card.
// Games come from games.json in the launcher repo; versions and APKs come from each game's latest GitHub release.
public class LauncherApp : MonoBehaviour
{
    const float CardW = 984f, CardH = 450f;

    RectTransform root, safe, content, logoRt, refreshRt;
    CanvasGroup group;
    Starfield sky;
    Image logoSpark;
    Text summaryTxt, footerTxt, toastTxt;
    CanvasGroup toastGroup;
    float toastUntil, nextPoll, lastCheck;
    int checking;
    bool built, sleepLocked;

    readonly List<GameEntry> games = new List<GameEntry>();
    GameEntry self;

    public static LauncherApp Create(Transform canvasParent, Starfield sky)
    {
        var rt = Gfx.Stretch("Launcher", canvasParent);
        var cg = rt.gameObject.AddComponent<CanvasGroup>();
        cg.alpha = 0f; cg.blocksRaycasts = false; cg.interactable = false;
        var app = rt.gameObject.AddComponent<LauncherApp>();
        app.Init(rt, cg, sky);
        return app;
    }

    void Init(RectTransform r, CanvasGroup g, Starfield s)
    {
        root = r; group = g; sky = s;
        self = new GameEntry { isSelf = true, installed = true };
        self.def = new GameDef
        {
            id = "starfall", name = "STARFALL", tagline = "A new version of the launcher is ready.",
            repo = Catalog.SelfRepo, package = Application.identifier, color = "#FFCA57"
        };
        self.accent = Gfx.Gold;
        self.latest = LoadCachedRelease("starfall");

        BuildChrome();
        ApplyGames(Catalog.LoadSaved() ?? Catalog.Defaults());
        built = true;
        StartCoroutine(Boot());
    }

    public void Reveal(float dur) { StartCoroutine(RevealRoutine(dur)); }

    IEnumerator RevealRoutine(float dur)
    {
        float e = 0f;
        while (e < dur)
        {
            e += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            float p = Mathf.Clamp01(e / dur);
            float ease = 1f - Mathf.Pow(1f - p, 3f);
            group.alpha = ease;
            root.localScale = Vector3.one * Mathf.Lerp(1.06f, 1f, ease);
            yield return null;
        }
        group.alpha = 1f; root.localScale = Vector3.one;
        group.blocksRaycasts = true; group.interactable = true;
    }

    // ------------------------------------------------------------------ layout
    void BuildChrome()
    {
        safe = Gfx.Stretch("Safe", root);

        var header = Gfx.RT("Header", safe, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 170f));
        header.anchorMin = new Vector2(0f, 1f); header.anchorMax = new Vector2(1f, 1f); header.sizeDelta = new Vector2(0f, 170f);
        var hi = Gfx.RT("Inner", header, Gfx.Mid, Gfx.Mid, Vector2.zero, new Vector2(1080f, 170f));

        logoRt = Gfx.RT("Logo", hi, new Vector2(0f, 0.5f), Gfx.Mid, new Vector2(100f, 0f), new Vector2(96f, 96f));
        Gfx.Img(Gfx.RT("LogoGlow", logoRt, Gfx.Mid, Gfx.Mid, Vector2.zero, new Vector2(240f, 240f)), Gfx.Glow, new Color(1f, 0.75f, 0.3f, 0.55f));
        logoSpark = Gfx.Img(Gfx.Stretch("Spark", logoRt), Gfx.Sparkle, Gfx.Gold);
        Gfx.SpacedText(hi, "Word", "STARFALL", 54, 10f, Color.white, new Vector2(0f, 0.5f), new Vector2(176f, 14f), 0f);
        Gfx.Txt(hi, "By", "by TheFallenStar", 24, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(178f, -30f), new Vector2(400f, 34f), false, false, Gfx.Dim);

        var rb = Gfx.RT("Refresh", hi, new Vector2(1f, 0.5f), Gfx.Mid, new Vector2(-100f, 0f), new Vector2(104f, 104f));
        var rbImg = Gfx.Img(rb, Gfx.Disc, Gfx.PanelLight, false, true);
        Gfx.Img(Gfx.Stretch("Rim", rb), Gfx.Ring, new Color(1f, 1f, 1f, 0.18f));
        refreshRt = Gfx.RT("Icon", rb, Gfx.Mid, Gfx.Mid, Vector2.zero, new Vector2(54f, 54f));
        Gfx.Img(refreshRt, Gfx.Icon("refresh"), Color.white);
        var rbtn = rb.gameObject.AddComponent<Button>();
        StyleButton(rbtn, rbImg);
        rbtn.onClick.AddListener(() => { Sfx.Tick(); CheckAll(); });

        var scrollRt = Gfx.Stretch("Scroll", safe);
        scrollRt.offsetMax = new Vector2(0f, -170f);
        var vp = Gfx.Stretch("Viewport", scrollRt);
        vp.gameObject.AddComponent<RectMask2D>();
        Gfx.Img(vp, Gfx.White, new Color(0f, 0f, 0f, 0.004f), false, true);

        content = Gfx.RT("Content", vp, new Vector2(0f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 100f));
        content.anchorMin = new Vector2(0f, 1f); content.anchorMax = new Vector2(1f, 1f); content.sizeDelta = new Vector2(0f, 100f);
        var vlg = content.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(48, 48, 8, 260);
        vlg.spacing = 32f;
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = true; vlg.childControlHeight = true;
        vlg.childForceExpandWidth = false; vlg.childForceExpandHeight = false;
        var fit = content.gameObject.AddComponent<ContentSizeFitter>();
        fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        fit.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;

        var sr = scrollRt.gameObject.AddComponent<ScrollRect>();
        sr.content = content; sr.viewport = vp;
        sr.horizontal = false; sr.vertical = true;
        sr.movementType = ScrollRect.MovementType.Elastic;
        sr.inertia = true; sr.decelerationRate = 0.135f; sr.scrollSensitivity = 30f;

        var toast = Gfx.RT("Toast", safe, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(900f, 130f));
        toastGroup = toast.gameObject.AddComponent<CanvasGroup>();
        toastGroup.alpha = 0f; toastGroup.blocksRaycasts = false; toastGroup.interactable = false;
        Gfx.Img(toast, Gfx.RRect(36), new Color(0.07f, 0.08f, 0.19f, 0.97f), true);
        Gfx.Img(Gfx.Stretch("Rim", toast), Gfx.RRectOutline(36, 2f), new Color(1f, 1f, 1f, 0.16f), true);
        toastTxt = Gfx.Label(toast, "Text", 31, TextAnchor.MiddleCenter, Color.white, false);
        toastTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
        toastTxt.rectTransform.offsetMin = new Vector2(36f, 8f); toastTxt.rectTransform.offsetMax = new Vector2(-36f, -8f);
    }

    static void StyleButton(Button b, Graphic target)
    {
        b.targetGraphic = target;
        b.transition = Selectable.Transition.ColorTint;
        var cb = b.colors;
        cb.normalColor = Color.white; cb.highlightedColor = Color.white; cb.selectedColor = Color.white;
        cb.pressedColor = new Color(0.72f, 0.72f, 0.72f, 1f); cb.disabledColor = new Color(1f, 1f, 1f, 0.55f);
        cb.fadeDuration = 0.05f;
        b.colors = cb;
        b.navigation = new Navigation { mode = Navigation.Mode.None };
    }

    Btn MakeBtn(Transform parent, string name, string icon, int fontSize, bool iconCentered, UnityEngine.Events.UnityAction onClick)
    {
        var b = new Btn();
        b.rt = Gfx.RT(name, parent, Gfx.TL, Gfx.TL, Vector2.zero, new Vector2(300f, 120f));
        b.bg = Gfx.Img(b.rt, Gfx.RRect(30), Gfx.Gold, true, true);
        Gfx.Img(Gfx.Stretch("Outline", b.rt), Gfx.RRectOutline(30, 2f), new Color(1f, 1f, 1f, 0.22f), true);
        Vector2 ia = iconCentered ? Gfx.Mid : new Vector2(0f, 0.5f);
        var ic = Gfx.RT("Icon", b.rt, ia, Gfx.Mid, iconCentered ? Vector2.zero : new Vector2(62f, 0f), new Vector2(iconCentered ? 56f : 52f, iconCentered ? 56f : 52f));
        b.icon = Gfx.Img(ic, Gfx.Icon(icon), Gfx.GoldInk);
        b.label = Gfx.Label(b.rt, "Label", fontSize, TextAnchor.MiddleCenter, Gfx.GoldInk, true);
        if (!iconCentered) b.label.rectTransform.offsetMin = new Vector2(70f, 0f);
        b.button = b.rt.gameObject.AddComponent<Button>();
        StyleButton(b.button, b.bg);
        b.button.onClick.AddListener(onClick);
        return b;
    }

    void BuildCard(GameEntry e)
    {
        Color ac = e.accent;
        var card = Gfx.RT("Card_" + e.def.id, content, Gfx.TL, Gfx.TL, Vector2.zero, new Vector2(CardW, CardH));
        e.card = card;
        var le = card.gameObject.AddComponent<LayoutElement>();
        le.preferredWidth = CardW; le.preferredHeight = CardH;
        Gfx.Img(card, Gfx.RRect(40), Gfx.PanelCol, true, true);

        var clip = Gfx.Stretch("Clip", card);
        clip.gameObject.AddComponent<RectMask2D>();
        Gfx.Img(Gfx.RT("Glow", clip, Gfx.TL, Gfx.Mid, new Vector2(210f, -150f), new Vector2(760f, 760f)), Gfx.Glow, new Color(ac.r, ac.g, ac.b, 0.20f));
        Gfx.Img(Gfx.Stretch("Outline", card), Gfx.RRectOutline(40, 2f), new Color(ac.r, ac.g, ac.b, 0.5f), true);

        // icon (masked to a rounded square); falls back to a star badge until the game's icon.png is loaded
        var frame = Gfx.RT("IconFrame", card, Gfx.TL, Gfx.TL, new Vector2(44f, -44f), new Vector2(196f, 196f));
        Gfx.Img(frame, Gfx.RRect(44), new Color(ac.r * 0.30f + 0.03f, ac.g * 0.30f + 0.03f, ac.b * 0.30f + 0.05f, 1f), true);
        var mask = frame.gameObject.AddComponent<Mask>();
        mask.showMaskGraphic = true;
        var fb = Gfx.Stretch("Fallback", frame);
        e.fallbackArt = fb.gameObject;
        Gfx.Img(Gfx.RT("Glow", fb, Gfx.Mid, Gfx.Mid, Vector2.zero, new Vector2(230f, 230f)), Gfx.Glow, new Color(ac.r, ac.g, ac.b, 0.55f));
        Gfx.Img(Gfx.RT("Star", fb, Gfx.Mid, Gfx.Mid, Vector2.zero, new Vector2(120f, 120f)), Gfx.Sparkle, new Color(Mathf.Min(1f, ac.r + 0.3f), Mathf.Min(1f, ac.g + 0.3f), Mathf.Min(1f, ac.b + 0.3f), 1f));
        e.iconImg = Gfx.Img(Gfx.Stretch("Art", frame), null, Color.white);
        e.iconImg.enabled = false;

        e.nameTxt = Gfx.Txt(card, "Name", e.def.name, 58, TextAnchor.MiddleLeft, Gfx.TL, Gfx.TL, new Vector2(276f, -50f), new Vector2(470f, 72f), true, false, Color.white);
        e.tagTxt = Gfx.Txt(card, "Tagline", e.def.tagline, 30, TextAnchor.UpperLeft, Gfx.TL, Gfx.TL, new Vector2(276f, -128f), new Vector2(664f, 80f), false, true, Gfx.Dim);
        e.infoTxt = Gfx.Txt(card, "Info", "", 28, TextAnchor.MiddleLeft, Gfx.TL, Gfx.TL, new Vector2(276f, -206f), new Vector2(664f, 40f), false, false, Gfx.Ice);

        var badge = Gfx.RT("Badge", card, Gfx.TR, Gfx.TR, new Vector2(-40f, -46f), new Vector2(190f, 52f));
        e.badgeBg = Gfx.Img(badge, Gfx.RRect(26), Gfx.Gold, true);
        e.badgeTxt = Gfx.Label(badge, "Label", 24, TextAnchor.MiddleCenter, Gfx.GoldInk, true);

        e.bPrimary = MakeBtn(card, "Primary", "download", 38, false, () => OnPrimary(e));
        e.bSecondary = MakeBtn(card, "Secondary", "play", 36, false, () => LaunchGame(e));
        e.bRemove = MakeBtn(card, "Remove", "trash", 30, true, () => RemoveGame(e));

        var pr = Gfx.RT("Progress", card, Gfx.TL, Gfx.TL, new Vector2(44f, -292f), new Vector2(896f, 120f));
        e.progressRow = pr;
        var track = Gfx.RT("Track", pr, Gfx.TL, Gfx.TL, Vector2.zero, new Vector2(740f, 120f));
        Gfx.Img(track, Gfx.RRect(30), new Color(0.03f, 0.04f, 0.10f, 1f), true);
        e.barFill = Gfx.Img(Gfx.Stretch("Fill", track), Gfx.RRect(30), new Color(ac.r, ac.g, ac.b, 0.85f), true);
        e.barTxt = Gfx.Label(track, "Text", 32, TextAnchor.MiddleCenter, Color.white, true);
        e.bCancel = MakeBtn(pr, "Cancel", "close", 30, true, () => CancelBusy(e));
        e.bCancel.rt.anchoredPosition = new Vector2(776f, 0f);
        e.bCancel.rt.sizeDelta = new Vector2(120f, 120f);
        Style(e.bCancel, "", "close", Gfx.PanelLight, Color.white, true);

        ApplyIcon(e);
    }

    Text MakeLine(string name, float h, int size, Color col)
    {
        var t = Gfx.Txt(content, name, "", size, TextAnchor.MiddleCenter, Gfx.TL, Gfx.TL, Vector2.zero, new Vector2(CardW, h), false, false, col);
        var le = t.gameObject.AddComponent<LayoutElement>();
        le.preferredWidth = CardW; le.preferredHeight = h;
        return t;
    }

    void RebuildContent()
    {
        for (int i = content.childCount - 1; i >= 0; i--)
        {
            var c = content.GetChild(i).gameObject;
            c.SetActive(false);
            Destroy(c);
        }
        RefreshInstalledAll();
        summaryTxt = MakeLine("Summary", 64f, 30, Gfx.Ice);
        BuildCard(self);
        foreach (var e in games) BuildCard(e);
        footerTxt = MakeLine("Footer", 90f, 26, Gfx.Dim);
        footerTxt.text = "STARFALL v" + Application.version + "  ·  by TheFallenStar";
        foreach (var e in games) if (e.iconSprite == null) StartCoroutine(LoadIcon(e));
        RefreshAll();
    }

    void ApplyGames(GameDef[] defs)
    {
        var old = new Dictionary<string, GameEntry>();
        foreach (var e in games) old[e.def.id] = e;
        games.Clear();
        foreach (var d in defs)
        {
            GameEntry e;
            if (!old.TryGetValue(d.id, out e)) { e = new GameEntry(); e.latest = LoadCachedRelease(d.id); }
            e.def = d;
            e.accent = Catalog.ParseColor(d.color, Gfx.Gold);
            games.Add(e);
        }
        RebuildContent();
    }

    // ------------------------------------------------------------------ state
    static ReleaseInfo LoadCachedRelease(string id)
    {
        string j = PlayerPrefs.GetString("rel_" + id, "");
        if (j.Length == 0) return null;
        try { return JsonUtility.FromJson<ReleaseInfo>(j); } catch (Exception) { return null; }
    }

    void RefreshInstalled(GameEntry e)
    {
        string vn; long tm;
        bool ins = Native.GetInstalled(e.def.package, out vn, out tm);
        e.installedName = vn; e.installedTime = tm;
        if (e.isSelf) { e.installed = true; return; }
        e.installed = ins;
        if (!ins)
        {
            PlayerPrefs.DeleteKey("inst_" + e.def.id);
            PlayerPrefs.DeleteKey("instt_" + e.def.id);
        }
    }

    void RefreshInstalledAll()
    {
        RefreshInstalled(self);
        foreach (var e in games) RefreshInstalled(e);
    }

    // The game builds do not set their version name from version.txt, so the launcher remembers which release
    // it installed. That memory is trusted only while the package's update time is unchanged.
    int[] InstalledVersion(GameEntry e)
    {
        if (e.isSelf) return Catalog.ParseVersion(Application.version);
        string tag = PlayerPrefs.GetString("inst_" + e.def.id, "");
        string tm = PlayerPrefs.GetString("instt_" + e.def.id, "");
        if (tag.Length > 0 && tm == e.installedTime.ToString()) return Catalog.ParseVersion(tag);
        return Catalog.ParseVersion(e.installedName);
    }

    string HaveString(GameEntry e)
    {
        if (e.isSelf) return "v" + Application.version;
        string tag = PlayerPrefs.GetString("inst_" + e.def.id, "");
        string tm = PlayerPrefs.GetString("instt_" + e.def.id, "");
        if (tag.Length > 0 && tm == e.installedTime.ToString()) return tag;
        return string.IsNullOrEmpty(e.installedName) ? null : "v" + e.installedName;
    }

    St Status(GameEntry e)
    {
        bool hasRel = e.latest != null && !string.IsNullOrEmpty(e.latest.apkUrl);
        if (!e.installed) return hasRel ? St.NotInstalled : St.NoRelease;
        if (!hasRel) return St.Current;
        int[] want = Catalog.ParseVersion(e.latest.tag);
        if (want == null) return St.Current;
        int[] have = InstalledVersion(e);
        if (have == null) return e.isSelf ? St.Current : St.Update;
        return Catalog.Compare(have, want) < 0 ? St.Update : St.Current;
    }

    bool AnyBusy()
    {
        if (self.phase != Phase.Idle) return true;
        foreach (var e in games) if (e.phase != Phase.Idle) return true;
        return false;
    }

    // ------------------------------------------------------------------ UI refresh
    void RefreshAll()
    {
        RefreshUI(self);
        foreach (var e in games) RefreshUI(e);
        RefreshSummary();
        LayoutRebuilder.ForceRebuildLayoutImmediate(content);
    }

    void RefreshSummary()
    {
        if (summaryTxt == null) return;
        int n = games.Count, ins = 0, upd = 0;
        foreach (var e in games)
        {
            if (e.installed) ins++;
            if (Status(e) == St.Update) upd++;
        }
        string s = n + (n == 1 ? " game" : " games") + "  ·  " + ins + " installed";
        if (checking > 0) s += "  ·  checking…";
        else if (upd > 0) s += "  ·  <color=#FFCA57>" + upd + (upd == 1 ? " update" : " updates") + "</color>";
        else s += "  ·  all up to date";
        summaryTxt.text = s;
    }

    void Style(Btn b, string label, string iconId, Color bg, Color fg, bool enabled)
    {
        b.rt.gameObject.SetActive(true);
        b.label.text = label; b.label.color = fg;
        b.bg.color = bg;
        b.icon.sprite = Gfx.Icon(iconId); b.icon.color = fg;
        b.button.interactable = enabled;
    }

    static void Place(Btn b, float x, float y, float w)
    {
        b.rt.anchoredPosition = new Vector2(x, -y);
        b.rt.sizeDelta = new Vector2(w, 120f);
    }

    void RefreshUI(GameEntry e)
    {
        if (e.card == null) return;
        St st = Status(e);
        bool busy = e.phase != Phase.Idle;
        if (e.isSelf) e.card.gameObject.SetActive(st == St.Update || busy);

        string badge = null; Color bgc = Color.clear, fgc = Color.white;
        if (!busy)
        {
            if (st == St.Update) { badge = "UPDATE"; bgc = Gfx.Gold; fgc = Gfx.GoldInk; }
            else if (st == St.Current && !e.isSelf) { badge = "INSTALLED"; bgc = new Color(0.12f, 0.30f, 0.24f, 1f); fgc = Gfx.Good; }
            else if (st == St.NoRelease && !e.installed) { badge = "NO RELEASE"; bgc = new Color(1f, 1f, 1f, 0.08f); fgc = Gfx.Dim; }
        }
        e.badgeBg.gameObject.SetActive(badge != null);
        if (badge != null) { e.badgeBg.color = bgc; e.badgeTxt.text = badge; e.badgeTxt.color = fgc; }

        e.infoTxt.text = InfoLine(e, st);
        bool problem = !busy && e.latest == null && !e.checking && !e.installed && !e.noRelease && !string.IsNullOrEmpty(e.error);
        e.infoTxt.color = problem ? Gfx.Bad : Gfx.Ice;

        e.progressRow.gameObject.SetActive(busy);
        e.bPrimary.rt.gameObject.SetActive(false);
        e.bSecondary.rt.gameObject.SetActive(false);
        e.bRemove.rt.gameObject.SetActive(false);
        if (busy) { UpdateProgress(e); return; }

        bool canPlay = e.installed && !e.isSelf;
        switch (st)
        {
            case St.NotInstalled:
                Style(e.bPrimary, "INSTALL", "download", Gfx.Gold, Gfx.GoldInk, true);
                Place(e.bPrimary, 44f, 292f, 896f);
                break;
            case St.Update:
                Style(e.bPrimary, "UPDATE", "up", Gfx.Violet, Color.white, true);
                if (e.isSelf) { Place(e.bPrimary, 44f, 292f, 896f); break; }
                Place(e.bPrimary, 44f, 292f, 430f);
                Style(e.bSecondary, "PLAY", "play", Gfx.PanelLight, Color.white, true);
                Place(e.bSecondary, 494f, 292f, 310f);
                Style(e.bRemove, "", "trash", Gfx.PanelLight, Gfx.Dim, true);
                Place(e.bRemove, 824f, 292f, 116f);
                break;
            default:
                if (canPlay)
                {
                    Style(e.bPrimary, "PLAY", "play", Gfx.Good, Gfx.GoldInk, true);
                    Place(e.bPrimary, 44f, 292f, 762f);
                    Style(e.bRemove, "", "trash", Gfx.PanelLight, Gfx.Dim, true);
                    Place(e.bRemove, 826f, 292f, 114f);
                }
                else if (!e.isSelf)
                {
                    Style(e.bPrimary, "UNAVAILABLE", "download", Gfx.PanelLight, Gfx.Dim, false);
                    Place(e.bPrimary, 44f, 292f, 896f);
                }
                break;
        }
    }

    string InfoLine(GameEntry e, St st)
    {
        var l = e.latest;
        bool hasRel = l != null && !string.IsNullOrEmpty(l.apkUrl);
        if (e.phase == Phase.Downloading && hasRel) return "Downloading " + l.tag + "  ·  " + Catalog.FormatSize(l.apkSize);
        if (e.phase == Phase.Installing && hasRel) return "Installing " + l.tag;
        if (!hasRel)
        {
            if (e.checking) return "Checking releases…";
            if (e.noRelease) return "No release published yet";
            if (e.installed) return "Installed  ·  couldn't check for updates";
            return string.IsNullOrEmpty(e.error) ? "Couldn't reach GitHub" : e.error;
        }
        string size = Catalog.FormatSize(l.apkSize);
        string ago = Catalog.TimeAgo(l.published);
        switch (st)
        {
            case St.Update:
                string have = HaveString(e);
                return (have != null ? have + " to " + l.tag : "Update available  ·  " + l.tag) + "  ·  " + size;
            case St.Current:
                return "Up to date  ·  " + l.tag + (ago.Length > 0 ? "  ·  " + ago : "");
            default:
                return l.tag + "  ·  " + size + (ago.Length > 0 ? "  ·  " + ago : "");
        }
    }

    void UpdateProgress(GameEntry e)
    {
        if (e.barFill == null || e.barTxt == null) return;
        if (e.phase == Phase.Downloading)
        {
            float p = Mathf.Clamp01(e.progress);
            e.barFill.rectTransform.anchorMax = new Vector2(Mathf.Max(0.05f, p), 1f);
            long total = e.latest != null ? e.latest.apkSize : 0;
            e.barTxt.text = "Downloading  " + Mathf.RoundToInt(p * 100f) + "%  ·  " + Catalog.FormatSize(e.downloaded) + " / " + Catalog.FormatSize(total);
        }
        else if (e.phase == Phase.Installing)
        {
            e.barFill.rectTransform.anchorMax = Vector2.one;
            e.barTxt.text = "Confirm in the Android installer";
        }
    }

    void ApplyIcon(GameEntry e)
    {
        if (e.iconImg == null) return;
        bool has = e.iconSprite != null;
        e.iconImg.sprite = e.iconSprite;
        e.iconImg.enabled = has;
        if (e.fallbackArt != null) e.fallbackArt.SetActive(!has);
    }

    void Toast(string msg, Color col, float secs = 4f)
    {
        toastTxt.text = msg; toastTxt.color = col;
        toastUntil = Time.unscaledTime + secs;
    }

    // ------------------------------------------------------------------ actions
    void OnPrimary(GameEntry e)
    {
        Sfx.Tick();
        if (e.phase != Phase.Idle) return;
        St st = Status(e);
        if (st == St.NotInstalled || st == St.Update) BeginInstall(e);
        else if (st == St.Current && !e.isSelf) LaunchGame(e);
    }

    void BeginInstall(GameEntry e)
    {
        if (AnyBusy()) { Toast("Finish the current install first.", Gfx.Dim); return; }
        if (e.latest == null || string.IsNullOrEmpty(e.latest.apkUrl)) { Toast("There is no release to install yet.", Gfx.Bad); return; }
        if (!Native.CanInstall())
        {
            Toast("Allow STARFALL to install apps, then come back and tap again.", Gfx.Gold, 7f);
            Native.OpenInstallSettings();
            return;
        }
        StartCoroutine(InstallRoutine(e));
    }

    void LaunchGame(GameEntry e)
    {
        Sfx.Tick();
        StartCoroutine(LaunchRoutine(e));
    }

    IEnumerator LaunchRoutine(GameEntry e)
    {
        sky.warpRate = 3.2f; sky.warpTarget = 1f;
        Sfx.Whoosh();
        float t = 0f;
        while (t < 0.42f) { t += Time.unscaledDeltaTime; yield return null; }
        if (!Native.Launch(e.def.package))
        {
            sky.warpTarget = 0f;
            Toast("Couldn't open " + e.def.name + ". Try reinstalling it.", Gfx.Bad);
            yield break;
        }
        yield return new WaitForSecondsRealtime(1f);
        sky.warpTarget = 0f;
    }

    void RemoveGame(GameEntry e)
    {
        Sfx.Tick();
        Native.Uninstall(e.def.package);
        Toast("Confirm the uninstall of " + e.def.name + " in the Android prompt.", Gfx.Dim, 5f);
    }

    void CancelBusy(GameEntry e)
    {
        Sfx.Tick();
        e.cancel = true;
        if (e.phase == Phase.Installing)
        {
            e.phase = Phase.Idle;
            RefreshUI(e); RefreshSummary();
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
        }
    }

    string ApkDir()
    {
        string dir = Path.Combine(Application.persistentDataPath, "apks");
        Directory.CreateDirectory(dir);
        return dir;
    }

    void DeleteApks(GameEntry e, string keep)
    {
        try
        {
            foreach (string f in Directory.GetFiles(ApkDir(), e.def.id + "_*"))
                if (keep == null || f != keep) File.Delete(f);
        }
        catch (Exception) { }
    }

    void Fail(GameEntry e, string msg)
    {
        e.phase = Phase.Idle;
        if (!string.IsNullOrEmpty(msg)) Toast(msg, Gfx.Bad, 6f);
        RefreshUI(e); RefreshSummary();
        LayoutRebuilder.ForceRebuildLayoutImmediate(content);
    }

    IEnumerator InstallRoutine(GameEntry e)
    {
        var rel = e.latest;
        string file = Path.Combine(ApkDir(), e.def.id + "_" + rel.tag.Replace('/', '_') + ".apk");
        string part = file + ".part";
        e.cancel = false; e.error = null;
        DeleteApks(e, file);

        bool have = File.Exists(file) && rel.apkSize > 0 && new FileInfo(file).Length == rel.apkSize;
        if (!have)
        {
            e.phase = Phase.Downloading; e.progress = 0f; e.downloaded = 0;
            RefreshUI(e); RefreshSummary();
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            try { if (File.Exists(part)) File.Delete(part); } catch (Exception) { }

            string failMsg = null;
            using (var req = UnityWebRequest.Get(rel.apkUrl))
            {
                req.downloadHandler = new DownloadHandlerFile(part) { removeFileOnAbort = true };
                e.req = req;
                var op = req.SendWebRequest();
                while (!op.isDone)
                {
                    e.downloaded = (long)req.downloadedBytes;
                    e.progress = rel.apkSize > 0 ? Mathf.Clamp01((float)e.downloaded / rel.apkSize) : req.downloadProgress;
                    UpdateProgress(e);
                    if (e.cancel) req.Abort();
                    yield return null;
                }
                e.req = null;
                if (e.cancel) failMsg = "";
                else if (req.result != UnityWebRequest.Result.Success) failMsg = "Download failed: " + req.error;
            }
            if (failMsg != null)
            {
                try { if (File.Exists(part)) File.Delete(part); } catch (Exception) { }
                Fail(e, failMsg);
                yield break;
            }
            string moveErr = null;
            try
            {
                if (File.Exists(file)) File.Delete(file);
                File.Move(part, file);
            }
            catch (Exception ex) { moveErr = ex.Message; }
            if (moveErr != null) { Fail(e, "Couldn't save the download: " + moveErr); yield break; }
        }

        if (e.cancel) { Fail(e, ""); yield break; }

        string vn; long tm;
        Native.GetInstalled(e.def.package, out vn, out tm);
        e.preTime = tm;
        string err = Native.InstallApk(file);
        if (!string.IsNullOrEmpty(err)) { Fail(e, "Couldn't start the installer: " + err); yield break; }
        e.phase = Phase.Installing;
        e.installStart = Time.realtimeSinceStartup;
        RefreshUI(e); RefreshSummary();
    }

    void PollInstalls()
    {
        string res = Native.PollResult();
        var list = new List<GameEntry>(games);
        list.Add(self);
        foreach (var e in list)
        {
            if (e.phase != Phase.Installing) continue;
            string vn; long tm;
            bool ins = Native.GetInstalled(e.def.package, out vn, out tm);
            if (ins && tm != e.preTime) { OnInstalled(e, vn, tm); continue; }
            if (res.StartsWith("fail")) { OnInstallFailed(e, res); res = ""; continue; }
            if (Time.realtimeSinceStartup - e.installStart > 240f) Fail(e, "The install timed out. Tap the button to try again.");
        }
    }

    void OnInstalled(GameEntry e, string vn, long tm)
    {
        PlayerPrefs.SetString("inst_" + e.def.id, e.latest.tag);
        PlayerPrefs.SetString("instt_" + e.def.id, tm.ToString());
        PlayerPrefs.Save();
        e.installed = true; e.installedName = vn; e.installedTime = tm;
        e.phase = Phase.Idle;
        DeleteApks(e, null);
        Sfx.Chime();
        Toast(e.def.name + " " + e.latest.tag + " is installed.", Gfx.Good);
        RefreshUI(e); RefreshSummary();
        LayoutRebuilder.ForceRebuildLayoutImmediate(content);
    }

    void OnInstallFailed(GameEntry e, string res)
    {
        string[] p = res.Split(new[] { ':' }, 3);
        int code; int.TryParse(p.Length > 1 ? p[1] : "", out code);
        string detail = p.Length > 2 ? p[2] : "";
        string msg;
        switch (code)
        {
            case 3: msg = "Install cancelled."; break;
            case 5:
            case 7: msg = "Android refused the update: the installed copy has a different signature. Uninstall " + e.def.name + " first, then install again."; break;
            case 6: msg = "Not enough storage to install " + e.def.name + "."; break;
            default: msg = "Install failed (" + code + "). " + detail; break;
        }
        Fail(e, code == 3 ? null : msg);
        if (code == 3) Toast(msg, Gfx.Dim);
    }

    // ------------------------------------------------------------------ network
    IEnumerator Boot()
    {
        CheckAll();
        yield return LoadRegistry();
    }

    IEnumerator LoadRegistry()
    {
        string url = "https://raw.githubusercontent.com/" + Catalog.SelfRepo + "/HEAD/games.json";
        string json = null;
        using (var req = UnityWebRequest.Get(url))
        {
            req.timeout = 10;
            yield return req.SendWebRequest();
            if (req.result == UnityWebRequest.Result.Success) json = req.downloadHandler.text;
        }
        if (string.IsNullOrEmpty(json)) yield break;
        if (json == PlayerPrefs.GetString("games_json", "")) yield break;
        var defs = Catalog.Parse(json);
        if (defs == null) yield break;
        PlayerPrefs.SetString("games_json", json);
        PlayerPrefs.Save();
        ApplyGames(defs);
        CheckAll();
    }

    public void CheckAll()
    {
        RefreshInstalledAll();
        if (!self.checking) StartCoroutine(FetchLatest(self));
        foreach (var e in games) if (!e.checking) StartCoroutine(FetchLatest(e));
        foreach (var e in games) if (e.iconSprite == null) StartCoroutine(LoadIcon(e));
        RefreshAll();
    }

    static GhAsset PickAsset(GhRelease r, GameDef d)
    {
        if (r == null || r.assets == null) return null;
        foreach (var a in r.assets)
        {
            if (a == null || string.IsNullOrEmpty(a.name) || string.IsNullOrEmpty(a.browser_download_url)) continue;
            if (!a.name.EndsWith(".apk", StringComparison.OrdinalIgnoreCase)) continue;
            if (!string.IsNullOrEmpty(d.asset) && a.name.IndexOf(d.asset, StringComparison.OrdinalIgnoreCase) < 0) continue;
            return a;
        }
        return null;
    }

    IEnumerator FetchLatest(GameEntry e)
    {
        checking++;
        e.checking = true; e.error = null; e.noRelease = false;
        RefreshUI(e); RefreshSummary();

        string body = null, err = null;
        long code = 0;
        using (var req = UnityWebRequest.Get("https://api.github.com/repos/" + e.def.repo + "/releases/latest"))
        {
            req.SetRequestHeader("Accept", "application/vnd.github+json");
            req.timeout = 20;
            yield return req.SendWebRequest();
            code = req.responseCode;
            if (req.result == UnityWebRequest.Result.Success) body = req.downloadHandler.text;
            else err = req.error;
        }

        if (body != null)
        {
            try
            {
                var r = JsonUtility.FromJson<GhRelease>(body);
                var a = PickAsset(r, e.def);
                if (r != null && a != null && !string.IsNullOrEmpty(r.tag_name))
                {
                    e.latest = new ReleaseInfo { tag = r.tag_name, apkName = a.name, apkUrl = a.browser_download_url, apkSize = a.size, published = r.published_at };
                    PlayerPrefs.SetString("rel_" + e.def.id, JsonUtility.ToJson(e.latest));
                    PlayerPrefs.Save();
                }
                else e.noRelease = true;
            }
            catch (Exception) { e.error = "Unexpected answer from GitHub"; }
        }
        else if (code == 404) e.noRelease = true;
        else if (code == 403 || code == 429) e.error = "GitHub rate limit reached, try again later";
        else e.error = "Couldn't reach GitHub (" + err + ")";

        e.checking = false;
        checking--;
        lastCheck = Time.unscaledTime;
        RefreshUI(e); RefreshSummary();
        LayoutRebuilder.ForceRebuildLayoutImmediate(content);
    }

    IEnumerator LoadIcon(GameEntry e)
    {
        string dir = Path.Combine(Application.persistentDataPath, "icons");
        string cache = Path.Combine(dir, e.def.id + ".png");
        try
        {
            Directory.CreateDirectory(dir);
            if (File.Exists(cache)) SetIcon(e, File.ReadAllBytes(cache));
        }
        catch (Exception) { }

        byte[] bytes = null;
        using (var req = UnityWebRequest.Get("https://raw.githubusercontent.com/" + e.def.repo + "/HEAD/" + (string.IsNullOrEmpty(e.def.icon) ? "icon.png" : e.def.icon)))
        {
            req.timeout = 20;
            yield return req.SendWebRequest();
            if (req.result == UnityWebRequest.Result.Success) bytes = req.downloadHandler.data;
        }
        if (bytes == null || bytes.Length < 100) yield break;
        if (SetIcon(e, bytes))
        {
            try { File.WriteAllBytes(cache, bytes); } catch (Exception) { }
        }
    }

    bool SetIcon(GameEntry e, byte[] bytes)
    {
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (!tex.LoadImage(bytes)) { Destroy(tex); return false; }
        tex.wrapMode = TextureWrapMode.Clamp;
        e.iconSprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), Gfx.Mid, 100f);
        ApplyIcon(e);
        return true;
    }

    // ------------------------------------------------------------------ frame
    void Update()
    {
        if (!built) return;
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        float t = Time.unscaledTime;

        Rect sa = Screen.safeArea;
        if (Screen.width > 0 && Screen.height > 0)
        {
            safe.anchorMin = new Vector2(sa.xMin / Screen.width, sa.yMin / Screen.height);
            safe.anchorMax = new Vector2(sa.xMax / Screen.width, sa.yMax / Screen.height);
            safe.offsetMin = Vector2.zero; safe.offsetMax = Vector2.zero;
        }

        logoRt.localScale = Vector3.one * (1f + 0.05f * Mathf.Sin(t * 1.7f));
        logoSpark.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.5f) * 8f);
        if (checking > 0) refreshRt.Rotate(0f, 0f, -240f * dt);
        else refreshRt.localRotation = Quaternion.Lerp(refreshRt.localRotation, Quaternion.identity, dt * 8f);

        float target = t < toastUntil ? 1f : 0f;
        toastGroup.alpha = Mathf.MoveTowards(toastGroup.alpha, target, dt * 5f);

        PulseEntry(self, t);
        foreach (var e in games) PulseEntry(e, t);

        if (t >= nextPoll)
        {
            nextPoll = t + 0.8f;
            PollInstalls();
        }

        bool busy = AnyBusy();
        if (busy != sleepLocked)
        {
            sleepLocked = busy;
            Screen.sleepTimeout = busy ? SleepTimeout.NeverSleep : SleepTimeout.SystemSetting;
        }
    }

    void PulseEntry(GameEntry e, float t)
    {
        if (e.card == null || !e.card.gameObject.activeInHierarchy) return;
        if (e.phase == Phase.Installing && e.barFill != null)
        {
            Color c = e.accent;
            e.barFill.color = new Color(c.r, c.g, c.b, 0.45f + 0.35f * Mathf.Sin(t * 4f));
        }
        else if (e.phase == Phase.Idle && e.bPrimary != null && e.bPrimary.rt.gameObject.activeSelf && Status(e) == St.Update)
        {
            e.bPrimary.rt.localScale = Vector3.one * (1f + 0.012f * Mathf.Sin(t * 3f));
        }
        else if (e.bPrimary != null)
        {
            e.bPrimary.rt.localScale = Vector3.one;
        }
    }

    void OnApplicationFocus(bool focus)
    {
        if (!built || !focus) return;
        sky.warpTarget = 0f;
        RefreshInstalledAll();
        RefreshAll();
        if (Time.unscaledTime - lastCheck > 300f) CheckAll();
    }
}
