using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;

public class TouchableButton : MonoBehaviour
{
    private System.Action onClickAction;
    private Camera cachedCamera;

    public void Initialize(System.Action onClick)
    {
        onClickAction = onClick;
    }

    void Start()
    {
        try
        {
            if (!EnhancedTouchSupport.enabled)
            {
                EnhancedTouchSupport.Enable();
            }
        }
        catch { }
    }

    void Update()
    {
        if (cachedCamera == null)
        {
            cachedCamera = Camera.main;
            if (cachedCamera == null)
            {
                cachedCamera = FindAnyObjectByType<Camera>();
            }
        }

        // 1. Mouse Input (New Input System)
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            Vector2 mousePos = Mouse.current.position.ReadValue();
            if (!IsPointerOverUI(mousePos))
            {
                HandleRaycast(mousePos);
            }
        }

        // 2. Touch Input (Mobile)
        if (Touchscreen.current != null)
        {
            var activeTouches = UnityEngine.InputSystem.EnhancedTouch.Touch.activeTouches;
            foreach (var touch in activeTouches)
            {
                if (touch.phase == UnityEngine.InputSystem.TouchPhase.Began)
                {
                    if (!IsPointerOverUI(touch.screenPosition, touch.touchId))
                    {
                        HandleRaycast(touch.screenPosition);
                    }
                }
            }
        }
    }

    private bool IsPointerOverUI(Vector2 screenPosition, int pointerId = -1)
    {
        if (EventSystem.current == null) return false;

        if (pointerId >= 0)
        {
            return EventSystem.current.IsPointerOverGameObject(pointerId);
        }
        return EventSystem.current.IsPointerOverGameObject();
    }

    private void HandleRaycast(Vector2 screenPosition)
    {
        if (cachedCamera == null) return;

        Ray ray = cachedCamera.ScreenPointToRay(screenPosition);
        if (Physics.Raycast(ray, out RaycastHit hit))
        {
            if (hit.collider != null && (hit.collider.gameObject == gameObject || hit.collider.transform.IsChildOf(transform)))
            {
                onClickAction?.Invoke();
            }
        }
    }
}
