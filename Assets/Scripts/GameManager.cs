using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Wordys.Core;

public enum PlayMode
{
    Journey,
    FreePlay,
    Daily
}

/// <summary>Everything the end-of-round screen needs to show.</summary>
public class RoundResult
{
    public PlayMode Mode;
    /// <summary>Journey mode: the level that was played.</summary>
    public int Level;
    public bool Won;
    public string Word;
    public int GuessesUsed;
    public int MaxGuesses;
    public int CoinsEarned;
    public int Streak;
    public bool ChapterCompleted;
    public ChestContent Chest;
    /// <summary>Daily mode only: emoji result for sharing.</summary>
    public string ShareText;
    /// <summary>Daily mode only: today's word was already played; this is the stored result.</summary>
    public bool AlreadyPlayed;
}

/// <summary>
/// Round flow for the three modes (spec §5, §6):
/// Start* → guesses (GridManager) → OnWin / OnLastRowFailed → popup → ContinueAfterPopup.
/// Rules live in Wordys.Core; this class applies them and drives the scene.
/// </summary>
public class GameManager : MonoBehaviour
{
    [SerializeField] private GridManager gridManager;
    [SerializeField] private WordManager wordManager;
    [SerializeField] private TMP_Text levelText;
    [SerializeField] private PopupController popupController;
    [SerializeField] private MainMenuController mainMenuController;

    private readonly EconomyConfig economy = EconomyConfig.Default;

    private GameLanguage language;
    private int wordLength = 5;
    private bool extraGuessUsed;
    private int dailyDay;
    private RoundHints roundHints;

    public PlayMode Mode { get; private set; }
    /// <summary>Journey mode only.</summary>
    public LevelSpec CurrentLevel { get; private set; }
    public int CurrentWordLength => wordLength;
    public EconomyConfig Economy => economy;

    public event Action<RoundResult> OnRoundEnded;
    /// <summary>Mode, level or word length changed (game HUD title).</summary>
    public event Action OnRoundInfoChanged;

    /// <summary>Language of the round being played.</summary>
    public GameLanguage RoundLanguage => language;
    public WordManager Words => wordManager;
    public GridManager Grid => gridManager;

    private SaveData Data => SaveStore.Instance.Data;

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

    #region Starting rounds

    public void StartJourney()
    {
        Mode = PlayMode.Journey;
        language = GameSettings.Language;

        var journey = Data.Journey(language);
        CurrentLevel = LevelRules.Get(journey.Level);
        wordLength = CurrentLevel.WordLength;

        if (!LoadWordsOrReturn(wordLength))
            return;

        // The level keeps its word until it is won or lost (coming back shows the same word).
        if (journey.CurrentWord == null || journey.CurrentWord.Length != wordLength || !wordManager.IsValidWord(journey.CurrentWord))
        {
            journey.CurrentWord = new JourneyWordPicker(wordManager.Answers).Pick(journey.Used(wordLength), new System.Random());
            journey.CurrentGuesses.Clear(); // guesses belonged to the old word
            journey.Hints = new RoundHints();
            journey.ExtraGuessUsed = false;
            SaveStore.Instance.MarkDirty();
        }

        wordManager.SetTarget(journey.CurrentWord);
        BeginRound(CurrentLevel.MaxGuesses + (journey.ExtraGuessUsed ? 1 : 0), journey.Hints);
        extraGuessUsed = journey.ExtraGuessUsed;
        ResumeRound(journey.CurrentGuesses);
    }

    public void StartFreePlay(int length)
    {
        Mode = PlayMode.FreePlay;
        language = GameSettings.Language;
        CurrentLevel = null;

        var unlocked = LevelRules.UnlockedLengths(Data.Journey(language).HighestLevel);
        wordLength = Contains(unlocked, length) ? length : unlocked[unlocked.Count - 1];

        if (!LoadWordsOrReturn(wordLength))
            return;

        wordManager.SelectRandomWord();
        BeginRound(LevelRules.NormalGuesses);
    }

    public void StartDaily()
    {
        Mode = PlayMode.Daily;
        language = GameSettings.Language;
        CurrentLevel = null;
        wordLength = 5;

        if (!LoadWordsOrReturn(wordLength))
            return;

        var daily = Data.DailyFor(language);
        dailyDay = DailyWord.DayNumber(DateTime.Now);
        string word = DailyProgress.SavedAnswer(daily, dailyDay);
        if (string.IsNullOrEmpty(word))
        {
            var dailyList = wordManager.LoadDailyList(language);
            if (dailyList.Count == 0)
            {
                mainMenuController.ShowMenu();
                Effects.Toast(L.Get("daily_unavailable"));
                return;
            }
            word = DailyWord.WordFor(dailyDay, dailyList);
        }
        wordManager.SetTarget(word);

        if (DailyProgress.HasPlayed(daily, dailyDay))
        {
            if (string.IsNullOrEmpty(daily.LastWord))
            {
                daily.LastWord = wordManager.TargetWord;
                SaveStore.Instance.MarkDirty();
            }
            ShowStoredDailyResult(daily, wordManager.TargetWord);
            return;
        }

        if (DailyProgress.BeginAttempt(daily, dailyDay, wordManager.TargetWord))
            SaveStore.Instance.MarkDirty();

        BeginRound(LevelRules.NormalGuesses, daily.Hints);
        ResumeRound(daily.InProgressGuesses);
    }

    /// <summary>
    /// Puts back the guesses of an unfinished round, so leaving and coming back
    /// never gives a fresh board. If every row was already used, the round ends now.
    /// </summary>
    private void ResumeRound(List<string> saved)
    {
        // Copy: replaying must not append to the list it reads.
        bool allRowsUsed = gridManager.ReplayGuesses(new List<string>(saved));
        if (gridManager.LastReplaySolved)
        {
            // The player left during the win animation: finish the win now.
            gridManager.gameEnded = true;
            OnWin();
        }
        else if (allRowsUsed)
        {
            gridManager.gameEnded = true;
            OnLastRowFailed();
        }
        else
        {
            gridManager.RestoreHints(roundHints);
            OnRoundInfoChanged?.Invoke();
        }
    }

    /// <summary>Called by GridManager after each valid guess, before win/lose is decided.</summary>
    public void OnGuessSubmitted(string guess)
    {
        roundHints.RevealedColumns.Clear();
        if (Mode == PlayMode.Journey)
            Data.Journey(language).CurrentGuesses.Add(guess);
        else if (Mode == PlayMode.Daily)
            Data.DailyFor(language).InProgressGuesses.Add(guess);
        else
            return;

        SaveStore.Instance.MarkDirty();
    }

    private bool LoadWordsOrReturn(int length)
    {
        wordManager.LoadWords(language, length);
        if (wordManager.HasWords)
            return true;

        mainMenuController.ShowMenu();
        return false;
    }

    public void RecordRevealedColumn(int column)
    {
        roundHints.Used = true;
        roundHints.RevealedColumns.Add(column);
    }

    public void RecordEliminatedLetters(IReadOnlyList<char> letters)
    {
        roundHints.Used = true;
        roundHints.EliminatedLetters += string.Concat(letters);
    }

    private void BeginRound(int maxGuesses, RoundHints savedHints = null)
    {
        extraGuessUsed = false;
        roundHints = savedHints ?? new RoundHints();
        gridManager.SetupGrid(wordLength, maxGuesses, language);
        UpdateLevelUI();
    }

    #endregion

    #region Round end

    /// <summary>Called by GridManager when the row matches the word.</summary>
    public void OnWin()
    {
        int guesses = gridManager.CurrentRow + 1;
        var result = NewResult(true, guesses);

        switch (Mode)
        {
            case PlayMode.Journey:
                var outcome = JourneyProgress.ApplyWin(Data, language, CurrentLevel, wordManager.TargetWord, guesses, economy);
                AdPolicy.OnLevelCompleted(Data.Ads);
                result.CoinsEarned = outcome.Coins;
                result.ChapterCompleted = outcome.ChapterCompleted;
                result.Chest = outcome.Chest;
                result.Streak = Data.Journey(language).Streak;
                break;

            case PlayMode.FreePlay:
                var free = Data.FreePlayStats(language, wordLength);
                JourneyProgress.RecordWin(free, guesses);
                Data.Coins += economy.FreePlayWin;
                result.CoinsEarned = economy.FreePlayWin;
                result.Streak = free.Streak;
                break;

            case PlayMode.Daily:
                var daily = Data.DailyFor(language);
                DailyProgress.ApplyResult(daily, dailyDay, true, guesses, gridManager.Guesses);
                Data.Coins += economy.DailyWordWin;
                result.CoinsEarned = economy.DailyWordWin;
                result.Streak = daily.Streak;
                result.ShareText = ShareText.Build(language, dailyDay, gridManager.RowStates, true, LevelRules.NormalGuesses, daily.Streak);
                break;
        }

        Achievements.RecordWin(Data, guesses, Mode == PlayMode.Journey && CurrentLevel != null && CurrentLevel.IsHard,
            roundHints.Used);
        EndRound(result);
    }

    /// <summary>Called by GridManager when the last row was wrong.</summary>
    public void OnLastRowFailed()
    {
        // Spec §5.3: one extra-guess offer per journey level.
        if (Mode == PlayMode.Journey && !extraGuessUsed)
        {
            popupController.ShowExtraGuessOffer(economy.ExtraGuessCost, CoinManager.Instance.GetCoins() >= economy.ExtraGuessCost);
            return;
        }

        OnLose();
    }

    public bool TryBuyExtraGuess()
    {
        if (extraGuessUsed || !CoinManager.Instance.SpendCoins(economy.ExtraGuessCost))
            return false;

        GrantExtraGuess();
        return true;
    }

    /// <summary>Extra guess paid with a rewarded ad instead of coins.</summary>
    public bool GrantExtraGuessFree()
    {
        if (extraGuessUsed)
            return false;
        GrantExtraGuess();
        return true;
    }

    private void GrantExtraGuess()
    {
        extraGuessUsed = true;
        Data.Journey(language).ExtraGuessUsed = true;
        SaveStore.Instance.MarkDirty();
        gridManager.AddRow();
    }

    /// <summary>Player declined the extra-guess offer.</summary>
    public void DeclineExtraGuess() => OnLose();

    private void OnLose()
    {
        var result = NewResult(false, gridManager.CurrentRow);

        switch (Mode)
        {
            case PlayMode.Journey:
                JourneyProgress.ApplyLoss(Data, language, CurrentLevel, wordManager.TargetWord);
                AdPolicy.OnLevelCompleted(Data.Ads);
                break;

            case PlayMode.FreePlay:
                JourneyProgress.RecordLoss(Data.FreePlayStats(language, wordLength));
                break;

            case PlayMode.Daily:
                var daily = Data.DailyFor(language);
                DailyProgress.ApplyResult(daily, dailyDay, false, gridManager.CurrentRow, gridManager.Guesses);
                result.ShareText = ShareText.Build(language, dailyDay, gridManager.RowStates, false, LevelRules.NormalGuesses, daily.Streak);
                break;
        }

        EndRound(result);
    }

    private void ShowStoredDailyResult(DailyState daily, string word)
    {
        var rows = new List<LetterState[]>();
        foreach (var guess in daily.LastGuesses)
            rows.Add(GuessScorer.Score(guess, word));

        var result = new RoundResult
        {
            Mode = PlayMode.Daily,
            Won = daily.LastWon,
            Word = word,
            GuessesUsed = rows.Count,
            MaxGuesses = LevelRules.NormalGuesses,
            Streak = daily.Streak,
            AlreadyPlayed = true,
            ShareText = ShareText.Build(language, dailyDay, rows, daily.LastWon, LevelRules.NormalGuesses, daily.Streak)
        };

        mainMenuController.ShowGame();
        gridManager.SetupGrid(wordLength, LevelRules.NormalGuesses, language);
        gridManager.ReplayGuesses(daily.LastGuesses); // show today's board behind the result
        gridManager.gameEnded = true;
        UpdateLevelUI();
        ShowResult(result);
    }

    private RoundResult NewResult(bool won, int guesses) => new RoundResult
    {
        Mode = Mode,
        Level = Mode == PlayMode.Journey && CurrentLevel != null ? CurrentLevel.Level : 0,
        Won = won,
        Word = wordManager.TargetWord,
        GuessesUsed = guesses,
        MaxGuesses = gridManager.MaxRows
    };

    private void EndRound(RoundResult result)
    {
        SaveStore.Instance.MarkDirty();
        if (Mode == PlayMode.Daily)
            Services.Analytics?.Log("daily_end", ("won", result.Won), ("guesses", result.GuessesUsed));
        else
            Services.Analytics?.Log("level_end", ("mode", Mode.ToString()), ("level", result.Level),
                ("length", wordLength), ("won", result.Won), ("guesses", result.GuessesUsed));
        UpdateLevelUI();
        ShowResult(result);
        OnRoundEnded?.Invoke(result);
    }

    private void ShowResult(RoundResult result)
    {
        if (result.Won)
            popupController.ShowWin(result);
        else
            popupController.ShowLose(result);
    }

    #endregion

    #region Navigation

    public void ReturnToMenu()
    {
        mainMenuController.ShowMenu();
    }

    /// <summary>Popup "continue": next level / next free word / back to menu after the daily word.</summary>
    public void ContinueAfterPopup()
    {
        switch (Mode)
        {
            case PlayMode.Journey: StartJourney(); break;
            case PlayMode.FreePlay: StartFreePlay(wordLength); break;
            default: ReturnToMenu(); break;
        }
    }

    #endregion

    private void UpdateLevelUI()
    {
        OnRoundInfoChanged?.Invoke();
        if (levelText == null)
            return;

        switch (Mode)
        {
            case PlayMode.Journey:
                int level = Data.Journey(language).Level;
                levelText.text = L.Get("level", level);
                break;
            case PlayMode.FreePlay:
                levelText.text = L.Get("free_play_n", wordLength);
                break;
            default:
                levelText.text = L.Get("daily_word");
                break;
        }
    }

    private static bool Contains(IReadOnlyList<int> list, int value)
    {
        foreach (int v in list)
            if (v == value)
                return true;
        return false;
    }
}
