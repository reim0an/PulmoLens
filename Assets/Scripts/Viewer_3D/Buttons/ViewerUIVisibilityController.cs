using System.Collections.Generic;
using UnityEngine;

public class ViewerUIVisibilityController : MonoBehaviour
{

    [Header("Highlight")]
    public GameObject hideInterfaceHighlight;

    [Header("Always Visible UI")]
    public GameObject partInfoPanel;
    public GameObject logo;
    public GameObject identifier;
    public GameObject hideInterfaceButton;

    [Header("UI Root")]
    public GameObject uiRoot;   // usually yung Canvas or UI parent

    private List<GameObject> hiddenObjects = new List<GameObject>();
    private bool isHiddenMode = false;

    public void ToggleHideInterface()
    {
        if (!isHiddenMode)
            HideUI();
        else
            ShowUI();
    }

    private void HideUI()
    {
        hiddenObjects.Clear();

        foreach (Transform child in uiRoot.transform)
        {
            GameObject go = child.gameObject;

            if (go == partInfoPanel) continue;
            if (go == logo) continue;
            if (go == identifier) continue;
            if (go == hideInterfaceButton) continue;

            if (go.activeSelf)
            {
                go.SetActive(false);
                hiddenObjects.Add(go);
            }
        }

        if (hideInterfaceHighlight != null)
            hideInterfaceHighlight.SetActive(true);

        isHiddenMode = true;
    }

    private void ShowUI()
    {
        foreach (GameObject go in hiddenObjects)
        {
            if (go != null)
                go.SetActive(true);
        }

        hiddenObjects.Clear();

 
        if (hideInterfaceHighlight != null)
            hideInterfaceHighlight.SetActive(false);

        isHiddenMode = false;
    }
}