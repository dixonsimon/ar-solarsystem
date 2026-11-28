using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;

public class ObjectControl : MonoBehaviour
{
    [Header("Target")]
    public Transform augmentedObject;  // Reference to the augmented object

    [Header("Settings")]
    public float rotateSpeed = 60f;
    public float scaleSpeed = 0.05f;  // Scale speed multiplier
    public float minScale = 0.05f;    // Minimum scale limit
    public float maxScale = 3f;       // Maximum scale limit

    private float lastPinchDistance = 0f;
    private Vector2 lastMousePos;
    private bool isMouseDragging = false;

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

        if (augmentedObject == null)
        {
            augmentedObject = transform;
        }
    }

    void Update()
    {
        if (augmentedObject == null) return;

        HandleTouchInput();
        HandleMouseInput();
    }

    private bool IsOverUI(Vector2 pos, int id = -1)
    {
        if (EventSystem.current == null) return false;
        if (id >= 0) return EventSystem.current.IsPointerOverGameObject(id);
        return EventSystem.current.IsPointerOverGameObject();
    }

    private void HandleMouseInput()
    {
        if (Mouse.current == null) return;

        // 1. Mouse Scroll to Scale
        float scroll = Mouse.current.scroll.ReadValue().y;
        if (Mathf.Abs(scroll) > 0.01f)
        {
            float scaleDelta = 1f + Mathf.Sign(scroll) * 0.1f;
            ApplyScale(scaleDelta);
        }

        // 2. Mouse Drag to Rotate
        bool rightPressed = Mouse.current.rightButton.isPressed;
        bool leftPressed = Mouse.current.leftButton.isPressed;
        Vector2 currentMousePos = Mouse.current.position.ReadValue();

        if (rightPressed || (leftPressed && !IsOverUI(currentMousePos)))
        {
            if (!isMouseDragging)
            {
                isMouseDragging = true;
                lastMousePos = currentMousePos;
            }
            else
            {
                Vector2 delta = currentMousePos - lastMousePos;
                if (delta.sqrMagnitude > 0.01f)
                {
                    augmentedObject.Rotate(Vector3.up, -delta.x * rotateSpeed * 0.005f, Space.World);
                    augmentedObject.Rotate(Vector3.right, delta.y * rotateSpeed * 0.005f, Space.World);
                }
                lastMousePos = currentMousePos;
            }
        }
        else
        {
            isMouseDragging = false;
        }
    }

    private void HandleTouchInput()
    {
        if (Touchscreen.current == null) return;

        var activeTouches = UnityEngine.InputSystem.EnhancedTouch.Touch.activeTouches;
        int touchCount = activeTouches.Count;

        if (touchCount == 1)
        {
            var touch = activeTouches[0];
            if (!IsOverUI(touch.screenPosition, touch.touchId) && touch.phase == UnityEngine.InputSystem.TouchPhase.Moved)
            {
                augmentedObject.Rotate(Vector3.up, -touch.delta.x * rotateSpeed * 0.005f, Space.World);
                augmentedObject.Rotate(Vector3.right, touch.delta.y * rotateSpeed * 0.005f, Space.World);
            }
        }
        else if (touchCount == 2)
        {
            var touch1 = activeTouches[0];
            var touch2 = activeTouches[1];
            float pinchDistance = Vector2.Distance(touch1.screenPosition, touch2.screenPosition);

            if (lastPinchDistance > 0f)
            {
                float delta = pinchDistance - lastPinchDistance;
                float scaleFactor = 1f + (delta * scaleSpeed * 0.01f);
                ApplyScale(scaleFactor);
            }
            lastPinchDistance = pinchDistance;
        }
        else
        {
            lastPinchDistance = 0f;
        }
    }

    public void ApplyScale(float factor)
    {
        Vector3 newScale = augmentedObject.localScale * factor;
        newScale.x = Mathf.Clamp(newScale.x, minScale, maxScale);
        newScale.y = Mathf.Clamp(newScale.y, minScale, maxScale);
        newScale.z = Mathf.Clamp(newScale.z, minScale, maxScale);
        augmentedObject.localScale = newScale;
    }
}
