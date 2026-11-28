using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// In-game HUD for the AR Solarsim scene, built in code.
/// Handles mode switching (AR marker / 3D), the planet dock, info cards with
/// zoom-to-planet, time controls, and the AR "find the marker" guide.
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

    // widgets
    UIFader topBar, bottomBar, infoCard, arGuide, hint, settingsSheet, markerSheet, foundToast, lostBanner;
    Image modeHighlight; TextMeshProUGUI modeAR, modeFree;
    UIKit.ButtonRefs pauseBtn, orbitsBtn;
    TextMeshProUGUI speedLabel, timeLabel;
    Slider speedSlider;
    readonly Image[] dockRings = new Image[PlanetInfo.All.Length];

    // info card widgets
    Image cardArt, cardGlow, cardAccentBar; TextMeshProUGUI cardName, cardKind, cardTagline, cardFact;
    readonly TextMeshProUGUI[] statLabels = new TextMeshProUGUI[6];
    readonly TextMeshProUGUI[] statValues = new TextMeshProUGUI[6];

    bool paused, orbitsOn = true, markerTracked, everTracked;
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

        if (arCamera != null) { clearColorAR = arCamera.backgroundColor; clearFlagsAR = arCamera.clearFlags; }

        BuildUI();

        bool free = PlayerPrefs.GetInt("SimulationMode", 0) == 1;
        SetMode(free ? SolarViewController.Mode.Free : SolarViewController.Mode.AR, true);
        StartCoroutine(ReapplyVisibility());

        // Vuforia turns its camera feed on when it finishes starting; re-apply our choice then.
        var app = Vuforia.VuforiaApplication.Instance;
        if (app != null)
        {
            app.OnVuforiaStarted += OnVuforiaStarted;
            if (app.IsRunning) OnVuforiaStarted();
        }
        StartCoroutine(HideHintLater());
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
    }

    // ================= UI =================
    void BuildUI()
    {
        canvas = UIKit.CreateCanvas("HUDCanvas", 20);
        canvas.transform.SetParent(transform, false);
        var root = (RectTransform)canvas.transform;

        // soft top & bottom shading so controls read over a busy camera image
        var topShade = UIKit.Img("TopShade", root, UIKit.FadeUp, new Color(0, 0, 0, 0.55f));
        topShade.rectTransform.localScale = new Vector3(1, -1, 1);
        UIKit.Place(topShade.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(4000, 220));
        topShade.rectTransform.anchorMin = new Vector2(0, 1); topShade.rectTransform.anchorMax = new Vector2(1, 1); topShade.rectTransform.sizeDelta = new Vector2(0, 220);
        var botShade = UIKit.Img("BottomShade", root, UIKit.FadeUp, new Color(0, 0, 0, 0.6f));
        botShade.rectTransform.anchorMin = new Vector2(0, 0); botShade.rectTransform.anchorMax = new Vector2(1, 0); botShade.rectTransform.pivot = new Vector2(0.5f, 0);
        botShade.rectTransform.sizeDelta = new Vector2(0, 280);

        safe = UIKit.Rect("Safe", root);
        safe.gameObject.AddComponent<SafeArea>();

        BuildTopBar();
        BuildBottomBar();
        BuildInfoCard();
        BuildARGuide();
        BuildToasts();
        settingsSheet = BuildSettingsSheet();
        markerSheet = BuildMarkerSheet();
    }

    UIFader Group(string name, Transform parent, Vector2 hiddenOffset)
    {
        var rt = UIKit.Rect(name, parent);
        UIKit.Stretch(rt);
        rt.gameObject.AddComponent<CanvasGroup>();
        var f = rt.gameObject.AddComponent<UIFader>();
        f.hiddenOffset = hiddenOffset;
        return f;
    }

    void BuildTopBar()
    {
        topBar = Group("TopBar", safe, new Vector2(0, 80));
        var t = topBar.transform;
        // Back
        var back = UIKit.Button("Back", t, null, UIKit.Icon.Back, new Vector2(92, 92));
        UIKit.Place(back.bg.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -32), new Vector2(92, 92));
        UIKit.Click(back.button, GoToMenu);

        // Time readout
        var titleSmall = UIKit.Label("Title", t, "SOLAR EXPLORER", 36, UIKit.Text, true);
        titleSmall.textWrappingMode = TextWrappingModes.NoWrap;
        UIKit.Place(titleSmall.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(152, -34), new Vector2(460, 50));
        timeLabel = UIKit.Label("Time", t, "", 22, UIKit.Accent);
        timeLabel.characterSpacing = 2; timeLabel.fontStyle = FontStyles.Bold; timeLabel.textWrappingMode = TextWrappingModes.NoWrap;
        UIKit.Place(timeLabel.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(154, -88), new Vector2(460, 32));

        // Mode segmented control
        var seg = UIKit.Panel("ModeToggle", t, 46, UIKit.Glass);
        UIKit.Place(seg.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -32), new Vector2(420, 92));
        modeHighlight = UIKit.Img("Highlight", seg.transform, UIKit.Rounded(40), UIKit.Accent);
        UIKit.Place(modeHighlight.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(6, 0), new Vector2(204, 80));
        modeAR = SegLabel(seg.transform, "AR MARKER", 0, () => SetMode(SolarViewController.Mode.AR, false));
        modeFree = SegLabel(seg.transform, "3D SPACE", 1, () => SetMode(SolarViewController.Mode.Free, false));

        // Right buttons
        float x = -40;
        var settings = UIKit.Button("Settings", t, null, UIKit.Icon.Gear, new Vector2(92, 92));
        UIKit.Place(settings.bg.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(x, -32), new Vector2(92, 92));
        UIKit.Click(settings.button, () => settingsSheet.SetVisible(true));
        x -= 108;
        var help = UIKit.Button("Help", t, null, UIKit.Icon.Help, new Vector2(92, 92));
        UIKit.Place(help.bg.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(x, -32), new Vector2(92, 92));
        UIKit.Click(help.button, () => { if (view.CurrentMode == SolarViewController.Mode.AR) arGuide.SetVisible(true); else ShowHint(); });
        x -= 108;
        orbitsBtn = UIKit.Button("Orbits", t, null, UIKit.Icon.Orbit, new Vector2(92, 92));
        UIKit.Place(orbitsBtn.bg.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(x, -32), new Vector2(92, 92));
        UIKit.Click(orbitsBtn.button, ToggleOrbits);
        x -= 108;
        var reset = UIKit.Button("Reset", t, null, UIKit.Icon.Reset, new Vector2(92, 92));
        UIKit.Place(reset.bg.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(x, -32), new Vector2(92, 92));
        UIKit.Click(reset.button, () => { CloseCard(); view.ResetView(); });

        topBar.SetVisible(true, true);
    }

    TextMeshProUGUI SegLabel(Transform seg, string text, int index, System.Action onClick)
    {
        var rt = UIKit.Rect(text, seg);
        UIKit.Place(rt, new Vector2(index * 0.5f, 0), new Vector2(0, 0), Vector2.zero, Vector2.zero);
        rt.anchorMax = new Vector2(index * 0.5f + 0.5f, 1);
        var hit = rt.gameObject.AddComponent<Image>(); hit.color = new Color(0, 0, 0, 0);
        var b = rt.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None;
        UIKit.Click(b, onClick);
        var l = UIKit.Label("Label", rt, text, 26, UIKit.Text, false, TextAlignmentOptions.Center);
        l.fontStyle = FontStyles.Bold; l.characterSpacing = 2;
        UIKit.Stretch(l.rectTransform);
        return l;
    }

    void BuildBottomBar()
    {
        bottomBar = Group("BottomBar", safe, new Vector2(0, -180));
        var t = bottomBar.transform;

        // Time controls (left)
        var tc = UIKit.Panel("TimeControls", t, 46, UIKit.Glass);
        UIKit.Place(tc.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(40, 36), new Vector2(560, 148));
        pauseBtn = UIKit.Button("Pause", tc.transform, null, UIKit.Icon.Pause, new Vector2(108, 108), UIKit.Accent);
        pauseBtn.icon.color = UIKit.Bg;
        UIKit.Place(pauseBtn.bg.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(20, 0), new Vector2(108, 108));
        UIKit.Click(pauseBtn.button, TogglePause);

        var sl = UIKit.Label("SpeedTitle", tc.transform, "SIMULATION SPEED", 20, UIKit.TextFaint);
        sl.characterSpacing = 3; sl.fontStyle = FontStyles.Bold;
        UIKit.Place(sl.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(150, -22), new Vector2(380, 30));
        float yearSec = GlobalSpeedController.Instance != null ? GlobalSpeedController.Instance.earthYearSimTime : 60f;
        // slider: left = slow (long year), right = fast (short year)
        speedSlider = UIKit.Slider("Speed", tc.transform, 0f, 1f, YearToSlider(yearSec), new Vector2(380, 56));
        UIKit.Place((RectTransform)speedSlider.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(150, -4), new Vector2(380, 56));
        speedLabel = UIKit.Label("SpeedValue", tc.transform, "", 24, UIKit.Text);
        UIKit.Place(speedLabel.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(150, 14), new Vector2(380, 34));
        speedSlider.onValueChanged.AddListener(v => ApplySpeed(SliderToYear(v)));
        ApplySpeed(yearSec);

        // Planet dock (right)
        var dock = UIKit.Panel("Dock", t, 46, UIKit.Glass);
        var drt = dock.rectTransform;
        drt.anchorMin = new Vector2(0, 0); drt.anchorMax = new Vector2(1, 0); drt.pivot = new Vector2(0.5f, 0);
        drt.offsetMin = new Vector2(620, 36); drt.offsetMax = new Vector2(-40, 184);

        var viewport = UIKit.Rect("Viewport", dock.transform);
        UIKit.Stretch(viewport, 16, 16, 6, 6);
        viewport.gameObject.AddComponent<RectMask2D>();
        var content = UIKit.Rect("Content", viewport);
        content.anchorMin = new Vector2(0, 0); content.anchorMax = new Vector2(0, 1); content.pivot = new Vector2(0, 0.5f);
        var hl = content.gameObject.AddComponent<HorizontalLayoutGroup>();
        hl.spacing = 6; hl.childControlWidth = false; hl.childControlHeight = false; hl.childForceExpandWidth = false; hl.childAlignment = TextAnchor.MiddleLeft;
        hl.padding = new RectOffset(4, 4, 0, 0);
        var fitter = content.gameObject.AddComponent<ContentSizeFitter>(); fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        var scroll = dock.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport; scroll.content = content; scroll.horizontal = true; scroll.vertical = false;
        scroll.movementType = ScrollRect.MovementType.Elastic; scroll.scrollSensitivity = 30;

        for (int i = 0; i < PlanetInfo.All.Length; i++) DockItem(content, i);

        bottomBar.SetVisible(true, true);
    }

    void DockItem(Transform parent, int index)
    {
        var info = PlanetInfo.All[index];
        var item = UIKit.Rect(info.name, parent);
        item.sizeDelta = new Vector2(128, 136);
        var hit = item.gameObject.AddComponent<Image>(); hit.color = new Color(0, 0, 0, 0);
        var b = item.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None;
        item.gameObject.AddComponent<PressFeedback>();
        int idx = index;
        UIKit.Click(b, () => OpenPlanet(idx), true);

        var ring = UIKit.Img("Ring", item, UIKit.RoundedStroke(46, 3), new Color(info.accent.r, info.accent.g, info.accent.b, 0f));
        UIKit.Place(ring.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -6), new Vector2(92, 92));
        dockRings[index] = ring;
        var glow = UIKit.Img("Glow", item, UIKit.Glow, new Color(info.accent.r, info.accent.g, info.accent.b, 0.30f));
        UIKit.Place(glow.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -52), new Vector2(120, 120));
        var art = info.Art;
        var icon = UIKit.Img("Art", item, art != null ? art : UIKit.Circle, art != null ? Color.white : info.accent);
        icon.preserveAspect = true;
        float sz = info.key == "Saturn" ? 96 : 72;
        UIKit.Place(icon.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -52), new Vector2(sz, sz));
        var label = UIKit.Label("Name", item, info.name, 22, UIKit.TextDim, false, TextAlignmentOptions.Center);
        label.fontStyle = FontStyles.Bold;
        UIKit.Place(label.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 4), new Vector2(128, 30));
    }

    void BuildInfoCard()
    {
        infoCard = Group("InfoCardGroup", safe, new Vector2(120, 0));
        var t = infoCard.transform;

        var card = UIKit.Panel("InfoCard", t, 44, new Color(0.05f, 0.08f, 0.17f, 0.90f));
        var crt = card.rectTransform;
        crt.anchorMin = new Vector2(1, 0); crt.anchorMax = new Vector2(1, 1); crt.pivot = new Vector2(1, 0.5f);
        crt.sizeDelta = new Vector2(760, -190); crt.anchoredPosition = new Vector2(-40, -60);

        cardAccentBar = UIKit.Img("Accent", card.transform, UIKit.Rounded(4), UIKit.Accent);
        UIKit.Place(cardAccentBar.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(48, -44), new Vector2(64, 8));

        cardKind = UIKit.Label("Kind", card.transform, "", 24, UIKit.Accent);
        cardKind.characterSpacing = 4; cardKind.fontStyle = FontStyles.Bold;
        UIKit.Place(cardKind.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(128, -30), new Vector2(380, 36));

        cardName = UIKit.Label("Name", card.transform, "", 96, UIKit.Text, true);
        cardName.textWrappingMode = TextWrappingModes.NoWrap;
        UIKit.Place(cardName.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(44, -70), new Vector2(440, 120));

        cardTagline = UIKit.Label("Tagline", card.transform, "", 28, UIKit.TextDim);
        cardTagline.lineSpacing = 4;
        UIKit.Place(cardTagline.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(48, -192), new Vector2(430, 80));

        cardGlow = UIKit.Img("ArtGlow", card.transform, UIKit.Glow, new Color(1, 1, 1, 0.3f));
        UIKit.Place(cardGlow.rectTransform, new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(-150, -150), new Vector2(360, 360));
        cardArt = UIKit.Img("Art", card.transform, null, Color.white);
        cardArt.preserveAspect = true;
        UIKit.Place(cardArt.rectTransform, new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(-150, -150), new Vector2(220, 220));

        // stats grid 2x3
        var grid = UIKit.Rect("Stats", card.transform);
        grid.anchorMin = new Vector2(0, 1); grid.anchorMax = new Vector2(1, 1); grid.pivot = new Vector2(0.5f, 1);
        grid.offsetMin = new Vector2(44, 0); grid.offsetMax = new Vector2(-44, 0);
        grid.anchoredPosition = new Vector2(0, -300); grid.sizeDelta = new Vector2(-88, 300);
        var gl = grid.gameObject.AddComponent<GridLayoutGroup>();
        gl.cellSize = new Vector2(330, 90); gl.spacing = new Vector2(12, 12); gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount; gl.constraintCount = 2;
        for (int i = 0; i < 6; i++)
        {
            var cell = UIKit.Panel("Stat" + i, grid, 20, new Color(1, 1, 1, 0.05f), false);
            statLabels[i] = UIKit.Label("L", cell.transform, "", 20, UIKit.TextFaint);
            statLabels[i].characterSpacing = 2; statLabels[i].fontStyle = FontStyles.Bold;
            UIKit.Stretch(statLabels[i].rectTransform, 22, 12, 10, 50);
            statValues[i] = UIKit.Label("V", cell.transform, "", 28, UIKit.Text);
            statValues[i].fontStyle = FontStyles.Bold; statValues[i].textWrappingMode = TextWrappingModes.NoWrap;
            statValues[i].enableAutoSizing = true; statValues[i].fontSizeMin = 18; statValues[i].fontSizeMax = 28;
            UIKit.Stretch(statValues[i].rectTransform, 22, 12, 40, 10);
        }

        // fact box
        var fact = UIKit.Panel("Fact", card.transform, 24, new Color(1, 1, 1, 0.06f), false);
        var frt = fact.rectTransform;
        frt.anchorMin = new Vector2(0, 0); frt.anchorMax = new Vector2(1, 1);
        frt.offsetMin = new Vector2(44, 132); frt.offsetMax = new Vector2(-44, -620);
        var fl = UIKit.Label("FactTitle", fact.transform, "DID YOU KNOW?", 20, UIKit.Warm);
        fl.characterSpacing = 4; fl.fontStyle = FontStyles.Bold;
        UIKit.Place(fl.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -16), new Vector2(400, 30));
        cardFact = UIKit.Label("FactText", fact.transform, "", 25, UIKit.Text);
        cardFact.lineSpacing = 6; cardFact.enableAutoSizing = true; cardFact.fontSizeMin = 18; cardFact.fontSizeMax = 26;
        UIKit.Stretch(cardFact.rectTransform, 24, 24, 54, 16);

        // nav row
        var prev = UIKit.Button("Prev", card.transform, null, UIKit.Icon.ChevronLeft, new Vector2(92, 92));
        UIKit.Place(prev.bg.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(40, 28), new Vector2(92, 92));
        UIKit.Click(prev.button, () => Step(-1));
        var next = UIKit.Button("Next", card.transform, null, UIKit.Icon.ChevronRight, new Vector2(92, 92));
        UIKit.Place(next.bg.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(144, 28), new Vector2(92, 92));
        UIKit.Click(next.button, () => Step(1));
        var backSys = UIKit.Button("BackToSystem", card.transform, "Back to system", UIKit.Icon.Orbit, new Vector2(400, 92), UIKit.Accent, 28);
        backSys.icon.color = UIKit.Bg; backSys.label.color = UIKit.Bg;
        UIKit.Place(backSys.bg.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-40, 28), new Vector2(400, 92));
        UIKit.Click(backSys.button, CloseCard);

        infoCard.SetVisible(false, true);
    }

    void BuildARGuide()
    {
        arGuide = Group("ARGuide", canvas.transform, Vector2.zero);
        var t = arGuide.transform;
        var dim = UIKit.Img("Dim", t, null, new Color(0.01f, 0.02f, 0.06f, 0.45f));
        UIKit.Stretch(dim.rectTransform);

        var frame = UIKit.Img("ScanFrame", t, UIKit.IconSprite(UIKit.Icon.Scan), new Color(1, 1, 1, 0.9f));
        UIKit.Place(frame.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 150), new Vector2(420, 420));
        var pulse = frame.gameObject.AddComponent<UIPulse>(); pulse.speed = 2.4f; pulse.minScale = 0.92f; pulse.maxScale = 1.04f;

        var card = UIKit.Panel("GuideCard", t, 40, new Color(0.05f, 0.08f, 0.17f, 0.94f));
        UIKit.Place(card.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 50), new Vector2(1500, 360));

        var thumbFrame = UIKit.Panel("Thumb", card.transform, 20, Color.white, false);
        UIKit.Place(thumbFrame.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(40, 0), new Vector2(480, 260));
        var tex = Resources.Load<Texture2D>("solartracker");
        if (tex != null)
        {
            var raw = UIKit.Rect("Img", thumbFrame.transform).gameObject.AddComponent<RawImage>();
            raw.texture = tex; raw.raycastTarget = false;
            UIKit.Stretch(raw.rectTransform, 10, 10, 10, 10);
            var fit = raw.gameObject.AddComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent; fit.aspectRatio = (float)tex.width / tex.height;
        }

        var title = UIKit.Label("Title", card.transform, "POINT YOUR CAMERA AT THE MARKER", 44, UIKit.Text, true);
        UIKit.Place(title.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(560, -36), new Vector2(900, 64));
        var body = UIKit.Label("Body", card.transform,
            "AR mode needs this <b>Solar Tracker</b> image. Your phone can't scan its own screen, so open it on a computer or second phone, or print it. Hold your phone <b>30–60 cm</b> away until the planets appear.",
            27, UIKit.TextDim);
        body.lineSpacing = 6; body.richText = true;
        UIKit.Place(body.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(560, -108), new Vector2(900, 130));

        var show = UIKit.Button("ShowMarker", card.transform, "View marker", UIKit.Icon.Image, new Vector2(320, 88), null, 26);
        UIKit.Place(show.bg.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(560, 36), new Vector2(320, 88));
        UIKit.Click(show.button, () => markerSheet.SetVisible(true));
        var use3d = UIKit.Button("Use3D", card.transform, "Use 3D mode instead", UIKit.Icon.Orbit, new Vector2(420, 88), UIKit.Accent, 26);
        use3d.icon.color = UIKit.Bg; use3d.label.color = UIKit.Bg;
        UIKit.Place(use3d.bg.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(900, 36), new Vector2(420, 88));
        UIKit.Click(use3d.button, () => SetMode(SolarViewController.Mode.Free, false));
        var close = UIKit.Button("Close", card.transform, null, UIKit.Icon.Close, new Vector2(76, 76));
        UIKit.Place(close.bg.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -24), new Vector2(76, 76));
        UIKit.Click(close.button, () => arGuide.SetVisible(false));

        arGuide.SetVisible(false, true);
    }

    void BuildToasts()
    {
        hint = Group("Hint", safe, new Vector2(0, 30));
        var h = UIKit.Panel("Chip", hint.transform, 36, UIKit.Glass);
        UIKit.Place(h.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -150), new Vector2(980, 72));
        var hl = UIKit.Label("Text", h.transform, "Tap a planet to explore   ·   Drag to rotate   ·   Pinch to zoom", 26, UIKit.Text, false, TextAlignmentOptions.Center);
        UIKit.Stretch(hl.rectTransform, 20, 20, 0, 0);
        hint.SetVisible(false, true);

        foundToast = Group("Found", safe, new Vector2(0, 30));
        var f = UIKit.Panel("Chip", foundToast.transform, 36, new Color(0.10f, 0.35f, 0.25f, 0.92f));
        UIKit.Place(f.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -150), new Vector2(520, 72));
        var fl = UIKit.Label("Text", f.transform, "Marker found — enjoy the view!", 26, UIKit.Text, false, TextAlignmentOptions.Center);
        UIKit.Stretch(fl.rectTransform, 20, 20, 0, 0);
        foundToast.SetVisible(false, true);

        lostBanner = Group("Lost", safe, new Vector2(0, 30));
        var l = UIKit.Panel("Chip", lostBanner.transform, 36, new Color(0.40f, 0.20f, 0.08f, 0.92f));
        UIKit.Place(l.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -150), new Vector2(720, 72));
        var ll = UIKit.Label("Text", l.transform, "Marker lost — point the camera back at it", 26, UIKit.Text, false, TextAlignmentOptions.Center);
        UIKit.Stretch(ll.rectTransform, 20, 20, 0, 0);
        lostBanner.SetVisible(false, true);
    }

    UIFader Sheet(string name, string title, Vector2 size, out RectTransform body)
    {
        var dim = UIKit.Img(name, canvas.transform, null, new Color(0.01f, 0.02f, 0.06f, 0.75f), true);
        UIKit.Stretch(dim.rectTransform);
        dim.gameObject.AddComponent<CanvasGroup>();
        var fader = dim.gameObject.AddComponent<UIFader>(); fader.hiddenOffset = Vector2.zero;
        var card = UIKit.Panel("Card", dim.transform, 40, new Color(0.07f, 0.10f, 0.20f, 0.97f));
        UIKit.Place(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
        var t = UIKit.Label("Title", card.transform, title, 52, UIKit.Text, true);
        UIKit.Place(t.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(56, -40), new Vector2(size.x - 200, 76));
        var close = UIKit.Button("Close", card.transform, null, UIKit.Icon.Close, new Vector2(84, 84));
        UIKit.Place(close.bg.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-36, -36), new Vector2(84, 84));
        UIKit.Click(close.button, () => fader.SetVisible(false));
        body = UIKit.Rect("Body", card.transform);
        UIKit.Stretch(body, 56, 56, 140, 50);
        fader.SetVisible(false, true);
        return fader;
    }

    UIFader BuildSettingsSheet()
    {
        RectTransform body;
        var f = Sheet("Settings", "SETTINGS", new Vector2(960, 520), out body);
        var am = AudioManager.Instance;
        SettingRow(body, "Music", 0, am ? am.MusicVolume : 0.8f, v => { if (AudioManager.Instance) AudioManager.Instance.SetMusicVolume(v); });
        SettingRow(body, "Sound effects", 1, am ? am.SFXVolume : 1f, v => { if (AudioManager.Instance) AudioManager.Instance.SetSFXVolume(v); });
        var menu = UIKit.Button("Menu", body, "Main menu", UIKit.Icon.Back, new Vector2(320, 88), null, 26);
        UIKit.Place(menu.bg.rectTransform, new Vector2(0, 0), new Vector2(0, 0), Vector2.zero, new Vector2(320, 88));
        UIKit.Click(menu.button, GoToMenu);
        return f;
    }

    void SettingRow(RectTransform body, string label, int row, float value, System.Action<float> onChange)
    {
        float y = -row * 110;
        var l = UIKit.Label(label, body, label, 32, UIKit.Text);
        UIKit.Place(l.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, y - 10), new Vector2(300, 60));
        var s = UIKit.Slider(label + "Slider", body, 0, 1, value, new Vector2(440, 60));
        UIKit.Place((RectTransform)s.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-110, y - 10), new Vector2(440, 60));
        var val = UIKit.Label("Val", body, Mathf.RoundToInt(value * 100) + "%", 28, UIKit.TextDim, false, TextAlignmentOptions.Right);
        UIKit.Place(val.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(0, y - 10), new Vector2(100, 60));
        s.onValueChanged.AddListener(v => { onChange(v); val.text = Mathf.RoundToInt(v * 100) + "%"; });
    }

    UIFader BuildMarkerSheet()
    {
        RectTransform body;
        var f = Sheet("MarkerSheet", "SOLAR TRACKER MARKER", new Vector2(1400, 820), out body);
        var frame = UIKit.Panel("Frame", body, 24, Color.white, false);
        UIKit.Place(frame.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(780, 400));
        var tex = Resources.Load<Texture2D>("solartracker");
        if (tex != null)
        {
            var raw = UIKit.Rect("Img", frame.transform).gameObject.AddComponent<RawImage>();
            raw.texture = tex; raw.raycastTarget = false;
            UIKit.Stretch(raw.rectTransform, 12, 12, 12, 12);
            var fit = raw.gameObject.AddComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent; fit.aspectRatio = (float)tex.width / tex.height;
        }
        var info = UIKit.Label("Info", body,
            "Put this image <b>on another screen or on paper</b> — your phone can't scan itself.\n\n•  Open it on your computer or another phone\n•  Or print it (A5 or bigger)\n\nKeep it flat and well lit, then hold your phone 30–60 cm away.",
            27, UIKit.TextDim);
        info.lineSpacing = 6; info.richText = true;
        UIKit.Place(info.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), Vector2.zero, new Vector2(480, 520));
        return f;
    }

    // ================= Behaviour =================
    void SetMode(SolarViewController.Mode mode, bool initial)
    {
        CloseCard();
        view.SetMode(mode);
        bool ar = mode == SolarViewController.Mode.AR;

        // segmented control
        var hrt = modeHighlight.rectTransform;
        StopCoroutine("SlideHighlight");
        StartCoroutine(SlideHighlight(ar ? 6f : 210f, initial));
        modeAR.color = ar ? UIKit.Bg : UIKit.Text;
        modeFree.color = ar ? UIKit.Text : UIKit.Bg;

        // camera feed only in AR mode; deep-space background in 3D mode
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

    IEnumerator SlideHighlight(float x, bool instant)
    {
        var rt = modeHighlight.rectTransform;
        if (instant) { rt.anchoredPosition = new Vector2(x, 0); yield break; }
        while (Mathf.Abs(rt.anchoredPosition.x - x) > 0.5f)
        {
            rt.anchoredPosition = new Vector2(Mathf.Lerp(rt.anchoredPosition.x, x, 1f - Mathf.Exp(-16f * Time.unscaledDeltaTime)), 0);
            yield return null;
        }
        rt.anchoredPosition = new Vector2(x, 0);
    }

    void SetCameraFeed(bool on)
    {
        var vb = Vuforia.VuforiaBehaviour.Instance;
        try
        {
            if (vb != null && vb.VideoBackground != null)
            {
                if (on) vb.VideoBackground.StartVideoBackgroundRendering();
                else vb.VideoBackground.StopVideoBackgroundRendering();
            }
        }
        catch (System.Exception e) { Debug.LogWarning("Video background toggle failed: " + e.Message); }

        if (arCamera != null)
        {
            if (on) { arCamera.clearFlags = clearFlagsAR; arCamera.backgroundColor = clearColorAR; }
            else { arCamera.clearFlags = CameraClearFlags.SolidColor; arCamera.backgroundColor = new Color(0.01f, 0.015f, 0.04f, 1f); }
        }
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
            StartCoroutine(Toast(foundToast, 2.2f));
            if (!everTracked) StartCoroutine(ShowHintAfter(2.6f));
            everTracked = true;
            // Vuforia re-enables everything under the marker; respect the orbit toggle.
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

    IEnumerator Toast(UIFader f, float seconds)
    {
        f.SetVisible(true);
        float t = 0; while (t < seconds) { t += Time.unscaledDeltaTime; yield return null; }
        f.SetVisible(false);
    }

    void ShowHint() { StopCoroutine("HintRoutine"); StartCoroutine("HintRoutine"); }
    IEnumerator HintRoutine() { yield return Toast(hint, 5f); }
    IEnumerator HideHintLater() { yield return null; if (view.CurrentMode == SolarViewController.Mode.Free) ShowHint(); }
    IEnumerator ShowHintAfter(float d) { float t = 0; while (t < d) { t += Time.unscaledDeltaTime; yield return null; } ShowHint(); }

    void OpenPlanet(int index)
    {
        if (index < 0 || index >= PlanetInfo.All.Length) return;
        if (view.planets[index] == null) return;
        var info = PlanetInfo.All[index];

        cardName.text = info.name.ToUpper();
        cardKind.text = info.kind.ToUpper();
        cardKind.color = info.accent;
        cardAccentBar.color = info.accent;
        cardTagline.text = info.tagline;
        var art = info.Art;
        cardArt.sprite = art != null ? art : UIKit.Circle;
        cardArt.color = art != null ? Color.white : info.accent;
        cardArt.rectTransform.sizeDelta = info.key == "Saturn" ? new Vector2(300, 300) : new Vector2(220, 220);
        cardGlow.color = new Color(info.accent.r, info.accent.g, info.accent.b, 0.45f);
        for (int i = 0; i < 6; i++)
        {
            bool has = i < info.stats.GetLength(0);
            statLabels[i].transform.parent.gameObject.SetActive(has);
            if (!has) continue;
            statLabels[i].text = info.stats[i, 0].ToUpper();
            statValues[i].text = info.stats[i, 1];
        }
        cardFact.text = info.fact;

        for (int i = 0; i < dockRings.Length; i++)
            if (dockRings[i]) { var c = PlanetInfo.All[i].accent; dockRings[i].color = new Color(c.r, c.g, c.b, i == index ? 1f : 0f); }

        view.Focus(index);
        infoCard.SetVisible(true);
        bottomBar.SetVisible(false);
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
        if (infoCard != null) infoCard.SetVisible(false);
        if (bottomBar != null) bottomBar.SetVisible(true);
        for (int i = 0; i < dockRings.Length; i++) if (dockRings[i]) { var c = dockRings[i].color; c.a = 0; dockRings[i].color = c; }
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
        orbitsBtn.icon.color = orbitsOn ? UIKit.Text : UIKit.TextFaint;
        orbitsBtn.bg.color = orbitsOn ? UIKit.GlassHi : new Color(0.05f, 0.07f, 0.12f, 0.6f);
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
        speedLabel.text = "1 Earth year = <b>" + (yearSec >= 60f ? (yearSec / 60f).ToString("0.#") + " min" : yearSec.ToString("0") + " s") + "</b>";
    }

    void GoToMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }

    void Update()
    {
        // simulated time readout
        if (GlobalSpeedController.Instance != null)
        {
            simYears += Time.deltaTime / Mathf.Max(0.01f, GlobalSpeedController.Instance.earthYearSimTime);
            if (timeLabel) timeLabel.text = "SIM TIME  " + simYears.ToString("0.00") + " YEARS";
        }

        // The bottom bar hides behind the marker guide and while a planet card is open.
        if (bottomBar != null && arGuide != null && infoCard != null)
        {
            bool wantBar = !arGuide.IsVisible && !infoCard.IsVisible;
            if (bottomBar.IsVisible != wantBar) bottomBar.SetVisible(wantBar);
        }

        // Android back button
        var kb = UnityEngine.InputSystem.Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame)
        {
            if (settingsSheet.IsVisible) settingsSheet.SetVisible(false);
            else if (markerSheet.IsVisible) markerSheet.SetVisible(false);
            else if (infoCard.IsVisible) CloseCard();
            else GoToMenu();
        }
    }
}
