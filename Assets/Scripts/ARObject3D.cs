using System.Collections;
using UnityEngine;

/// <summary>
/// ARObject3D — Base para qualquer objeto 3D num marker.
/// Coloca no GameObject raiz do teu modelo 3D (filho do ImageTarget).
/// 
/// Funcionalidades:
///  • Aparece/desaparece com o marker (animação de escala)
///  • Suporta rotação e escala por toque (gestos)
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
    public float rotationSensitivity = 0.3f;
    public float scaleSensitivity = 0.01f;
    public float minScale = 0.3f;
    public float maxScale = 3.0f;

    [Header("Animação do Animator")]
    public string defaultAnimationTrigger = "Idle";
    public string interactAnimationTrigger = "Interact";

    // ─── Componentes ──────────────────────────────────────────────────────────
    private Animator animator;
    private Vector3 originalScale;
    private bool isVisible = false;
    private Coroutine scaleCoroutine;

    // Touch / drag state
    private Vector2 lastTouchPos;
    private bool isDragging = false;
    private float lastPinchDistance = 0f;

    // ─── Unity Lifecycle ──────────────────────────────────────────────────────

    void Awake()
    {
        animator = GetComponentInChildren<Animator>();
        originalScale = transform.localScale;
        // Começa invisível
        transform.localScale = Vector3.zero;
    }

    void Update()
    {
        if (!isVisible) return;

        if (autoRotate)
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

        // Mostrar informação
        ARManager.Instance?.ShowInfoPanel($"<b>{objectName}</b>\n{objectDescription}");

        Debug.Log($"[ARObject3D] Interação em: {objectName}");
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

    private void HandleMouseInput()
    {
        // Rotação com botão esquerdo
        if (Input.GetMouseButtonDown(0))
        {
            lastTouchPos = Input.mousePosition;
            isDragging = true;
        }
        if (Input.GetMouseButton(0) && isDragging)
        {
            Vector2 delta = (Vector2)Input.mousePosition - lastTouchPos;
            transform.Rotate(Vector3.up, -delta.x * rotationSensitivity, Space.World);
            transform.Rotate(Vector3.right, delta.y * rotationSensitivity, Space.World);
            lastTouchPos = Input.mousePosition;
        }
        if (Input.GetMouseButtonUp(0)) isDragging = false;

        // Escala com scroll
        float scroll = Input.mouseScrollDelta.y;
        if (Mathf.Abs(scroll) > 0.01f)
        {
            Vector3 newScale = transform.localScale + Vector3.one * scroll * scaleSensitivity * 10f;
            newScale = Vector3.ClampMagnitude(newScale, maxScale);
            if (newScale.magnitude > minScale)
                transform.localScale = newScale;
        }
    }

    private void HandleTouchInput()
    {
        if (Input.touchCount == 1)
        {
            Touch t = Input.GetTouch(0);
            if (t.phase == TouchPhase.Began)
            {
                lastTouchPos = t.position;
                isDragging = true;
            }
            else if (t.phase == TouchPhase.Moved && isDragging)
            {
                Vector2 delta = t.position - lastTouchPos;
                transform.Rotate(Vector3.up, -delta.x * rotationSensitivity, Space.World);
                transform.Rotate(Vector3.right, delta.y * rotationSensitivity, Space.World);
                lastTouchPos = t.position;
            }
            else if (t.phase == TouchPhase.Ended) isDragging = false;
        }
        else if (Input.touchCount == 2)
        {
            isDragging = false;
            Touch t0 = Input.GetTouch(0);
            Touch t1 = Input.GetTouch(1);

            float currentDist = Vector2.Distance(t0.position, t1.position);

            if (t1.phase == TouchPhase.Began)
            {
                lastPinchDistance = currentDist;
            }
            else if (t0.phase == TouchPhase.Moved || t1.phase == TouchPhase.Moved)
            {
                float delta = currentDist - lastPinchDistance;
                Vector3 newScale = transform.localScale + Vector3.one * delta * scaleSensitivity;
                float mag = newScale.magnitude;
                if (mag >= minScale && mag <= maxScale)
                    transform.localScale = newScale;
                lastPinchDistance = currentDist;
            }
        }
    }

    // ─── Utilitários ──────────────────────────────────────────────────────────

    private IEnumerator ScaleTo(Vector3 target, float duration)
    {
        Vector3 start = transform.localScale;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = scaleInCurve.Evaluate(elapsed / duration);
            transform.localScale = Vector3.Lerp(start, target, t);
            yield return null;
        }
        transform.localScale = target;
    }

    // ─── Click / Tap no objeto ────────────────────────────────────────────────

    void OnMouseDown()
    {
        // Funciona em editor e no web player
        if (isVisible) TriggerInteraction();
    }
}
