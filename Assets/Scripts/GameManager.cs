using TMPro;
using UnityEngine;
using Wordys.Core;

/// <summary>
/// Round flow: menu -> StartGame -> guesses -> OnWin / OnLose -> popup -> next round.
/// </summary>
public class GameManager : MonoBehaviour
{
    [SerializeField] private GridManager gridManager;
    [SerializeField] private WordManager wordManager;
    [SerializeField] private TMP_Text levelText;
    [SerializeField] private PopupController popupController;
    [SerializeField] private MainMenuController mainMenuController;

    [Header("Rewards")]
    [SerializeField] private int baseWinCoins = 10;
    [Tooltip("Extra coins for each unused row (solving in fewer guesses pays more).")]
    [SerializeField] private int bonusPerUnusedRow = 5;

    private int currentWordLength = 5;
    private GameLanguage currentLanguage;

    public int CurrentWordLength => currentWordLength;
    public GameLanguage CurrentLanguage => currentLanguage;
    public int Level => Stats.Get(currentLanguage, currentWordLength).level;

    private StatsManager Stats => StatsManager.Instance;

    private void Start()
    {
        popupController.Init(this);
        GameSettings.OnLanguageChanged += HandleLanguageChanged;
        mainMenuController.ShowMenu();
    }

    private void OnDestroy()
    {
        GameSettings.OnLanguageChanged -= HandleLanguageChanged;
    }

    private void HandleLanguageChanged(GameLanguage _) => UpdateLevelUI();

    /// <summary>Kept for StatisticsController.</summary>
    public (int level, int played) GetStats(int length)
    {
        var s = Stats.Get(GameSettings.Language, length);
        return (s.level, s.totalGames);
    }

    public void StartGame(int length)
    {
        currentWordLength = length;
        currentLanguage = GameSettings.Language;

        wordManager.LoadWords(currentLanguage, length);
        if (!wordManager.HasWords)
        {
            mainMenuController.ShowMenu();
            return;
        }

        gridManager.SetupGrid(length);
        StartNewRound();
    }

    public void ReturnToMenu()
    {
        mainMenuController.ShowMenu();
    }

    private void StartNewRound()
    {
        wordManager.SelectRandomWord();
        gridManager.ResetGrid();
        UpdateLevelUI();
    }

    public void OnWin()
    {
        int attempts = gridManager.CurrentRow + 1;
        Stats.RecordWin(currentLanguage, currentWordLength, attempts);

        int coins = baseWinCoins + bonusPerUnusedRow * (gridManager.MaxRows - attempts);
        if (CoinManager.Instance != null)
            CoinManager.Instance.AddCoins(coins);

        // The grid is left as-is so the player sees the solved row behind the popup.
        popupController.ShowWin(wordManager.TargetWord, coins);
    }

    public void OnLose()
    {
        Stats.RecordLoss(currentLanguage, currentWordLength);
        popupController.ShowLose(wordManager.TargetWord);
    }

    /// <summary>Called by the popup's continue button (both after a win and a loss).</summary>
    public void ContinueAfterPopup()
    {
        StartNewRound();
    }

    private void UpdateLevelUI()
    {
        if (levelText != null)
            levelText.text = L.Get("level", Level);
    }
}
