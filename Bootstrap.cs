using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static class Bootstrap
{
    static bool built;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        if (built) return;
        built = true;

        Application.targetFrameRate = 60;
        QualitySettings.vSyncCount = 0;

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Gfx.Space0;
        cam.cullingMask = 0;
        camGo.AddComponent<AudioListener>();
        Sfx.Init(camGo);

        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        Canvas skyCanvas = MakeCanvas("SkyCanvas", 0);
        Canvas uiCanvas = MakeCanvas("UICanvas", 10);
        Canvas introCanvas = MakeCanvas("IntroCanvas", 20);

        var sky = Starfield.Create(skyCanvas.transform, 110);
        var app = LauncherApp.Create(uiCanvas.transform, sky);
        IntroSequence.Create(introCanvas, sky, app);
    }

    static Canvas MakeCanvas(string name, int order)
    {
        var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(ResponsiveScaler));
        var c = go.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = order;
        return c;
    }
}

// Portrait uses a 1080x1920 layout matched on width, landscape a 1920x1080 layout matched on height.
public class ResponsiveScaler : MonoBehaviour
{
    CanvasScaler cs;
    bool land;

    void Awake()
    {
        cs = GetComponent<CanvasScaler>();
        Apply(true);
    }

    void Update() { Apply(false); }

    void Apply(bool force)
    {
        bool l = Screen.width > Screen.height;
        if (!force && l == land) return;
        land = l;
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = l ? new Vector2(1920f, 1080f) : new Vector2(1080f, 1920f);
        cs.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        cs.matchWidthOrHeight = l ? 1f : 0f;
    }
}
