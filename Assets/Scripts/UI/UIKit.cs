using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// Code-first UI toolkit following Apple's dark-mode design language:
/// neutral surfaces + one accent, Inter type on an iOS-style scale, a fixed
/// radius scale with capsule controls, 2px line icons, and spring motion.
/// Canvas units: 1080 tall in landscape (~2.77 units per iOS point).
public static class UIKit
{
    // ---------- Colour (iOS dark system palette) ----------
    public static readonly Color Black      = new Color(0f, 0f, 0f, 1f);
    public static readonly Color Surface1   = Hex("#1C1C1E");             // elevated
    public static readonly Color Surface2   = Hex("#2C2C2E");             // further elevated
    public static readonly Color Surface3   = Hex("#3A3A3C");
    public static readonly Color Bar        = new Color(0.11f, 0.11f, 0.12f, 0.78f); // floating controls over 3D
    public static readonly Color Sheet      = new Color(0.11f, 0.11f, 0.12f, 0.97f);
    public static readonly Color Fill       = new Color(0.47f, 0.47f, 0.50f, 0.36f); // systemFill
    public static readonly Color Fill2      = new Color(0.47f, 0.47f, 0.50f, 0.32f);
    public static readonly Color Fill3      = new Color(0.46f, 0.46f, 0.50f, 0.24f);
    public static readonly Color Fill4      = new Color(0.46f, 0.46f, 0.50f, 0.18f);
    public static readonly Color Separator  = new Color(0.33f, 0.33f, 0.35f, 0.60f);
    public static readonly Color Label      = Hex("#F5F5F7");
    public static readonly Color Label2     = new Color(0.92f, 0.92f, 0.96f, 0.62f);
    public static readonly Color Label3     = new Color(0.92f, 0.92f, 0.96f, 0.32f);
    public static readonly Color Accent     = Hex("#0A84FF");             // the one accent: interactive / primary
    public static readonly Color Red        = Hex("#FF453A");
    public static readonly Color Green      = Hex("#30D158");
    public static readonly Color Thumb      = Hex("#636366");

    public static Color Hex(string h) { Color c; ColorUtility.TryParseHtmlString(h, out c); return c; }
    public static Color A(Color c, float a) { c.a = a; return c; }

    // ---------- Type scale (iOS sizes in pt * 2.77) ----------
    public enum Type { LargeTitle, Title1, Title2, Title3, Headline, Body, Callout, Subheadline, Footnote, Caption, Display }

    public static float Size(Type t)
    {
        switch (t)
        {
            case Type.Display:     return 128f;
            case Type.LargeTitle:  return 94f;
            case Type.Title1:      return 76f;
            case Type.Title2:      return 61f;
            case Type.Title3:      return 55f;
            case Type.Headline:    return 46f;
            case Type.Body:        return 46f;
            case Type.Callout:     return 43f;
            case Type.Subheadline: return 40f;
            case Type.Footnote:    return 36f;
            default:               return 33f;
        }
    }

    // TMP characterSpacing is in 1/100 em (Apple SF tracking, applied to Inter)
    static float Tracking(Type t)
    {
        switch (t)
        {
            case Type.Display:    return -1.5f;
            case Type.LargeTitle: return -0.8f;
            case Type.Title1:     return -0.5f;
            case Type.Title2:     return -0.8f;
            case Type.Title3:     return -1.2f;
            case Type.Headline:
            case Type.Body:       return -1.6f;
            case Type.Callout:    return -1.4f;
            case Type.Subheadline:return -1.0f;
            case Type.Footnote:   return -0.6f;
            default:              return 0f;
        }
    }

    public enum Weight { Regular, Medium, Semibold, Bold }

    static readonly Dictionary<Weight, TMP_FontAsset> fonts = new Dictionary<Weight, TMP_FontAsset>();
    public static TMP_FontAsset Font(Weight w)
    {
        TMP_FontAsset f;
        if (fonts.TryGetValue(w, out f) && f != null) return f;
        string n = w == Weight.Regular ? "Inter-Regular" : w == Weight.Medium ? "Inter-Medium" : w == Weight.Semibold ? "Inter-SemiBold" : "InterDisplay-Bold";
        f = Resources.Load<TMP_FontAsset>("Fonts/" + n + " SDF");
        if (f == null) f = TMP_Settings.defaultFontAsset;
        fonts[w] = f;
        return f;
    }

    static Weight DefaultWeight(Type t)
    {
        switch (t)
        {
            case Type.Display:
            case Type.LargeTitle: return Weight.Bold;
            case Type.Title1:
            case Type.Title2:
            case Type.Title3:
            case Type.Headline:   return Weight.Semibold;
            default:              return Weight.Regular;
        }
    }

    // ---------- Radius scale ----------
    public const int RSm = 28, RMd = 39, RLg = 50, RXl = 78, R2xl = 100; // 10/14/18/28/36 pt

    // ---------- Procedural sprites ----------
    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    /// 9-sliced rounded rectangle (white; tint with Image.color). Pass a large radius for capsules.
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
                // superellipse-ish corner (continuous curvature look)
                float dx = Mathf.Max(0, Mathf.Abs(x + 0.5f - size * 0.5f) - (size * 0.5f - r - 2));
                float dy = Mathf.Max(0, Mathf.Abs(y + 0.5f - size * 0.5f) - (size * 0.5f - r - 2));
                float n = 2.6f;
                float d = (Mathf.Pow(Mathf.Pow(dx, n) + Mathf.Pow(dy, n), 1f / n)) - r;
                px[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(0.5f - d) * 255));
            }
        tex.SetPixels32(px); tex.Apply(false, true);
        float b = radius + 2;
        s = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        s.name = key; cache[key] = s; return s;
    }

    /// Rounded outline (hairline borders / device outline), 9-sliced.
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
                float dx = Mathf.Max(0, Mathf.Abs(x + 0.5f - size * 0.5f) - (size * 0.5f - r - 2));
                float dy = Mathf.Max(0, Mathf.Abs(y + 0.5f - size * 0.5f) - (size * 0.5f - r - 2));
                float n = 2.6f;
                float d = (Mathf.Pow(Mathf.Pow(dx, n) + Mathf.Pow(dy, n), 1f / n)) - r;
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

    /// Vertical scrim: transparent at top -> opaque at bottom (flip Y for top scrims).
    public static Sprite Scrim { get { return Get("scrim", 64, (u, v) => Mathf.SmoothStep(0f, 1f, 1f - v)); } }

    /// Horizontal scrim: opaque at left -> transparent at right.
    public static Sprite ScrimH { get { return Get("scrimh", 64, (u, v) => Mathf.SmoothStep(0f, 1f, 1f - u)); } }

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

    // ---------- Line icons (Lucide-style: 24 grid, 2px round strokes) ----------
    public enum Icon { ChevronLeft, ChevronRight, Close, Play, Pause, Settings, Orbit, Reset, Camera, Cube, Help, Image, Scan, Phone, Rotate, Sparkle }

    public static Sprite IconSprite(Icon icon)
    {
        string key = "icon_" + icon;
        Sprite s;
        if (cache.TryGetValue(key, out s) && s != null) return s;
        const int N = 144;
        var tex = NewTex(N, N);
        var px = new Color32[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                // icon space: 24x24 grid, y down like SVG
                var p = new Vector2((x + 0.5f) / N * 24f, (1f - (y + 0.5f) / N) * 24f);
                float d = IconSdf(icon, p) * (N / 24f);
                px[y * N + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(0.5f - d) * 255));
            }
        tex.SetPixels32(px); tex.Apply(false, true);
        s = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100);
        s.name = key; cache[key] = s; return s;
    }

    const float SW = 1.0f; // half stroke width in 24-grid units (2px stroke)

    static Vector2 V(float x, float y) { return new Vector2(x, y); }
    static float Seg(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 pa = p - a, ba = b - a;
        float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
        return (pa - ba * h).magnitude - SW;
    }
    static float Poly(Vector2 p, params Vector2[] pts)
    {
        float m = float.MaxValue;
        for (int i = 0; i < pts.Length - 1; i++) m = Mathf.Min(m, Seg(p, pts[i], pts[i + 1]));
        return m;
    }
    static float Ring(Vector2 p, Vector2 c, float r) { return Mathf.Abs((p - c).magnitude - r) - SW; }
    static float Disc(Vector2 p, Vector2 c, float r) { return (p - c).magnitude - r; }
    static float Arc(Vector2 p, Vector2 c, float r, float fromDeg, float toDeg)
    {
        Vector2 q = p - c;
        float a = Mathf.Atan2(-q.y, q.x) * Mathf.Rad2Deg; // y-down -> standard angle
        a = (a + 360f) % 360f;
        float f = (fromDeg + 360f) % 360f, t = (toDeg + 360f) % 360f;
        bool inside = f <= t ? (a >= f && a <= t) : (a >= f || a <= t);
        if (inside) return Mathf.Abs(q.magnitude - r) - SW;
        Vector2 e1 = c + new Vector2(Mathf.Cos(f * Mathf.Deg2Rad), -Mathf.Sin(f * Mathf.Deg2Rad)) * r;
        Vector2 e2 = c + new Vector2(Mathf.Cos(t * Mathf.Deg2Rad), -Mathf.Sin(t * Mathf.Deg2Rad)) * r;
        return Mathf.Min((p - e1).magnitude, (p - e2).magnitude) - SW;
    }
    static float RRect(Vector2 p, Vector2 c, Vector2 half, float r)
    {
        Vector2 q = new Vector2(Mathf.Abs(p.x - c.x), Mathf.Abs(p.y - c.y)) - half + new Vector2(r, r);
        float d = new Vector2(Mathf.Max(q.x, 0), Mathf.Max(q.y, 0)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0) - r;
        return Mathf.Abs(d) - SW;
    }
    static float FilledTri(Vector2 p, Vector2 a, Vector2 b, Vector2 c, float round)
    {
        Vector2 e0 = b - a, e1 = c - b, e2 = a - c, v0 = p - a, v1 = p - b, v2 = p - c;
        Vector2 pq0 = v0 - e0 * Mathf.Clamp01(Vector2.Dot(v0, e0) / Vector2.Dot(e0, e0));
        Vector2 pq1 = v1 - e1 * Mathf.Clamp01(Vector2.Dot(v1, e1) / Vector2.Dot(e1, e1));
        Vector2 pq2 = v2 - e2 * Mathf.Clamp01(Vector2.Dot(v2, e2) / Vector2.Dot(e2, e2));
        float s = Mathf.Sign(e0.x * e2.y - e0.y * e2.x);
        Vector2 d = Vector2.Min(Vector2.Min(new Vector2(pq0.sqrMagnitude, s * (v0.x * e0.y - v0.y * e0.x)),
                                            new Vector2(pq1.sqrMagnitude, s * (v1.x * e1.y - v1.y * e1.x))),
                                            new Vector2(pq2.sqrMagnitude, s * (v2.x * e2.y - v2.y * e2.x)));
        return -Mathf.Sqrt(d.x) * Mathf.Sign(d.y) - round;
    }
    static float FilledRRect(Vector2 p, Vector2 c, Vector2 half, float r)
    {
        Vector2 q = new Vector2(Mathf.Abs(p.x - c.x), Mathf.Abs(p.y - c.y)) - half + new Vector2(r, r);
        return new Vector2(Mathf.Max(q.x, 0), Mathf.Max(q.y, 0)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0) - r;
    }
    static float Min(params float[] v) { float m = v[0]; for (int i = 1; i < v.Length; i++) m = Mathf.Min(m, v[i]); return m; }

    /// Circular arrow: a 300° arc with a chevron head at its end, pointing along the direction of travel.
    static float RotateArrow(Vector2 p, bool clockwise)
    {
        Vector2 c = V(12, 12.5f); float r = 8f;
        // standard angles (CCW, y-up). The gap sits at the top-right (cw) or top-left (ccw).
        float headAng = clockwise ? 50f : 130f;
        float arc = clockwise ? Arc(p, c, r, headAng - 300f, headAng) : Arc(p, c, r, headAng, headAng + 300f);
        float a = headAng * Mathf.Deg2Rad;
        Vector2 tip = c + new Vector2(Mathf.Cos(a), -Mathf.Sin(a)) * r;            // icon space is y-down
        Vector2 travel = clockwise ? new Vector2(Mathf.Sin(a), Mathf.Cos(a)) : new Vector2(-Mathf.Sin(a), -Mathf.Cos(a));
        travel = new Vector2(travel.x, travel.y).normalized;
        Vector2 perp = new Vector2(-travel.y, travel.x);
        Vector2 point = tip + travel * 3.2f, b1 = tip - travel * 1.6f + perp * 3.6f, b2 = tip - travel * 1.6f - perp * 3.6f;
        return Min(arc, FilledTri(p, point, b1, b2, 0.5f));
    }

    static float IconSdf(Icon icon, Vector2 p)
    {
        switch (icon)
        {
            case Icon.ChevronLeft:  return Poly(p, V(15, 18), V(9, 12), V(15, 6));
            case Icon.ChevronRight: return Poly(p, V(9, 18), V(15, 12), V(9, 6));
            case Icon.Close:        return Min(Seg(p, V(18, 6), V(6, 18)), Seg(p, V(6, 6), V(18, 18)));
            case Icon.Play:         return FilledTri(p, V(7.5f, 4.5f), V(7.5f, 19.5f), V(19.5f, 12), 0.9f);
            case Icon.Pause:        return Min(FilledRRect(p, V(8, 12), V(2.2f, 7.5f), 1.2f), FilledRRect(p, V(16, 12), V(2.2f, 7.5f), 1.2f));
            case Icon.Settings:
                {
                    // sliders-horizontal: reads as "settings" with clean strokes
                    return Min(Seg(p, V(3, 7), V(10, 7)), Seg(p, V(14, 7), V(21, 7)), Ring(p, V(12, 7), 2.2f),
                               Seg(p, V(3, 17), V(5, 17)), Seg(p, V(9, 17), V(21, 17)), Ring(p, V(7, 17), 2.2f));
                }
            case Icon.Orbit:
                // Lucide "orbit": centre body, an orbit broken where two planets sit
                return Min(Ring(p, V(12, 12), 3f),
                           Arc(p, V(12, 12), 9f, 32f, 178f), Arc(p, V(12, 12), 9f, 212f, 358f),
                           Ring(p, V(12, 12) + new Vector2(Mathf.Cos(15f * Mathf.Deg2Rad), -Mathf.Sin(15f * Mathf.Deg2Rad)) * 9f, 2.2f),
                           Ring(p, V(12, 12) + new Vector2(Mathf.Cos(195f * Mathf.Deg2Rad), -Mathf.Sin(195f * Mathf.Deg2Rad)) * 9f, 2.2f));
            case Icon.Reset: // rotate-ccw: open circle with an arrowhead at the top-left end
                return RotateArrow(p, false);
            case Icon.Camera:
                return Min(RRect(p, V(12, 13.5f), V(9.5f, 6.5f), 2.2f), Ring(p, V(12, 13.5f), 3.2f), Poly(p, V(8.5f, 7f), V(10f, 4.5f), V(14f, 4.5f), V(15.5f, 7f)));
            case Icon.Cube:
                return Min(Poly(p, V(12, 2.8f), V(20.5f, 7.4f), V(20.5f, 16.6f), V(12, 21.2f), V(3.5f, 16.6f), V(3.5f, 7.4f), V(12, 2.8f)),
                           Poly(p, V(3.5f, 7.4f), V(12, 12), V(20.5f, 7.4f)), Seg(p, V(12, 12), V(12, 21.2f)));
            case Icon.Help:
                return Min(Ring(p, V(12, 12), 9.5f), Arc(p, V(12, 9.6f), 2.6f, -70f, 180f), Seg(p, V(12, 12.2f), V(12, 13.4f)), Disc(p, V(12, 17), 1.15f));
            case Icon.Image:
                return Min(RRect(p, V(12, 12), V(9, 9), 2.2f), Ring(p, V(9, 9), 1.8f), Poly(p, V(21, 15), V(16, 10.2f), V(5, 21)));
            case Icon.Scan:
                return Min(Poly(p, V(3, 8), V(3, 5), V(5, 3), V(8, 3)), Poly(p, V(16, 3), V(19, 3), V(21, 5), V(21, 8)),
                           Poly(p, V(21, 16), V(21, 19), V(19, 21), V(16, 21)), Poly(p, V(8, 21), V(5, 21), V(3, 19), V(3, 16)));
            case Icon.Phone:
                return Min(RRect(p, V(12, 12), V(6.5f, 10), 2.2f), Seg(p, V(11, 18.2f), V(13, 18.2f)));
            case Icon.Rotate: // rotate-cw
                return RotateArrow(p, true);
            case Icon.Sparkle:
                {
                    Vector2 q = p - V(12, 12);
                    float d = Mathf.Pow(Mathf.Abs(q.x), 0.55f) + Mathf.Pow(Mathf.Abs(q.y), 0.55f) - Mathf.Pow(8.5f, 0.55f);
                    return d * 2.2f;
                }
        }
        return 1f;
    }

    // ---------- Factories ----------
    public static Canvas CreateCanvas(string name, int sortOrder, bool portrait = false)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortOrder;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = portrait ? new Vector2(1080, 1920) : new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = portrait ? 0f : 1f; // keep the short side constant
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

    /// Surface: rounded rectangle defined by fill contrast (no borders, no shadows).
    public static Image Surface(string name, Transform parent, int radius, Color fill, bool raycast = true)
    {
        return Img(name, parent, Rounded(radius), fill, raycast);
    }

    public static Image Hairline(string name, Transform parent)
    {
        return Img(name, parent, null, Separator);
    }

    public static TextMeshProUGUI Text(string name, Transform parent, string text, Type type, Color color, TextAlignmentOptions align = TextAlignmentOptions.TopLeft, Weight? weight = null)
    {
        var rt = Rect(name, parent);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.font = Font(weight ?? DefaultWeight(type));
        t.text = text; t.fontSize = Size(type); t.color = color; t.alignment = align;
        t.characterSpacing = Tracking(type);
        t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.overflowMode = TextOverflowModes.Overflow;
        t.lineSpacing = type == Type.Display || type == Type.LargeTitle ? -6f : (type == Type.Body || type == Type.Callout || type == Type.Subheadline ? 6f : 0f);
        return t;
    }

    public enum Style { Filled, Gray, Glass, Plain }

    public class ButtonRefs { public Button button; public Image bg; public TextMeshProUGUI label; public Image icon; public RectTransform rt; }

    /// Capsule button. Filled = the one primary action; Gray = secondary; Glass = floating control; Plain = text/icon only.
    public static ButtonRefs Button(string name, Transform parent, string label, Icon? icon, Style style, float height, float width = 0, Type type = Type.Headline)
    {
        var refs = new ButtonRefs();
        Color fill = style == Style.Filled ? Accent : style == Style.Gray ? Fill : style == Style.Glass ? Bar : new Color(0, 0, 0, 0);
        refs.bg = Img(name, parent, Rounded(Mathf.RoundToInt(height / 2f)), fill, true);
        refs.rt = refs.bg.rectTransform;
        refs.button = refs.bg.gameObject.AddComponent<Button>();
        refs.button.transition = Selectable.Transition.None;
        refs.bg.gameObject.AddComponent<PressFeedback>();

        Color fg = style == Style.Filled ? Color.white : style == Style.Plain ? Accent : Label;
        bool hasLabel = !string.IsNullOrEmpty(label);
        float isz = Mathf.Round(height * (hasLabel ? 0.42f : 0.46f));
        float pad = height * 0.42f;

        float labelW = 0;
        if (hasLabel)
        {
            refs.label = Text("Label", refs.bg.transform, label, type, fg, TextAlignmentOptions.Center, style == Style.Plain ? Weight.Regular : Weight.Semibold);
            refs.label.textWrappingMode = TextWrappingModes.NoWrap;
            labelW = refs.label.GetPreferredValues(label).x;
        }
        if (width <= 0) width = hasLabel ? labelW + pad * 2 + (icon.HasValue ? isz + 16 : 0) : height;
        refs.rt.sizeDelta = new Vector2(width, height);

        if (icon.HasValue)
        {
            refs.icon = Img("Icon", refs.bg.transform, IconSprite(icon.Value), fg);
            if (hasLabel)
            {
                float total = isz + 16 + labelW;
                Place(refs.icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 0.5f), new Vector2(-total / 2f, 0), new Vector2(isz, isz));
            }
            else Place(refs.icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(isz, isz));
        }
        if (hasLabel)
        {
            if (icon.HasValue)
            {
                float total = isz + 16 + labelW;
                Place(refs.label.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 0.5f), new Vector2(-total / 2f + isz + 16, 0), new Vector2(labelW + 4, height));
                refs.label.alignment = TextAlignmentOptions.MidlineLeft;
            }
            else Stretch(refs.label.rectTransform);
        }
        return refs;
    }

    /// iOS-style slider: thin capsule track, accent fill, white round thumb.
    public static Slider Slider(string name, Transform parent, float min, float max, float value, float width)
    {
        var root = Rect(name, parent);
        root.sizeDelta = new Vector2(width, 90);
        var slider = root.gameObject.AddComponent<Slider>();
        var hit = root.gameObject.AddComponent<Image>(); hit.color = new Color(0, 0, 0, 0);

        var bg = Img("Track", root, Rounded(6), Fill);
        bg.rectTransform.anchorMin = new Vector2(0, 0.5f); bg.rectTransform.anchorMax = new Vector2(1, 0.5f);
        bg.rectTransform.sizeDelta = new Vector2(0, 11);

        var fillArea = Rect("Fill Area", root);
        fillArea.anchorMin = new Vector2(0, 0.5f); fillArea.anchorMax = new Vector2(1, 0.5f);
        fillArea.sizeDelta = new Vector2(0, 11);
        var fill = Img("Fill", fillArea, Rounded(6), Accent);
        fill.rectTransform.anchorMin = Vector2.zero; fill.rectTransform.anchorMax = new Vector2(0, 1);
        fill.rectTransform.sizeDelta = new Vector2(0, 0);

        // Slider stretches the handle vertically to the slide area, so make that area exactly thumb-high.
        var handleArea = Rect("Handle Slide Area", root);
        handleArea.anchorMin = new Vector2(0, 0.5f); handleArea.anchorMax = new Vector2(1, 0.5f);
        handleArea.offsetMin = new Vector2(38, -38); handleArea.offsetMax = new Vector2(-38, 38);
        var handle = Img("Handle", handleArea, Circle, Color.white, true);
        handle.rectTransform.sizeDelta = new Vector2(76, 0);

        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
        slider.minValue = min; slider.maxValue = max; slider.value = value;
        root.gameObject.AddComponent<SliderGrab>();
        return slider;
    }

    public static void Click(Button b, Action a)
    {
        b.onClick.AddListener(() =>
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayClickSound();
            a();
        });
    }
}

/// Damped spring (Apple-style "response / dampingFraction" parameterisation).
public struct Spring
{
    public float value, velocity;
    public static void Step(ref float x, ref float v, float target, float response, float damping, float dt)
    {
        if (float.IsNaN(x) || float.IsInfinity(x) || float.IsNaN(v) || float.IsInfinity(v)) { x = target; v = 0; return; }
        if (dt <= 0) return;
        dt = Mathf.Min(dt, 0.05f); // a hitch shouldn't fling the animation
        float k = Mathf.Pow(2f * Mathf.PI / Mathf.Max(0.05f, response), 2f);
        float c = 4f * Mathf.PI * damping / Mathf.Max(0.05f, response);
        int steps = Mathf.Clamp(Mathf.CeilToInt(dt / 0.002f), 1, 30);
        float h = dt / steps; // h*sqrt(k) stays well under 1 -> stable semi-implicit Euler
        for (int i = 0; i < steps; i++)
        {
            float a = -k * (x - target) - c * v;
            v += a * h;
            x += v * h;
        }
    }
}

/// Press feedback: scale to 0.97 on press, snappy spring back (damping 0.85, response 0.35).
public class PressFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    public float pressedScale = 0.96f;
    float target = 1f, s = 1f, v;
    public void OnPointerDown(PointerEventData e) { target = pressedScale; }
    public void OnPointerUp(PointerEventData e) { target = 1f; }
    public void OnPointerExit(PointerEventData e) { target = 1f; }
    void Update()
    {
        if (Mathf.Abs(s - target) < 0.0005f && Mathf.Abs(v) < 0.001f) return;
        Spring.Step(ref s, ref v, target, target < 1f ? 0.15f : 0.35f, target < 1f ? 1f : 0.85f, Time.unscaledDeltaTime);
        transform.localScale = new Vector3(s, s, 1f);
    }
}

/// Slider thumb grows slightly while dragged.
public class SliderGrab : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    RectTransform handle; float s = 1f, v, target = 1f;
    void Awake() { var sl = GetComponent<UnityEngine.UI.Slider>(); if (sl) handle = sl.handleRect; }
    public void OnPointerDown(PointerEventData e) { target = 1.15f; }
    public void OnPointerUp(PointerEventData e) { target = 1f; }
    void Update()
    {
        if (handle == null) return;
        Spring.Step(ref s, ref v, target, 0.35f, 0.85f, Time.unscaledDeltaTime);
        handle.localScale = new Vector3(s, s, 1);
    }
}

/// Show/hide with a "materialize" transition: opacity + scale 0.94->1 + slide, on a smooth spring
/// (damping 1.0, response 0.45). Interruptible; uses unscaled time.
[RequireComponent(typeof(CanvasGroup))]
public class UIFader : MonoBehaviour
{
    public Vector2 hiddenOffset = new Vector2(0, -40);
    public float hiddenScale = 0.96f;
    public float response = 0.45f;
    public float delay = 0f;
    CanvasGroup cg; RectTransform rt; Vector2 shownPos; bool visible; bool init;
    float t, tv; float delayLeft;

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
        if (v && !visible) delayLeft = delay;
        visible = v;
        if (v) gameObject.SetActive(true);
        cg.interactable = v; cg.blocksRaycasts = v;
        if (instant) { t = v ? 1f : 0f; tv = 0; Apply(); if (!v) gameObject.SetActive(false); }
    }

    void Apply()
    {
        float a = Mathf.Clamp01(t);
        cg.alpha = a;
        float sc = Mathf.LerpUnclamped(hiddenScale, 1f, t);
        rt.localScale = new Vector3(sc, sc, 1);
        rt.anchoredPosition = Vector2.LerpUnclamped(shownPos + hiddenOffset, shownPos, t);
    }

    void Update()
    {
        Init();
        float dt = Time.unscaledDeltaTime;
        if (visible && delayLeft > 0) { delayLeft -= dt; return; }
        Spring.Step(ref t, ref tv, visible ? 1f : 0f, visible ? response : response * 0.7f, 1f, dt);
        Apply();
        if (!visible && t < 0.01f) { t = 0; tv = 0; Apply(); gameObject.SetActive(false); }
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
