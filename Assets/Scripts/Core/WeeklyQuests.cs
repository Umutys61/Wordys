using System;
using System.Collections.Generic;
using System.Linq;

// quest_win_levels | 15 seviye geç | Clear 15 levels
// quest_win_hard | 3 zor seviye geç | Clear 3 hard levels
// quest_daily_solve | 5 Günün Kelimesi çöz | Solve 5 Daily Words
// quest_no_hint | İpucusuz 8 seviye geç | Clear 8 levels without hints
// quest_fast_win | 3 kelimeyi 3 tahminde bul | Solve 3 words in 3 guesses
// quest_free_play | Serbest Oyun'da 5 kelime bul | Find 5 words in Free Play
// quest_long_word | 6+ harfli 5 kelime bul | Find 5 words of 6+ letters
// quest_streak_days | 4 gün oyna | Play on 4 days

// Operations that can start a week accept the highest level; the badge reads the current board.

namespace Wordys.Core
{
    public enum QuestEvent { LevelWon, DailySolved, FreePlayWon, DayPlayed, ChainLinks }

    public enum QuestRoundKind { Journey, Daily, DailyArchive, FreePlay }

    public struct QuestContext
    {
        public bool Hard;
        public bool UsedHint;
        public int Guesses;
        public int WordLength;
        public int ChainLinks;
    }

    public sealed class QuestDef
    {
        public string Id { get; }
        public string TextKey => "quest_" + Id;
        public int Target { get; }
        public int Reward { get; }
        public int MinLevel { get; }
        internal Func<QuestEvent, QuestContext, bool> Matches { get; }

        internal QuestDef(string id, int target, int reward, Func<QuestEvent, QuestContext, bool> matches,
                          int minLevel = 1)
        {
            Id = id;
            Target = target;
            Reward = reward;
            MinLevel = minLevel;
            Matches = matches;
        }
    }

    public sealed class WeeklyQuestEntry
    {
        public string Id;
        public int Progress;
        public bool Claimed;
    }

    public sealed class WeeklyQuestState
    {
        public int Week;
        public List<WeeklyQuestEntry> Entries = new List<WeeklyQuestEntry>();
        /// <summary>One bit per local day, with Monday at bit zero.</summary>
        public int PlayedDays;
        public bool ChestClaimed;
    }

    /// <summary>Weekly quest rules. Pass the player's local date and time to every operation.</summary>
    public static class WeeklyQuests
    {
        public const int QuestsPerWeek = 3;
        public const int ChestCoins = 300;
        public const int ChestHints = 1;
        private const long TicksPerWeek = 7 * TimeSpan.TicksPerDay;
        private static readonly int LastWeek = WeekNumber(DateTime.MaxValue);

        public static readonly IReadOnlyList<QuestDef> Pool = Array.AsReadOnly(new[]
        {
            new QuestDef("win_levels", 15, 150, (e, _) => e == QuestEvent.LevelWon),
            new QuestDef("win_hard", 3, 200, (e, ctx) => e == QuestEvent.LevelWon && ctx.Hard),
            new QuestDef("daily_solve", 5, 200, (e, _) => e == QuestEvent.DailySolved),
            new QuestDef("no_hint", 8, 200, (e, ctx) => e == QuestEvent.LevelWon && !ctx.UsedHint),
            new QuestDef("fast_win", 3, 150, (e, ctx) => IsWin(e) && ctx.Guesses >= 1 && ctx.Guesses <= 3),
            new QuestDef("free_play", 5, 150, (e, _) => e == QuestEvent.FreePlayWon),
            new QuestDef("long_word", 5, 200, (e, ctx) => IsWin(e) && ctx.WordLength >= 6, LevelRules.SixLetterUnlock),
            new QuestDef("streak_days", 4, 150, (e, _) => e == QuestEvent.DayPlayed),
            new QuestDef("chain_links", 25, 150, (e, _) => e == QuestEvent.ChainLinks)
        });

        /// <summary>A continuous week number from Monday 0001-01-01. Zero denotes a fresh save.</summary>
        public static int WeekNumber(DateTime localDate) => (int)(localDate.Ticks / TicksPerWeek) + 1;

        public static QuestDef GetDefinition(string id)
        {
            foreach (var quest in Pool)
                if (quest.Id == id)
                    return quest;
            return null;
        }

        public static void EnsureWeek(WeeklyQuestState s, DateTime localNow) =>
            EnsureWeek(s, localNow, int.MaxValue);

        public static void EnsureWeek(WeeklyQuestState s, DateTime localNow, int highestLevel)
        {
            int week = WeekNumber(localNow);
            if (s.Week >= week && s.Week <= LastWeek && HasValidEntries(s.Entries))
                return;

            s.Entries = SelectEntries(week, Math.Max(1, highestLevel));
            s.Week = week;
            s.PlayedDays = 0;
            s.ChestClaimed = false;
        }

        public static void RecordRound(WeeklyQuestState s, DateTime localNow, QuestRoundKind kind, bool won,
                                       QuestContext ctx, int highestLevel)
        {
            QuestEvent win;
            switch (kind)
            {
                case QuestRoundKind.Journey: win = QuestEvent.LevelWon; break;
                case QuestRoundKind.Daily: win = QuestEvent.DailySolved; break;
                case QuestRoundKind.FreePlay: win = QuestEvent.FreePlayWon; break;
                default: return;
            }

            Record(s, localNow, QuestEvent.DayPlayed, ctx, highestLevel);
            if (won)
                Record(s, localNow, win, ctx, highestLevel);
        }

        public static void Record(WeeklyQuestState s, DateTime localNow, QuestEvent e, QuestContext ctx,
                                  int highestLevel = int.MaxValue)
        {
            if (!IsCurrentWeek(s, localNow, highestLevel))
                return;

            if (e == QuestEvent.DayPlayed)
            {
                int day = ((int)localNow.DayOfWeek + 6) % 7;
                int flag = 1 << day;
                if ((s.PlayedDays & flag) != 0)
                    return;
                s.PlayedDays |= flag;
            }

            foreach (var entry in s.Entries)
            {
                var quest = GetDefinition(entry.Id);
                if (!entry.Claimed && entry.Progress < quest.Target && quest.Matches(e, ctx))
                    entry.Progress = Math.Min(quest.Target, Math.Max(0, entry.Progress)
                        + (e == QuestEvent.ChainLinks ? Math.Max(0, Math.Min(quest.Target, ctx.ChainLinks)) : 1));
            }
        }

        public static bool CanClaim(WeeklyQuestState s, DateTime localNow, string id, int highestLevel = int.MaxValue) =>
            FindClaimable(s, localNow, id, highestLevel) != null;

        public static int ClaimableCount(WeeklyQuestState s, DateTime localNow)
        {
            if (s.Week != WeekNumber(localNow) || !HasValidEntries(s.Entries))
                return 0;

            int count = s.Entries.Count(IsClaimable);
            return IsChestReady(s) ? count + 1 : count;
        }

        public static TimeSpan TimeLeft(DateTime localNow) =>
            TimeSpan.FromTicks(TicksPerWeek - localNow.Ticks % TicksPerWeek);

        /// <summary>Marks the quest claimed and returns its coin reward, or zero if unavailable.</summary>
        public static int Claim(WeeklyQuestState s, DateTime localNow, string id, int highestLevel = int.MaxValue)
        {
            var entry = FindClaimable(s, localNow, id, highestLevel);
            if (entry == null)
                return 0;

            entry.Claimed = true;
            return GetDefinition(entry.Id).Reward;
        }

        public static bool WeekChestReady(WeeklyQuestState s, DateTime localNow, int highestLevel = int.MaxValue) =>
            IsCurrentWeek(s, localNow, highestLevel) && IsChestReady(s);

        /// <summary>Marks the chest claimed and returns its rewards, or null if unavailable.</summary>
        public static ChestContent ClaimWeekChest(WeeklyQuestState s, DateTime localNow, int highestLevel = int.MaxValue)
        {
            if (!WeekChestReady(s, localNow, highestLevel))
                return null;

            s.ChestClaimed = true;
            return new ChestContent { Coins = ChestCoins, HintTokens = ChestHints };
        }

        private static bool IsWin(QuestEvent e) =>
            e == QuestEvent.LevelWon || e == QuestEvent.DailySolved || e == QuestEvent.FreePlayWon;

        private static bool IsCurrentWeek(WeeklyQuestState s, DateTime localNow, int highestLevel)
        {
            EnsureWeek(s, localNow, highestLevel);
            // A clock rollback must not reopen previously claimed rewards.
            return s.Week == WeekNumber(localNow);
        }

        private static WeeklyQuestEntry FindClaimable(WeeklyQuestState s, DateTime localNow, string id, int highestLevel)
        {
            if (!IsCurrentWeek(s, localNow, highestLevel))
                return null;

            var entry = s.Entries.Find(item => item.Id == id);
            return entry != null && IsClaimable(entry) ? entry : null;
        }

        private static bool IsClaimable(WeeklyQuestEntry entry) =>
            !entry.Claimed && entry.Progress >= GetDefinition(entry.Id).Target;

        private static bool IsChestReady(WeeklyQuestState s) =>
            !s.ChestClaimed && s.Entries.All(entry => entry.Claimed);

        private static bool HasValidEntries(List<WeeklyQuestEntry> entries) =>
            entries?.Count == QuestsPerWeek &&
            entries.All(entry => entry != null && GetDefinition(entry.Id) != null) &&
            entries.Select(entry => entry.Id).Distinct().Count() == QuestsPerWeek;

        private static List<WeeklyQuestEntry> SelectEntries(int week, int highestLevel)
        {
            var eligible = Pool.Where(quest => quest.MinLevel <= highestLevel && quest.Id != "chain_links").ToArray();
            int count = eligible.Length;
            int combinations = count * (count - 1) * (count - 2) / 6;
            // Step 17 visits all trios in either current pool (35 or 56 combinations).
            int index = (week - 1) * 17 % combinations;

            for (int first = 0; first < count - 2; first++)
                for (int second = first + 1; second < count - 1; second++)
                    for (int third = second + 1; third < count; third++)
                        if (index-- == 0)
                            return new List<WeeklyQuestEntry>
                            {
                                new WeeklyQuestEntry { Id = eligible[first].Id },
                                new WeeklyQuestEntry { Id = eligible[second].Id },
                                new WeeklyQuestEntry { Id = week % 8 == 0 ? "chain_links" : eligible[third].Id }
                            };

            throw new InvalidOperationException("The weekly quest pool did not produce a trio.");
        }
    }
}
