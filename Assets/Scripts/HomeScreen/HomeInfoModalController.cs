using UnityEngine;

public class HomeInfoModalController : MonoBehaviour
{
    [Header("Modal Root")]
    public GameObject infoModal;

    public void OpenInfoModal()
    {
        if (infoModal != null)
            infoModal.SetActive(true);
    }

    public void CloseInfoModal()
    {
        if (infoModal != null)
            infoModal.SetActive(false);
    }
}