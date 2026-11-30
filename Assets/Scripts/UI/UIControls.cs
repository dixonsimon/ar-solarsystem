using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// iOS-style segmented control: capsule track (tertiary fill) with a raised thumb
/// that slides on a snappy spring. Equal-width text segments.
public class SegmentedControl : MonoBehaviour
{
    public event Action<int> Changed;
    RectTransform thumb; TextMeshProUGUI[] labels; float segW; int index;
    float x, v; bool init;

    public int Index { get { return index; } }

    public static SegmentedControl Create(string name, Transform parent, string[] items, float segWidth, float height)
    {
        var track = UIKit.Img(name, parent, UIKit.Rounded(Mathf.RoundToInt(height / 2f)), UIKit.Fill3, true);
        track.rectTransform.sizeDelta = new Vector2(segWidth * items.Length + 8, height);
        var sc = track.gameObject.AddComponent<SegmentedControl>();
        sc.segW = segWidth;
        var th = UIKit.Img("Thumb", track.transform, UIKit.Rounded(Mathf.RoundToInt((height - 8) / 2f)), UIKit.Thumb);
        sc.thumb = th.rectTransform;
        UIKit.Place(sc.thumb, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(4, 0), new Vector2(segWidth, height - 8));
        sc.labels = new TextMeshProUGUI[items.Length];
        for (int i = 0; i < items.Length; i++)
        {
            int idx = i;
            var seg = UIKit.Rect(items[i], track.transform);
            UIKit.Place(seg, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(4 + segWidth * i, 0), new Vector2(segWidth, height));
            var hit = seg.gameObject.AddComponent<Image>(); hit.color = new Color(0, 0, 0, 0);
            var b = seg.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None;
            UIKit.Click(b, () => sc.Select(idx, true));
            var l = UIKit.Text("Label", seg, items[i], UIKit.Type.Subheadline, UIKit.Label, TextAlignmentOptions.Center, UIKit.Weight.Semibold);
            l.textWrappingMode = TextWrappingModes.NoWrap;
            UIKit.Stretch(l.rectTransform);
            sc.labels[i] = l;
        }
        return sc;
    }

    public void Select(int i, bool notify)
    {
        bool changed = i != index;
        index = i;
        for (int k = 0; k < labels.Length; k++) labels[k].color = k == i ? UIKit.Label : UIKit.Label2;
        if (!init) { x = 4 + segW * i; init = true; thumb.anchoredPosition = new Vector2(x, 0); }
        if (notify && changed && Changed != null) Changed(i);
    }

    public void SetInstant(int i) { index = i; init = false; Select(i, false); }

    void Update()
    {
        float target = 4 + segW * index;
        Spring.Step(ref x, ref v, target, 0.35f, 0.85f, Time.unscaledDeltaTime);
        thumb.anchoredPosition = new Vector2(x, 0);
    }
}

/// Bottom sheet: dimmed backdrop + surface rising from the bottom edge with a grabber,
/// left-aligned title and a trailing "Done" button. Tap backdrop or swipe down to dismiss.
public class Sheet : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public RectTransform body;
    public RectTransform card;
    CanvasGroup backdrop; float t, tv; bool visible; float drag;
    float hiddenY;

    public bool IsVisible { get { return visible; } }

    public static Sheet Create(Transform canvas, string title, float width, float height)
    {
        var root = UIKit.Rect(title + " Sheet", canvas);
        UIKit.Stretch(root);
        var dim = UIKit.Img("Backdrop", root, null, new Color(0, 0, 0, 0.55f), true);
        UIKit.Stretch(dim.rectTransform);
        var sheet = root.gameObject.AddComponent<Sheet>();
        sheet.backdrop = dim.gameObject.AddComponent<CanvasGroup>();
        var dimBtn = dim.gameObject.AddComponent<Button>(); dimBtn.transition = Selectable.Transition.None;
        dimBtn.onClick.AddListener(() => sheet.Show(false));

        var card = UIKit.Surface("Card", root, UIKit.R2xl, UIKit.Sheet);
        sheet.card = card.rectTransform;
        // extend below the screen so only the top corners are rounded
        UIKit.Place(sheet.card, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, -UIKit.R2xl), new Vector2(width, height + UIKit.R2xl));
        sheet.hiddenY = -(height + UIKit.R2xl) - 40;

        var grab = UIKit.Img("Grabber", card.transform, UIKit.Rounded(8), UIKit.Label3);
        UIKit.Place(grab.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -18), new Vector2(100, 14));

        var t = UIKit.Text("Title", card.transform, title, UIKit.Type.Title2, UIKit.Label);
        t.textWrappingMode = TextWrappingModes.NoWrap;
        UIKit.Place(t.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(64, -58), new Vector2(width - 400, 80));

        var done = UIKit.Button("Done", card.transform, "Done", null, UIKit.Style.Plain, 110, 0, UIKit.Type.Headline);
        done.label.font = UIKit.Font(UIKit.Weight.Semibold);
        UIKit.Place(done.rt, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-36, -42), done.rt.sizeDelta);
        UIKit.Click(done.button, () => sheet.Show(false));

        sheet.body = UIKit.Rect("Body", card.transform);
        UIKit.Stretch(sheet.body, 64, 64, 170, UIKit.R2xl + 48);

        sheet.gameObject.SetActive(false);
        return sheet;
    }

    public void Show(bool show)
    {
        visible = show;
        if (show) { gameObject.SetActive(true); drag = 0; }
        backdrop.blocksRaycasts = show;
    }

    public void OnBeginDrag(PointerEventData e) { }
    public void OnDrag(PointerEventData e)
    {
        var canvas = GetComponentInParent<Canvas>();
        float scale = canvas != null ? canvas.scaleFactor : 1f;
        drag = Mathf.Min(0, drag + e.delta.y / scale);
    }
    public void OnEndDrag(PointerEventData e) { if (drag < -160) Show(false); else drag = 0; }

    void Update()
    {
        Spring.Step(ref t, ref tv, visible ? 1f : 0f, visible ? 0.45f : 0.35f, 1f, Time.unscaledDeltaTime);
        float y = Mathf.LerpUnclamped(hiddenY, -UIKit.R2xl, t) + drag;
        card.anchoredPosition = new Vector2(0, y);
        backdrop.alpha = Mathf.Clamp01(t);
        if (!visible && t < 0.01f) { t = 0; tv = 0; gameObject.SetActive(false); }
    }
}

/// Inset grouped list section (iOS Settings style).
public static class ListGroup
{
    public static RectTransform Create(Transform parent, Vector2 pos, float width, float rowHeight, int rows, out RectTransform[] rowRects)
    {
        var g = UIKit.Surface("Group", parent, UIKit.RLg, UIKit.Surface2, false);
        var rt = g.rectTransform;
        UIKit.Place(rt, new Vector2(0, 1), new Vector2(0, 1), pos, new Vector2(width, rowHeight * rows));
        rowRects = new RectTransform[rows];
        for (int i = 0; i < rows; i++)
        {
            var r = UIKit.Rect("Row" + i, rt);
            UIKit.Place(r, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -rowHeight * i), new Vector2(width, rowHeight));
            rowRects[i] = r;
            if (i < rows - 1)
            {
                var sep = UIKit.Hairline("Sep", rt);
                UIKit.Place(sep.rectTransform, new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(44, -rowHeight * (i + 1)), new Vector2(width - 44, 2));
            }
        }
        return rt;
    }
}
