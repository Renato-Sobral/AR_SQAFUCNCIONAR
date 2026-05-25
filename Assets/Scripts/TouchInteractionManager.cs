using UnityEngine;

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
    private bool isDragging;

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
        if (Input.GetMouseButtonDown(0))
        {
            TrySelectObject(Input.mousePosition);
            lastSingleTouchPos = Input.mousePosition;
            isDragging = true;
        }

        if (Input.GetMouseButton(0) && isDragging && currentTarget != null)
        {
            Vector2 delta = (Vector2)Input.mousePosition - lastSingleTouchPos;
            RotateTarget(delta);
            lastSingleTouchPos = Input.mousePosition;
        }

        if (Input.GetMouseButtonUp(0)) isDragging = false;

        // Scroll = escala
        float scroll = Input.mouseScrollDelta.y;
        if (Mathf.Abs(scroll) > 0.001f && currentTarget != null)
            ScaleTarget(scroll * 20f * scaleSensitivity);
    }

    // ─── Touch (mobile / WebGL mobile) ───────────────────────────────────────

    private void HandleTouchInput()
    {
        if (Input.touchCount == 1)
        {
            Touch touch = Input.GetTouch(0);
            switch (touch.phase)
            {
                case TouchPhase.Began:
                    TrySelectObject(touch.position);
                    lastSingleTouchPos = touch.position;
                    isDragging = true;
                    break;

                case TouchPhase.Moved:
                    if (isDragging && currentTarget != null)
                    {
                        Vector2 delta = touch.position - lastSingleTouchPos;
                        RotateTarget(delta);
                        lastSingleTouchPos = touch.position;
                    }
                    break;

                case TouchPhase.Ended:
                    isDragging = false;
                    break;
            }
        }
        else if (Input.touchCount == 2)
        {
            isDragging = false;
            Touch t0 = Input.GetTouch(0);
            Touch t1 = Input.GetTouch(1);
            float dist = Vector2.Distance(t0.position, t1.position);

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

    private void TrySelectObject(Vector2 screenPos)
    {
        Camera cam = arCamera != null ? arCamera : Camera.main;
        if (cam == null) return;

        Ray ray = cam.ScreenPointToRay(screenPos);
        if (Physics.Raycast(ray, out RaycastHit hit, 100f))
        {
            ARObject3D obj = hit.collider.GetComponentInParent<ARObject3D>();
            if (obj != null)
            {
                currentTarget = obj;
                obj.TriggerInteraction();
                ARUIManager.Instance?.SelectObject(obj);
                return;
            }
        }

        // Clique no vazio — deselecionar
        currentTarget = null;
        ARUIManager.Instance?.DeselectObject();
        ARManager.Instance?.HideInfoPanel();
    }

    private void RotateTarget(Vector2 delta)
    {
        if (currentTarget == null) return;
        currentTarget.transform.Rotate(Vector3.up, -delta.x * rotationSensitivity, Space.World);
        currentTarget.transform.Rotate(Vector3.right, delta.y * rotationSensitivity, Space.World);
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
