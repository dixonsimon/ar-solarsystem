using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using ETouch = UnityEngine.InputSystem.EnhancedTouch.Touch;

/// Owns where the solar system sits and how the player moves it:
///  - places it on the AR marker or floating in front of the camera (3D mode)
///  - drag to rotate, pinch / mouse wheel to zoom
///  - tap a planet (or call Focus) to fly in so it fills the view, tracking it along its orbit
public class SolarViewController : MonoBehaviour
{
    public enum Mode { AR, Free }

    [Header("References")]
    public Transform simRoot;
    public Transform marker;              // Vuforia ImageTarget
    public Camera cam;

    [Header("Placement")]
    public float freeDistance = 30f;      // metres in front of the camera (3D mode)
    public float arScale = 0.38f;         // system scale on the marker (marker is 5 units wide)
    public float arLift = 0.6f;           // height above the marker
    public float freeTilt = 22f;

    [Header("Focus")]
    public float freeFocusDistance = 9f;
    public float focusScreenFraction = 0.30f; // planet radius as fraction of half screen height
    public float arFocusRadius = 1.1f;        // planet radius on the marker when focused

    public Mode CurrentMode { get; private set; }
    public Transform Focused { get; private set; }
    public int FocusedIndex { get; private set; }
    public bool InputEnabled = true;

    /// Raised when the player taps a planet in the 3D view (index into PlanetInfo.All).
    public event Action<int> PlanetTapped;

    /// Raised when the player taps the 3D view but not on a planet (used to show/hide the HUD).
    public event Action EmptyTapped;

    // planet registry
    public readonly Transform[] planets = new Transform[PlanetInfo.All.Length];
    readonly Renderer[] planetRenderers = new Renderer[PlanetInfo.All.Length];

    // user view state
    float yaw, pitch, zoom = 1f, focusZoom = 1f;
    Vector3 freeBasePos; Quaternion freeBaseRot; Vector3 baseScale = Vector3.one;
    float focusRadiusPerScale;
    bool snapNext = true;

    // input state
    Vector2 pressPos; float pressTime; bool pressing; bool pressOverUI; bool dragged;
    float lastPinch;

    void Awake()
    {
        if (!EnhancedTouchSupport.enabled) EnhancedTouchSupport.Enable();
    }

    public void Init(Transform root, Transform markerTf, Camera camera)
    {
        simRoot = root; marker = markerTf; cam = camera;
        baseScale = Vector3.one;
        FocusedIndex = -1;
        RegisterPlanets();
    }

    void RegisterPlanets()
    {
        var bodies = simRoot.GetComponentsInChildren<CelestialBody>(true);
        for (int i = 0; i < PlanetInfo.All.Length; i++)
        {
            string key = PlanetInfo.All[i].key;
            Transform found = null;
            if (key == "Sun") found = simRoot.Find("Sun");
            else
                foreach (var b in bodies)
                    if (b.name.StartsWith(key, StringComparison.OrdinalIgnoreCase)) { found = b.transform; break; }
            planets[i] = found;
            planetRenderers[i] = found != null ? MainRenderer(found) : null;
            if (found == null) Debug.LogWarning("SolarViewController: planet not found: " + key);
        }
    }

    static Renderer MainRenderer(Transform t)
    {
        Renderer best = null; float bestSize = -1;
        foreach (var r in t.GetComponentsInChildren<MeshRenderer>(true))
        {
            string n = r.name.ToLower();
            if (n.Contains("ring") || n.EndsWith("_lod")) continue;
            float s = r.bounds.extents.magnitude;
            if (s > bestSize) { bestSize = s; best = r; }
        }
        return best;
    }

    // ---------- Modes ----------
    public void SetMode(Mode m)
    {
        CurrentMode = m;
        if (m == Mode.Free)
        {
            simRoot.SetParent(null, true);
            Vector3 origin = cam != null ? cam.transform.position : Vector3.zero;
            Vector3 fwd = cam != null ? Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized : Vector3.forward;
            if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
            freeBasePos = origin + fwd * freeDistance + Vector3.down * (freeDistance * 0.08f);
            freeBaseRot = Quaternion.LookRotation(fwd, Vector3.up) * Quaternion.Euler(freeTilt, 0, 0);
        }
        else if (marker != null)
        {
            simRoot.SetParent(marker, false);
        }
        snapNext = true;
    }

    public void ResetView()
    {
        yaw = 0; pitch = 0; zoom = 1f; focusZoom = 1f;
        if (CurrentMode == Mode.Free) SetMode(Mode.Free);
    }

    public void Focus(int index)
    {
        if (index < 0 || index >= planets.Length || planets[index] == null) { Unfocus(); return; }
        Focused = planets[index];
        FocusedIndex = index;
        focusZoom = 1f;
        var r = planetRenderers[index];
        float worldRadius = r != null ? Mathf.Max(r.bounds.extents.x, r.bounds.extents.z) : 0.5f;
        float rootScale = Mathf.Max(0.0001f, simRoot.lossyScale.x);
        focusRadiusPerScale = Mathf.Max(0.0005f, worldRadius / rootScale);
    }

    public void Unfocus()
    {
        Focused = null;
        FocusedIndex = -1;
    }

    // ---------- Frame ----------
    void Update()
    {
        if (simRoot == null) return;
        if (InputEnabled) HandleInput();
    }

    void LateUpdate()
    {
        if (simRoot == null) return;

        // World-space pose of the "home" placement
        Vector3 basePosW; Quaternion baseRotW; Vector3 parentScale = Vector3.one;
        if (CurrentMode == Mode.AR && marker != null)
        {
            basePosW = marker.TransformPoint(new Vector3(0, arLift, 0));
            baseRotW = marker.rotation;
            parentScale = marker.lossyScale;
        }
        else
        {
            basePosW = freeBasePos;
            baseRotW = freeBaseRot;
        }
        float homeScale = (CurrentMode == Mode.AR ? arScale : 1f);

        Quaternion rot = baseRotW * Quaternion.Euler(pitch, 0, 0) * Quaternion.Euler(0, yaw, 0);
        float scale; Vector3 pos;

        if (Focused != null)
        {
            Vector3 target; float desiredRadius;
            FocusTarget(out target, out desiredRadius);
            float s0 = homeScale * zoom;
            float radiusAtS0 = focusRadiusPerScale * s0 * parentScale.x;
            scale = s0 * (desiredRadius / Mathf.Max(0.0001f, radiusAtS0)) * focusZoom;

            Vector3 local = simRoot.InverseTransformPoint(Focused.position);        // independent of root pose
            Vector3 world = rot * Vector3.Scale(local, parentScale * scale);
            pos = target - world;
        }
        else
        {
            scale = homeScale * zoom;
            pos = basePosW;
        }

        float k = snapNext ? 1f : 1f - Mathf.Exp(-7f * Time.unscaledDeltaTime);
        snapNext = false;

        simRoot.position = Vector3.Lerp(simRoot.position, pos, k);
        simRoot.rotation = Quaternion.Slerp(simRoot.rotation, rot, k);
        float cur = simRoot.localScale.x;
        float next = Mathf.Exp(Mathf.Lerp(Mathf.Log(Mathf.Max(cur, 1e-5f)), Mathf.Log(Mathf.Max(scale, 1e-5f)), k)); // log-lerp feels natural for zoom
        simRoot.localScale = Vector3.one * next;
    }

    void FocusTarget(out Vector3 target, out float radius)
    {
        if (CurrentMode == Mode.AR && marker != null)
        {
            radius = arFocusRadius * marker.lossyScale.x;
            target = marker.position + marker.up * (arLift + radius * 1.2f);
            return;
        }
        float d = freeFocusDistance;
        float halfH = d * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float halfW = halfH * cam.aspect;
        radius = halfH * focusScreenFraction;
        // Shift left so the info card on the right doesn't cover the planet.
        target = cam.transform.position + cam.transform.forward * d - cam.transform.right * (halfW * 0.33f);
    }

    // ---------- Input ----------
    bool OverUI(Vector2 pos, int pointerId)
    {
        if (EventSystem.current == null) return false;
        var data = new PointerEventData(EventSystem.current) { position = pos };
        var results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(data, results);
        return results.Count > 0;
    }

    void HandleInput()
    {
        var touches = ETouch.activeTouches;
        if (touches.Count >= 2)
        {
            dragged = true;
            var a = touches[0]; var b = touches[1];
            float d = Vector2.Distance(a.screenPosition, b.screenPosition);
            if (lastPinch > 0 && !pressOverUI) ApplyZoom(d / lastPinch);
            lastPinch = d;
            return;
        }
        lastPinch = 0;

        if (touches.Count == 1)
        {
            var t = touches[0];
            if (t.phase == UnityEngine.InputSystem.TouchPhase.Began) BeginPress(t.screenPosition, t.touchId);
            else if (t.phase == UnityEngine.InputSystem.TouchPhase.Moved) MovePress(t.screenPosition, t.delta);
            else if (t.phase == UnityEngine.InputSystem.TouchPhase.Ended) EndPress(t.screenPosition);
            else if (t.phase == UnityEngine.InputSystem.TouchPhase.Canceled) pressing = false;
            return;
        }

        var mouse = Mouse.current;
        if (mouse == null || Touchscreen.current != null && Touchscreen.current.primaryTouch.isInProgress) return;
        Vector2 mp = mouse.position.ReadValue();
        if (mouse.leftButton.wasPressedThisFrame) BeginPress(mp, -1);
        else if (mouse.leftButton.isPressed && pressing) MovePress(mp, mouse.delta.ReadValue());
        else if (mouse.leftButton.wasReleasedThisFrame) EndPress(mp);
        float scroll = mouse.scroll.ReadValue().y;
        if (Mathf.Abs(scroll) > 0.01f && !OverUI(mp, -1)) ApplyZoom(scroll > 0 ? 1.1f : 1f / 1.1f);
    }

    void BeginPress(Vector2 pos, int id)
    {
        pressing = true; dragged = false;
        pressPos = pos; pressTime = Time.unscaledTime;
        pressOverUI = OverUI(pos, id);
    }

    void MovePress(Vector2 pos, Vector2 delta)
    {
        if (!pressing || pressOverUI) return;
        if ((pos - pressPos).sqrMagnitude > 18f * 18f * DpiScale * DpiScale) dragged = true;
        if (!dragged) return;
        float perPx = 180f / Mathf.Max(600f, Screen.height); // half a screen height ~ 90 deg
        yaw -= delta.x * perPx;
        pitch = Mathf.Clamp(pitch + delta.y * perPx, -60f, 60f);
    }

    void EndPress(Vector2 pos)
    {
        if (!pressing) return;
        pressing = false;
        if (pressOverUI || dragged || Time.unscaledTime - pressTime > 0.45f) return;
        int idx = PickPlanet(pos);
        if (idx >= 0) { if (PlanetTapped != null) PlanetTapped(idx); }
        else if (EmptyTapped != null) EmptyTapped();
    }

    float DpiScale { get { return Screen.dpi > 0 ? Screen.dpi / 160f : 1f; } }

    void ApplyZoom(float factor)
    {
        if (Focused != null) focusZoom = Mathf.Clamp(focusZoom * factor, 0.4f, 3f);
        else zoom = Mathf.Clamp(zoom * factor, 0.5f, 4f);
    }

    /// Nearest visible planet to a screen point (generous radius so small planets are easy to hit).
    public int PickPlanet(Vector2 screen)
    {
        if (cam == null) return -1;
        int best = -1; float bestScore = float.MaxValue;
        float slop = 70f * DpiScale;
        for (int i = 0; i < planets.Length; i++)
        {
            var p = planets[i]; var r = planetRenderers[i];
            if (p == null || r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
            Vector3 sp = cam.WorldToScreenPoint(r.bounds.center);
            if (sp.z <= 0) continue;
            Vector3 edge = cam.WorldToScreenPoint(r.bounds.center + cam.transform.right * r.bounds.extents.magnitude);
            float sr = Mathf.Abs(edge.x - sp.x);
            float d = Vector2.Distance(screen, sp) - sr;
            if (d < slop && d < bestScore) { bestScore = d; best = i; }
        }
        return best;
    }
}
