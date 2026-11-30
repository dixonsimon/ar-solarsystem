using UnityEngine;

/// Draws a thin orbit ring for a planet. The ring lives in the same local space
/// as the planet's orbit, so it moves, tilts and scales with the solar system.
/// Visibility follows the solar system's renderers (Vuforia tracking / HUD toggle).
public class OrbitPathAuto : MonoBehaviour
{
    public Transform centerObject;             // The object the planet orbits (e.g. the Sun)
    public int segments = 128;
    [Tooltip("Ring thickness as a fraction of the orbit radius.")]
    public float relativeWidth = 0.006f;
    public float minWidth = 0.015f;
    public Color orbitColor = new Color(0.2f, 0.7f, 1f, 0.45f);

    private LineRenderer ring;
    private Transform space;
    private CelestialBody body;

    void Start()
    {
        if (centerObject == null)
        {
            var sun = transform.parent != null ? transform.parent.Find("Sun") : null;
            if (sun != null) centerObject = sun;
        }
        if (centerObject == null) return;

        body = GetComponent<CelestialBody>();
        space = centerObject.parent != null ? centerObject.parent : centerObject;

        // Old setups put a world-space LineRenderer on the planet itself; retire it.
        var legacy = GetComponent<LineRenderer>();
        if (legacy != null) Destroy(legacy);

        var go = new GameObject(name + " Orbit");
        go.transform.SetParent(space, false);
        go.layer = gameObject.layer;

        ring = go.AddComponent<LineRenderer>();
        ring.useWorldSpace = false;
        ring.loop = true;
        ring.positionCount = segments;
        ring.alignment = LineAlignment.View;
        ring.numCapVertices = 0;
        ring.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ring.receiveShadows = false;

        Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
        if (unlit == null) unlit = Shader.Find("Sprites/Default");
        var mat = new Material(unlit);
        if (mat.HasProperty("_Surface"))
        {
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }
        mat.color = orbitColor;
        ring.material = mat;
        ring.startColor = ring.endColor = orbitColor;

        // Match the planet's current visibility (hidden until the marker is tracked in AR mode).
        var r = GetComponent<Renderer>() ?? GetComponentInChildren<Renderer>();
        ring.enabled = r == null || r.enabled;
    }

    void LateUpdate()
    {
        if (ring == null || centerObject == null || space == null) return;

        Vector3 c = space.InverseTransformPoint(centerObject.position);
        float radius;
        if (body != null && body.OrbitRadiusLocal > 0f)
        {
            radius = body.OrbitRadiusLocal;
        }
        else
        {
            Vector3 p = space.InverseTransformPoint(transform.position);
            radius = Vector3.Distance(p, c);
        }

        for (int i = 0; i < segments; i++)
        {
            float a = (i / (float)segments) * 2f * Mathf.PI;
            ring.SetPosition(i, c + new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius));
        }

        // LineRenderer width is in world units. Keep it roughly constant on screen:
        // proportional to the distance from the camera to this planet, capped by the orbit size.
        float scale = space.lossyScale.x;
        float byOrbit = Mathf.Max(minWidth, radius * relativeWidth) * scale;
        var cam = Camera.main;
        if (cam != null)
        {
            float dist = Vector3.Distance(cam.transform.position, transform.position);
            // never thinner than ~1.5px or thicker than ~3.5px-equivalent, whatever the zoom
            ring.widthMultiplier = Mathf.Max(dist * 0.0016f, Mathf.Min(byOrbit, dist * 0.0035f));
        }
        else ring.widthMultiplier = byOrbit;
    }

    void OnDestroy()
    {
        if (ring != null) Destroy(ring.gameObject);
    }
}
