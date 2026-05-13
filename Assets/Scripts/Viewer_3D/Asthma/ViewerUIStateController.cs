using UnityEngine;

public class ViewerUIStateController : MonoBehaviour
{
    private int openModalCount = 0;

    public void RegisterModalOpen()
    {
        openModalCount++;
        openModalCount = Mathf.Max(openModalCount, 0);

        Debug.Log("Modal opened. Count = " + openModalCount);
    }

    public void RegisterModalClose()
    {
        openModalCount--;
        openModalCount = Mathf.Max(openModalCount, 0);

        Debug.Log("Modal closed. Count = " + openModalCount);
    }

    public bool IsInputBlocked()
    {
        return openModalCount > 0;
    }
}