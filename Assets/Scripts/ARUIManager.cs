using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

/// <summary>
/// ARUIManager — Gere toda a interface de utilizador da aplicação AR.
/// Coloca num Canvas (Screen Space - Overlay).
/// </summary>
public class ARUIManager : MonoBehaviour
{
    public static ARUIManager Instance { get; private set; }

    [Header("Painel de Informação")]
    public GameObject infoPanel;
    public GameObject infoContentPanel;
    public TextMeshProUGUI infoTitleText;
    public TextMeshProUGUI infoBodyText;
    public Button openInfoButton;
    public Button closeInfoButton;
    [TextArea(2, 4)]
    public string defaultInfoTitle = "Informação";
    [TextArea(3, 8)]
    public string defaultInfoBody = "Texto do painel";

    [Header("HUD - Estado dos Markers")]
    public GameObject hudPanel;
    public TextMeshProUGUI markerCountText;
    public TextMeshProUGUI statusText;

    [Header("Painel de Controlo de Objeto")]
    public GameObject objectControlPanel;
    public Button animButton1;
    public Button animButton2;
    public Button animButton3;
    public Button resetScaleButton;
    public Button toggleRotateButton;

    [Header("Splash / Tutorial")]
    public GameObject splashPanel;
    public float splashDuration = 3f;

    [Header("Animação do Painel")]
    public float panelAnimDuration = 0.25f;

    // Objeto selecionado atualmente
    private ARObject3D selectedObject;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
        if (openInfoButton != null)
            openInfoButton.onClick.AddListener(OpenInfoPanel);

        // Botão de fechar info
        if (closeInfoButton != null)
            closeInfoButton.onClick.AddListener(HideInfoPanel);

        // Botão reset escala
        if (resetScaleButton != null)
            resetScaleButton.onClick.AddListener(ResetSelectedObjectScale);

        // Splash
        if (splashPanel != null)
            StartCoroutine(HideSplashAfterDelay());

        // Subscrever eventos
        ARManager.OnMarkerStateChanged += OnMarkerStateChanged;

        HideInfoPanel();
        UpdateHUD(0);
    }

    void OnDestroy()
    {
        ARManager.OnMarkerStateChanged -= OnMarkerStateChanged;
    }

    // ─── Info Panel ───────────────────────────────────────────────────────────

    public void ShowInfoPanel(string title, string body)
    {
        if (infoTitleText != null) infoTitleText.text = title;
        if (infoBodyText != null) infoBodyText.text = body;
        if (infoPanel != null)
            infoPanel.SetActive(true);

        GameObject panelToShow = infoContentPanel != null ? infoContentPanel : infoPanel;
        if (panelToShow != null)
        {
            panelToShow.SetActive(true);
            StartCoroutine(AnimatePanel(panelToShow, true));
        }
    }

    public void OpenInfoPanel()
    {
        ShowInfoPanel(defaultInfoTitle, defaultInfoBody);
    }

    public void HideInfoPanel()
    {
        GameObject panelToHide = infoContentPanel != null ? infoContentPanel : infoPanel;
        if (panelToHide != null)
            StartCoroutine(AnimatePanel(panelToHide, false));
    }

    // ─── HUD ──────────────────────────────────────────────────────────────────

    private void OnMarkerStateChanged(string markerName, bool isTracked)
    {
        int count = ARManager.Instance != null ? ARManager.Instance.GetActiveMarkerCount() : 0;
        UpdateHUD(count);
    }

    private void UpdateHUD(int activeCount)
    {
        if (markerCountText != null)
            markerCountText.text = $"Markers: {activeCount}";

        if (statusText != null)
        {
            if (activeCount == 0)
                statusText.text = "📷 Aponta para um marker";
            else if (activeCount == 1)
                statusText.text = "✅ 1 marker detetado";
            else
                statusText.text = $"🎯 {activeCount} markers em simultâneo!";
        }
    }

    // ─── Controlo de Objeto ───────────────────────────────────────────────────

    public void SelectObject(ARObject3D obj)
    {
        selectedObject = obj;
        if (objectControlPanel != null) objectControlPanel.SetActive(true);
    }

    public void DeselectObject()
    {
        selectedObject = null;
        if (objectControlPanel != null) objectControlPanel.SetActive(false);
    }

    public void TriggerAnimation1()
    {
        selectedObject?.PlayAnimation("Interact");
    }

    public void TriggerAnimation2()
    {
        selectedObject?.GetComponentInChildren<ObjectAnimationController>()?.SpinOnce();
    }

    public void TriggerAnimation3()
    {
        TriggerAllObjectsJump();
    }

    public void TriggerAllObjectsJump()
    {
        Debug.Log("[ARUIManager] TriggerAllObjectsJump called");
        ARObject3D[] allObjects = null;
#if UNITY_2023_2_OR_NEWER
        allObjects = FindObjectsByType<ARObject3D>(FindObjectsSortMode.None);
#else
        allObjects = FindObjectsOfType<ARObject3D>(true);
#endif

        if (allObjects == null || allObjects.Length == 0)
        {
            Debug.LogWarning("[ARUIManager] No ARObject3D instances found to jump.");
            return;
        }

        Debug.Log($"[ARUIManager] Found {allObjects.Length} ARObject3D instances. Triggering jump.");
        foreach (ARObject3D obj in allObjects)
        {
            if (obj == null || !obj.isActiveAndEnabled) continue;

            var animCtrl = obj.GetComponentInChildren<ObjectAnimationController>();
            if (animCtrl != null)
            {
                // If the object has a dedicated animation controller, use its visual bounce as a fallback.
                animCtrl.BounceScale();
            }
            else
            {
                // Otherwise use the position-based jump we implemented.
                obj.TriggerJumpAnimation();
            }
        }
    }

    private void ResetSelectedObjectScale()
    {
        if (selectedObject != null)
            selectedObject.transform.localScale = Vector3.one;
    }

    // ─── Utilitários ──────────────────────────────────────────────────────────

    private IEnumerator HideSplashAfterDelay()
    {
        yield return new WaitForSeconds(splashDuration);
        if (splashPanel != null)
            splashPanel.SetActive(false);
    }

    private IEnumerator AnimatePanel(GameObject panel, bool show)
    {
        CanvasGroup cg = panel.GetComponent<CanvasGroup>();
        if (cg == null) cg = panel.AddComponent<CanvasGroup>();

        if (show) panel.SetActive(true);

        float start = show ? 0f : 1f;
        float end = show ? 1f : 0f;
        float elapsed = 0f;

        while (elapsed < panelAnimDuration)
        {
            elapsed += Time.deltaTime;
            cg.alpha = Mathf.Lerp(start, end, elapsed / panelAnimDuration);
            yield return null;
        }
        cg.alpha = end;

        if (!show) panel.SetActive(false);
    }
}
