using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// Main menu, built entirely in code (see UIKit for the visual language).
public class MainMenuUI : MonoBehaviour
{
    public string gameScene = "AR Solarsim";

    Canvas canvas;
    RectTransform safe;
    UIFader mainGroup, settingsSheet, howSheet, markerSheet;
    CanvasGroup fadeOverlay;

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

        // --- Background ---
        var bgFill = UIKit.Img("BgFill", root, null, UIKit.Bg);
        UIKit.Stretch(bgFill.rectTransform);
        var space = Resources.Load<Texture2D>("MenuArt/space");
        if (space != null)
        {
            var raw = UIKit.Rect("Space", root).gameObject.AddComponent<RawImage>();
            raw.texture = space; raw.raycastTarget = false; raw.color = new Color(1, 1, 1, 0.85f);
            UIKit.Stretch(raw.rectTransform, -80, -80, -60, -60);
            raw.gameObject.AddComponent<UIDrift>();
        }
        var glowL = UIKit.Img("NebulaA", root, UIKit.Glow, new Color(UIKit.Accent2.r, UIKit.Accent2.g, UIKit.Accent2.b, 0.28f));
        UIKit.Place(glowL.rectTransform, new Vector2(0.2f, 0.55f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1400, 1100));
        var glowR = UIKit.Img("NebulaB", root, UIKit.Glow, new Color(UIKit.Accent.r, UIKit.Accent.g, UIKit.Accent.b, 0.18f));
        UIKit.Place(glowR.rectTransform, new Vector2(0.85f, 0.35f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1200, 1000));
        var vig = UIKit.Img("Vignette", root, UIKit.Vignette, new Color(0, 0, 0, 0.85f));
        UIKit.Stretch(vig.rectTransform);

        safe = UIKit.Rect("Safe", root);
        safe.gameObject.AddComponent<SafeArea>();

        BuildMain();
        settingsSheet = BuildSettings();
        howSheet = BuildHowTo();
        markerSheet = BuildMarker();

        // Fade overlay used for scene transitions
        var fo = UIKit.Img("Fade", root, null, Color.black, false);
        UIKit.Stretch(fo.rectTransform);
        fadeOverlay = fo.gameObject.AddComponent<CanvasGroup>();
        fadeOverlay.alpha = 1f; fadeOverlay.blocksRaycasts = false;
        StartCoroutine(FadeTo(0f, 0.6f));
    }

    void BuildMain()
    {
        var group = UIKit.Rect("Main", safe);
        UIKit.Stretch(group);
        group.gameObject.AddComponent<CanvasGroup>();
        mainGroup = group.gameObject.AddComponent<UIFader>();
        mainGroup.hiddenOffset = new Vector2(-60, 0);

        // --- Left: brand block ---
        var brand = UIKit.Rect("Brand", group);
        UIKit.Place(brand, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(110, 30), new Vector2(860, 640));

        var logoGlow = UIKit.Img("LogoGlow", brand, UIKit.Glow, new Color(UIKit.Warm.r, UIKit.Warm.g, UIKit.Warm.b, 0.35f));
        UIKit.Place(logoGlow.rectTransform, new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(110, -110), new Vector2(380, 380));
        logoGlow.gameObject.AddComponent<UIPulse>().speed = 1.2f;
        var sun = Resources.Load<Sprite>("PlanetArt/sun");
        var logo = UIKit.Img("Sun", brand, sun != null ? sun : UIKit.Circle, sun != null ? Color.white : UIKit.Warm);
        logo.preserveAspect = true;
        UIKit.Place(logo.rectTransform, new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(110, -110), new Vector2(190, 190));
        logo.gameObject.AddComponent<Spin>().degPerSec = 6f;

        var kicker = UIKit.Label("Kicker", brand, "AUGMENTED REALITY  ·  SPACE EXPLORER", 24, UIKit.Accent);
        kicker.characterSpacing = 6; kicker.fontStyle = FontStyles.Bold;
        UIKit.Place(kicker.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -250), new Vector2(860, 40));

        var title = UIKit.Label("Title", brand, "SOLAR\nEXPLORER", 132, UIKit.Text, true);
        title.lineSpacing = -12; title.characterSpacing = 8;
        title.textWrappingMode = TextWrappingModes.NoWrap;
        title.enableVertexGradient = true;
        title.colorGradient = new VertexGradient(Color.white, Color.white, new Color(0.62f, 0.82f, 1f), new Color(0.75f, 0.68f, 1f));
        UIKit.Place(title.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(-4, -290), new Vector2(860, 330));

        var sub = UIKit.Label("Subtitle", brand, "Bring the whole solar system into your room. Tap any planet to fly in close and learn its secrets.", 30, UIKit.TextDim);
        sub.lineSpacing = 8;
        UIKit.Place(sub.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -630), new Vector2(760, 110));

        // --- Right: mode cards ---
        var cards = UIKit.Rect("Cards", group);
        UIKit.Place(cards, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-110, 40), new Vector2(720, 560));

        ModeCard(cards, "AR MODE", "Place the solar system on the Solar Tracker marker", UIKit.Icon.Camera, UIKit.Accent, new Vector2(0, 0), () => StartGame(0));
        ModeCard(cards, "3D EXPLORER", "Explore freely in 3D — no marker needed", UIKit.Icon.Orbit, UIKit.Accent2, new Vector2(0, -290), () => StartGame(1));

        // --- Bottom row ---
        var row = UIKit.Rect("BottomRow", group);
        UIKit.Place(row, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-110, 60), new Vector2(720, 90));
        var hl = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        hl.spacing = 16; hl.childAlignment = TextAnchor.MiddleRight; hl.childControlWidth = false; hl.childControlHeight = false; hl.childForceExpandWidth = false;

        var how = UIKit.Button("HowBtn", row, "How to play", UIKit.Icon.Help, new Vector2(250, 84), null, 26);
        UIKit.Click(how.button, () => Show(howSheet));
        var marker = UIKit.Button("MarkerBtn", row, "Marker", UIKit.Icon.Image, new Vector2(200, 84), null, 26);
        UIKit.Click(marker.button, () => Show(markerSheet));
        var settings = UIKit.Button("SettingsBtn", row, null, UIKit.Icon.Gear, new Vector2(84, 84));
        UIKit.Click(settings.button, () => Show(settingsSheet));
        var quit = UIKit.Button("QuitBtn", row, null, UIKit.Icon.Power, new Vector2(84, 84));
        quit.icon.color = UIKit.Danger;
        UIKit.Click(quit.button, Quit);

        var foot = UIKit.Label("Footer", group, "v" + Application.version + "  ·  Vuforia Engine", 20, UIKit.TextFaint);
        UIKit.Place(foot.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(110, 40), new Vector2(600, 30));

        mainGroup.SetVisible(true, true);
    }

    void ModeCard(Transform parent, string title, string desc, UIKit.Icon icon, Color accent, Vector2 pos, System.Action onClick)
    {
        var card = UIKit.Panel(title, parent, 36, new Color(0.08f, 0.11f, 0.22f, 0.82f));
        UIKit.Place(card.rectTransform, new Vector2(0, 1), new Vector2(0, 1), pos, new Vector2(720, 260));
        var btn = card.gameObject.AddComponent<Button>(); btn.transition = Selectable.Transition.None;
        card.gameObject.AddComponent<PressFeedback>();
        UIKit.Click(btn, onClick, true);

        var glow = UIKit.Img("Glow", card.transform, UIKit.Glow, new Color(accent.r, accent.g, accent.b, 0.35f));
        UIKit.Place(glow.rectTransform, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(130, 0), new Vector2(360, 360));
        var disc = UIKit.Img("Disc", card.transform, UIKit.Circle, new Color(accent.r, accent.g, accent.b, 0.18f));
        UIKit.Place(disc.rectTransform, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(130, 0), new Vector2(150, 150));
        var ring = UIKit.Img("Ring", card.transform, UIKit.RoundedStroke(75, 3), new Color(accent.r, accent.g, accent.b, 0.8f));
        UIKit.Place(ring.rectTransform, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(130, 0), new Vector2(150, 150));
        var ic = UIKit.Img("Icon", card.transform, UIKit.IconSprite(icon), accent);
        UIKit.Place(ic.rectTransform, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(130, 0), new Vector2(84, 84));

        var t = UIKit.Label("Title", card.transform, title, 54, UIKit.Text, true);
        UIKit.Place(t.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0), new Vector2(250, 4), new Vector2(380, 70));
        var d = UIKit.Label("Desc", card.transform, desc, 26, UIKit.TextDim);
        UIKit.Place(d.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 1), new Vector2(250, -6), new Vector2(380, 90));

        var go = UIKit.Img("Go", card.transform, UIKit.Circle, accent);
        UIKit.Place(go.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-34, 0), new Vector2(64, 64));
        var arrow = UIKit.Img("Arrow", go.transform, UIKit.IconSprite(UIKit.Icon.ChevronRight), UIKit.Bg);
        UIKit.Stretch(arrow.rectTransform, 10, 10, 10, 10);
    }

    // ---------- Sheets ----------
    UIFader Sheet(string name, string title, Vector2 size, out RectTransform body)
    {
        var dim = UIKit.Img(name, (RectTransform)canvas.transform, null, new Color(0.01f, 0.02f, 0.06f, 0.72f), true);
        UIKit.Stretch(dim.rectTransform);
        dim.gameObject.AddComponent<CanvasGroup>();
        var fader = dim.gameObject.AddComponent<UIFader>();
        fader.hiddenOffset = Vector2.zero;

        var card = UIKit.Panel("Card", dim.transform, 40, new Color(0.07f, 0.10f, 0.20f, 0.96f));
        UIKit.Place(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
        card.gameObject.AddComponent<CanvasGroup>();
        var cf = card.gameObject.AddComponent<UIFader>(); cf.hiddenOffset = new Vector2(0, -50);

        var t = UIKit.Label("Title", card.transform, title, 56, UIKit.Text, true);
        UIKit.Place(t.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(56, -40), new Vector2(size.x - 200, 80));
        var close = UIKit.Button("Close", card.transform, null, UIKit.Icon.Close, new Vector2(84, 84));
        UIKit.Place(close.bg.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-36, -36), new Vector2(84, 84));
        UIKit.Click(close.button, () => Hide(fader));

        body = UIKit.Rect("Body", card.transform);
        UIKit.Stretch(body, 56, 56, 140, 50);
        fader.SetVisible(false, true);
        cf.SetVisible(true, true);
        return fader;
    }

    UIFader BuildSettings()
    {
        RectTransform body;
        var f = Sheet("Settings", "SETTINGS", new Vector2(1000, 720), out body);
        var am = AudioManager.Instance;
        SettingRow(body, "Master volume", 0, am != null ? am.MasterVolume : 1f, v => { if (AudioManager.Instance) AudioManager.Instance.SetMasterVolume(v); });
        SettingRow(body, "Music", 1, am != null ? am.MusicVolume : 0.8f, v => { if (AudioManager.Instance) AudioManager.Instance.SetMusicVolume(v); });
        SettingRow(body, "Sound effects", 2, am != null ? am.SFXVolume : 1f, v => { if (AudioManager.Instance) AudioManager.Instance.SetSFXVolume(v); });

        var ql = UIKit.Label("QualityLabel", body, "Graphics", 32, UIKit.Text);
        UIKit.Place(ql.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -3 * 120 - 20), new Vector2(300, 60));
        var seg = UIKit.Rect("Quality", body);
        UIKit.Place(seg, new Vector2(1, 1), new Vector2(1, 1), new Vector2(0, -3 * 120 - 10), new Vector2(560, 80));
        var hl = seg.gameObject.AddComponent<HorizontalLayoutGroup>(); hl.spacing = 12; hl.childControlWidth = true; hl.childForceExpandWidth = true; hl.childControlHeight = true;
        string[] names = { "Low", "Medium", "High" };
        int[] levels = { 1, 3, 5 };
        var btns = new UIKit.ButtonRefs[3];
        System.Action refresh = () =>
        {
            int q = QualitySettings.GetQualityLevel();
            int best = 0; for (int i = 0; i < 3; i++) if (Mathf.Abs(levels[i] - q) < Mathf.Abs(levels[best] - q)) best = i;
            for (int i = 0; i < 3; i++) { btns[i].bg.color = i == best ? UIKit.Accent : UIKit.GlassHi; btns[i].label.color = i == best ? UIKit.Bg : UIKit.Text; }
        };
        for (int i = 0; i < 3; i++)
        {
            int idx = i;
            btns[i] = UIKit.Button(names[i], seg, names[i], null, new Vector2(170, 80), null, 28);
            UIKit.Click(btns[i].button, () =>
            {
                int lvl = Mathf.Min(levels[idx], QualitySettings.names.Length - 1);
                if (GameSettings.Instance != null) GameSettings.Instance.SetQuality(lvl); else QualitySettings.SetQualityLevel(lvl, true);
                refresh();
            });
        }
        refresh();
        return f;
    }

    void SettingRow(RectTransform body, string label, int row, float value, System.Action<float> onChange)
    {
        float y = -row * 120;
        var l = UIKit.Label(label, body, label, 32, UIKit.Text);
        UIKit.Place(l.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, y - 20), new Vector2(300, 60));
        var s = UIKit.Slider(label + "Slider", body, 0, 1, value, new Vector2(460, 60));
        UIKit.Place((RectTransform)s.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-110, y - 20), new Vector2(450, 60));
        var val = UIKit.Label("Val", body, Mathf.RoundToInt(value * 100) + "%", 28, UIKit.TextDim, false, TextAlignmentOptions.Right);
        UIKit.Place(val.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(0, y - 20), new Vector2(100, 60));
        s.onValueChanged.AddListener(v => { onChange(v); val.text = Mathf.RoundToInt(v * 100) + "%"; });
    }

    UIFader BuildHowTo()
    {
        RectTransform body;
        var f = Sheet("HowTo", "HOW TO PLAY", new Vector2(1500, 780), out body);
        var row = UIKit.Rect("Steps", body);
        UIKit.Stretch(row, 0, 0, 0, 0);
        var hl = row.gameObject.AddComponent<HorizontalLayoutGroup>(); hl.spacing = 30; hl.childControlWidth = true; hl.childForceExpandWidth = true; hl.childControlHeight = true; hl.childForceExpandHeight = true;
        Step(row, UIKit.Icon.Image, "1  ·  Get the marker", "Tap \"Marker\" on the menu. Open that image on a computer or second phone, or print it.", UIKit.Accent);
        Step(row, UIKit.Icon.Scan, "2  ·  Scan it", "Choose AR Mode and point your camera at the marker from 30–60 cm away. The planets appear on top of it.", UIKit.Accent2);
        Step(row, UIKit.Icon.Orbit, "3  ·  Explore", "Drag to rotate, pinch to zoom. Tap any planet to fly in and read its facts. No marker? Use 3D Explorer.", UIKit.Warm);
        return f;
    }

    void Step(Transform parent, UIKit.Icon icon, string title, string text, Color accent)
    {
        var card = UIKit.Panel(title, parent, 30, new Color(1, 1, 1, 0.04f));
        var disc = UIKit.Img("Disc", card.transform, UIKit.Circle, new Color(accent.r, accent.g, accent.b, 0.18f));
        UIKit.Place(disc.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(150, 150));
        var ic = UIKit.Img("Icon", disc.transform, UIKit.IconSprite(icon), accent);
        UIKit.Stretch(ic.rectTransform, 34, 34, 34, 34);
        var t = UIKit.Label("Title", card.transform, title, 34, UIKit.Text, false, TextAlignmentOptions.Center);
        t.fontStyle = FontStyles.Bold;
        UIKit.Place(t.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -215), new Vector2(400, 50));
        var d = UIKit.Label("Text", card.transform, text, 27, UIKit.TextDim, false, TextAlignmentOptions.Top);
        d.lineSpacing = 6;
        UIKit.Stretch(d.rectTransform, 34, 34, 280, 30);
        d.alignment = TextAlignmentOptions.Center;
    }

    UIFader BuildMarker()
    {
        RectTransform body;
        var f = Sheet("Marker", "SOLAR TRACKER MARKER", new Vector2(1500, 860), out body);
        var tex = Resources.Load<Texture2D>("solartracker");
        var frame = UIKit.Panel("Frame", body, 24, Color.white, false);
        UIKit.Place(frame.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(820, 420));
        if (tex != null)
        {
            var raw = UIKit.Rect("Marker", frame.transform).gameObject.AddComponent<RawImage>();
            raw.texture = tex; raw.raycastTarget = false;
            UIKit.Stretch(raw.rectTransform, 14, 14, 14, 14);
            var fit = raw.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent; fit.aspectRatio = (float)tex.width / tex.height;
        }
        var info = UIKit.Label("Info", body,
            "<b>Your phone can't scan its own screen</b>, so put this image somewhere else:\n\n" +
            "•  Show it on your computer or a second phone\n" +
            "•  Or print it on paper (A5 or larger works best)\n\n" +
            "Then choose <color=#54CCFF>AR Mode</color> and point your camera at it from 30–60 cm. Keep it flat and well lit.",
            28, UIKit.TextDim);
        info.lineSpacing = 6; info.richText = true;
        UIKit.Place(info.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), Vector2.zero, new Vector2(520, 520));
        return f;
    }

    // ---------- Actions ----------
    void Show(UIFader f) { f.SetVisible(true); }
    void Hide(UIFader f) { f.SetVisible(false); }

    void StartGame(int mode)
    {
        PlayerPrefs.SetInt("SimulationMode", mode);
        PlayerPrefs.Save();
        StartCoroutine(LoadGame());
    }

    IEnumerator LoadGame()
    {
        fadeOverlay.blocksRaycasts = true;
        yield return FadeTo(1f, 0.35f);
        SceneManager.LoadScene(gameScene);
    }

    IEnumerator FadeTo(float a, float dur)
    {
        float start = fadeOverlay.alpha, t = 0;
        while (t < dur) { t += Time.unscaledDeltaTime; fadeOverlay.alpha = Mathf.Lerp(start, a, t / dur); yield return null; }
        fadeOverlay.alpha = a;
    }

    void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void Update()
    {
        // Android back button closes sheets first
        if (UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (settingsSheet.IsVisible) Hide(settingsSheet);
            else if (howSheet.IsVisible) Hide(howSheet);
            else if (markerSheet.IsVisible) Hide(markerSheet);
        }
    }
}

public class Spin : MonoBehaviour
{
    public float degPerSec = 10f;
    void Update() { transform.Rotate(0, 0, -degPerSec * Time.unscaledDeltaTime); }
}
