using UnityEngine;

public class ViewerModelSetupController : MonoBehaviour
{
    [Header("References")]
    public Transform modelVisualRoot;   // HealthyLungs_Visual
    public Transform modelPartsRoot;    // HealthyLungs

    [Header("Options")]
    public bool centerOnStart = true;

    private void Start()
    {
        if (centerOnStart)
            CenterModelVisual();
    }

    [ContextMenu("Center Model Visual")]
    public void CenterModelVisual()
    {
        if (modelVisualRoot == null || modelPartsRoot == null)
            return;

        Renderer[] renderers = modelPartsRoot.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
            return;

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);

        Vector3 worldCenter = bounds.center;

        // move visual root so model center aligns with pivot origin
        Vector3 delta = modelVisualRoot.position - worldCenter;
        modelVisualRoot.position += delta;

        Debug.Log("Model visual centered to pivot.");
    }
}