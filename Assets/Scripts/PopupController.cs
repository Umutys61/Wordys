using TMPro;
using UnityEngine;
using Wordys.Core;

public class PopupController : MonoBehaviour
{
    [SerializeField] private GameObject darkOverlay;
    [SerializeField] private GameObject winPopup;
    [SerializeField] private GameObject losePopup;
    [SerializeField] private TMP_Text winInfoText;
    [SerializeField] private TMP_Text loseInfoText;

    private GameManager gameManager;

    public bool IsOpen => darkOverlay != null && darkOverlay.activeSelf;

    public void Init(GameManager manager)
    {
        gameManager = manager;
        HideAll();
    }

    private void HideAll()
    {
        darkOverlay.SetActive(false);
        winPopup.SetActive(false);
        losePopup.SetActive(false);
    }

    public void ShowWin(string word, int coins)
    {
        if (winInfoText != null)
            winInfoText.text = L.Get("win_info", word, coins);

        darkOverlay.SetActive(true);
        winPopup.SetActive(true);
    }

    public void ShowLose(string word)
    {
        if (loseInfoText != null)
            loseInfoText.text = L.Get("lose_info", word);

        darkOverlay.SetActive(true);
        losePopup.SetActive(true);
    }

    // Wired to the popup buttons in the scene.
    public void OnContinue()
    {
        HideAll();
        gameManager.ContinueAfterPopup();
    }

    public void OnMainMenu()
    {
        HideAll();
        gameManager.ReturnToMenu();
    }
}
