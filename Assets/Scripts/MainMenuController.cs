using UnityEngine;
using Wordys.Core;

/// <summary>
/// Entry points for starting rounds and switching between the menu and the game.
/// The screens themselves are built by AppUI; this keeps GameManager's old calls working.
/// </summary>
public class MainMenuController : MonoBehaviour
{
    [SerializeField] private GameManager gameManager;
    [SerializeField] private GameObject menuPanel;
    [SerializeField] private GameObject gamePanel;

    public GameObject GamePanel => gamePanel;

    public void OnPlayJourney()
    {
        ShowGame();
        gameManager.StartJourney();
    }

    public void OnPlayDaily()
    {
        ShowGame();
        gameManager.StartDaily();
    }

    public void OnPlayDailyArchive(int day)
    {
        ShowGame();
        gameManager.StartDaily(day);
    }

    public void OnFreePlay(int length)
    {
        ShowGame();
        gameManager.StartFreePlay(length);
    }

    public void ShowMenu()
    {
        if (menuPanel != null)
            menuPanel.SetActive(false); // replaced by AppUI's home screen

        if (AppUI.Instance != null)
            AppUI.Instance.ShowHome();
        else
            gamePanel.SetActive(false);
    }

    public void ShowGame()
    {
        if (AppUI.Instance != null)
            AppUI.Instance.ShowGame();
        else
            gamePanel.SetActive(true);
    }

    /// <summary>Old (hidden) menu buttons are still bound to this in the scene.</summary>
    public void OnWordLengthSelected(int length) => OnPlayJourney();

    public void ToggleLanguage()
    {
        GameSettings.Language = GameSettings.Language == GameLanguage.Turkish
            ? GameLanguage.English
            : GameLanguage.Turkish;
    }

    public void SetTurkish() => GameSettings.Language = GameLanguage.Turkish;
    public void SetEnglish() => GameSettings.Language = GameLanguage.English;
}
