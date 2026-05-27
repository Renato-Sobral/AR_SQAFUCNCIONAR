using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

public enum ObjectDragMode
{
    Rotate,
    Move
}

/// <summary>
/// ARObject3D — Base para qualquer objeto 3D num marker.
/// Coloca no GameObject raiz do teu modelo 3D (filho do ImageTarget).
///
/// Funcionalidades:
///  • Aparece/desaparece com o marker (animação de escala)
///  • Suporta rotação, escala e reposicionamento por toque/rato
///  • Pode ativar animações via botão
///  • Mostra informação sobre o objeto
/// </summary>
public class ARObject3D : MonoBehaviour
{
    [Header("Informação do Objeto")]
    public string objectName = "Objeto 3D";
    [TextArea(3, 6)]
    public string objectDescription = "Descrição do objeto.";

    [Header("Animação de Aparecimento")]
    public float scaleInDuration = 0.4f;
    public AnimationCurve scaleInCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

    [Header("Rotação Automática")]
    public bool autoRotate = false;
    public float autoRotateSpeed = 30f;
    public Vector3 autoRotateAxis = Vector3.up;

    [Header("Interação por Toque/Rato")]
    public bool enableTouchInteraction = true;
    public Camera interactionCamera;
    public ObjectDragMode dragMode = ObjectDragMode.Rotate;
    [Tooltip("Se verdadeiro, o objeto ficará escondido (scale = 0) até o marker ser encontrado. Se falso, o objeto não será forçado a zero scale na inicialização.")]
    public bool hideUntilMarker = true;
    public float rotationSensitivity = 0.3f;
    public float scaleSensitivity = 0.01f;
    public float minScale = 0.3f;
    public float maxScale = 3.0f;
    public float dragThresholdPixels = 6f;

    [Header("Animação do Animator")]
    public string defaultAnimationTrigger = "Idle";
    public string interactAnimationTrigger = "Interact";

    [Header("Animação de Salto")]
    public float jumpHeight = 0.08f;
    public float jumpDuration = 0.35f;

    // ─── Componentes ──────────────────────────────────────────────────────────
    private Animator animator;
    private Vector3 originalScale;
    private bool isVisible = false;
    private Coroutine scaleCoroutine;
    private Coroutine jumpCoroutine;

    // Touch / drag state
    private Vector2 lastTouchPos;
    private bool isDragging = false;
    private float lastPinchDistance = 0f;
    private bool isPositionDragging = false;
    private bool pendingTap = false;
    private Vector2 dragStartScreenPos;
    private Plane dragPlane;
    private Vector3 dragOffset;

    // ─── Unity Lifecycle ──────────────────────────────────────────────────────

    void Awake()
    {
        EnhancedTouchSupport.Enable();

        animator = GetComponentInChildren<Animator>();
        originalScale = transform.localScale;
        // Só começa invisível se estivermos configurados para isso e formos filho de um ImageTarget/Marker
        bool hasMarkerParent = GetComponentInParent<MarkerEventHandler>() != null;
        if (hideUntilMarker && hasMarkerParent)
        {
            transform.localScale = Vector3.zero;
            isVisible = false;
        }
        else
        {
            // Mantém visível por padrão
            isVisible = true;
        }

        // FIX: fall back to Camera.main if none assigned
        if (interactionCamera == null)
            interactionCamera = Camera.main;
    }

    void Update()
    {
        if (!isVisible) return;

        // FIX: only auto-rotate when the user is not dragging, so both don't fight
        if (autoRotate && !isDragging)
            transform.Rotate(autoRotateAxis, autoRotateSpeed * Time.deltaTime, Space.Self);

        if (enableTouchInteraction)
            HandleInput();
    }

    // ─── Marker callbacks ─────────────────────────────────────────────────────

    public void OnMarkerFound()
    {
        isVisible = true;
        if (scaleCoroutine != null) StopCoroutine(scaleCoroutine);
        scaleCoroutine = StartCoroutine(ScaleTo(originalScale, scaleInDuration));

        PlayAnimation(defaultAnimationTrigger);
    }

    public void OnMarkerLost()
    {
        isVisible = false;
        if (scaleCoroutine != null) StopCoroutine(scaleCoroutine);
        scaleCoroutine = StartCoroutine(ScaleTo(Vector3.zero, scaleInDuration * 0.6f));
    }

    // ─── Animações ────────────────────────────────────────────────────────────

    private IEnumerator ScaleTo(Vector3 target, float duration)
    {
        Vector3 start = transform.localScale;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float curveT = scaleInCurve.Evaluate(t);
            transform.localScale = Vector3.LerpUnclamped(start, target, curveT);
            yield return null;
        }
        transform.localScale = target;
    }

    public void PlayAnimation(string triggerName)
    {
        if (animator != null && !string.IsNullOrEmpty(triggerName))
        {
            animator.ResetTrigger(triggerName);
            animator.SetTrigger(triggerName);
        }
    }

    /// <summary>
    /// Chamado pelo botão de interação na UI ou por toque no objeto.
    /// </summary>
    public void TriggerInteraction()
    {
        PlayAnimation(interactAnimationTrigger);

        // FIX: null-coalesce objectDescription to avoid null concat
        string name = objectName ?? "Objeto";
        string desc = objectDescription ?? "";
        ARManager.Instance?.ShowInfoPanel($"<b>{name}</b>\n{desc}");

        Debug.Log($"[ARObject3D] Interação em: {objectName}");
    }

    public void TriggerJumpAnimation()
    {
        if (!isVisible) return;

        if (jumpCoroutine != null)
            StopCoroutine(jumpCoroutine);

        jumpCoroutine = StartCoroutine(JumpRoutine());
    }

    private IEnumerator JumpRoutine()
    {
        Debug.Log($"[ARObject3D] JumpRoutine START on '{gameObject.name}' (jumpHeight={jumpHeight}, jumpDuration={jumpDuration})");

        Vector3 startPos = transform.localPosition;
        float halfDuration = Mathf.Max(0.05f, jumpDuration * 0.5f);
        float elapsed = 0f;

        while (elapsed < halfDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / halfDuration);
            float eased = Mathf.SmoothStep(0f, 1f, t);
            transform.localPosition = startPos + Vector3.up * (jumpHeight * eased);
            yield return null;
        }

        elapsed = 0f;
        while (elapsed < halfDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / halfDuration);
            float eased = Mathf.SmoothStep(1f, 0f, t);
            transform.localPosition = startPos + Vector3.up * (jumpHeight * eased);
            yield return null;
        }

        transform.localPosition = startPos;
        Debug.Log($"[ARObject3D] JumpRoutine END on '{gameObject.name}'");
        jumpCoroutine = null;
    }

    // ─── Input (toque & rato) ─────────────────────────────────────────────────

    private void HandleInput()
    {
#if UNITY_EDITOR || UNITY_STANDALONE
        HandleMouseInput();
#else
        HandleTouchInput();
#endif
    }

    // ─── FIX: unified scale helper using Clamp instead of ClampMagnitude ──────
    // ClampMagnitude clamps the vector length, not per-axis values, which caused
    // non-uniform scales to behave incorrectly. We clamp the uniform scalar instead.
    private void ApplyScaleDelta(float delta)
    {
        float currentUniform = transform.localScale.x;
        float newUniform = Mathf.Clamp(currentUniform + delta, minScale, maxScale);
        transform.localScale = Vector3.one * newUniform;
    }

    private void HandleMouseInput()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null) return;

        if (dragMode == ObjectDragMode.Move)
        {
            HandleMousePositionDrag();

            float wheelScroll = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(wheelScroll) > 0.01f)
                ApplyScaleDelta(wheelScroll * scaleSensitivity * 10f);

            return;
        }

        // Rotation with left button
        if (mouse.leftButton.wasPressedThisFrame)
        {
            lastTouchPos = mouse.position.ReadValue();
            isDragging = true;
        }
        if (mouse.leftButton.isPressed && isDragging)
        {
            Vector2 currentPosition = mouse.position.ReadValue();
            Vector2 delta = currentPosition - lastTouchPos;
            transform.Rotate(Vector3.up, -delta.x * rotationSensitivity, Space.World);
            transform.Rotate(Vector3.right, delta.y * rotationSensitivity, Space.World);
            lastTouchPos = currentPosition;
        }
        if (mouse.leftButton.wasReleasedThisFrame) isDragging = false;

        // Scale with scroll wheel
        float scroll = mouse.scroll.ReadValue().y;
        if (Mathf.Abs(scroll) > 0.01f)
            ApplyScaleDelta(scroll * scaleSensitivity * 10f);
    }

    private void HandleTouchInput()
    {
        if (Touch.activeTouches.Count == 0) return;

        if (dragMode == ObjectDragMode.Move)
        {
            HandleTouchPositionDrag();
            return;
        }

        if (Touch.activeTouches.Count == 1)
        {
            Touch t = Touch.activeTouches[0];
            if (t.phase == TouchPhase.Began)
            {
                lastTouchPos = t.screenPosition;
                isDragging = true;
                pendingTap = true;
                dragStartScreenPos = t.screenPosition;
            }
            else if (t.phase == TouchPhase.Moved && isDragging)
            {
                // Cancel tap if finger moved beyond threshold
                if (pendingTap && Vector2.Distance(t.screenPosition, dragStartScreenPos) > dragThresholdPixels)
                    pendingTap = false;

                Vector2 delta = t.screenPosition - lastTouchPos;
                transform.Rotate(Vector3.up, -delta.x * rotationSensitivity, Space.World);
                transform.Rotate(Vector3.right, delta.y * rotationSensitivity, Space.World);
                lastTouchPos = t.screenPosition;
            }
            else if (t.phase == TouchPhase.Ended)
            {
                if (pendingTap)
                    TriggerInteraction();
                isDragging = false;
                pendingTap = false;
            }
        }
        else if (Touch.activeTouches.Count >= 2)
        {
            // FIX: completed the truncated pinch-zoom block
            isDragging = false;
            pendingTap = false;

            Touch t0 = Touch.activeTouches[0];
            Touch t1 = Touch.activeTouches[1];

            float currentDist = Vector2.Distance(t0.screenPosition, t1.screenPosition);

            if (t1.phase == TouchPhase.Began)
            {
                lastPinchDistance = currentDist;
            }
            else if (t0.phase == TouchPhase.Moved || t1.phase == TouchPhase.Moved)
            {
                float pinchDelta = currentDist - lastPinchDistance;
                ApplyScaleDelta(pinchDelta * scaleSensitivity);
                lastPinchDistance = currentDist;
            }
        }
    }

    // ─── Position drag helpers ────────────────────────────────────────────────

    private void HandleMousePositionDrag()
    {
        if (interactionCamera == null) return;

        Mouse mouse = Mouse.current;
        if (mouse == null) return;

        if (mouse.leftButton.wasPressedThisFrame)
        {
            dragStartScreenPos = mouse.position.ReadValue();
            isPositionDragging = false;
            pendingTap = true;

            dragPlane = new Plane(interactionCamera.transform.forward, transform.position);
            Ray ray = interactionCamera.ScreenPointToRay(mouse.position.ReadValue());
            if (dragPlane.Raycast(ray, out float enter))
                dragOffset = transform.position - ray.GetPoint(enter);
        }

        if (mouse.leftButton.isPressed)
        {
            if (!isPositionDragging &&
                Vector2.Distance(mouse.position.ReadValue(), dragStartScreenPos) > dragThresholdPixels)
            {
                isPositionDragging = true;
                pendingTap = false;
            }

            if (isPositionDragging)
            {
                Ray ray = interactionCamera.ScreenPointToRay(mouse.position.ReadValue());
                if (dragPlane.Raycast(ray, out float enter))
                    transform.position = ray.GetPoint(enter) + dragOffset;
            }
        }

        if (mouse.leftButton.wasReleasedThisFrame)
        {
            if (pendingTap)
                TriggerInteraction();
            isPositionDragging = false;
            pendingTap = false;
        }
    }

    private void HandleTouchPositionDrag()
    {
        if (interactionCamera == null) return;

        if (Touch.activeTouches.Count == 0) return;

        if (Touch.activeTouches.Count == 1)
        {
            Touch t = Touch.activeTouches[0];

            if (t.phase == TouchPhase.Began)
            {
                dragStartScreenPos = t.screenPosition;
                isPositionDragging = false;
                pendingTap = true;

                dragPlane = new Plane(interactionCamera.transform.forward, transform.position);
                Ray ray = interactionCamera.ScreenPointToRay(t.screenPosition);
                if (dragPlane.Raycast(ray, out float enter))
                    dragOffset = transform.position - ray.GetPoint(enter);
            }
            else if (t.phase == TouchPhase.Moved)
            {
                if (!isPositionDragging &&
                    Vector2.Distance(t.screenPosition, dragStartScreenPos) > dragThresholdPixels)
                {
                    isPositionDragging = true;
                    pendingTap = false;
                }

                if (isPositionDragging)
                {
                    Ray ray = interactionCamera.ScreenPointToRay(t.screenPosition);
                    if (dragPlane.Raycast(ray, out float enter))
                        transform.position = ray.GetPoint(enter) + dragOffset;
                }
            }
            else if (t.phase == TouchPhase.Ended)
            {
                if (pendingTap)
                    TriggerInteraction();
                isPositionDragging = false;
                pendingTap = false;
            }
        }
        else if (Touch.activeTouches.Count >= 2)
        {
            isPositionDragging = false;
            pendingTap = false;

            Touch t0 = Touch.activeTouches[0];
            Touch t1 = Touch.activeTouches[1];
            float currentDist = Vector2.Distance(t0.screenPosition, t1.screenPosition);

            if (t1.phase == TouchPhase.Began)
            {
                lastPinchDistance = currentDist;
            }
            else if (t0.phase == TouchPhase.Moved || t1.phase == TouchPhase.Moved)
            {
                float pinchDelta = currentDist - lastPinchDistance;
                ApplyScaleDelta(pinchDelta * scaleSensitivity);
                lastPinchDistance = currentDist;
            }
        }
    }
}