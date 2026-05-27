using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

/// <summary>
/// TouchInteractionManager — Gere gestos globais:
///  • 1 dedo: roda o objeto selecionado
///  • 2 dedos (pinch): escala o objeto selecionado
///  • Toque curto: seleciona objeto / dispara animação
/// 
/// Coloca num GameObject vazio "InputManager".
/// </summary>
public class TouchInteractionManager : MonoBehaviour
{
    [Header("Sensibilidades")]
    public float rotationSensitivity = 0.4f;
    public float scaleSensitivity = 0.005f;
    public float minScale = 0.1f;
    public float maxScale = 5.0f;

    [Header("Câmera AR")]
    public Camera arCamera;

    private ARObject3D currentTarget;
    private Vector2 lastSingleTouchPos;
    private float lastPinchDistance;
    private Plane dragPlane;
    private Vector3 dragOffset;
    private bool isDragging;

    void Awake()
    {
        EnhancedTouchSupport.Enable();
    }

    void Update()
    {
#if UNITY_EDITOR || UNITY_STANDALONE
        HandleMouseInput();
#else
        HandleTouchInput();
#endif
    }

    // ─── Mouse (editor / WebGL desktop) ──────────────────────────────────────

    private void HandleMouseInput()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null) return;

        if (mouse.leftButton.wasPressedThisFrame)
        {
            Vector2 mousePosition = mouse.position.ReadValue();
            isDragging = TrySelectObject(mousePosition);
            if (isDragging)
            {
                lastSingleTouchPos = mousePosition;
                BeginDrag(mousePosition);
            }
        }

        if (mouse.leftButton.isPressed && isDragging && currentTarget != null)
        {
            Vector2 mousePosition = mouse.position.ReadValue();
            UpdateDragPosition(mousePosition);
            lastSingleTouchPos = mousePosition;
        }

        if (mouse.leftButton.wasReleasedThisFrame) isDragging = false;

        // Scroll = escala
        float scroll = mouse.scroll.ReadValue().y;
        if (Mathf.Abs(scroll) > 0.001f && currentTarget != null)
            ScaleTarget(scroll * 20f * scaleSensitivity);
    }

    // ─── Touch (mobile / WebGL mobile) ───────────────────────────────────────

    private void HandleTouchInput()
    {
        if (Touch.activeTouches.Count == 0) return;

        if (Touch.activeTouches.Count == 1)
        {
            Touch touch = Touch.activeTouches[0];
            switch (touch.phase)
            {
                case TouchPhase.Began:
                    isDragging = TrySelectObject(touch.screenPosition);
                    if (isDragging)
                    {
                        lastSingleTouchPos = touch.screenPosition;
                        BeginDrag(touch.screenPosition);
                    }
                    break;

                case TouchPhase.Moved:
                    if (isDragging && currentTarget != null)
                    {
                        UpdateDragPosition(touch.screenPosition);
                        lastSingleTouchPos = touch.screenPosition;
                    }
                    break;

                case TouchPhase.Ended:
                    isDragging = false;
                    break;
            }
        }
        else if (Touch.activeTouches.Count >= 2)
        {
            isDragging = false;
            Touch t0 = Touch.activeTouches[0];
            Touch t1 = Touch.activeTouches[1];
            float dist = Vector2.Distance(t0.screenPosition, t1.screenPosition);

            if (t1.phase == TouchPhase.Began)
                lastPinchDistance = dist;
            else if ((t0.phase == TouchPhase.Moved || t1.phase == TouchPhase.Moved) && currentTarget != null)
            {
                float delta = dist - lastPinchDistance;
                ScaleTarget(delta * scaleSensitivity);
                lastPinchDistance = dist;
            }
        }
    }

    // ─── Lógica de Interação ──────────────────────────────────────────────────

    private bool TrySelectObject(Vector2 screenPos)
    {
        Camera cam = arCamera != null ? arCamera : Camera.main;
        if (cam == null) return false;

        Ray ray = cam.ScreenPointToRay(screenPos);
        if (Physics.Raycast(ray, out RaycastHit hit, 100f))
        {
            ARObject3D obj = hit.collider.GetComponentInParent<ARObject3D>();
            if (obj != null)
            {
                currentTarget = obj;
                obj.TriggerInteraction();
                ARUIManager.Instance?.SelectObject(obj);
                return true;
            }
        }

        // Clique no vazio — deselecionar
        currentTarget = null;
        ARUIManager.Instance?.DeselectObject();
        ARManager.Instance?.HideInfoPanel();
        return false;
    }

    private void BeginDrag(Vector2 screenPos)
    {
        Camera cam = arCamera != null ? arCamera : Camera.main;
        if (cam == null || currentTarget == null) return;

        dragPlane = new Plane(cam.transform.forward, currentTarget.transform.position);
        Ray ray = cam.ScreenPointToRay(screenPos);

        if (dragPlane.Raycast(ray, out float enter))
        {
            Vector3 hitPoint = ray.GetPoint(enter);
            dragOffset = currentTarget.transform.position - hitPoint;
        }
        else
        {
            dragOffset = Vector3.zero;
        }
    }

    private void UpdateDragPosition(Vector2 screenPos)
    {
        if (currentTarget == null) return;

        Camera cam = arCamera != null ? arCamera : Camera.main;
        if (cam == null) return;

        Ray ray = cam.ScreenPointToRay(screenPos);
        if (dragPlane.Raycast(ray, out float enter))
        {
            Vector3 hitPoint = ray.GetPoint(enter);
            currentTarget.transform.position = hitPoint + dragOffset;
        }
    }

    private void ScaleTarget(float delta)
    {
        if (currentTarget == null) return;
        Vector3 newScale = currentTarget.transform.localScale + Vector3.one * delta;
        float mag = newScale.x; // assumindo escala uniforme
        if (mag >= minScale && mag <= maxScale)
            currentTarget.transform.localScale = newScale;
    }
}
