using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Vuforia;

/// <summary>
/// ARManager — Gestão central de todos os markers e objetos 3D.
/// Attach this to a persistent GameObject in the scene (e.g., "ARManager").
/// </summary>
public class ARManager : MonoBehaviour
{
    public static ARManager Instance { get; private set; }

    [Header("Configuração de Markers")]
    [Tooltip("Lista de todos os ImageTarget GameObjects da cena")]
    public List<GameObject> imageTargets = new List<GameObject>();

    [Header("UI")]
    public GameObject infoPanel;
    public TMPro.TextMeshProUGUI infoText;
    [Tooltip("When true, the info panel will open/close automatically when markers change.")]
    public bool autoShowInfoOnMarkerChange = true;

    // Dicionário para saber quais markers estão ativos
    private Dictionary<string, bool> activeMarkers = new Dictionary<string, bool>();

    // Evento disparado quando qualquer marker muda de estado
    public delegate void MarkerStateChanged(string markerName, bool isTracked);
    public static event MarkerStateChanged OnMarkerStateChanged;

    void Awake()
    {
        // Singleton pattern
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void Start()
    {
        // Registar todos os markers automaticamente
        foreach (GameObject target in imageTargets)
        {
            if (target != null)
            {
                string name = target.name;
                activeMarkers[name] = false;

                // Adicionar o handler se não tiver
                MarkerEventHandler handler = target.GetComponent<MarkerEventHandler>();
                if (handler == null)
                    handler = target.AddComponent<MarkerEventHandler>();

                handler.Initialize(name);
            }
        }

        HideInfoPanel();
        Debug.Log($"[ARManager] Iniciado com {imageTargets.Count} markers registados.");
    }

    /// <summary>
    /// Chamado pelo MarkerEventHandler quando um marker é detetado ou perdido.
    /// </summary>
    public void SetMarkerActive(string markerName, bool isActive)
    {
        if (activeMarkers.ContainsKey(markerName))
            activeMarkers[markerName] = isActive;

        OnMarkerStateChanged?.Invoke(markerName, isActive);

        int count = GetActiveMarkerCount();
        Debug.Log($"[ARManager] Marker '{markerName}' → {(isActive ? "DETETADO" : "PERDIDO")} | Ativos: {count}");

        UpdateMultiTargetUI();
    }

    public bool IsMarkerActive(string markerName)
    {
        return activeMarkers.ContainsKey(markerName) && activeMarkers[markerName];
    }

    public int GetActiveMarkerCount()
    {
        int count = 0;
        foreach (var kv in activeMarkers)
            if (kv.Value) count++;
        return count;
    }

    // ─── Info Panel ───────────────────────────────────────────────────────────

    public void ShowInfoPanel(string text)
    {
        if (ARUIManager.Instance != null)
        {
            ARUIManager.Instance.ShowInfoPanel("Info", text);
            return;
        }

        if (infoPanel != null) infoPanel.SetActive(true);
        if (infoText != null) infoText.text = text;
    }

    public void HideInfoPanel()
    {
        if (ARUIManager.Instance != null)
        {
            ARUIManager.Instance.HideInfoPanel();
            return;
        }

        if (infoPanel != null) infoPanel.SetActive(false);
    }

    // ─── Multi-target feedback ────────────────────────────────────────────────

    private void UpdateMultiTargetUI()
    {
        int count = GetActiveMarkerCount();
        if (!autoShowInfoOnMarkerChange)
        {
            // Do not automatically open/close the info panel when markers change.
            return;
        }

        if (count > 1)
        {
            ShowInfoPanel($"✅ {count} markers ativos em simultâneo!\nMulti-target ativo.");
        }
        else if (count == 1)
        {
            // Encontrar qual está ativo
            foreach (var kv in activeMarkers)
                if (kv.Value) { ShowInfoPanel($"Marker: {kv.Key}"); break; }
        }
        else
        {
            HideInfoPanel();
        }
    }
}
