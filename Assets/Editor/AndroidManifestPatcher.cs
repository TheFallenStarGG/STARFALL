#if UNITY_ANDROID
using System.IO;
using System.Xml;
using UnityEditor.Android;
using UnityEngine;

// Adds the permissions the launcher needs (install APKs, see other apps, uninstall) to the exported Android project.
public class AndroidManifestPatcher : IPostGenerateGradleAndroidProject
{
    public int callbackOrder { get { return 0; } }

    static readonly string[] Permissions =
    {
        "android.permission.INTERNET",
        "android.permission.REQUEST_INSTALL_PACKAGES",
        "android.permission.REQUEST_DELETE_PACKAGES",
        "android.permission.QUERY_ALL_PACKAGES"
    };

    public void OnPostGenerateGradleAndroidProject(string path)
    {
        string[] candidates =
        {
            Path.Combine(path, "src/main/AndroidManifest.xml"),
            Path.Combine(path, "unityLibrary/src/main/AndroidManifest.xml"),
            Path.Combine(path, "../launcher/src/main/AndroidManifest.xml")
        };

        int patched = 0;
        foreach (string manifest in candidates)
        {
            if (!File.Exists(manifest)) continue;
            Patch(manifest);
            patched++;
        }
        if (patched == 0)
            Debug.LogError("MANIFEST: no AndroidManifest.xml found under " + path + ", installs will not work.");
    }

    static void Patch(string manifestPath)
    {
        const string ns = "http://schemas.android.com/apk/res/android";
        var doc = new XmlDocument();
        doc.Load(manifestPath);
        XmlElement root = doc.DocumentElement;

        foreach (string perm in Permissions)
        {
            bool has = false;
            foreach (XmlNode n in root.SelectNodes("uses-permission"))
            {
                XmlAttribute a = n.Attributes["name", ns];
                if (a != null && a.Value == perm) { has = true; break; }
            }
            if (has) continue;
            XmlElement el = doc.CreateElement("uses-permission");
            XmlAttribute at = doc.CreateAttribute("android", "name", ns);
            at.Value = perm;
            el.Attributes.Append(at);
            root.AppendChild(el);
        }
        doc.Save(manifestPath);
        Debug.Log("MANIFEST: permissions added to " + manifestPath);
    }
}
#endif
