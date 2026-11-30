using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// In-game HUD for the AR Solarsim scene, built in code.
/// Mode switching (AR marker / 3D), planet dock, zoom-to-planet info panel,
/// time controls and the AR "find the marker" guide.
public class GameHUD : MonoBehaviour
{
    public static GameHUD Instance { get; private set; }

    [Header("Scene references (auto-found if empty)")]
    public Transform simRoot;
    public Transform marker;
    public Camera arCamera;

    SolarViewController view;
    Canvas canvas;
    RectTransform safe;

    UIFader topLeft, modeGroup, toolbar, bottomBar, infoPanel, arGuide, hint, foundToast, lostBanner;
    Sheet settingsSheet, markerSheet;
    SegmentedControl modeSeg;
    UIKit.ButtonRefs pauseBtn, orbitsBtn;
    TextMeshProUGUI speedLabel;
    readonly TextMeshProUGUI[] dockNames = new TextMeshProUGUI[PlanetInfo.All.Length];

    // info panel widgets
    Image cardArt; TextMeshProUGUI cardName, cardKind, cardTagline, cardFact;
    readonly TextMeshProUGUI[] statLabels = new TextMeshProUGUI[6];
    readonly TextMeshProUGUI[] statValues = new TextMeshProUGUI[6];
    UIKit.ButtonRefs prevBtn, nextBtn;

    bool paused, orbitsOn = true, markerTracked, everTracked;

    // Full-screen mode: tap empty space to hide / show every control.
    bool hudHidden;
    int hideCount;
    CanvasGroup scrimGroup;
    float scrimA = 1f, scrimV;
    UIFader tapHint;
    float simYears;
    Color clearColorAR;
    CameraClearFlags clearFlagsAR;

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        if (FindAnyObjectByType<AudioManager>() == null) new GameObject("AudioManager").AddComponent<AudioManager>();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        Time.timeScale = 1f;
        var app = Vuforia.VuforiaApplication.Instance;
        if (app != null) app.OnVuforiaStarted -= OnVuforiaStarted;
    }

    void OnVuforiaStarted()
    {
        if (view != null) SetCameraFeed(view.CurrentMode == SolarViewController.Mode.AR);
    }

    void Start()
    {
        FindSceneRefs();
        DisableLegacy();

        view = gameObject.AddComponent<SolarViewController>();
        view.Init(simRoot, marker, arCamera);
        view.PlanetTapped += i => OpenPlanet(i);
        view.EmptyTapped += OnEmptyTap;

        if (arCamera != null) { clearColorAR = arCamera.backgroundColor; clearFlagsAR = arCamera.clearFlags; }

        BuildUI();

        bool free = PlayerPrefs.GetInt("SimulationMode", 0) == 1;
        modeSeg.SetInstant(free ? 1 : 0);
        SetMode(free ? SolarViewController.Mode.Free : SolarViewController.Mode.AR, true);
        StartCoroutine(ReapplyVisibility());
        StartCoroutine(Entrance());

        var app = Vuforia.VuforiaApplication.Instance;
        if (app != null)
        {
            app.OnVuforiaStarted += OnVuforiaStarted;
            if (app.IsRunning) OnVuforiaStarted();
        }
    }

    void FindSceneRefs()
    {
        if (marker == null) { var it = GameObject.Find("ImageTarget"); if (it) marker = it.transform; }
        if (simRoot == null && marker != null) simRoot = marker.Find("SolarSim AROBJECT");
        if (simRoot == null) { var s = GameObject.Find("SolarSim AROBJECT"); if (s) simRoot = s.transform; }
        if (arCamera == null) arCamera = Camera.main;
        if (simRoot != null) simRoot.gameObject.SetActive(true);
    }

    /// Turns off the old UI and input scripts that this HUD replaces.
    void DisableLegacy()
    {
        var oldHud = GameObject.Find("InGameHUD"); if (oldHud) oldHud.SetActive(false);
        if (simRoot == null) return;
        foreach (var n in new[] { "Canvas (1)", "Main Canvas", "Panel Manager" })
        {
            var t = simRoot.Find(n); if (t) t.gameObject.SetActive(false);
        }
        foreach (var mb in simRoot.GetComponents<MonoBehaviour>())
            if (mb != null && mb.GetType().Name == "ObjectControl") mb.enabled = false;

        // Planets use LODGroups (detailed mesh up close, "_Lod" sphere when small). The switch
        // depends on screen size and the quality level's LOD bias, so on lower settings planets
        // vanished when zoomed out or even when focused. They're cheap spheres: drop the LOD
        // switching, always draw the detailed mesh, and retire the "_Lod" copies and planet glows.
        foreach (var lg in simRoot.GetComponentsInChildren<LODGroup>(true))
        {
            var lods = lg.GetLODs();
            if (lods.Length > 0)
                foreach (var r in lods[0].renderers)
                    if (r != null) r.gameObject.SetActive(true);
            Destroy(lg);
        }
        foreach (var t in simRoot.GetComponentsInChildren<Transform>(true))
        {
            if (t.name.EndsWith("_Lod")) t.gameObject.SetActive(false);
            else if (t.name.StartsWith("Glow") && (t.parent == null || !t.parent.name.StartsWith("Sun"))) t.gameObject.SetActive(false);
        }
    }

    // ================= UI =================
    void BuildUI()
    {
        canvas = UIKit.CreateCanvas("HUDCanvas", 20);
        canvas.transform.SetParent(transform, false);
        var root = (RectTransform)canvas.transform;

        // Soft scrims behind the floating bars so they stay legible over a bright camera image.
        var scrims = UIKit.Rect("Scrims", root);
        UIKit.Stretch(scrims);
        scrimGroup = scrims.gameObject.AddComponent<CanvasGroup>();
        scrimGroup.blocksRaycasts = false; scrimGroup.interactable = false;
        var top = UIKit.Img("TopScrim", scrims, UIKit.Scrim, new Color(0, 0, 0, 0.35f));
        top.rectTransform.localScale = new Vector3(1, -1, 1);
        top.rectTransform.anchorMin = new Vector2(0, 1); top.rectTransform.anchorMax = new Vector2(1, 1); top.rectTransform.pivot = new Vector2(0.5f, 0);
        top.rectTransform.sizeDelta = new Vector2(0, 240); top.rectTransform.anchoredPosition = Vector2.zero;
        var bot = UIKit.Img("BottomScrim", scrims, UIKit.Scrim, new Color(0, 0, 0, 0.35f));
        bot.rectTransform.anchorMin = new Vector2(0, 0); bot.rectTransform.anchorMax = new Vector2(1, 0); bot.rectTransform.pivot = new Vector2(0.5f, 0);
        bot.rectTransform.sizeDelta = new Vector2(0, 300);

        safe = UIKit.Rect("Safe", root);
        safe.gameObject.AddComponent<SafeArea>();

        BuildTop();
        BuildBottom();
        BuildInfoPanel();
        BuildARGuide();
        BuildToasts();
        settingsSheet = BuildSettingsSheet();
        markerSheet = Sheet.Create(canvas.transform, "Solar Tracker Marker", 1500, 820);
        MainMenuUI.MarkerContent(markerSheet.body);

        foreach (var g in new[] { topLeft, modeGroup, toolbar, bottomBar, infoPanel, arGuide, hint, foundToast, lostBanner, tapHint })
            g.SetVisible(false, true);
    }

    UIFader Group(string name, Transform parent, Vector2 hiddenOffset)
    {
        var rt = UIKit.Rect(name, parent);
        UIKit.Stretch(rt);
        rt.gameObject.AddComponent<CanvasGroup>();
        var f = rt.gameObject.AddComponent<UIFader>();
        f.hiddenOffset = hiddenOffset; f.hiddenScale = 1f;
        // Stays active while children are built (text measuring needs an active hierarchy);
        // BuildUI hides every group once everything exists.
        return f;
    }

    void BuildTop()
    {
        topLeft = Group("TopLeft", safe, new Vector2(0, 60));
        var back = UIKit.Button("Back", topLeft.transform, null, UIKit.Icon.ChevronLeft, UIKit.Style.Glass, 110);
        UIKit.Place(back.rt, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -28), back.rt.sizeDelta);
        UIKit.Click(back.button, GoToMenu);

        modeGroup = Group("ModeGroup", safe, new Vector2(0, 60));
        modeSeg = SegmentedControl.Create("Mode", modeGroup.transform, new[] { "AR Marker", "3D Space" }, 270, 110);
        modeSeg.GetComponent<Image>().color = UIKit.Bar;
        UIKit.Place((RectTransform)modeSeg.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -28), ((RectTransform)modeSeg.transform).sizeDelta);
        modeSeg.Changed += i => SetMode(i == 0 ? SolarViewController.Mode.AR : SolarViewController.Mode.Free, false);

        toolbar = Group("Toolbar", safe, new Vector2(0, 60));
        var barW = 4 * 108 + 16;
        var bar = UIKit.Surface("Bar", toolbar.transform, 55, UIKit.Bar);
        UIKit.Place(bar.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-40, -28), new Vector2(barW, 110));
        var icons = new[] { UIKit.Icon.Reset, UIKit.Icon.Orbit, UIKit.Icon.Help, UIKit.Icon.Settings };
        for (int i = 0; i < icons.Length; i++)
        {
            var b = UIKit.Button(icons[i].ToString(), bar.transform, null, icons[i], UIKit.Style.Plain, 110, 108);
            b.icon.color = UIKit.Label;
            UIKit.Place(b.rt, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(8 + 108 * i, 0), new Vector2(108, 110));
            var ic = icons[i];
            if (ic == UIKit.Icon.Orbit) orbitsBtn = b;
            UIKit.Click(b.button, () =>
            {
                if (ic == UIKit.Icon.Reset) { CloseCard(); view.ResetView(); }
                else if (ic == UIKit.Icon.Orbit) ToggleOrbits();
                else if (ic == UIKit.Icon.Help) { if (view.CurrentMode == SolarViewController.Mode.AR && !markerTracked) arGuide.SetVisible(true); else ShowHint(); }
                else settingsSheet.Show(true);
            });
        }
    }

    void BuildBottom()
    {
        bottomBar = Group("BottomBar", safe, new Vector2(0, -80));
        var t = bottomBar.transform;

        // Time controls
        var tc = UIKit.Surface("TimeControls", t, 70, UIKit.Bar);
        UIKit.Place(tc.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(40, 28), new Vector2(760, 200));
        pauseBtn = UIKit.Button("Pause", tc.transform, null, UIKit.Icon.Pause, UIKit.Style.Gray, 120);
        UIKit.Place(pauseBtn.rt, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(40, 0), pauseBtn.rt.sizeDelta);
        UIKit.Click(pauseBtn.button, TogglePause);

        var title = UIKit.Text("SpeedTitle", tc.transform, "Speed", UIKit.Type.Footnote, UIKit.Label2, TextAlignmentOptions.TopLeft, UIKit.Weight.Medium);
        UIKit.Place(title.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(196, -30), new Vector2(200, 44));
        speedLabel = UIKit.Text("SpeedValue", tc.transform, "", UIKit.Type.Footnote, UIKit.Label, TextAlignmentOptions.TopRight, UIKit.Weight.Medium);
        UIKit.Place(speedLabel.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-40, -30), new Vector2(360, 44));
        float yearSec = GlobalSpeedController.Instance != null ? GlobalSpeedController.Instance.earthYearSimTime : 60f;
        var speed = UIKit.Slider("Speed", tc.transform, 0f, 1f, YearToSlider(yearSec), 524);
        UIKit.Place((RectTransform)speed.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(196, 22), new Vector2(524, 90));
        speed.onValueChanged.AddListener(v => ApplySpeed(SliderToYear(v)));
        ApplySpeed(yearSec);

        // Planet dock
        var dock = UIKit.Surface("Dock", t, 70, UIKit.Bar);
        var drt = dock.rectTransform;
        drt.anchorMin = new Vector2(0, 0); drt.anchorMax = new Vector2(1, 0); drt.pivot = new Vector2(0.5f, 0);
        drt.offsetMin = new Vector2(824, 28); drt.offsetMax = new Vector2(-40, 228);

        var viewport = UIKit.Rect("Viewport", dock.transform);
        UIKit.Stretch(viewport, 24, 24, 0, 0);
        viewport.gameObject.AddComponent<RectMask2D>();
        var content = UIKit.Rect("Content", viewport);
        content.anchorMin = new Vector2(0, 0); content.anchorMax = new Vector2(0, 1); content.pivot = new Vector2(0, 0.5f);
        var hl = content.gameObject.AddComponent<HorizontalLayoutGroup>();
        hl.spacing = 0; hl.childControlWidth = false; hl.childControlHeight = false; hl.childForceExpandWidth = false; hl.childAlignment = TextAnchor.MiddleLeft;
        var fitter = content.gameObject.AddComponent<ContentSizeFitter>(); fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        var scroll = dock.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport; scroll.content = content; scroll.horizontal = true; scroll.vertical = false;
        scroll.movementType = ScrollRect.MovementType.Elastic; scroll.scrollSensitivity = 30; scroll.decelerationRate = 0.12f;

        for (int i = 0; i < PlanetInfo.All.Length; i++) DockItem(content, i);
    }

    void DockItem(Transform parent, int index)
    {
        var info = PlanetInfo.All[index];
        var item = UIKit.Rect(info.name, parent);
        item.sizeDelta = new Vector2(150, 200);
        var hit = item.gameObject.AddComponent<Image>(); hit.color = new Color(0, 0, 0, 0);
        var b = item.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None;
        item.gameObject.AddComponent<PressFeedback>().pressedScale = 0.92f;
        int idx = index;
        UIKit.Click(b, () => OpenPlanet(idx));

        var art = info.Art;
        var icon = UIKit.Img("Art", item, art != null ? art : UIKit.Circle, art != null ? Color.white : UIKit.Fill);
        icon.preserveAspect = true;
        float sz = info.key == "Saturn" ? 120 : 86;
        UIKit.Place(icon.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -78), new Vector2(sz, sz));
        var label = UIKit.Text("Name", item, info.name, UIKit.Type.Caption, UIKit.Label2, TextAlignmentOptions.Center, UIKit.Weight.Medium);
        label.textWrappingMode = TextWrappingModes.NoWrap;
        UIKit.Place(label.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 22), new Vector2(150, 40));
        dockNames[index] = label;
    }

    void BuildInfoPanel()
    {
        infoPanel = Group("InfoPanel", safe, new Vector2(80, 0));
        var card = UIKit.Surface("Card", infoPanel.transform, UIKit.RXl, UIKit.Sheet);
        var crt = card.rectTransform;
        crt.anchorMin = new Vector2(1, 0); crt.anchorMax = new Vector2(1, 1); crt.pivot = new Vector2(1, 0.5f);
        crt.sizeDelta = new Vector2(860, -56); crt.anchoredPosition = new Vector2(-28, 0);
        var c = card.transform;

        var close = UIKit.Button("Close", c, null, UIKit.Icon.Close, UIKit.Style.Gray, 88);
        UIKit.Place(close.rt, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-32, -32), close.rt.sizeDelta);
        UIKit.Click(close.button, CloseCard);

        cardArt = UIKit.Img("Art", c, null, Color.white);
        cardArt.preserveAspect = true;
        UIKit.Place(cardArt.rectTransform, new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(136, -136), new Vector2(190, 190));

        cardKind = UIKit.Text("Kind", c, "", UIKit.Type.Subheadline, UIKit.Label2, TextAlignmentOptions.TopLeft, UIKit.Weight.Medium);
        UIKit.Place(cardKind.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(262, -70), new Vector2(460, 50));
        cardName = UIKit.Text("Name", c, "", UIKit.Type.LargeTitle, UIKit.Label);
        cardName.textWrappingMode = TextWrappingModes.NoWrap;
        UIKit.Place(cardName.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(258, -114), new Vector2(500, 110));

        cardTagline = UIKit.Text("Tagline", c, "", UIKit.Type.Callout, UIKit.Label2);
        UIKit.Place(cardTagline.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(44, -258), new Vector2(772, 110));

        // facts: 3 columns x 2 rows, no boxes, separated by space
        for (int i = 0; i < 6; i++)
        {
            int col = i % 3, row = i / 3;
            var cell = UIKit.Rect("Fact" + i, c);
            UIKit.Place(cell, new Vector2(0, 1), new Vector2(0, 1), new Vector2(44 + col * 264, -386 - row * 110), new Vector2(236, 100));
            statLabels[i] = UIKit.Text("L", cell, "", UIKit.Type.Footnote, UIKit.Label2);
            UIKit.Place(statLabels[i].rectTransform, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(236, 44));
            statValues[i] = UIKit.Text("V", cell, "", UIKit.Type.Callout, UIKit.Label, TextAlignmentOptions.TopLeft, UIKit.Weight.Semibold);
            statValues[i].textWrappingMode = TextWrappingModes.NoWrap;
            statValues[i].enableAutoSizing = true; statValues[i].fontSizeMin = 30; statValues[i].fontSizeMax = UIKit.Size(UIKit.Type.Callout);
            UIKit.Place(statValues[i].rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -44), new Vector2(228, 56));
        }

        var sep = UIKit.Hairline("Sep", c);
        sep.rectTransform.anchorMin = new Vector2(0, 1); sep.rectTransform.anchorMax = new Vector2(1, 1); sep.rectTransform.pivot = new Vector2(0.5f, 1);
        sep.rectTransform.offsetMin = new Vector2(44, -620); sep.rectTransform.offsetMax = new Vector2(-44, -618);

        var dyk = UIKit.Text("DidYouKnow", c, "Did you know?", UIKit.Type.Headline, UIKit.Label);
        UIKit.Place(dyk.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(44, -650), new Vector2(600, 56));
        cardFact = UIKit.Text("Fact", c, "", UIKit.Type.Callout, UIKit.Label2);
        cardFact.enableAutoSizing = true; cardFact.fontSizeMin = 34; cardFact.fontSizeMax = UIKit.Size(UIKit.Type.Callout);
        var frt = cardFact.rectTransform;
        frt.anchorMin = new Vector2(0, 0); frt.anchorMax = new Vector2(1, 1);
        frt.offsetMin = new Vector2(44, 180); frt.offsetMax = new Vector2(-44, -716);

        prevBtn = NavButton(c, "Prev", false);
        UIKit.Place(prevBtn.rt, new Vector2(0, 0), new Vector2(0, 0), new Vector2(44, 40), new Vector2(374, 116));
        UIKit.Click(prevBtn.button, () => Step(-1));
        nextBtn = NavButton(c, "Next", true);
        UIKit.Place(nextBtn.rt, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-44, 40), new Vector2(374, 116));
        UIKit.Click(nextBtn.button, () => Step(1));
    }

    /// Gray capsule with the neighbouring planet's name and a chevron on the outer edge.
    UIKit.ButtonRefs NavButton(Transform parent, string name, bool next)
    {
        var b = UIKit.Button(name, parent, " ", null, UIKit.Style.Gray, 116, 374, UIKit.Type.Headline);
        b.icon = UIKit.Img("Chevron", b.bg.transform, UIKit.IconSprite(next ? UIKit.Icon.ChevronRight : UIKit.Icon.ChevronLeft), UIKit.Label2);
        UIKit.Place(b.icon.rectTransform, new Vector2(next ? 1 : 0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(next ? -52 : 52, 0), new Vector2(50, 50));
        b.label.alignment = TextAlignmentOptions.Center;
        UIKit.Stretch(b.label.rectTransform, next ? 32 : 84, next ? 84 : 32, 0, 0);
        return b;
    }

    void BuildARGuide()
    {
        arGuide = Group("ARGuide", canvas.transform, Vector2.zero);
        var t = arGuide.transform;
        var dim = UIKit.Img("Dim", t, null, new Color(0, 0, 0, 0.4f));
        UIKit.Stretch(dim.rectTransform);

        var finder = UIKit.Img("Viewfinder", t, UIKit.IconSprite(UIKit.Icon.Scan), new Color(1, 1, 1, 0.9f));
        UIKit.Place(finder.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 170), new Vector2(460, 460));
        finder.gameObject.AddComponent<Breathe>();

        var card = UIKit.Surface("Card", t, UIKit.RXl, UIKit.Sheet);
        UIKit.Place(card.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(1640, 400));
        var thumb = UIKit.Surface("Thumb", card.transform, UIKit.RLg, Color.white, false);
        UIKit.Place(thumb.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(40, 0), new Vector2(560, 300));
        var tex = Resources.Load<Texture2D>("solartracker");
        if (tex != null)
        {
            var raw = UIKit.Rect("Img", thumb.transform).gameObject.AddComponent<RawImage>();
            raw.texture = tex; raw.raycastTarget = false;
            UIKit.Stretch(raw.rectTransform, 14, 14, 14, 14);
            var fit = raw.gameObject.AddComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent; fit.aspectRatio = (float)tex.width / tex.height;
        }

        var title = UIKit.Text("Title", card.transform, "Point at the Solar Tracker image", UIKit.Type.Title3, UIKit.Label);
        UIKit.Place(title.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(648, -44), new Vector2(860, 70));
        var body = UIKit.Text("Body", card.transform,
            "Open it on another screen or print it, then hold your phone 30–60 cm away.",
            UIKit.Type.Subheadline, UIKit.Label2);
        UIKit.Place(body.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(648, -118), new Vector2(900, 110));

        var view3d = UIKit.Button("Use3D", card.transform, "Use 3D Instead", UIKit.Icon.Cube, UIKit.Style.Filled, 116, 0, UIKit.Type.Headline);
        UIKit.Place(view3d.rt, new Vector2(0, 0), new Vector2(0, 0), new Vector2(648, 40), view3d.rt.sizeDelta);
        UIKit.Click(view3d.button, () => { modeSeg.Select(1, true); });
        var show = UIKit.Button("ShowMarker", card.transform, "View Marker", UIKit.Icon.Image, UIKit.Style.Gray, 116, 0, UIKit.Type.Headline);
        UIKit.Place(show.rt, new Vector2(0, 0), new Vector2(0, 0), new Vector2(648 + view3d.rt.sizeDelta.x + 24, 40), show.rt.sizeDelta);
        UIKit.Click(show.button, () => markerSheet.Show(true));
        var close = UIKit.Button("Close", card.transform, null, UIKit.Icon.Close, UIKit.Style.Gray, 80);
        UIKit.Place(close.rt, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-28, -28), close.rt.sizeDelta);
        UIKit.Click(close.button, () => arGuide.SetVisible(false));
    }

    UIFader Toast(string name, string text, Color dot)
    {
        var f = Group(name, safe, new Vector2(0, 40));
        f.hiddenScale = 0.96f;
        var t = UIKit.Text("Text", f.transform, text, UIKit.Type.Subheadline, UIKit.Label, TextAlignmentOptions.MidlineLeft, UIKit.Weight.Medium);
        t.textWrappingMode = TextWrappingModes.NoWrap;
        float w = t.GetPreferredValues(text).x;
        bool hasDot = dot.a > 0;
        float total = w + 96 + (hasDot ? 44 : 0);
        var chip = UIKit.Surface("Chip", f.transform, 50, UIKit.Bar, false);
        UIKit.Place(chip.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -168), new Vector2(total, 100));
        t.transform.SetParent(chip.transform, false);
        UIKit.Place(t.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(hasDot ? 92 : 48, 0), new Vector2(w + 8, 80));
        if (hasDot)
        {
            var d = UIKit.Img("Dot", chip.transform, UIKit.Circle, dot);
            UIKit.Place(d.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(48, 0), new Vector2(26, 26));
        }
        return f;
    }

    void BuildToasts()
    {
        hint = Toast("Hint", "Tap a planet to explore  ·  Tap empty space for full screen", new Color(0, 0, 0, 0));
        foundToast = Toast("Found", "Marker found", UIKit.Green);
        lostBanner = Toast("Lost", "Marker lost — aim at it again", UIKit.Hex("#FF9F0A"));
        tapHint = Toast("TapHint", "Tap anywhere to show controls", new Color(0, 0, 0, 0));
    }

    Sheet BuildSettingsSheet()
    {
        var s = Sheet.Create(canvas.transform, "Settings", 1240, 640);
        RectTransform[] rows;
        ListGroup.Create(s.body, Vector2.zero, 1112, 132, 2, out rows);
        var am = AudioManager.Instance;
        MainMenuUI.SliderRow(rows[0], "Music", am ? am.MusicVolume : 0.8f, v => { if (AudioManager.Instance) AudioManager.Instance.SetMusicVolume(v); });
        MainMenuUI.SliderRow(rows[1], "Sound Effects", am ? am.SFXVolume : 1f, v => { if (AudioManager.Instance) AudioManager.Instance.SetSFXVolume(v); });
        RectTransform[] rows2;
        ListGroup.Create(s.body, new Vector2(0, -312), 1112, 132, 1, out rows2);
        var menu = UIKit.Button("Menu", rows2[0], "Return to Main Menu", null, UIKit.Style.Plain, 132, 1112, UIKit.Type.Body);
        menu.label.alignment = TextAlignmentOptions.MidlineLeft; UIKit.Stretch(menu.label.rectTransform, 44, 0, 0, 0);
        UIKit.Place(menu.rt, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(1112, 132));
        UIKit.Click(menu.button, GoToMenu);
        return s;
    }

    IEnumerator Entrance()
    {
        yield return null;
        topLeft.delay = 0.05f; modeGroup.delay = 0.07f; toolbar.delay = 0.09f; bottomBar.delay = 0.13f;
        topLeft.SetVisible(true); modeGroup.SetVisible(true); toolbar.SetVisible(true);
        if (!arGuide.IsVisible) bottomBar.SetVisible(true);
        entranceDone = true;
    }

    bool entranceDone;

    /// Tap on empty space: closes an open planet panel, otherwise toggles full-screen mode.
    void OnEmptyTap()
    {
        if (arGuide.IsVisible || settingsSheet.IsVisible || markerSheet.IsVisible) return;
        if (infoPanel.IsVisible) { CloseCard(); return; }
        SetHudHidden(!hudHidden);
    }

    void SetHudHidden(bool hidden)
    {
        if (hudHidden == hidden) return;
        hudHidden = hidden;
        topLeft.SetVisible(!hidden);
        bool panelOpen = infoPanel != null && infoPanel.IsVisible;
        modeGroup.SetVisible(!hidden && !panelOpen);
        toolbar.SetVisible(!hidden && !panelOpen);
        if (hidden)
        {
            hint.SetVisible(false); foundToast.SetVisible(false); lostBanner.SetVisible(false);
            hideCount++;
            if (hideCount <= 2) StartCoroutine(ShowFor(tapHint, 1.8f)); // teach the gesture the first couple of times
        }
        else tapHint.SetVisible(false);
    }

    // ================= Behaviour =================
    void SetMode(SolarViewController.Mode mode, bool initial)
    {
        CloseCard();
        view.SetMode(mode);
        bool ar = mode == SolarViewController.Mode.AR;

        SetCameraFeed(ar);

        // The star field and Oort cloud are huge backdrops: great in space, clutter in your room.
        if (simRoot != null)
            foreach (var n in new[] { "Galaxy Stars (1)", "Galaxy Stars", "Oort Cloud" })
            {
                var bg = simRoot.Find(n);
                if (bg) bg.gameObject.SetActive(!ar);
            }

        if (ar)
        {
            SetSimVisible(markerTracked);
            arGuide.SetVisible(!markerTracked, initial);
            lostBanner.SetVisible(false);
        }
        else
        {
            SetSimVisible(true);
            arGuide.SetVisible(false, initial);
            lostBanner.SetVisible(false);
            foundToast.SetVisible(false);
            if (!initial) ShowHint();
        }
        PlayerPrefs.SetInt("SimulationMode", ar ? 0 : 1);
    }

    GameObject spaceBackdrop;

    /// 3D mode hides the camera feed behind a black sphere around the camera.
    /// (Stopping Vuforia's video background instead makes it blit with a null material every frame.)
    void SetCameraFeed(bool on)
    {
        if (arCamera == null) return;
        if (spaceBackdrop == null)
        {
            spaceBackdrop = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            spaceBackdrop.name = "SpaceBackdrop";
            Destroy(spaceBackdrop.GetComponent<Collider>());
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            var mat = new Material(shader);
            mat.SetColor("_BaseColor", Color.black);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f); // visible from inside
            mat.renderQueue = 1000; // drawn first: stars (1500) and everything else render over it
            var r = spaceBackdrop.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            spaceBackdrop.transform.SetParent(arCamera.transform, false);
            float radius = Mathf.Min(arCamera.farClipPlane * 0.8f, 1500f);
            spaceBackdrop.transform.localScale = Vector3.one * radius * 2f;
        }
        spaceBackdrop.SetActive(!on);
    }

    void SetSimVisible(bool visible)
    {
        if (simRoot == null) return;
        foreach (var r in simRoot.GetComponentsInChildren<Renderer>(true))
        {
            if (r is LineRenderer) r.enabled = visible && orbitsOn;
            else r.enabled = visible;
        }
        foreach (var c in simRoot.GetComponentsInChildren<Collider>(true)) c.enabled = visible;
    }

    /// Called by ARMarkerListener when Vuforia tracking changes.
    public void OnTargetTrackingUpdated(bool tracked)
    {
        bool was = markerTracked;
        markerTracked = tracked;
        if (view == null || view.CurrentMode != SolarViewController.Mode.AR) return;

        if (tracked && !was)
        {
            arGuide.SetVisible(false);
            lostBanner.SetVisible(false);
            if (AudioManager.Instance) AudioManager.Instance.PlayChimeSound();
            StartCoroutine(ShowFor(foundToast, 1.8f));
            if (!everTracked) StartCoroutine(ShowHintAfter(2.2f));
            everTracked = true;
            StartCoroutine(ApplyOrbitsNextFrame());
        }
        else if (!tracked && was)
        {
            lostBanner.SetVisible(true);
            StartCoroutine(ShowGuideIfStillLost(4f));
        }
    }

    IEnumerator ApplyOrbitsNextFrame() { yield return null; SetOrbitsVisible(orbitsOn); }

    /// Planets' orbit rings are created in their own Start(), a frame or two after ours.
    IEnumerator ReapplyVisibility()
    {
        for (int i = 0; i < 3; i++)
        {
            yield return null;
            bool show = view.CurrentMode == SolarViewController.Mode.Free || markerTracked;
            SetSimVisible(show);
        }
    }

    IEnumerator ShowGuideIfStillLost(float delay)
    {
        float t = 0; while (t < delay) { t += Time.unscaledDeltaTime; yield return null; }
        if (!markerTracked && view.CurrentMode == SolarViewController.Mode.AR) { lostBanner.SetVisible(false); arGuide.SetVisible(true); }
    }

    IEnumerator ShowFor(UIFader f, float seconds)
    {
        f.SetVisible(true);
        float t = 0; while (t < seconds) { t += Time.unscaledDeltaTime; yield return null; }
        f.SetVisible(false);
    }

    void ShowHint() { if (hudHidden) return; StopCoroutine("HintRoutine"); StartCoroutine("HintRoutine"); }
    IEnumerator HintRoutine() { yield return ShowFor(hint, 4f); }
    IEnumerator ShowHintAfter(float d) { float t = 0; while (t < d) { t += Time.unscaledDeltaTime; yield return null; } ShowHint(); }

    void OpenPlanet(int index)
    {
        if (index < 0 || index >= PlanetInfo.All.Length) return;
        if (hudHidden) SetHudHidden(false);
        if (view.planets[index] == null) return;
        var info = PlanetInfo.All[index];

        cardName.text = info.name;
        cardKind.text = info.kind;
        cardTagline.text = info.tagline;
        var art = info.Art;
        cardArt.sprite = art != null ? art : UIKit.Circle;
        cardArt.color = art != null ? Color.white : UIKit.Fill;
        cardArt.rectTransform.sizeDelta = info.key == "Saturn" ? new Vector2(196, 196) : new Vector2(170, 170);
        for (int i = 0; i < 6; i++)
        {
            bool has = i < info.stats.GetLength(0);
            statLabels[i].transform.parent.gameObject.SetActive(has);
            if (!has) continue;
            statLabels[i].text = info.stats[i, 0];
            statValues[i].text = info.stats[i, 1];
        }
        cardFact.text = info.fact;

        int n = PlanetInfo.All.Length;
        prevBtn.label.text = PlanetInfo.All[(index - 1 + n) % n].name;
        nextBtn.label.text = PlanetInfo.All[(index + 1) % n].name;

        for (int i = 0; i < dockNames.Length; i++)
            if (dockNames[i]) { dockNames[i].color = i == index ? UIKit.Label : UIKit.Label2; dockNames[i].font = UIKit.Font(i == index ? UIKit.Weight.Semibold : UIKit.Weight.Medium); }

        view.Focus(index);
        infoPanel.SetVisible(true);
        toolbar.SetVisible(false);
        modeGroup.SetVisible(false);
        hint.SetVisible(false);
        ApplyTimeScale();
    }

    void Step(int dir)
    {
        int n = PlanetInfo.All.Length;
        int i = view.FocusedIndex;
        for (int k = 0; k < n; k++)
        {
            i = (i + dir + n) % n;
            if (view.planets[i] != null) { OpenPlanet(i); return; }
        }
    }

    void CloseCard()
    {
        if (view == null) return;
        view.Unfocus();
        if (infoPanel != null) infoPanel.SetVisible(false);
        if (toolbar != null && topLeft != null && topLeft.IsVisible && !hudHidden) { toolbar.SetVisible(true); modeGroup.SetVisible(true); }
        for (int i = 0; i < dockNames.Length; i++) if (dockNames[i]) { dockNames[i].color = UIKit.Label2; dockNames[i].font = UIKit.Font(UIKit.Weight.Medium); }
        ApplyTimeScale();
    }

    void TogglePause()
    {
        paused = !paused;
        pauseBtn.icon.sprite = UIKit.IconSprite(paused ? UIKit.Icon.Play : UIKit.Icon.Pause);
        ApplyTimeScale();
    }

    /// Paused = stop; focused on a planet = slow motion so it's easy to look at.
    void ApplyTimeScale()
    {
        Time.timeScale = paused ? 0f : (view != null && view.Focused != null ? 0.2f : 1f);
    }

    void ToggleOrbits()
    {
        orbitsOn = !orbitsOn;
        orbitsBtn.icon.color = orbitsOn ? UIKit.Label : UIKit.Label3;
        SetOrbitsVisible(orbitsOn);
    }

    void SetOrbitsVisible(bool on)
    {
        if (simRoot == null) return;
        bool simShown = view.CurrentMode == SolarViewController.Mode.Free || markerTracked;
        foreach (var lr in simRoot.GetComponentsInChildren<LineRenderer>(true)) lr.enabled = on && simShown;
    }

    // speed slider mapping: 0..1 -> year length 240 s .. 6 s (log scale)
    static float SliderToYear(float v) { return Mathf.Exp(Mathf.Lerp(Mathf.Log(240f), Mathf.Log(6f), v)); }
    static float YearToSlider(float y) { return Mathf.InverseLerp(Mathf.Log(240f), Mathf.Log(6f), Mathf.Log(Mathf.Clamp(y, 6f, 240f))); }

    void ApplySpeed(float yearSec)
    {
        if (GlobalSpeedController.Instance != null) GlobalSpeedController.Instance.earthYearSimTime = yearSec;
        speedLabel.text = "1 year = " + (yearSec >= 60f ? (yearSec / 60f).ToString("0.#") + " min" : yearSec.ToString("0") + " s");
    }

    void GoToMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }

    void Update()
    {
        if (GlobalSpeedController.Instance != null)
            simYears += Time.deltaTime / Mathf.Max(0.01f, GlobalSpeedController.Instance.earthYearSimTime);

        // The bottom bar hides behind the marker guide, while a planet panel is open, and in full-screen mode.
        if (bottomBar != null && arGuide != null && infoPanel != null && topLeft != null && entranceDone)
        {
            bool wantBar = !hudHidden && !arGuide.IsVisible && !infoPanel.IsVisible;
            if (bottomBar.IsVisible != wantBar) bottomBar.SetVisible(wantBar);
        }

        // scrims follow the HUD
        if (scrimGroup != null)
        {
            Spring.Step(ref scrimA, ref scrimV, hudHidden ? 0f : 1f, 0.45f, 1f, Time.unscaledDeltaTime);
            scrimGroup.alpha = Mathf.Clamp01(scrimA);
        }

        var kb = UnityEngine.InputSystem.Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame)
        {
            if (hudHidden) SetHudHidden(false);
            else if (settingsSheet.IsVisible) settingsSheet.Show(false);
            else if (markerSheet.IsVisible) markerSheet.Show(false);
            else if (infoPanel.IsVisible) CloseCard();
            else GoToMenu();
        }
    }
}

/// Slow, subtle breathing for the AR viewfinder (shows where to aim).
public class Breathe : MonoBehaviour
{
    void Update()
    {
        float t = (Mathf.Sin(Time.unscaledTime * 2.2f) + 1f) * 0.5f;
        float s = Mathf.Lerp(0.97f, 1.02f, t);
        transform.localScale = new Vector3(s, s, 1);
    }
}
