using System;
using UnityEngine;

// Thin wrapper over Assets/Plugins/Android/StarfallNative.java. Everything is a harmless no-op outside Android.
public static class Native
{
#if UNITY_ANDROID && !UNITY_EDITOR
    const string Cls = "com.thefallenstar.starfall.StarfallNative";

    static T Call<T>(string method, params object[] args)
    {
        try { using (var c = new AndroidJavaClass(Cls)) return c.CallStatic<T>(method, args); }
        catch (Exception e) { Debug.LogWarning("Native." + method + " failed: " + e.Message); return default(T); }
    }

    static void CallVoid(string method, params object[] args)
    {
        try { using (var c = new AndroidJavaClass(Cls)) c.CallStatic(method, args); }
        catch (Exception e) { Debug.LogWarning("Native." + method + " failed: " + e.Message); }
    }
#endif

    public static bool GetInstalled(string pkg, out string versionName, out long updateTime)
    {
        versionName = ""; updateTime = 0;
#if UNITY_ANDROID && !UNITY_EDITOR
        string s = Call<string>("getInstalled", pkg);
        if (string.IsNullOrEmpty(s)) return false;
        int i = s.IndexOf('|');
        versionName = i >= 0 ? s.Substring(0, i) : s;
        if (i >= 0) long.TryParse(s.Substring(i + 1), out updateTime);
        return true;
#else
        return false;
#endif
    }

    public static bool CanInstall()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        return Call<bool>("canInstall");
#else
        return true;
#endif
    }

    public static void OpenInstallSettings()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        CallVoid("openInstallSettings");
#endif
    }

    // "" = the system installer was started, anything else is an error message
    public static string InstallApk(string path)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        return Call<string>("installApk", path) ?? "native call failed";
#else
        return "Installing only works on Android.";
#endif
    }

    public static bool Launch(string pkg)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        return Call<bool>("launch", pkg);
#else
        return false;
#endif
    }

    public static void Uninstall(string pkg)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        CallVoid("uninstall", pkg);
#endif
    }

    public static string PollResult()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        return Call<string>("pollResult") ?? "";
#else
        return "";
#endif
    }
}
