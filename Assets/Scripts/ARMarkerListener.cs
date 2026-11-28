using UnityEngine;
using Vuforia;

public class ARMarkerListener : MonoBehaviour
{
    private ObserverBehaviour observerBehaviour;

    void Start()
    {
        observerBehaviour = GetComponent<ObserverBehaviour>();
        if (observerBehaviour != null)
        {
            observerBehaviour.OnTargetStatusChanged += OnStatusChanged;
        }
    }

    void OnStatusChanged(ObserverBehaviour behaviour, TargetStatus status)
    {
        bool isTracked = (status.Status == Status.TRACKED || status.Status == Status.EXTENDED_TRACKED);

        if (GameHUD.Instance != null)
        {
            GameHUD.Instance.OnTargetTrackingUpdated(isTracked);
        }
    }

    void OnDestroy()
    {
        if (observerBehaviour != null)
        {
            observerBehaviour.OnTargetStatusChanged -= OnStatusChanged;
        }
    }
}
