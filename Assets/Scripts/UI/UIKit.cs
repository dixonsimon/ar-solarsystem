using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// Small code-first UI toolkit: theme colours, procedurally generated sprites
/// (rounded panels, circles, glows, vector icons) and factory helpers so the
/// menu and HUD share one consistent look without hand-made art.
public static class UIKit
{
    // ---------- Theme ----------
    public static readonly Color Bg        = new Color(0.03f, 0.05f, 0.11f, 1f);
    public static readonly Color Glass     = new Color(0.07f, 0.10f, 0.20f, 0.78f);
    public static readonly Color GlassHi   = new Color(0.12f, 0.17f, 0.32f, 0.88f);
    public static readonly Color Stroke    = new Color(0.55f, 0.75f, 1f, 0.22f);
    public static readonly Color Accent    = new Color(0.33f, 0.80f, 1f, 1f);     // cyan
    public static readonly Color Accent2   = new Color(0.62f, 0.45f, 1f, 1f);     // violet
    public static readonly Color Warm      = new Color(1f, 0.70f, 0.30f, 1f);     // sun gold
    public static readonly Color Danger    = new Color(1f, 0.38f, 0.42f, 1f);
    public static readonly Color Text      = new Color(0.94f, 0.96f, 1f, 1f);
    public static readonly Color TextDim   = new Color(0.70f, 0.77f, 0.90f, 1f);
    public static readonly Color TextFaint = new Color(0.55f, 0.62f, 0.78f, 1f);

    static TMP_FontAsset bodyFont, displayFont;
    public static TMP_FontAsset BodyFont
    {
        get
        {
            if (bodyFont == null) bodyFont = TMP_Settings.defaultFontAsset;
            if (bodyFont == null) bodyFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            return bodyFont;
        }
    }
    public static TMP_FontAsset DisplayFont
    {
        get
        {
            if (displayFont == null) displayFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/Anton SDF");
            if (displayFont == null) displayFont = BodyFont;
            return displayFont;
        }
    }

    // ---------- Procedural sprites ----------
    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    /// 9-sliced rounded rectangle (white, tint with Image.color).
    public static Sprite Rounded(int radius)
    {
        string key = "r" + radius;
        Sprite s;
        if (cache.TryGetValue(key, out s) && s != null) return s;
        int size = radius * 2 + 4;
        var tex = NewTex(size, size);
        var px = new Color32[size * size];
        float r = radius;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float cx = Mathf.Clamp(x + 0.5f, r + 2, size - r - 2);
                float cy = Mathf.Clamp(y + 0.5f, r + 2, size - r - 2);
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy)) - r;
                float a = Mathf.Clamp01(0.5f - d);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
        tex.SetPixels32(px); tex.Apply(false, true);
        float b = radius + 2;
        s = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        s.name = key; cache[key] = s; return s;
    }

    /// Rounded outline ring (for borders), 9-sliced.
    public static Sprite RoundedStroke(int radius, float thickness)
    {
        string key = "rs" + radius + "_" + thickness;
        Sprite s;
        if (cache.TryGetValue(key, out s) && s != null) return s;
        int size = radius * 2 + 4;
        var tex = NewTex(size, size);
        var px = new Color32[size * size];
        float r = radius;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float cx = Mathf.Clamp(x + 0.5f, r + 2, size - r - 2);
                float cy = Mathf.Clamp(y + 0.5f, r + 2, size - r - 2);
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy)) - r;
                float outer = Mathf.Clamp01(0.5f - d);
                float inner = Mathf.Clamp01(0.5f - (d + thickness));
                px[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(outer - inner) * 255));
            }
        tex.SetPixels32(px); tex.Apply(false, true);
        float b = radius + 2;
        s = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        s.name = key; cache[key] = s; return s;
    }

    public static Sprite Circle { get { return Get("circle", 128, (u, v) => Mathf.Clamp01((0.5f - Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f))) * 128f)); } }

    /// Soft radial glow.
    public static Sprite Glow { get { return Get("glow", 128, (u, v) => { float d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2f; return Mathf.Pow(Mathf.Clamp01(1f - d), 2.2f); }); } }

    /// Vertical gradient (alpha 0 at top -> 1 at bottom).
    public static Sprite FadeUp { get { return Get("fadeup", 64, (u, v) => Mathf.SmoothStep(0f, 1f, 1f - v)); } }

    /// Radial vignette (transparent centre, dark edges).
    public static Sprite Vignette { get { return Get("vignette", 256, (u, v) => { float d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 1.45f; return Mathf.SmoothStep(0f, 1f, d); }); } }

    static Sprite Get(string key, int size, Func<float, float, float> alpha)
    {
        Sprite s;
        if (cache.TryGetValue(key, out s) && s != null) return s;
        var tex = NewTex(size, size);
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                px[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alpha((x + 0.5f) / size, (y + 0.5f) / size)) * 255));
        tex.SetPixels32(px); tex.Apply(false, true);
        s = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100);
        s.name = key; cache[key] = s; return s;
    }

    static Texture2D NewTex(int w, int h)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
        t.wrapMode = TextureWrapMode.Clamp;
        t.filterMode = FilterMode.Bilinear;
        return t;
    }

    // ---------- Vector icons ----------
    public enum Icon { Back, Close, Play, Pause, Gear, Orbit, Reset, Camera, Cube, Info, Help, Image, Power, ChevronLeft, ChevronRight, Speed, Scan }

    public static Sprite IconSprite(Icon icon)
    {
        string key = "icon_" + icon;
        Sprite s;
        if (cache.TryGetValue(key, out s) && s != null) return s;
        const int N = 128;
        var tex = NewTex(N, N);
        var px = new Color32[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                var p = new Vector2((x + 0.5f) / N, (y + 0.5f) / N);
                float d = IconSdf(icon, p) * N;           // distance in pixels
                float a = Mathf.Clamp01(0.5f - d);
                px[y * N + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
        tex.SetPixels32(px); tex.Apply(false, true);
        s = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100);
        s.name = key; cache[key] = s; return s;
    }

    const float W = 0.055f; // stroke half-width (uv)

    static float Seg(Vector2 p, Vector2 a, Vector2 b, float w)
    {
        Vector2 pa = p - a, ba = b - a;
        float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
        return (pa - ba * h).magnitude - w;
    }
    static float Ring(Vector2 p, Vector2 c, float r, float w) { return Mathf.Abs((p - c).magnitude - r) - w; }
    static float Disc(Vector2 p, Vector2 c, float r) { return (p - c).magnitude - r; }
    static float Box(Vector2 p, Vector2 c, Vector2 half, float round)
    {
        Vector2 q = new Vector2(Mathf.Abs(p.x - c.x), Mathf.Abs(p.y - c.y)) - half + new Vector2(round, round);
        return new Vector2(Mathf.Max(q.x, 0), Mathf.Max(q.y, 0)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0) - round;
    }
    static float Tri(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
    {
        // signed distance to triangle (negative inside)
        Vector2 e0 = b - a, e1 = c - b, e2 = a - c;
        Vector2 v0 = p - a, v1 = p - b, v2 = p - c;
        Vector2 pq0 = v0 - e0 * Mathf.Clamp01(Vector2.Dot(v0, e0) / Vector2.Dot(e0, e0));
        Vector2 pq1 = v1 - e1 * Mathf.Clamp01(Vector2.Dot(v1, e1) / Vector2.Dot(e1, e1));
        Vector2 pq2 = v2 - e2 * Mathf.Clamp01(Vector2.Dot(v2, e2) / Vector2.Dot(e2, e2));
        float s = Mathf.Sign(e0.x * e2.y - e0.y * e2.x);
        Vector2 d = Vector2.Min(Vector2.Min(new Vector2(pq0.sqrMagnitude, s * (v0.x * e0.y - v0.y * e0.x)),
                                            new Vector2(pq1.sqrMagnitude, s * (v1.x * e1.y - v1.y * e1.x))),
                                            new Vector2(pq2.sqrMagnitude, s * (v2.x * e2.y - v2.y * e2.x)));
        return -Mathf.Sqrt(d.x) * Mathf.Sign(d.y);
    }
    static float Min(params float[] v) { float m = v[0]; for (int i = 1; i < v.Length; i++) m = Mathf.Min(m, v[i]); return m; }

    static float IconSdf(Icon icon, Vector2 p)
    {
        Vector2 c = new Vector2(0.5f, 0.5f);
        switch (icon)
        {
            case Icon.Back:
            case Icon.ChevronLeft:
                return Min(Seg(p, new Vector2(0.60f, 0.24f), new Vector2(0.36f, 0.5f), W), Seg(p, new Vector2(0.36f, 0.5f), new Vector2(0.60f, 0.76f), W));
            case Icon.ChevronRight:
                return Min(Seg(p, new Vector2(0.40f, 0.24f), new Vector2(0.64f, 0.5f), W), Seg(p, new Vector2(0.64f, 0.5f), new Vector2(0.40f, 0.76f), W));
            case Icon.Close:
                return Min(Seg(p, new Vector2(0.28f, 0.28f), new Vector2(0.72f, 0.72f), W), Seg(p, new Vector2(0.28f, 0.72f), new Vector2(0.72f, 0.28f), W));
            case Icon.Play:
                return Tri(p, new Vector2(0.34f, 0.24f), new Vector2(0.34f, 0.76f), new Vector2(0.78f, 0.5f)) - 0.02f;
            case Icon.Pause:
                return Min(Box(p, new Vector2(0.37f, 0.5f), new Vector2(0.07f, 0.24f), 0.03f), Box(p, new Vector2(0.63f, 0.5f), new Vector2(0.07f, 0.24f), 0.03f));
            case Icon.Gear:
                {
                    float ang = Mathf.Atan2(p.y - 0.5f, p.x - 0.5f);
                    float r = 0.30f + 0.06f * Mathf.Clamp(Mathf.Cos(ang * 8f) * 3f, -1f, 1f);
                    float outer = (p - c).magnitude - r;
                    float hole = 0.11f - (p - c).magnitude;
                    return Mathf.Max(outer, hole);
                }
            case Icon.Orbit:
                {
                    // tilted orbit ring with a sun in the middle and a planet riding the ring
                    Vector2 q = p - c;
                    float a = 25f * Mathf.Deg2Rad;
                    q = new Vector2(q.x * Mathf.Cos(a) + q.y * Mathf.Sin(a), -q.x * Mathf.Sin(a) + q.y * Mathf.Cos(a));
                    q.y *= 2.6f;
                    float ell = Mathf.Abs(q.magnitude - 0.40f) - W * 0.75f;
                    Vector2 planet = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.385f;
                    float gap = Disc(p, c, 0.20f);
                    if (gap < 0) ell = Mathf.Max(ell, -gap); // ring passes behind the sun
                    return Min(ell, Disc(p, c, 0.13f), Disc(p, planet, 0.075f));
                }
            case Icon.Reset:
                {
                    float ring = Ring(p, c, 0.27f, W);
                    float ang = Mathf.Atan2(p.y - 0.5f, p.x - 0.5f) * Mathf.Rad2Deg;
                    if (ang > 60f && ang < 120f) ring = 1f; // gap at top
                    float head = Tri(p, new Vector2(0.56f, 0.86f), new Vector2(0.56f, 0.66f), new Vector2(0.72f, 0.76f));
                    return Min(ring, head);
                }
            case Icon.Camera:
                {
                    float body = Mathf.Abs(Box(p, new Vector2(0.5f, 0.46f), new Vector2(0.32f, 0.22f), 0.06f)) - W * 0.8f;
                    float bump = Box(p, new Vector2(0.5f, 0.71f), new Vector2(0.10f, 0.05f), 0.02f);
                    return Min(body, Ring(p, new Vector2(0.5f, 0.46f), 0.10f, W * 0.8f), bump);
                }
            case Icon.Cube:
                {
                    Vector2 t = new Vector2(0.5f, 0.80f), l = new Vector2(0.22f, 0.64f), r = new Vector2(0.78f, 0.64f), m = new Vector2(0.5f, 0.48f);
                    Vector2 bl = new Vector2(0.22f, 0.32f), br = new Vector2(0.78f, 0.32f), b = new Vector2(0.5f, 0.16f);
                    float w = W * 0.8f;
                    return Min(Seg(p, t, l, w), Seg(p, t, r, w), Seg(p, l, m, w), Seg(p, r, m, w), Seg(p, m, b, w), Seg(p, l, bl, w), Seg(p, r, br, w), Seg(p, bl, b, w), Seg(p, br, b, w));
                }
            case Icon.Info:
                return Min(Ring(p, c, 0.36f, W * 0.8f), Seg(p, new Vector2(0.5f, 0.30f), new Vector2(0.5f, 0.52f), W), Disc(p, new Vector2(0.5f, 0.66f), 0.06f));
            case Icon.Help:
                {
                    float hook = Ring(p, new Vector2(0.5f, 0.62f), 0.13f, W * 0.9f);
                    if (p.y < 0.58f && p.x < 0.5f) hook = 1f;
                    return Min(Ring(p, c, 0.38f, W * 0.7f), hook, Seg(p, new Vector2(0.5f, 0.49f), new Vector2(0.5f, 0.40f), W * 0.9f), Disc(p, new Vector2(0.5f, 0.28f), 0.05f));
                }
            case Icon.Image:
                {
                    float frame = Mathf.Abs(Box(p, c, new Vector2(0.32f, 0.26f), 0.05f)) - W * 0.7f;
                    float mount = Tri(p, new Vector2(0.24f, 0.30f), new Vector2(0.48f, 0.58f), new Vector2(0.66f, 0.30f));
                    return Min(frame, mount, Disc(p, new Vector2(0.64f, 0.58f), 0.06f));
                }
            case Icon.Power:
                {
                    float ring = Ring(p, new Vector2(0.5f, 0.46f), 0.26f, W);
                    float ang = Mathf.Atan2(p.y - 0.46f, p.x - 0.5f) * Mathf.Rad2Deg;
                    if (ang > 55f && ang < 125f) ring = 1f;
                    return Min(ring, Seg(p, new Vector2(0.5f, 0.50f), new Vector2(0.5f, 0.80f), W));
                }
            case Icon.Speed:
                return Min(Tri(p, new Vector2(0.20f, 0.28f), new Vector2(0.20f, 0.72f), new Vector2(0.50f, 0.5f)), Tri(p, new Vector2(0.50f, 0.28f), new Vector2(0.50f, 0.72f), new Vector2(0.80f, 0.5f)));
            case Icon.Scan:
                {
                    float w = W * 0.9f;
                    return Min(Seg(p, new Vector2(0.18f, 0.36f), new Vector2(0.18f, 0.18f), w), Seg(p, new Vector2(0.18f, 0.18f), new Vector2(0.36f, 0.18f), w),
                               Seg(p, new Vector2(0.64f, 0.18f), new Vector2(0.82f, 0.18f), w), Seg(p, new Vector2(0.82f, 0.18f), new Vector2(0.82f, 0.36f), w),
                               Seg(p, new Vector2(0.82f, 0.64f), new Vector2(0.82f, 0.82f), w), Seg(p, new Vector2(0.82f, 0.82f), new Vector2(0.64f, 0.82f), w),
                               Seg(p, new Vector2(0.36f, 0.82f), new Vector2(0.18f, 0.82f), w), Seg(p, new Vector2(0.18f, 0.82f), new Vector2(0.18f, 0.64f), w),
                               Disc(p, c, 0.10f));
                }
        }
        return 1f;
    }

    // ---------- Factories ----------
    public static Canvas CreateCanvas(string name, int sortOrder)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortOrder;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 1f; // landscape: keep vertical sizes consistent
        EnsureEventSystem();
        return canvas;
    }

    public static void EnsureEventSystem()
    {
        if (EventSystem.current != null || UnityEngine.Object.FindAnyObjectByType<EventSystem>() != null) return;
        var es = new GameObject("EventSystem", typeof(EventSystem));
        es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
    }

    public static RectTransform Rect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = 5;
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        return rt;
    }

    public static RectTransform Stretch(RectTransform rt, float l = 0, float r = 0, float t = 0, float b = 0)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(l, b); rt.offsetMax = new Vector2(-r, -t);
        return rt;
    }

    public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = anchor; rt.pivot = pivot;
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        return rt;
    }

    public static Image Img(string name, Transform parent, Sprite sprite, Color color, bool raycast = false)
    {
        var rt = Rect(name, parent);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite; img.color = color; img.raycastTarget = raycast;
        if (sprite != null && sprite.border != Vector4.zero) img.type = Image.Type.Sliced;
        return img;
    }

    /// Glass card: translucent rounded panel with a faint outline.
    public static Image Panel(string name, Transform parent, int radius = 28, Color? fill = null, bool stroke = true)
    {
        var img = Img(name, parent, Rounded(radius), fill ?? Glass, true);
        if (stroke)
        {
            var s = Img("Stroke", img.transform, RoundedStroke(radius, 2f), Stroke);
            Stretch(s.rectTransform);
        }
        return img;
    }

    public static TextMeshProUGUI Label(string name, Transform parent, string text, float size, Color color, bool display = false, TextAlignmentOptions align = TextAlignmentOptions.Left)
    {
        var rt = Rect(name, parent);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.font = display ? DisplayFont : BodyFont;
        t.text = text; t.fontSize = size; t.color = color; t.alignment = align;
        t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.overflowMode = TextOverflowModes.Overflow;
        if (display) t.characterSpacing = 4f;
        return t;
    }

    public class ButtonRefs { public Button button; public Image bg; public TextMeshProUGUI label; public Image icon; }

    /// Pill/rounded button with optional icon and label.
    public static ButtonRefs Button(string name, Transform parent, string label, Icon? icon, Vector2 size, Color? fill = null, float fontSize = 30, int radius = 0)
    {
        var refs = new ButtonRefs();
        int rad = radius > 0 ? radius : Mathf.RoundToInt(Mathf.Min(size.x, size.y) / 2f);
        refs.bg = Panel(name, parent, Mathf.Min(rad, 64), fill ?? GlassHi);
        refs.bg.rectTransform.sizeDelta = size;
        refs.button = refs.bg.gameObject.AddComponent<Button>();
        refs.button.transition = Selectable.Transition.None;
        refs.bg.gameObject.AddComponent<PressFeedback>();

        bool hasLabel = !string.IsNullOrEmpty(label);
        if (icon.HasValue)
        {
            float isz = Mathf.Min(size.y * 0.5f, 56f);
            refs.icon = Img("Icon", refs.bg.transform, IconSprite(icon.Value), Text);
            if (hasLabel) Place(refs.icon.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(size.y * 0.32f, 0), new Vector2(isz, isz));
            else Place(refs.icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(isz, isz));
        }
        if (hasLabel)
        {
            refs.label = Label("Label", refs.bg.transform, label, fontSize, Text, false, TextAlignmentOptions.Center);
            refs.label.fontStyle = FontStyles.Bold;
            refs.label.textWrappingMode = TextWrappingModes.NoWrap;
            float left = icon.HasValue ? size.y * 0.32f + Mathf.Min(size.y * 0.5f, 56f) + 6 : 16;
            Stretch(refs.label.rectTransform, left, 16, 0, 0);
            if (icon.HasValue) refs.label.alignment = TextAlignmentOptions.Left;
        }
        return refs;
    }

    public static Slider Slider(string name, Transform parent, float min, float max, float value, Vector2 size)
    {
        var root = Rect(name, parent);
        root.sizeDelta = size;
        var slider = root.gameObject.AddComponent<Slider>();

        var bg = Img("Track", root, Rounded(8), new Color(1, 1, 1, 0.12f));
        bg.rectTransform.anchorMin = new Vector2(0, 0.5f); bg.rectTransform.anchorMax = new Vector2(1, 0.5f);
        bg.rectTransform.sizeDelta = new Vector2(0, 12);

        var fillArea = Rect("Fill Area", root);
        fillArea.anchorMin = new Vector2(0, 0.5f); fillArea.anchorMax = new Vector2(1, 0.5f);
        fillArea.sizeDelta = new Vector2(-24, 12);
        var fill = Img("Fill", fillArea, Rounded(8), Accent);
        fill.rectTransform.anchorMin = Vector2.zero; fill.rectTransform.anchorMax = new Vector2(0, 1);
        fill.rectTransform.sizeDelta = new Vector2(24, 0);

        var handleArea = Rect("Handle Slide Area", root);
        Stretch(handleArea, 18, 18, 0, 0);
        var handle = Img("Handle", handleArea, Circle, Color.white, true);
        handle.rectTransform.sizeDelta = new Vector2(40, 0);
        var glow = Img("Glow", handle.transform, Glow, new Color(Accent.r, Accent.g, Accent.b, 0.55f));
        Place(glow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(80, 80));
        glow.transform.SetAsFirstSibling();

        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
        slider.minValue = min; slider.maxValue = max; slider.value = value;
        return slider;
    }

    public static void Click(Button b, Action a, bool chime = false)
    {
        b.onClick.AddListener(() =>
        {
            if (AudioManager.Instance != null)
            {
                if (chime) AudioManager.Instance.PlayChimeSound(); else AudioManager.Instance.PlayClickSound();
            }
            a();
        });
    }
}

/// Subtle scale-down on press for every button (uses unscaled time so it works while paused).
public class PressFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    float target = 1f;
    public void OnPointerDown(PointerEventData e) { target = 0.94f; }
    public void OnPointerUp(PointerEventData e) { target = 1f; }
    public void OnPointerExit(PointerEventData e) { target = 1f; }
    void Update()
    {
        float s = Mathf.Lerp(transform.localScale.x, target, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
        transform.localScale = new Vector3(s, s, 1f);
    }
}

/// Fade + slide animation for panels (unscaled time).
[RequireComponent(typeof(CanvasGroup))]
public class UIFader : MonoBehaviour
{
    public Vector2 hiddenOffset = new Vector2(0, -40);
    public float speed = 10f;
    CanvasGroup cg; RectTransform rt; Vector2 shownPos; bool visible; bool init;

    public bool IsVisible { get { return visible; } }

    void Init()
    {
        if (init) return;
        init = true;
        cg = GetComponent<CanvasGroup>();
        rt = (RectTransform)transform;
        shownPos = rt.anchoredPosition;
    }

    public void SetVisible(bool v, bool instant = false)
    {
        Init();
        visible = v;
        if (v) gameObject.SetActive(true);
        cg.interactable = v; cg.blocksRaycasts = v;
        if (instant)
        {
            cg.alpha = v ? 1 : 0;
            rt.anchoredPosition = v ? shownPos : shownPos + hiddenOffset;
            if (!v) gameObject.SetActive(false);
        }
    }

    void Update()
    {
        Init();
        float k = 1f - Mathf.Exp(-speed * Time.unscaledDeltaTime);
        cg.alpha = Mathf.Lerp(cg.alpha, visible ? 1f : 0f, k);
        rt.anchoredPosition = Vector2.Lerp(rt.anchoredPosition, visible ? shownPos : shownPos + hiddenOffset, k);
        if (!visible && cg.alpha < 0.02f) gameObject.SetActive(false);
    }
}

/// Keeps content inside the device safe area (notches, rounded corners).
public class SafeArea : MonoBehaviour
{
    Rect last; RectTransform rt;
    void Awake() { rt = (RectTransform)transform; Apply(); }
    void Update() { if (Screen.safeArea != last) Apply(); }
    void Apply()
    {
        last = Screen.safeArea;
        if (Screen.width <= 0 || Screen.height <= 0) return;
        Vector2 min = last.position, max = last.position + last.size;
        min.x /= Screen.width; min.y /= Screen.height; max.x /= Screen.width; max.y /= Screen.height;
        rt.anchorMin = min; rt.anchorMax = max; rt.offsetMin = rt.offsetMax = Vector2.zero;
    }
}

/// Slowly pulses alpha/scale (for scan frames, hints).
public class UIPulse : MonoBehaviour
{
    public float speed = 2f, minScale = 0.96f, maxScale = 1.04f, minAlpha = 0.55f;
    Graphic g; Color baseColor;
    void Awake() { g = GetComponent<Graphic>(); if (g) baseColor = g.color; }
    void Update()
    {
        float t = (Mathf.Sin(Time.unscaledTime * speed) + 1f) * 0.5f;
        float s = Mathf.Lerp(minScale, maxScale, t);
        transform.localScale = new Vector3(s, s, 1);
        if (g) { var c = baseColor; c.a = baseColor.a * Mathf.Lerp(minAlpha, 1f, t); g.color = c; }
    }
}

/// Slow drift/zoom for background images.
public class UIDrift : MonoBehaviour
{
    public float amplitude = 0.04f, speed = 0.08f;
    void Update()
    {
        float t = Time.unscaledTime * speed;
        float s = 1.06f + Mathf.Sin(t) * amplitude;
        transform.localScale = new Vector3(s, s, 1);
        ((RectTransform)transform).anchoredPosition = new Vector2(Mathf.Sin(t * 0.7f) * 30f, Mathf.Cos(t * 0.5f) * 18f);
    }
}
