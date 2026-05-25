using UnityEngine;
using System.Runtime.InteropServices;

/// <summary>
/// WebGLBridge — Ponte entre Unity WebGL e o browser.
/// Permite que a página HTML chame funções Unity e vice-versa.
/// Coloca num GameObject "WebGLBridge" na cena.
/// 
/// NOTA: Só funciona em builds WebGL. É ignorado em mobile.
/// </summary>
public class WebGLBridge : MonoBehaviour
{
#if UNITY_WEBGL && !UNITY_EDITOR
    // Importa função JavaScript definida no teu jslib ou no template HTML
    [DllImport("__Internal")]
    private static extern void JS_OnMarkerDetected(string markerName, bool isActive);

    [DllImport("__Internal")]
    private static extern void JS_OnObjectInteracted(string objectName);
#endif

    void OnEnable()
    {
        ARManager.OnMarkerStateChanged += HandleMarkerChanged;
    }

    void OnDisable()
    {
        ARManager.OnMarkerStateChanged -= HandleMarkerChanged;
    }

    private void HandleMarkerChanged(string markerName, bool isActive)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        JS_OnMarkerDetected(markerName, isActive);
#endif
        Debug.Log($"[WebGLBridge] Marker event → {markerName}: {isActive}");
    }

    /// <summary>
    /// Chamado a partir do JavaScript com SendMessage().
    /// Exemplo JS: unityInstance.SendMessage('WebGLBridge', 'TriggerFromJS', 'MarkerA');
    /// </summary>
    public void TriggerFromJS(string markerName)
    {
        Debug.Log($"[WebGLBridge] Chamado do JS: {markerName}");
        // Podes usar isto para forçar animações via JS
    }
}
