using UnityEngine;
using Vuforia;

/// <summary>
/// MarkerEventHandler — Coloca num ImageTarget e gere o seu ciclo de vida.
/// Deteta quando o marker é encontrado/perdido e notifica o ARManager.
/// </summary>
public class MarkerEventHandler : DefaultObserverEventHandler
{
    [HideInInspector] public string markerName;

    // Referência ao objeto 3D filho (filho direto do ImageTarget)
    private ARObject3D arObject;

    public void Initialize(string name)
    {
        markerName = name;
        arObject = GetComponentInChildren<ARObject3D>(true);
    }

    // ─── Estado do marker ────────────────────────────────────────────────────

    private void HandleTargetFound()
    {
        ARManager.Instance?.SetMarkerActive(markerName, true);
        arObject?.OnMarkerFound();
        Debug.Log($"[MarkerEventHandler] FOUND: {markerName}");
    }

    private void HandleTargetLost()
    {
        ARManager.Instance?.SetMarkerActive(markerName, false);
        arObject?.OnMarkerLost();
        Debug.Log($"[MarkerEventHandler] LOST: {markerName}");
    }

    protected override void OnTrackingFound()
    {
        base.OnTrackingFound();
        HandleTargetFound();
    }

    protected override void OnTrackingLost()
    {
        base.OnTrackingLost();
        HandleTargetLost();
    }
}
