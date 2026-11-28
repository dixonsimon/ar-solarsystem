using UnityEngine;

/// Moves a body around its orbit center and spins it on its axis.
/// The orbit is computed in the local space of the center's parent, so the
/// whole system can be moved, tilted, rotated and scaled (AR marker, free
/// 3D mode, pinch/drag) and every orbit follows along.
public class CelestialBody : MonoBehaviour
{
    [Header("Orbit Settings")]
    public Transform orbitCenter;              // e.g. the Sun (or Earth for the Moon)
    public float orbitalPeriodDays = 365.25f;

    [Header("Rotation Settings")]
    public float rotationPeriodHours = 24f;

    private Transform space;                   // reference frame for the orbit plane
    private float baseRadius;                  // radius in 'space' local units at start
    private float orbitRadius;
    private float orbitAngle;
    private float rotationAngle;

    public Transform OrbitSpace { get { return space; } }
    public float OrbitRadiusLocal { get { return orbitRadius; } }

    void Start()
    {
        if (orbitCenter == null) return;

        space = orbitCenter.parent != null ? orbitCenter.parent : orbitCenter;

        Vector3 c = space.InverseTransformPoint(orbitCenter.position);
        Vector3 p = space.InverseTransformPoint(transform.position);
        Vector3 offset = p - c;

        baseRadius = offset.magnitude;
        orbitRadius = baseRadius;
        orbitAngle = Mathf.Atan2(offset.z, offset.x);
        rotationAngle = transform.localEulerAngles.y;
    }

    void Update()
    {
        if (orbitCenter == null || space == null || GlobalSpeedController.Instance == null)
            return;

        float yearSec = Mathf.Max(0.01f, GlobalSpeedController.Instance.earthYearSimTime);

        // Revolution
        float simOrbitalPeriod = Mathf.Max(0.0001f, (orbitalPeriodDays / 365.25f) * yearSec);
        orbitAngle += (2f * Mathf.PI / simOrbitalPeriod) * Time.deltaTime;

        Vector3 c = space.InverseTransformPoint(orbitCenter.position);
        Vector3 local = c + new Vector3(Mathf.Cos(orbitAngle) * orbitRadius, 0f, Mathf.Sin(orbitAngle) * orbitRadius);
        transform.position = space.TransformPoint(local);

        // Self-rotation (negative period = retrograde, e.g. Venus)
        float simRotationPeriod = (rotationPeriodHours / 24f) * GlobalSpeedController.Instance.earthDaySimTime;
        if (Mathf.Abs(simRotationPeriod) > 0.0001f)
            rotationAngle += (360f / simRotationPeriod) * Time.deltaTime;

        transform.rotation = space.rotation * Quaternion.Euler(0f, rotationAngle, 0f);
    }

    // Called by OrbitScaler when the Sun is resized.
    public void UpdateOrbitRadius(float scaleFactor)
    {
        orbitRadius = baseRadius * scaleFactor;
    }
}
