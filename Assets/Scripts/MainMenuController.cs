using UnityEngine;
using Wordys.Core;

public class MainMenuController : MonoBehaviour
{
    [SerializeField] private GameManager gameManager;
    [SerializeField] private GameObject menuPanel;
    [SerializeField] private GameObject gamePanel;

    // Wired to the 4/5/6/7 letter buttons.
    public void OnWordLengthSelected(int length)
    {
        menuPanel.SetActive(false);
        gamePanel.SetActive(true);
        gameManager.StartGame(length);
    }

    public void ShowMenu()
    {
        menuPanel.SetActive(true);
        gamePanel.SetActive(false);
    }

    // Wire a language button to one of these.
    public void ToggleLanguage()
    {
        GameSettings.Language = GameSettings.Language == GameLanguage.Turkish
            ? GameLanguage.English
            : GameLanguage.Turkish;
    }

    public void SetTurkish() => GameSettings.Language = GameLanguage.Turkish;
    public void SetEnglish() => GameSettings.Language = GameLanguage.English;
}
