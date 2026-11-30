using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// Main menu: a calm, left-aligned hero with one primary action, a render of the
/// solar system as the visual, and bottom sheets for help, the marker and settings.
public class MainMenuUI : MonoBehaviour
{
    public string gameScene = "AR Solarsim";

    Canvas canvas;
    RectTransform safe;
    Sheet settingsSheet, howSheet, markerSheet;
    CanvasGroup fadeOverlay;
    readonly System.Collections.Generic.List<UIFader> entrance = new System.Collections.Generic.List<UIFader>();

    void Awake()
    {
        Time.timeScale = 1f;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        if (FindAnyObjectByType<AudioManager>() == null) new GameObject("AudioManager").AddComponent<AudioManager>();
        if (FindAnyObjectByType<GameSettings>() == null) new GameObject("GameSettings").AddComponent<GameSettings>();
        Build();
    }

    void Build()
    {
        canvas = UIKit.CreateCanvas("MenuCanvas", 10);
        canvas.transform.SetParent(transform, false);
        var root = (RectTransform)canvas.transform;

        // --- Background: black + very dim star photo + the solar system render ---
        var bg = UIKit.Img("Black", root, null, UIKit.Black);
        UIKit.Stretch(bg.rectTransform);
        var space = Resources.Load<Texture2D>("MenuArt/space");
        if (space != null)
        {
            var raw = UIKit.Rect("Stars", root).gameObject.AddComponent<RawImage>();
            raw.texture = space; raw.raycastTarget = false; raw.color = new Color(0.55f, 0.55f, 0.6f, 0.35f);
            UIKit.Stretch(raw.rectTransform);
            var fit = raw.gameObject.AddComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; fit.aspectRatio = (float)space.width / space.height;
        }
        var hero = Resources.Load<Texture2D>("MenuArt/hero");
        if (hero != null)
        {
            var heroRt = UIKit.Rect("Hero", root);
            UIKit.Place(heroRt, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(160, -20), new Vector2(1500, 1500f * hero.height / hero.width));
            var raw = heroRt.gameObject.AddComponent<RawImage>();
            raw.texture = hero; raw.raycastTarget = false;
            heroRt.gameObject.AddComponent<CanvasGroup>();
            var hf = heroRt.gameObject.AddComponent<UIFader>(); hf.hiddenOffset = new Vector2(60, 0); hf.hiddenScale = 0.94f; hf.response = 0.9f; hf.delay = 0.05f;
            hf.SetVisible(false, true);
            entrance.Add(hf);
        }
        // legibility scrim on the left so text never fights the stars
        var scrim = UIKit.Img("Scrim", root, UIKit.ScrimH, new Color(0, 0, 0, 0.8f));
        scrim.rectTransform.anchorMin = new Vector2(0, 0); scrim.rectTransform.anchorMax = new Vector2(0.6f, 1);
        scrim.rectTransform.offsetMin = scrim.rectTransform.offsetMax = Vector2.zero;

        safe = UIKit.Rect("Safe", root);
        safe.gameObject.AddComponent<SafeArea>();

        BuildHero();
        settingsSheet = BuildSettings();
        howSheet = BuildHowTo();
        markerSheet = BuildMarker();

        var fo = UIKit.Img("Fade", root, null, Color.black, false);
        UIKit.Stretch(fo.rectTransform);
        fadeOverlay = fo.gameObject.AddComponent<CanvasGroup>();
        fadeOverlay.alpha = 1f; fadeOverlay.blocksRaycasts = false;
        StartCoroutine(Intro());
    }

    UIFader Enter(RectTransform rt, float delay)
    {
        rt.gameObject.AddComponent<CanvasGroup>();
        var f = rt.gameObject.AddComponent<UIFader>();
        f.hiddenOffset = new Vector2(0, -24); f.hiddenScale = 0.98f; f.delay = delay; f.response = 0.55f;
        f.SetVisible(false, true);
        entrance.Add(f);
        return f;
    }

    void BuildHero()
    {
        var col = UIKit.Rect("Column", safe);
        UIKit.Place(col, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(140, 50), new Vector2(1000, 720));

        var title = UIKit.Text("Title", col, "Solar\nExplorer", UIKit.Type.Display, UIKit.Label);
        title.lineSpacing = -14;
        UIKit.Place(title.rectTransform, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(1000, 290));
        Enter(title.rectTransform, 0.10f);

        var sub = UIKit.Text("Subtitle", col, "Watch the planets orbit in your room, then tap one to fly in and learn more.", UIKit.Type.Title3, UIKit.Label2, TextAlignmentOptions.TopLeft, UIKit.Weight.Regular);
        sub.lineSpacing = 8;
        UIKit.Place(sub.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -318), new Vector2(1000, 200));
        Enter(sub.rectTransform, 0.14f);

        var row = UIKit.Rect("Actions", col);
        UIKit.Place(row, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -578), new Vector2(1000, 136));
        var ar = UIKit.Button("StartAR", row, "Start AR", UIKit.Icon.Camera, UIKit.Style.Filled, 136, 0, UIKit.Type.Headline);
        UIKit.Place(ar.rt, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, ar.rt.sizeDelta);
        UIKit.Click(ar.button, () => StartGame(0));
        var free = UIKit.Button("Explore3D", row, "Explore in 3D", UIKit.Icon.Cube, UIKit.Style.Gray, 136, 0, UIKit.Type.Headline);
        UIKit.Place(free.rt, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(ar.rt.sizeDelta.x + 32, 0), free.rt.sizeDelta);
        UIKit.Click(free.button, () => StartGame(1));
        Enter(row, 0.18f);

        // Secondary links (borderless)
        var links = UIKit.Rect("Links", safe);
        UIKit.Place(links, new Vector2(0, 0), new Vector2(0, 0), new Vector2(104, 40), new Vector2(1400, 110));
        float x = 0;
        foreach (var item in new[] { "How It Works", "Get the Marker", "Settings" })
        {
            var b = UIKit.Button(item, links, item, null, UIKit.Style.Plain, 110, 0, UIKit.Type.Body);
            UIKit.Place(b.rt, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(x, 0), b.rt.sizeDelta);
            x += b.rt.sizeDelta.x + 8;
            string it = item;
            UIKit.Click(b.button, () =>
            {
                if (it == "How It Works") howSheet.Show(true);
                else if (it == "Get the Marker") markerSheet.Show(true);
                else settingsSheet.Show(true);
            });
        }
        Enter(links, 0.24f);
    }

    IEnumerator Intro()
    {
        float t = 0;
        while (t < 0.35f) { t += Time.unscaledDeltaTime; fadeOverlay.alpha = 1f - EaseOut(t / 0.35f); yield return null; }
        fadeOverlay.alpha = 0;
        foreach (var f in entrance) f.SetVisible(true);
    }

    static float EaseOut(float x) { x = Mathf.Clamp01(x); return 1f - Mathf.Pow(1f - x, 3f); }

    // ---------- Sheets ----------
    Sheet BuildSettings()
    {
        var s = Sheet.Create(canvas.transform, "Settings", 1240, 760);
        RectTransform[] rows;
        ListGroup.Create(s.body, Vector2.zero, 1112, 132, 4, out rows);
        var am = AudioManager.Instance;
        SliderRow(rows[0], "Master Volume", am ? am.MasterVolume : 1f, v => { if (AudioManager.Instance) AudioManager.Instance.SetMasterVolume(v); });
        SliderRow(rows[1], "Music", am ? am.MusicVolume : 0.8f, v => { if (AudioManager.Instance) AudioManager.Instance.SetMusicVolume(v); });
        SliderRow(rows[2], "Sound Effects", am ? am.SFXVolume : 1f, v => { if (AudioManager.Instance) AudioManager.Instance.SetSFXVolume(v); });

        var gl = UIKit.Text("Label", rows[3], "Graphics", UIKit.Type.Body, UIKit.Label, TextAlignmentOptions.MidlineLeft);
        UIKit.Stretch(gl.rectTransform, 44, 0, 0, 0);
        int[] levels = { 1, 3, 5 };
        var seg = SegmentedControl.Create("Quality", rows[3], new[] { "Low", "Medium", "High" }, 190, 88);
        UIKit.Place((RectTransform)seg.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-28, 0), ((RectTransform)seg.transform).sizeDelta);
        int q = QualitySettings.GetQualityLevel(), best = 0;
        for (int i = 0; i < 3; i++) if (Mathf.Abs(levels[i] - q) < Mathf.Abs(levels[best] - q)) best = i;
        seg.SetInstant(best);
        seg.Changed += i =>
        {
            int lvl = Mathf.Min(levels[i], QualitySettings.names.Length - 1);
            if (GameSettings.Instance != null) GameSettings.Instance.SetQuality(lvl); else QualitySettings.SetQualityLevel(lvl, true);
        };
        return s;
    }

    public static void SliderRow(RectTransform row, string label, float value, System.Action<float> onChange)
    {
        var l = UIKit.Text("Label", row, label, UIKit.Type.Body, UIKit.Label, TextAlignmentOptions.MidlineLeft);
        UIKit.Stretch(l.rectTransform, 44, 0, 0, 0);
        var s = UIKit.Slider("Slider", row, 0, 1, value, 560);
        UIKit.Place((RectTransform)s.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-36, 0), new Vector2(560, 90));
        s.onValueChanged.AddListener(v => onChange(v));
    }

    Sheet BuildHowTo()
    {
        var s = Sheet.Create(canvas.transform, "How It Works", 1400, 920);
        var steps = new[]
        {
            new { icon = UIKit.Icon.Image, title = "Get the marker", text = "Open the Solar Tracker image on a computer or a second phone, or print it. Your phone can’t scan its own screen." },
            new { icon = UIKit.Icon.Scan,  title = "Scan it",        text = "Tap Start AR and hold your phone 30–60 cm from the marker. The solar system appears on top of it." },
            new { icon = UIKit.Icon.Orbit, title = "Explore",        text = "Drag to rotate and pinch to zoom. Tap a planet to fly in and read about it. No marker? Use Explore in 3D." },
        };
        RectTransform[] rows;
        ListGroup.Create(s.body, Vector2.zero, 1272, 232, steps.Length, out rows);
        for (int i = 0; i < steps.Length; i++)
        {
            var ic = UIKit.Img("Icon", rows[i], UIKit.IconSprite(steps[i].icon), UIKit.Accent);
            UIKit.Place(ic.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(44, -36), new Vector2(72, 72));
            var t = UIKit.Text("Title", rows[i], steps[i].title, UIKit.Type.Headline, UIKit.Label);
            UIKit.Place(t.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(156, -36), new Vector2(1060, 60));
            var d = UIKit.Text("Text", rows[i], steps[i].text, UIKit.Type.Subheadline, UIKit.Label2);
            UIKit.Place(d.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(156, -94), new Vector2(1060, 130));
        }
        return s;
    }

    Sheet BuildMarker()
    {
        var s = Sheet.Create(canvas.transform, "Solar Tracker Marker", 1500, 820);
        MarkerContent(s.body);
        return s;
    }

    public static void MarkerContent(RectTransform body)
    {
        var frame = UIKit.Surface("Frame", body, UIKit.RLg, Color.white, false);
        UIKit.Place(frame.rectTransform, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(800, 410));
        var tex = Resources.Load<Texture2D>("solartracker");
        if (tex != null)
        {
            var raw = UIKit.Rect("Img", frame.transform).gameObject.AddComponent<RawImage>();
            raw.texture = tex; raw.raycastTarget = false;
            UIKit.Stretch(raw.rectTransform, 18, 18, 18, 18);
            var fit = raw.gameObject.AddComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent; fit.aspectRatio = (float)tex.width / tex.height;
        }
        var h = UIKit.Text("Heading", body, "Use another screen", UIKit.Type.Headline, UIKit.Label);
        h.textWrappingMode = TextWrappingModes.NoWrap;
        UIKit.Place(h.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(856, 0), new Vector2(520, 60));
        var info = UIKit.Text("Info", body,
            "Your phone can’t scan its own screen. Open this image on a computer or a second phone, or print it at A5 size or larger.\n\nKeep it flat and well lit, then hold your phone 30–60 cm away.",
            UIKit.Type.Subheadline, UIKit.Label2);
        UIKit.Place(info.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(856, -72), new Vector2(520, 400));
    }

    // ---------- Actions ----------
    void StartGame(int mode)
    {
        PlayerPrefs.SetInt("SimulationMode", mode);
        PlayerPrefs.Save();
        StartCoroutine(LoadGame());
    }

    IEnumerator LoadGame()
    {
        fadeOverlay.blocksRaycasts = true;
        float t = 0;
        while (t < 0.3f) { t += Time.unscaledDeltaTime; fadeOverlay.alpha = EaseOut(t / 0.3f); yield return null; }
        fadeOverlay.alpha = 1;
        SceneManager.LoadScene(gameScene);
    }

    void Update()
    {
        var kb = UnityEngine.InputSystem.Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame)
        {
            if (settingsSheet.IsVisible) settingsSheet.Show(false);
            else if (howSheet.IsVisible) howSheet.Show(false);
            else if (markerSheet.IsVisible) markerSheet.Show(false);
            else Application.Quit(); // Android back on the home screen leaves the app
        }
    }
}
