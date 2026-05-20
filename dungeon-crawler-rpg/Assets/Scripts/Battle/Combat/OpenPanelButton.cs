using UnityEngine;

public class OpenPanelButton : MonoBehaviour
{
    [SerializeField] private GameObject targetPanel;
    [SerializeField] private GameObject buttonToHide;

    public void OpenPanel()
    {
        targetPanel.SetActive(true);

        if (buttonToHide != null)
        {
            buttonToHide.SetActive(false);
        }
    }

    public void ClosePanel()
    {
        targetPanel.SetActive(false);

        if (buttonToHide != null)
        {
            buttonToHide.SetActive(true);
        }
    }
}