using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// Shown whenever the device is in portrait. The app is designed for landscape,
/// so instead of a squeezed layout we show a short, looping demonstration of the
/// phone turning sideways, plus a hint about Auto-rotate.
/// Lives for the whole session (DontDestroyOnLoad) and sits above every other canvas.
public class RotatePrompt : MonoBehaviour
{
    static RotatePrompt instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (instance != null) return;
        var go = new GameObject("RotatePrompt");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<RotatePrompt>();
    }

    Canvas canvas;
    CanvasGroup rootGroup;
    RectTransform phone, screenContent, planet, hintArrow;
    CanvasGroup phoneGroup, arrowGroup;
    UIFader titleF, bodyF, footF, phoneF;
    float shown, shownV;           // overlay opacity spring
    float angle, angleV;           // phone rotation spring (degrees)
    float inner, innerV;           // on-screen content counter-rotation
    float arrow, arrowV;           // arrow opacity
    float loopT;
    bool visible;

    void Awake()
    {
        canvas = UIKit.CreateCanvas("RotateCanvas", 1000, true);
        canvas.transform.SetParent(transform, false);
        var root = (RectTransform)canvas.transform;
        rootGroup = root.gameObject.AddComponent<CanvasGroup>();

        var bg = UIKit.Img("Background", root, null, UIKit.Black, true); // also blocks input underneath
        UIKit.Stretch(bg.rectTransform);

        // --- device illustration ---
        var phoneHolder = UIKit.Rect("PhoneHolder", root);
        UIKit.Place(phoneHolder, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 230), new Vector2(360, 700));
        phoneHolder.gameObject.AddComponent<CanvasGroup>();
        phoneF = phoneHolder.gameObject.AddComponent<UIFader>();
        phoneF.hiddenOffset = Vector2.zero; phoneF.hiddenScale = 0.9f; phoneF.response = 0.6f;

        phone = UIKit.Rect("Phone", phoneHolder);
        UIKit.Stretch(phone);
        phoneGroup = phone.gameObject.AddComponent<CanvasGroup>();
        var body = UIKit.Img("Body", phone, UIKit.Rounded(76), UIKit.Surface1);
        UIKit.Stretch(body.rectTransform);
        var outline = UIKit.Img("Outline", phone, UIKit.RoundedStroke(76, 7f), new Color(1, 1, 1, 0.85f));
        UIKit.Stretch(outline.rectTransform);
        var island = UIKit.Img("Island", phone, UIKit.Rounded(14), new Color(1, 1, 1, 0.85f));
        UIKit.Place(island.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -34), new Vector2(96, 28));

        // tiny solar system on the phone's screen
        screenContent = UIKit.Rect("Screen", phone);
        UIKit.Place(screenContent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -10), new Vector2(300, 300));
        var orbit = UIKit.Img("Orbit", screenContent, UIKit.RoundedStroke(120, 4f), new Color(1, 1, 1, 0.28f));
        UIKit.Place(orbit.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(240, 240));
        orbit.rectTransform.localScale = new Vector3(1f, 0.42f, 1f);
        var orbit2 = UIKit.Img("Orbit2", screenContent, UIKit.RoundedStroke(70, 4f), new Color(1, 1, 1, 0.22f));
        UIKit.Place(orbit2.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(140, 140));
        orbit2.rectTransform.localScale = new Vector3(1f, 0.42f, 1f);
        var sun = UIKit.Img("Sun", screenContent, UIKit.Circle, UIKit.Hex("#FF9F0A"));
        UIKit.Place(sun.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(46, 46));
        var p = UIKit.Img("Planet", screenContent, UIKit.Circle, UIKit.Hex("#64D2FF"));
        planet = p.rectTransform;
        UIKit.Place(planet, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(26, 26));

        // curved arrow hinting the direction of the turn
        var arr = UIKit.Img("Arrow", root, UIKit.IconSprite(UIKit.Icon.Rotate), UIKit.Accent);
        hintArrow = arr.rectTransform;
        UIKit.Place(hintArrow, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(250, 560), new Vector2(120, 120));
        arrowGroup = arr.gameObject.AddComponent<CanvasGroup>();
        arrowGroup.alpha = 0;

        // --- copy ---
        var title = UIKit.Text("Title", root, "Rotate your phone", UIKit.Type.Title1, UIKit.Label, TextAlignmentOptions.Center, UIKit.Weight.Bold);
        UIKit.Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1), new Vector2(0, -230), new Vector2(940, 100));
        titleF = Fade(title.rectTransform, 0.10f);

        var text = UIKit.Text("Body", root, "Solar Explorer is designed for landscape. Turn your phone sideways to continue.", UIKit.Type.Body, UIKit.Label2, TextAlignmentOptions.Top, UIKit.Weight.Regular);
        UIKit.Place(text.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1), new Vector2(0, -350), new Vector2(860, 170));
        bodyF = Fade(text.rectTransform, 0.15f);

        var foot = UIKit.Rect("AutoRotate", root);
        UIKit.Place(foot, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 150), new Vector2(940, 200));
        var chip = UIKit.Surface("Chip", foot, UIKit.RLg, UIKit.Surface1, false);
        UIKit.Stretch(chip.rectTransform);
        var ic = UIKit.Img("Icon", chip.transform, UIKit.IconSprite(UIKit.Icon.Rotate), UIKit.Label);
        UIKit.Place(ic.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(48, 0), new Vector2(80, 80));
        var ft = UIKit.Text("Text", chip.transform, "Nothing happening? Swipe down for Quick Settings and turn on Auto-rotate.", UIKit.Type.Subheadline, UIKit.Label2, TextAlignmentOptions.MidlineLeft);
        UIKit.Stretch(ft.rectTransform, 160, 48, 0, 0);
        footF = Fade(foot, 0.22f);

        rootGroup.alpha = 0; rootGroup.blocksRaycasts = false;
        canvas.enabled = false;
    }

    UIFader Fade(RectTransform rt, float delay)
    {
        rt.gameObject.AddComponent<CanvasGroup>();
        var f = rt.gameObject.AddComponent<UIFader>();
        f.hiddenOffset = new Vector2(0, -28); f.hiddenScale = 0.98f; f.delay = delay; f.response = 0.55f;
        f.SetVisible(false, true);
        return f;
    }

    /// Editor testing only: force the prompt on regardless of the window shape.
    public static bool DebugForce;

    static bool IsPortrait { get { return DebugForce || Screen.height > Screen.width; } }

    void SetVisible(bool v)
    {
        if (v == visible) return;
        visible = v;
        rootGroup.blocksRaycasts = v;
        if (v)
        {
            canvas.enabled = true;
            loopT = 0; angle = 0; angleV = 0; inner = 0; innerV = 0;
            phoneF.SetVisible(true); titleF.SetVisible(true); bodyF.SetVisible(true); footF.SetVisible(true);
        }
        else
        {
            phoneF.SetVisible(false); titleF.SetVisible(false); bodyF.SetVisible(false); footF.SetVisible(false);
        }
    }

    void Update()
    {
        SetVisible(IsPortrait);
        float dt = Time.unscaledDeltaTime;

        Spring.Step(ref shown, ref shownV, visible ? 1f : 0f, visible ? 0.45f : 0.3f, 1f, dt);
        rootGroup.alpha = Mathf.Clamp01(shown);
        if (!visible && shown < 0.01f) { shown = 0; if (canvas.enabled) canvas.enabled = false; return; }

        // Demonstration loop (4.4 s): hold upright -> turn sideways -> content settles -> turn back.
        loopT += dt;
        float cycle = 4.4f, t = loopT % cycle;
        if (loopT < 0.5f) t = 0; // let the entrance finish first
        float targetAngle = (t > 1.0f && t < 3.4f) ? -90f : 0f;
        float targetInner = (t > 1.45f && t < 3.4f) ? 90f : 0f;
        float targetArrow = (t > 0.45f && t < 1.25f) ? 1f : 0f;

        Spring.Step(ref angle, ref angleV, targetAngle, 0.7f, 1f, dt);      // gentle
        Spring.Step(ref inner, ref innerV, targetInner, 0.45f, 1f, dt);     // smooth
        Spring.Step(ref arrow, ref arrowV, targetArrow, 0.35f, 1f, dt);
        phone.localEulerAngles = new Vector3(0, 0, angle);
        screenContent.localEulerAngles = new Vector3(0, 0, inner);
        arrowGroup.alpha = Mathf.Clamp01(arrow);
        hintArrow.localEulerAngles = new Vector3(0, 0, -20f * Mathf.Clamp01(arrow));

        // planet orbiting on the tiny screen
        float a = Time.unscaledTime * 1.6f;
        planet.anchoredPosition = new Vector2(Mathf.Cos(a) * 120f, Mathf.Sin(a) * 120f * 0.42f);
    }
}
