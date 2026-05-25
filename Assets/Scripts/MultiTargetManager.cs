using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// MultiTargetManager — Deteta quando múltiplos markers estão visíveis em simultâneo
/// e pode ativar efeitos especiais ou objetos combinados.
/// 
/// Coloca este script num GameObject vazio chamado "MultiTargetManager".
/// </summary>
public class MultiTargetManager : MonoBehaviour
{
    [System.Serializable]
    public class MultiTargetCombo
    {
        [Tooltip("Nomes dos markers que têm de estar todos visíveis")]
        public List<string> requiredMarkers = new List<string>();
        [Tooltip("Objeto que aparece quando todos os markers da lista estão visíveis")]
        public GameObject comboObject;
        [Tooltip("Mensagem mostrada quando a combinação é detetada")]
        [TextArea(2, 4)]
        public string comboMessage = "Combinação detetada!";
        [HideInInspector] public bool wasActive = false;
    }

    [Header("Combinações de Markers")]
    public List<MultiTargetCombo> combos = new List<MultiTargetCombo>();

    [Header("Efeito Visual (opcional)")]
    public ParticleSystem comboEffect;

    void OnEnable()
    {
        ARManager.OnMarkerStateChanged += OnMarkerChanged;
    }

    void OnDisable()
    {
        ARManager.OnMarkerStateChanged -= OnMarkerChanged;
    }

    private void OnMarkerChanged(string markerName, bool isTracked)
    {
        EvaluateCombos();
    }

    private void EvaluateCombos()
    {
        if (ARManager.Instance == null) return;

        foreach (var combo in combos)
        {
            bool allActive = true;
            foreach (string marker in combo.requiredMarkers)
            {
                if (!ARManager.Instance.IsMarkerActive(marker))
                {
                    allActive = false;
                    break;
                }
            }

            // Entrou na combinação
            if (allActive && !combo.wasActive)
            {
                combo.wasActive = true;
                if (combo.comboObject != null) combo.comboObject.SetActive(true);
                if (comboEffect != null) comboEffect.Play();
                ARManager.Instance?.ShowInfoPanel("🎯 " + combo.comboMessage);
                Debug.Log($"[MultiTargetManager] Combo ativo: {string.Join(" + ", combo.requiredMarkers)}");
            }
            // Saiu da combinação
            else if (!allActive && combo.wasActive)
            {
                combo.wasActive = false;
                if (combo.comboObject != null) combo.comboObject.SetActive(false);
                Debug.Log($"[MultiTargetManager] Combo desativado: {string.Join(" + ", combo.requiredMarkers)}");
            }
        }
    }

    void Start()
    {
        // Garantir que os objetos de combo começam desativados
        foreach (var combo in combos)
            if (combo.comboObject != null)
                combo.comboObject.SetActive(false);
    }
}
