using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using Wordys.Core;

public enum PlayMode
{
    Journey,
    FreePlay,
    Daily,
    ThemeTrial
}

/// <summary>Everything the end-of-round screen needs to show.</summary>
public class RoundResult
{
    public PlayMode Mode;
    /// <summary>Journey mode: the level that was played.</summary>
    public int Level;
    public bool Won;
    public string Word;
    public GameLanguage Language;
    public int? DailyArchiveDay;
    public int GuessesUsed;
    public int MaxGuesses;
    public int CoinsEarned;
    public int Streak;
    public bool ChapterCompleted;
    public ChestContent Chest;
    /// <summary>Emoji result for sharing (daily: squares only; journey / free play: with the words).</summary>
    public string ShareText;
    /// <summary>Daily mode only: today's word was already played; this is the stored result.</summary>
    public bool AlreadyPlayed;
    /// <summary>Won and seen for the first time: it was just added to Sözlüğüm.</summary>
    public bool NewInDictionary;
    /// <summary>First journey round ever: the one-time welcome gift (already added to the coins).</summary>
    public int WelcomeCoins;
    public readonly RoundRewardState Rewards = new RoundRewardState();
    public bool RewardAdPending { get; set; }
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

    private EconomyConfig economy => EconomyConfig.Default;

    private GameLanguage language;
    private int wordLength = 5;
    private bool extraGuessUsed;
    private int dailyDay;
    private DailyArchiveRound archiveRound;
    private ThemeTrialState themeTrial;
    public AppScreen TrialOrigin { get; private set; } = AppScreen.Themes;
    /// <summary>Theme of the current (or last) theme trial.</summary>
    public string TrialTheme { get; private set; }
    private RoundHints roundHints;

    /// <summary>What the next hint of each kind costs in coins in this round.</summary>
    public int RevealCost => HintPricing.Cost(economy.HintRevealCost, roundHints?.RevealUses ?? 0);
    public int EliminateCost => HintPricing.Cost(economy.HintEliminateCost, roundHints?.EliminateUses ?? 0);

    public PlayMode Mode { get; private set; }
    /// <summary>Journey mode only.</summary>
    public LevelSpec CurrentLevel { get; private set; }
    public int CurrentWordLength => wordLength;
    public int CurrentMaxGuesses => gridManager.MaxRows;
    public int? DailyArchiveDay => archiveRound != null ? dailyDay : null;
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

    public void StartThemeTrial(string id)
    {
        var store = SaveStore.Instance;
        var themes = ThemeManager.Instance;
        if (store.WritesBlocked || !themes.Catalog.CanTry(Data, id))
            return;

        Data.Themes.Trials.TryGetValue(id, out var saved);
        var trialLanguage = saved?.Language ?? GameSettings.Language;
        wordManager.LoadWords(trialLanguage, ThemeTrialState.WordLength);
        if (!wordManager.HasWords)
        {
            Effects.Toast(L.Get("theme_trial_unavailable"));
            return;
        }

        bool resumed = saved != null && !string.IsNullOrEmpty(saved.Word);
        if (!resumed)
        {
            saved = new ThemeTrialState
            {
                Language = trialLanguage,
                // Each theme's trial gets its own word, so a second trial is not already solved.
                Word = new JourneyWordPicker(wordManager.Answers).Pick(
                    Data.Themes.Trials.Values.Where(t => t?.Word != null).Select(t => t.Word).ToList(), new System.Random())
            };
            Data.Themes.Trials[id] = saved;
            store.MarkDirty();
        }

        if (!store.Save(flushToDisk: true))
        {
            Effects.Toast(L.Get("theme_trial_unavailable"));
            return;
        }

        TrialOrigin = AppUI.Instance.Current == AppScreen.Shop ? AppScreen.Shop : AppScreen.Themes;
        TrialTheme = id;
        Services.Analytics?.Log("theme_trial_start", ("theme", id),
            ("origin", TrialOrigin == AppScreen.Shop ? "shop" : "themes"), ("resumed", resumed));
        themeTrial = saved;
        archiveRound = null;
        CurrentLevel = null;
        Mode = PlayMode.ThemeTrial;
        language = saved.Language;
        wordLength = ThemeTrialState.WordLength;
        wordManager.SetTarget(saved.Word);
        mainMenuController.ShowGame();
        themes.Preview(id);
        BeginRound(LevelRules.NormalGuesses);
        ResumeRound(saved.Guesses);
    }

    public void StartJourney()
    {
        archiveRound = null;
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

        // First level of a longer word length: celebrate it once (with a small gift) over the new board.
        int newLength = LengthUnlocks.Pending(journey);
        if (newLength > 0 && AppUI.Instance != null && !AppUI.Instance.Popups.Has<LengthUnlockPopup>())
            AppUI.Instance.Popups.Show<LengthUnlockPopup>(p => p.Setup(newLength));
    }

    public void StartFreePlay(int length)
    {
        archiveRound = null;
        Mode = PlayMode.FreePlay;
        language = GameSettings.Language;
        CurrentLevel = null;

        var unlocked = LevelRules.UnlockedLengths(Data.Journey(language).HighestLevel);
        wordLength = Contains(unlocked, length) ? length : unlocked[unlocked.Count - 1];

        if (!LoadWordsOrReturn(wordLength))
            return;

        var free = Data.FreePlayStats(language, wordLength);
        if (free.CurrentWord == null || free.CurrentWord.Length != wordLength || !wordManager.IsValidWord(free.CurrentWord))
        {
            free.ClearRound();
            wordManager.SelectRandomWord();
            free.CurrentWord = wordManager.TargetWord;
            SaveStore.Instance.MarkDirty();
        }
        else
            wordManager.SetTarget(free.CurrentWord);
        BeginRound(LevelRules.NormalGuesses, free.Hints);
        ResumeRound(free.CurrentGuesses);
    }

    public void StartDaily() => StartDaily(null);

    public void StartDaily(int? archiveDay)
    {
        archiveRound = null;
        Mode = PlayMode.Daily;
        language = GameSettings.Language;
        CurrentLevel = null;
        wordLength = 5;

        int today = DailyWord.DayNumber(DateTime.Now);
        if (archiveDay.HasValue && !DailyProgress.IsArchiveDay(archiveDay.Value, today))
        {
            mainMenuController.ShowMenu();
            Effects.Toast(L.Get("daily_unavailable"));
            return;
        }
        if (!LoadWordsOrReturn(wordLength))
            return;

        var daily = Data.DailyFor(language);
        dailyDay = archiveDay ?? today;
        string word = archiveDay.HasValue
            ? DailyProgress.FindArchiveRound(daily, dailyDay)?.Word
            : DailyProgress.SavedAnswer(daily, dailyDay);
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

        if (archiveDay.HasValue)
        {
            archiveRound = DailyProgress.OpenArchiveRound(daily, dailyDay, today, wordManager.TargetWord);
            SaveStore.Instance.MarkDirty();
            if (archiveRound.Won.HasValue)
                ShowStoredDailyResult(archiveRound.Guesses, archiveRound.Won.Value, 0);
            else
            {
                BeginRound(LevelRules.NormalGuesses, archiveRound.Hints);
                ResumeRound(archiveRound.Guesses);
            }
            return;
        }

        if (DailyProgress.HasPlayed(daily, dailyDay))
        {
            if (string.IsNullOrEmpty(daily.LastWord))
            {
                daily.LastWord = wordManager.TargetWord;
                SaveStore.Instance.MarkDirty();
            }
            ShowStoredDailyResult(daily.LastGuesses, daily.LastWon, daily.Streak);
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
        if (Mode == PlayMode.ThemeTrial)
        {
            themeTrial.RecordGuess(guess);
            SaveStore.Instance.MarkDirty();
            if (themeTrial.Completed)
            {
                SaveStore.Instance.Save(flushToDisk: true);
                Services.Analytics?.Log("theme_trial_end", ("theme", TrialTheme),
                    ("won", guess == themeTrial.Word), ("guesses", themeTrial.Guesses.Count));
            }
            return;
        }

        roundHints.RevealedColumns.Clear();
        if (Mode == PlayMode.Journey)
            Data.Journey(language).CurrentGuesses.Add(guess);
        else if (archiveRound != null)
            archiveRound.Guesses.Add(guess);
        else if (Mode == PlayMode.Daily)
            Data.DailyFor(language).InProgressGuesses.Add(guess);
        else
            Data.FreePlayStats(language, wordLength).CurrentGuesses.Add(guess);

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
        roundHints.RevealUses++;
    }

    public void RecordEliminatedLetters(IReadOnlyList<char> letters)
    {
        roundHints.Used = true;
        roundHints.EliminatedLetters += string.Concat(letters);
        roundHints.EliminateUses++;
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
        if (Mode == PlayMode.ThemeTrial)
        {
            ShowResult(result);
            return;
        }
        result.NewInDictionary = Vocabulary.Add(Data, language, wordManager.TargetWord);
        if (archiveRound != null)
        {
            archiveRound.Won = true;
            EndRound(result);
            return;
        }

        switch (Mode)
        {
            case PlayMode.Journey:
                var outcome = JourneyProgress.ApplyWin(Data, language, CurrentLevel, wordManager.TargetWord, guesses, economy);
                LeaderboardSync.OnLevelWon(Data, language);
                AdPolicy.OnLevelCompleted(Data.Ads);
                result.CoinsEarned = outcome.Coins;
                result.ChapterCompleted = outcome.ChapterCompleted;
                result.Chest = outcome.Chest;
                result.Streak = Data.Journey(language).Streak;
                FinishGuide(result);
                break;

            case PlayMode.FreePlay:
                var free = Data.FreePlayStats(language, wordLength);
                JourneyProgress.RecordWin(free, guesses);
                free.ClearRound();
                CoinFlow.Earn(Data, economy.FreePlayWin, "free_play_win");
                result.CoinsEarned = economy.FreePlayWin;
                result.Streak = free.Streak;
                break;

            case PlayMode.Daily:
                var daily = Data.DailyFor(language);
                DailyProgress.ApplyResult(daily, dailyDay, true, guesses, gridManager.Guesses);
                CoinFlow.Earn(Data, economy.DailyWordWin, "daily_win");
                result.CoinsEarned = economy.DailyWordWin;
                result.Streak = daily.Streak;
                result.ShareText = ShareText.Build(language, dailyDay, gridManager.RowStates, true, LevelRules.NormalGuesses, daily.Streak);
                break;
        }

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
        if (extraGuessUsed || !CoinManager.Instance.SpendCoins(economy.ExtraGuessCost, "extra_guess"))
            return false;

        GrantExtraGuess();
        return true;
    }

    /// <summary>Associate the earned right with the original journey round, even after its UI closes.</summary>
    public void WatchForExtraGuess(Action<bool> completed)
    {
        if (Mode != PlayMode.Journey || !gridManager.gameEnded || extraGuessUsed)
        {
            completed?.Invoke(false);
            return;
        }
        var journey = Data.Journey(language);
        var round = journey.Hints;
        Services.Ads.ShowRewarded(earned =>
        {
            bool granted = earned && journey.Hints == round && !journey.ExtraGuessUsed;
            if (granted)
            {
                journey.ExtraGuessUsed = true;
                if (Mode == PlayMode.Journey && roundHints == round &&
                    gridManager.GridRect.gameObject.activeInHierarchy)
                {
                    extraGuessUsed = true;
                    gridManager.AddRow();
                }
                RecordRewardedAd("extra_guess");
            }
            completed?.Invoke(granted);
        });
    }

    public void WatchForDoubleCoins(RoundResult result, Action<int> completed)
    {
        if (result.Mode == PlayMode.Daily || result.RewardAdPending ||
            !RewardedRules.CanDoubleCoins(result.CoinsEarned, result.AlreadyPlayed, result.Rewards))
        {
            completed?.Invoke(0);
            return;
        }

        result.RewardAdPending = true;
        Services.Ads.ShowRewarded(earned =>
        {
            result.RewardAdPending = false;
            int added = earned ? RewardedRules.ClaimDoubleCoins(Data, result.CoinsEarned, result.Rewards) : 0;
            if (added > 0)
                RecordRewardedAd("double_coins");
            completed?.Invoke(added);
        });
    }

    private void RecordRewardedAd(string kind)
    {
        AdPolicy.OnRewardedWatched(Data.Ads, Services.Now);
        var save = SaveStore.Instance;
        save.MarkDirty();
        save.Save(flushToDisk: true);
        Services.Analytics?.Log("ad_rewarded", ("kind", kind));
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
        if (Mode == PlayMode.ThemeTrial)
        {
            ShowResult(result);
            return;
        }
        if (archiveRound != null)
        {
            archiveRound.Won = false;
            EndRound(result);
            return;
        }

        switch (Mode)
        {
            case PlayMode.Journey:
                JourneyProgress.ApplyLoss(Data, language, CurrentLevel, wordManager.TargetWord);
                AdPolicy.OnLevelCompleted(Data.Ads);
                FinishGuide(result);
                break;

            case PlayMode.FreePlay:
                var free = Data.FreePlayStats(language, wordLength);
                JourneyProgress.RecordLoss(free);
                free.ClearRound();
                break;

            case PlayMode.Daily:
                var daily = Data.DailyFor(language);
                DailyProgress.ApplyResult(daily, dailyDay, false, gridManager.CurrentRow, gridManager.Guesses);
                result.ShareText = ShareText.Build(language, dailyDay, gridManager.RowStates, false, LevelRules.NormalGuesses, daily.Streak);
                break;
        }

        EndRound(result);
    }

    /// <summary>The first journey round ends the first-launch guide and brings the welcome gift (once).</summary>
    private void FinishGuide(RoundResult result)
    {
        if (Data.Onboarding.GuideDone)
            return;
        result.WelcomeCoins = Onboarding.FinishFirstRound(Data, economy);
        Services.Analytics?.Log("tutorial_done", ("won", result.Won), ("guesses", result.GuessesUsed));
    }

    private void ShowStoredDailyResult(IReadOnlyList<string> guesses, bool won, int streak)
    {
        mainMenuController.ShowGame();
        gridManager.SetupGrid(wordLength, LevelRules.NormalGuesses, language);
        gridManager.ReplayGuesses(guesses);
        gridManager.gameEnded = true;

        var result = NewResult(won, guesses.Count);
        result.Streak = streak;
        result.AlreadyPlayed = true;
        if (archiveRound == null)
            result.ShareText = ShareText.Build(language, dailyDay, gridManager.RowStates, won, LevelRules.NormalGuesses, streak);
        UpdateLevelUI();
        ShowResult(result);
    }

    private RoundResult NewResult(bool won, int guesses) => new RoundResult
    {
        Mode = Mode,
        Level = Mode == PlayMode.Journey && CurrentLevel != null ? CurrentLevel.Level : 0,
        Won = won,
        Word = wordManager.TargetWord,
        Language = language,
        DailyArchiveDay = DailyArchiveDay,
        GuessesUsed = guesses,
        MaxGuesses = gridManager.MaxRows
    };

    private void EndRound(RoundResult result)
    {
        // Journey and free play words differ per player: share them with the letters (the daily word stays hidden).
        if (result.ShareText == null && archiveRound == null && (Mode == PlayMode.Journey || Mode == PlayMode.FreePlay))
            result.ShareText = ShareText.BuildRound(language, result.Level, wordLength, gridManager.Guesses,
                gridManager.RowStates, result.Won, result.MaxGuesses, result.Word);
        RecordQuest(result);
        RecordAchievements(result);
        SaveStore.Instance.MarkDirty();
        if (archiveRound != null)
            Services.Analytics?.Log("daily_archive_end", ("won", result.Won), ("guesses", result.GuessesUsed));
        else if (Mode == PlayMode.Daily)
            Services.Analytics?.Log("daily_end", ("won", result.Won), ("guesses", result.GuessesUsed));
        else
            Services.Analytics?.Log("level_end", ("mode", Mode.ToString()), ("level", result.Level),
                ("length", wordLength), ("won", result.Won), ("guesses", result.GuessesUsed));
        UpdateLevelUI();
        ShowResult(result);
        OnRoundEnded?.Invoke(result);
    }

    /// <summary>
    /// Every finished round goes to the weekly quests (archive rounds count for nothing there).
    /// Runs after the win is applied, so a level just unlocked already counts as reached.
    /// </summary>
    private void RecordQuest(RoundResult result)
    {
        var kind = archiveRound != null ? QuestRoundKind.DailyArchive
            : Mode == PlayMode.Daily ? QuestRoundKind.Daily
            : Mode == PlayMode.FreePlay ? QuestRoundKind.FreePlay
            : QuestRoundKind.Journey;
        var context = new QuestContext
        {
            Hard = Mode == PlayMode.Journey && CurrentLevel != null && CurrentLevel.IsHard,
            UsedHint = roundHints != null && roundHints.Used,
            Guesses = result.GuessesUsed,
            WordLength = wordLength
        };
        WeeklyQuests.RecordRound(Data.Quests, DateTime.Now, kind, result.Won, context, QuestRewards.HighestLevel(Data));
    }

    /// <summary>Every finished round (won or lost, any mode) goes to the achievements once.</summary>
    private void RecordAchievements(RoundResult result)
    {
        bool sawYellow = false;
        foreach (var row in gridManager.RowStates)
            if (row != null && Array.IndexOf(row, LetterState.WrongPlace) >= 0)
                sawYellow = true;

        Achievements.RecordRound(Data, new AchievementRound
        {
            Won = result.Won,
            Mode = archiveRound != null ? AchievementMode.DailyArchive
                : Mode == PlayMode.Daily ? AchievementMode.Daily
                : Mode == PlayMode.FreePlay ? AchievementMode.FreePlay
                : AchievementMode.Journey,
            Language = result.Language,
            WordLength = result.Word != null ? result.Word.Length : wordLength,
            GuessesUsed = result.GuessesUsed,
            MaxGuesses = result.MaxGuesses,
            IsHard = Mode == PlayMode.Journey && CurrentLevel != null && CurrentLevel.IsHard,
            UsedHint = roundHints != null && roundHints.Used,
            SawYellow = sawYellow,
            LocalTime = DateTime.Now
        });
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
        if (Mode == PlayMode.ThemeTrial && AppUI.Instance != null)
        {
            AppUI.Instance.Show(TrialOrigin);
            return;
        }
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
            case PlayMode.ThemeTrial:
                levelText.text = L.Get("theme_trial_title");
                break;
            default:
                levelText.text = L.Get(archiveRound != null ? "daily_archive" : "daily_word");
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
