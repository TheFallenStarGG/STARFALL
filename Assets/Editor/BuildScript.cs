using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BuildScript
{
    const string ScenePath = "Assets/Scenes/Main.unity";

    public static void BuildAndroid()
    {
        try
        {
            PrepareScene();
            ConfigurePlayer();
            ApplyIcon();
            ApplySigning();

            string outDir = GetArg("-customBuildPath") ?? "build/Android";
            string outName = GetArg("-customBuildName") ?? "game";
            if (outDir.EndsWith(".apk", StringComparison.OrdinalIgnoreCase))
            {
                outName = Path.GetFileNameWithoutExtension(outDir);
                outDir = Path.GetDirectoryName(outDir);
            }
            Directory.CreateDirectory(outDir);
            string apk = Path.Combine(outDir, outName + ".apk");

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = apk,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                Debug.LogError("BUILD FAILED: " + report.summary.result + " (" + report.summary.totalErrors + " errors)");
                EditorApplication.Exit(1);
                return;
            }
            Debug.Log("BUILD OK: " + apk);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            EditorApplication.Exit(1);
        }
    }

    static string GetArg(string name)
    {
        var args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
            if (args[i] == name) return args[i + 1];
        return null;
    }

    static string ProjectRoot()
    {
        return Directory.GetParent(Application.dataPath).FullName;
    }

    static void PrepareScene()
    {
        Directory.CreateDirectory("Assets/Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    // version.txt (0.1.0) becomes the app's version name, so the launcher can compare it with release tags.
    // The version code is derived from it (0.1.7 -> 107) so every build counts as newer for Android.
    static void ReadVersion(out string name, out int code)
    {
        name = "0.1.0"; code = 1;
        try
        {
            string path = Path.Combine(ProjectRoot(), "version.txt");
            if (File.Exists(path))
            {
                string v = File.ReadAllText(path).Trim();
                if (v.StartsWith("v") || v.StartsWith("V")) v = v.Substring(1);
                string[] p = v.Split('.');
                if (p.Length == 3)
                {
                    int a = int.Parse(p[0]), b = int.Parse(p[1]), c = int.Parse(p[2]);
                    name = a + "." + b + "." + c;
                    code = Mathf.Max(1, a * 10000 + b * 100 + c);
                }
            }
        }
        catch (Exception e) { Debug.LogWarning("VERSION: could not read version.txt (" + e.Message + "), using 0.1.0."); }
    }

    static void ConfigurePlayer()
    {
        string verName; int verCode;
        ReadVersion(out verName, out verCode);

        PlayerSettings.companyName = "TheFallenStar";
        PlayerSettings.productName = "STARFALL";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.thefallenstar.starfall");
        PlayerSettings.bundleVersion = verName;
        PlayerSettings.Android.bundleVersionCode = verCode;
        Debug.Log("VERSION: " + verName + " (code " + verCode + ")");

        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
        PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Low);
        PlayerSettings.stripEngineCode = false;
        PlayerSettings.Android.forceInternetPermission = true;

        // UI app: gamma keeps the procedural sprites and alpha blending looking the way they were drawn
        PlayerSettings.colorSpace = ColorSpace.Gamma;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = true;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;

        EditorUserBuildSettings.buildAppBundle = false;
        EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
    }

    // Upload a square PNG named icon.png to the repo root and it becomes the app icon.
    // Without one, a golden four-point star on deep indigo is generated.
    static void ApplyIcon()
    {
        try
        {
            string source = null;
            foreach (var f in Directory.GetFiles(".", "*.png", SearchOption.TopDirectoryOnly))
            {
                if (string.Equals(Path.GetFileName(f), "icon.png", StringComparison.OrdinalIgnoreCase)) { source = f; break; }
            }

            const string dir = "Assets/AppIcon";
            const string dest = dir + "/icon.png";
            Directory.CreateDirectory(dir);
            if (source != null)
            {
                File.Copy(source, dest, true);
                Debug.Log("ICON: using " + source);
            }
            else
            {
                File.WriteAllBytes(dest, MakeDefaultIcon(512));
                Debug.Log("ICON: no icon.png in the repo root, generated the default star icon.");
            }
            AssetDatabase.ImportAsset(dest, ImportAssetOptions.ForceUpdate);

            var imp = AssetImporter.GetAtPath(dest) as TextureImporter;
            if (imp == null)
            {
                Debug.LogWarning("ICON: could not import " + dest + ", using Unity's default icon.");
                return;
            }
            imp.textureType = TextureImporterType.Default;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.isReadable = true;
            imp.maxTextureSize = 2048;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();

            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(dest);
            if (tex == null)
            {
                Debug.LogWarning("ICON: could not load " + dest + ", using Unity's default icon.");
                return;
            }
            if (tex.width != tex.height)
                Debug.LogWarning("ICON: icon.png is " + tex.width + "x" + tex.height + ", it should be square or it will be stretched.");

            int[] sizes = PlayerSettings.GetIconSizes(NamedBuildTarget.Android, IconKind.Application);
            var icons = new Texture2D[sizes.Length];
            for (int i = 0; i < icons.Length; i++) icons[i] = tex;
            PlayerSettings.SetIcons(NamedBuildTarget.Android, icons, IconKind.Application);
            Debug.Log("ICON: applied to " + icons.Length + " Android icon sizes.");
        }
        catch (Exception e)
        {
            Debug.LogWarning("ICON: failed (" + e.Message + "), using Unity's default icon.");
        }
    }

    static byte[] MakeDefaultIcon(int size)
    {
        var px = new Color32[size * size];
        Color gold = new Color(1f, 0.80f, 0.36f, 1f);
        Color inner = new Color(0.13f, 0.09f, 0.32f, 1f);
        Color outer = new Color(0.012f, 0.016f, 0.06f, 1f);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size * 2f - 1f;
                float v = (y + 0.5f) / size * 2f - 1f;
                float d = Mathf.Sqrt(u * u + v * v);
                Color c = Color.Lerp(inner, outer, Mathf.Clamp01(d * 0.95f));
                float glow = Mathf.Pow(Mathf.Clamp01(1f - d / 0.8f), 2.4f) * 0.45f;
                c = Color.Lerp(c, gold, glow);
                float su = u / 0.66f, sv = v / 0.66f;
                float star = Mathf.Clamp01((1f - (Mathf.Sqrt(Mathf.Abs(su)) + Mathf.Sqrt(Mathf.Abs(sv)))) * 3f);
                float core = Mathf.Pow(Mathf.Clamp01(1f - d / 0.26f), 2f);
                float m = Mathf.Clamp01(Mathf.Max(star, core));
                c = Color.Lerp(c, Color.Lerp(gold, Color.white, core), m);
                c.a = 1f;
                px[y * size + x] = c;
            }
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.SetPixels32(px);
        tex.Apply();
        byte[] png = tex.EncodeToPNG();
        UnityEngine.Object.DestroyImmediate(tex);
        return png;
    }

    static void ApplySigning()
    {
        string root = ProjectRoot();
        string keystore = Path.Combine(root, "signing", "starfall.keystore");
        string passFile = Path.Combine(root, "signing", "keystore-pass.txt");

        if (!File.Exists(keystore))
        {
            Debug.LogWarning("SIGNING: signing/starfall.keystore not found, so this APK is signed with a temporary debug key and the next update will need an uninstall first.");
            return;
        }
        if (!File.Exists(passFile))
            throw new Exception("SIGNING: keystore found but signing/keystore-pass.txt is missing. The 'Prepare signing' workflow step must run before the build.");

        string pass = File.ReadAllText(passFile).Trim();
        if (pass.Length == 0)
            throw new Exception("SIGNING: signing/keystore-pass.txt is empty. Check the ANDROID_KEYSTORE_PASSWORD secret.");

        PlayerSettings.Android.useCustomKeystore = true;
        PlayerSettings.Android.keystoreName = keystore;
        PlayerSettings.Android.keystorePass = pass;
        PlayerSettings.Android.keyaliasName = "starfall";
        PlayerSettings.Android.keyaliasPass = pass;
        Debug.Log("SIGNING: using " + keystore + " (alias starfall).");
    }
}
