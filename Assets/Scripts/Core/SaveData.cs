using System;
using System.Collections.Generic;

namespace Wordys.Core
{
    /// <summary>Win/loss record for one mode.</summary>
    public class ModeStats
    {
        public int Played;
        public int Wins;
        public int Streak;
        public int BestStreak;
        /// <summary>Wins by number of guesses used (index 0 = solved in 1).</summary>
        public int[] GuessDistribution = new int[LevelRules.NormalGuesses];
    }

    public class RoundHints
    {
        public bool Used;
        public List<int> RevealedColumns = new List<int>();
        public string EliminatedLetters = "";
        /// <summary>Hints taken this round; the price rises with them (RevealedColumns is cleared on every guess).</summary>
        public int RevealUses;
        public int EliminateUses;

        public void Repair()
        {
            RevealedColumns ??= new List<int>();
            EliminatedLetters ??= "";
            Used |= RevealedColumns.Count > 0 || EliminatedLetters.Length > 0;
            // Rounds saved before the counters existed.
            RevealUses = Math.Max(RevealUses, RevealedColumns.Count);
            if (EliminateUses < 1 && EliminatedLetters.Length > 0)
                EliminateUses = 1;
        }
    }

    public class JourneyState : ModeStats
    {
        public JourneyState() => GuessDistribution = new int[LevelRules.NormalGuesses + 1];

        public int Level = 1;
        public int HighestLevel = 1;
        /// <summary>Words already played per word length, oldest first.</summary>
        public Dictionary<int, List<string>> UsedWords = new Dictionary<int, List<string>>();
        /// <summary>Word assigned to the current level; null until picked.</summary>
        public string CurrentWord;
        /// <summary>Guesses already submitted on the current level (restored when the player comes back).</summary>
        public List<string> CurrentGuesses = new List<string>();
        public RoundHints Hints = new RoundHints();
        /// <summary>The one extra guess of the current level was bought.</summary>
        public bool ExtraGuessUsed;
        /// <summary>Longest word length whose "new length" celebration was shown (0 = not set yet; see LengthUnlocks).</summary>
        public int CelebratedLength;

        public List<string> Used(int length)
        {
            if (!UsedWords.TryGetValue(length, out var list))
                UsedWords[length] = list = new List<string>();
            return list;
        }
    }

    public class FreePlayState : ModeStats
    {
        public string CurrentWord;
        public List<string> CurrentGuesses = new List<string>();
        public RoundHints Hints = new RoundHints();

        public void ClearRound()
        {
            CurrentWord = null;
            CurrentGuesses.Clear();
            Hints = new RoundHints();
        }
    }

    public class DailyArchiveRound
    {
        public string Word;
        public List<string> Guesses = new List<string>();
        public RoundHints Hints = new RoundHints();
        /// <summary>Null until the round ends.</summary>
        public bool? Won;
    }

    public class DailyState : ModeStats
    {
        /// <summary>Day number of the last finished daily word; int.MinValue = never.</summary>
        public int LastPlayedDay = int.MinValue;
        public string LastWord;
        public bool LastWon;
        public List<string> LastGuesses = new List<string>();
        /// <summary>Day of the unfinished attempt in InProgressGuesses.</summary>
        public int InProgressDay = int.MinValue;
        public string InProgressWord;
        public List<string> InProgressGuesses = new List<string>();
        public RoundHints Hints = new RoundHints();
        public Dictionary<int, DailyArchiveRound> Archive = new Dictionary<int, DailyArchiveRound>();

        /// <summary>Streak shields held (each covers one missed day; see DailyProgress.ApplyShields).</summary>
        public int Shields;
        /// <summary>Last day a shield was earned with a rewarded ad (one per day).</summary>
        public int ShieldAdDay = int.MinValue;
        /// <summary>Missed days up to this one were covered by shields: the streak continues from here.</summary>
        public int StreakBridgedTo = int.MinValue;
        /// <summary>Shields spent since the player was last told (home shows a note, then clears it).</summary>
        public int ShieldsJustUsed;
        /// <summary>Day the free past daily word of the day was used.</summary>
        public int ArchiveFreeDay = int.MinValue;
    }

    /// <summary>Login reward calendar with a streak that continues across seven-day reward cycles.</summary>
    public class TrackedLoginState : LoginState
    {
        public int CurrentStreak;
        public int BestStreak;

        internal void RecordClaim(bool consecutive)
        {
            CurrentStreak = consecutive ? CurrentStreak + 1 : 1;
            BestStreak = Math.Max(BestStreak, CurrentStreak);
        }

        internal void Repair()
        {
            if (CurrentStreak <= 0 && !string.IsNullOrEmpty(LastClaimDate))
                CurrentStreak = Math.Max(0, Math.Min(7, LastClaimedDay));
            BestStreak = Math.Max(BestStreak, CurrentStreak);
        }
    }

    public class ThemeState
    {
        public List<string> Owned = new List<string> { "klasik" };
        public string Selected = "klasik";
        public Dictionary<string, ThemeTrialState> Trials = new Dictionary<string, ThemeTrialState>();
    }

    /// <summary>A single playable preview, saved independently of normal rounds.</summary>
    public class ThemeTrialState
    {
        public const int WordLength = 5;
        public GameLanguage Language;
        public string Word;
        public List<string> Guesses = new List<string>();
        public bool Completed;

        public void RecordGuess(string guess)
        {
            if (Completed)
                return;

            Guesses.Add(guess);
            Completed = guess == Word || Guesses.Count >= LevelRules.NormalGuesses;
        }
    }

    public class SettingsState
    {
        /// <summary>null until chosen (first launch picks from the device language).</summary>
        public GameLanguage? Language;
        public bool Sound = true;
        public bool Music = true;
        public bool Haptics = true;
        public bool ShowTileMarkers = true;
        /// <summary>Daily word reminders (local notifications).</summary>
        public bool Notifications = true;
        /// <summary>Target frames per second: 30, 60, or 0 = the highest the screen supports.</summary>
        public int FrameRate = 60;
        /// <summary>"How to play" was shown once (it opens by itself until then).</summary>
        public bool TutorialSeen;
        /// <summary>The bigger keyboard (word game and Word Chain).</summary>
        public bool LargeKeys;
        /// <summary>The first-start light / dark choice was made (StartTheme).</summary>
        public bool StartThemeChecked;
    }

    /// <summary>Everything the game remembers, in one versioned file (spec §13).</summary>
    public class SaveData
    {
        public const int CurrentVersion = 2;

        public int Version = CurrentVersion;
        public int Coins;
        public int HintTokens;
        public bool AdsRemoved;
        public HashSet<string> DeliveredPurchases = new HashSet<string>();

        /// <summary>First time this save was used (UTC seconds; 0 = not recorded yet). Starts the starter-pack window.</summary>
        public long FirstLaunchUnixSeconds;
        /// <summary>The starter pack's one-time coins were given (a restore must not give them again).</summary>
        public bool StarterPackDelivered;
        /// <summary>The starter-pack window opened by itself once already.</summary>
        public bool StarterOfferShown;

        /// <summary>Keyed by language code ("tr", "en").</summary>
        public Dictionary<string, JourneyState> Journeys = new Dictionary<string, JourneyState>();
        public Dictionary<string, Dictionary<int, FreePlayState>> FreePlay = new Dictionary<string, Dictionary<int, FreePlayState>>();
        public Dictionary<string, DailyState> Daily = new Dictionary<string, DailyState>();

        public TrackedLoginState Login = new TrackedLoginState();
        public AdState Ads = new AdState();
        public WordChainState WordChain = new WordChainState();
        public ThemeState Themes = new ThemeState();
        public SettingsState Settings = new SettingsState();
        public AchievementState Achievements = new AchievementState();
        public WeeklyQuestState Quests = new WeeklyQuestState();

        /// <summary>Solved words per language code, oldest first (Sözlüğüm; see Vocabulary).</summary>
        public Dictionary<string, List<string>> FoundWords = new Dictionary<string, List<string>>();
        /// <summary>FoundWords was filled from an older save's daily history once.</summary>
        public bool FoundWordsSeeded;
        public OnboardingState Onboarding = new OnboardingState();
        /// <summary>Levels climbed in the current leaderboard week, per language code (see Leaderboards).</summary>
        public Dictionary<string, WeeklyClimb> WeeklyClimbs = new Dictionary<string, WeeklyClimb>();

        /// <summary>Replaces sections a damaged or older file left null. Returns this.</summary>
        public SaveData Repair()
        {
            if (Version < CurrentVersion) Version = CurrentVersion;
            DeliveredPurchases ??= new HashSet<string>();
            Journeys ??= new Dictionary<string, JourneyState>();
            FreePlay ??= new Dictionary<string, Dictionary<int, FreePlayState>>();
            Daily ??= new Dictionary<string, DailyState>();
            (Login ??= new TrackedLoginState()).Repair();
            Ads ??= new AdState();
            WordChain ??= new WordChainState();
            WordChain.Records ??= new Dictionary<string, WordChainRecord>();
            Themes ??= new ThemeState();
            Themes.Owned ??= new List<string>();
            Themes.Trials ??= new Dictionary<string, ThemeTrialState>();
            foreach (var trial in Themes.Trials.Values)
                if (trial != null)
                    trial.Guesses ??= new List<string>();
            if (!Themes.Owned.Contains("klasik"))
                Themes.Owned.Insert(0, "klasik");
            if (string.IsNullOrEmpty(Themes.Selected) ||
                !Themes.Owned.Contains(Themes.Selected) && !ThemeCatalog.FreeIds.Contains(Themes.Selected))
                Themes.Selected = "klasik";
            Settings ??= new SettingsState();
            if (Settings.FrameRate != 0 && Settings.FrameRate != 30 && Settings.FrameRate != 60)
                Settings.FrameRate = 60;
            Achievements ??= new AchievementState();
            Quests ??= new WeeklyQuestState();
            if (Quests.ChestClaimed && Achievements.WeeklyChests == 0)
                Achievements.WeeklyChests = 1;
            WeeklyClimbs ??= new Dictionary<string, WeeklyClimb>();
            if (!Achievements.Seeded)
            {
                // Save from before achievements: count the words already found so progress is not lost.
                Achievements.Seeded = true;
                foreach (var j in Journeys.Values) Achievements.WordsFound += j?.Wins ?? 0;
                foreach (var d in Daily.Values) Achievements.WordsFound += d?.Wins ?? 0;
                foreach (var byLength in FreePlay.Values)
                    if (byLength != null)
                        foreach (var s in byLength.Values) Achievements.WordsFound += s?.Wins ?? 0;
            }
            Achievements.Claimed ??= new List<string>();
            Achievements.Announced ??= new List<string>();

            foreach (var key in new List<string>(Journeys.Keys))
            {
                var j = Journeys[key] ??= new JourneyState();
                RepairStats(j, LevelRules.NormalGuesses + 1);
                j.UsedWords ??= new Dictionary<int, List<string>>();
                foreach (var len in new List<int>(j.UsedWords.Keys))
                    j.UsedWords[len] ??= new List<string>();
                j.CurrentGuesses ??= new List<string>();
                (j.Hints ??= new RoundHints()).Repair();
                if (j.Level < 1) j.Level = 1;
                if (j.HighestLevel < j.Level) j.HighestLevel = j.Level;
            }

            foreach (var key in new List<string>(FreePlay.Keys))
            {
                var byLength = FreePlay[key] ??= new Dictionary<int, FreePlayState>();
                foreach (var len in new List<int>(byLength.Keys))
                {
                    var free = byLength[len] ??= new FreePlayState();
                    RepairStats(free);
                    free.CurrentGuesses ??= new List<string>();
                    (free.Hints ??= new RoundHints()).Repair();
                }
            }

            foreach (var key in new List<string>(Daily.Keys))
            {
                var d = Daily[key] ??= new DailyState();
                RepairStats(d);
                d.LastGuesses ??= new List<string>();
                d.InProgressGuesses ??= new List<string>();
                (d.Hints ??= new RoundHints()).Repair();
                d.Archive ??= new Dictionary<int, DailyArchiveRound>();
                foreach (int day in new List<int>(d.Archive.Keys))
                {
                    if (d.Archive[day] == null)
                    {
                        d.Archive.Remove(day);
                        continue;
                    }
                    var round = d.Archive[day];
                    round.Guesses ??= new List<string>();
                    (round.Hints ??= new RoundHints()).Repair();
                }
            }

            Onboarding ??= new OnboardingState();
            Wordys.Core.Onboarding.SkipForExistingPlayer(this);
            FoundWords ??= new Dictionary<string, List<string>>();
            foreach (var key in new List<string>(FoundWords.Keys))
                FoundWords[key] ??= new List<string>();
            if (!FoundWordsSeeded)
            {
                FoundWordsSeeded = true;
                Vocabulary.Seed(this);
            }

            return this;
        }

        private static void RepairStats(ModeStats s, int slots = LevelRules.NormalGuesses)
        {
            if (s.GuessDistribution == null)
            {
                s.GuessDistribution = new int[slots];
            }
            else if (s.GuessDistribution.Length != slots)
            {
                var fixedArray = new int[slots];
                System.Array.Copy(s.GuessDistribution, fixedArray, System.Math.Min(slots, s.GuessDistribution.Length));
                s.GuessDistribution = fixedArray;
            }
            if (s.Streak < 0) s.Streak = 0;
            if (s.BestStreak < s.Streak) s.BestStreak = s.Streak;
        }

        public JourneyState Journey(GameLanguage lang)
        {
            string key = LanguageInfo.Code(lang);
            if (!Journeys.TryGetValue(key, out var j))
                Journeys[key] = j = new JourneyState();
            return j;
        }

        public FreePlayState FreePlayStats(GameLanguage lang, int length)
        {
            string key = LanguageInfo.Code(lang);
            if (!FreePlay.TryGetValue(key, out var byLength))
                FreePlay[key] = byLength = new Dictionary<int, FreePlayState>();
            if (!byLength.TryGetValue(length, out var stats))
                byLength[length] = stats = new FreePlayState();
            return stats;
        }

        public DailyState DailyFor(GameLanguage lang)
        {
            string key = LanguageInfo.Code(lang);
            if (!Daily.TryGetValue(key, out var d))
                Daily[key] = d = new DailyState();
            return d;
        }
    }
}
