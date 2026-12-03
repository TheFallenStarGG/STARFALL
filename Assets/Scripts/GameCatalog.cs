using System;
using System.Globalization;
using UnityEngine;

[Serializable]
public class GameDef
{
    public string id;
    public string name;
    public string tagline;
    public string repo;
    public string package;
    public string color;
    public string asset;
    public string icon;
}

[Serializable]
public class GameList { public GameDef[] games; }

[Serializable]
public class ReleaseInfo
{
    public string tag;
    public string apkName;
    public string apkUrl;
    public long apkSize;
    public string published;
}

[Serializable]
public class GhAsset { public string name; public string browser_download_url; public long size; }

[Serializable]
public class GhRelease { public string tag_name; public string published_at; public GhAsset[] assets; }

public enum Phase { Idle, Downloading, Installing }
public enum St { NoRelease, NotInstalled, Current, Update }

public class Btn
{
    public RectTransform rt;
    public UnityEngine.UI.Image bg, icon;
    public UnityEngine.UI.Text label;
    public UnityEngine.UI.Button button;
}

public class GameEntry
{
    public GameDef def;
    public bool isSelf;
    public Color accent = Color.white;

    public ReleaseInfo latest;
    public bool checking, noRelease;
    public string error;

    public bool installed;
    public string installedName = "";
    public long installedTime;

    public Phase phase;
    public float progress;
    public long downloaded;
    public bool cancel;
    public UnityEngine.Networking.UnityWebRequest req;
    public long preTime;
    public float installStart;

    public Sprite iconSprite;

    // UI
    public RectTransform card, progressRow;
    public UnityEngine.UI.Image iconImg, badgeBg, barFill;
    public GameObject fallbackArt;
    public UnityEngine.UI.Text nameTxt, tagTxt, infoTxt, badgeTxt, barTxt;
    public Btn bPrimary, bSecondary, bRemove, bCancel;
}

public static class Catalog
{
    // The launcher's own repo: its latest release is the launcher update, and games.json in it lists the games.
    public const string SelfRepo = "TheFallenStarGG/STARFALL";

    public static GameDef[] Defaults()
    {
        return new[]
        {
            new GameDef { id = "hairtrigger", name = "HAIRTRIGGER", tagline = "Fast first-person shooter for mobile.", repo = "TheFallenStarGG/HAIRTRIGGER", package = "com.fpsstart.game", color = "#FFB020" },
            new GameDef { id = "forgeline", name = "FORGELINE", tagline = "Gather, craft and automate a factory.", repo = "TheFallenStarGG/FORGELINE", package = "com.fpsstart.forgeline", color = "#4FC3F7" },
            new GameDef { id = "hollowtide", name = "HOLLOWTIDE", tagline = "Night, fog and one lantern.", repo = "TheFallenStarGG/HOLLOWTIDE", package = "com.thefallenstar.hollowtide", color = "#9B7BFF" }
        };
    }

    public static GameDef[] Parse(string json)
    {
        try
        {
            var gl = JsonUtility.FromJson<GameList>(json);
            if (gl == null || gl.games == null) return null;
            var ok = new System.Collections.Generic.List<GameDef>();
            foreach (var g in gl.games)
            {
                if (g == null || string.IsNullOrEmpty(g.id) || string.IsNullOrEmpty(g.repo) || string.IsNullOrEmpty(g.package)) continue;
                if (string.IsNullOrEmpty(g.name)) g.name = g.id.ToUpperInvariant();
                if (g.tagline == null) g.tagline = "";
                ok.Add(g);
            }
            return ok.Count > 0 ? ok.ToArray() : null;
        }
        catch (Exception) { return null; }
    }

    public static GameDef[] LoadSaved()
    {
        string j = PlayerPrefs.GetString("games_json", "");
        return j.Length == 0 ? null : Parse(j);
    }

    public static int[] ParseVersion(string s)
    {
        if (string.IsNullOrEmpty(s)) return null;
        s = s.Trim();
        if (s.Length > 0 && (s[0] == 'v' || s[0] == 'V')) s = s.Substring(1);
        int cut = s.IndexOfAny(new[] { '-', '+', ' ' });
        if (cut >= 0) s = s.Substring(0, cut);
        string[] p = s.Split('.');
        var r = new int[3];
        for (int i = 0; i < 3; i++)
        {
            if (i >= p.Length) break;
            int v;
            if (!int.TryParse(p[i], out v)) return null;
            r[i] = v;
        }
        return r;
    }

    public static int Compare(int[] a, int[] b)
    {
        for (int i = 0; i < 3; i++)
            if (a[i] != b[i]) return a[i] < b[i] ? -1 : 1;
        return 0;
    }

    public static string FormatSize(long bytes)
    {
        if (bytes <= 0) return "? MB";
        double mb = bytes / 1048576.0;
        if (mb >= 1000) return (mb / 1024.0).ToString("0.0", CultureInfo.InvariantCulture) + " GB";
        return mb.ToString(mb >= 100 ? "0" : "0.0", CultureInfo.InvariantCulture) + " MB";
    }

    public static string TimeAgo(string iso)
    {
        DateTime d;
        if (string.IsNullOrEmpty(iso) || !DateTime.TryParse(iso, CultureInfo.InvariantCulture,
                DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out d)) return "";
        TimeSpan t = DateTime.UtcNow - d;
        if (t.TotalMinutes < 60) return "just now";
        if (t.TotalHours < 24) return (int)t.TotalHours + "h ago";
        if (t.TotalDays < 30) return (int)t.TotalDays + "d ago";
        if (t.TotalDays < 365) return (int)(t.TotalDays / 30) + "mo ago";
        return (int)(t.TotalDays / 365) + "y ago";
    }

    public static Color ParseColor(string hex, Color fallback)
    {
        Color c;
        if (!string.IsNullOrEmpty(hex) && ColorUtility.TryParseHtmlString(hex, out c)) { c.a = 1f; return c; }
        return fallback;
    }
}
