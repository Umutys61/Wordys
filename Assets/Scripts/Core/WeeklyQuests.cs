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

namespace Wordys.Core
{
    public enum QuestEvent { LevelWon, DailySolved, FreePlayWon, DayPlayed }

    public struct QuestContext
    {
        public bool Hard;
        public bool UsedHint;
        public int Guesses;
        public int WordLength;
    }

    public sealed class QuestDef
    {
        public string Id { get; }
        public string TextKey => "quest_" + Id;
        public int Target { get; }
        public int Reward { get; }
        internal Func<QuestEvent, QuestContext, bool> Matches { get; }

        internal QuestDef(string id, int target, int reward, Func<QuestEvent, QuestContext, bool> matches)
        {
            Id = id;
            Target = target;
            Reward = reward;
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
            new QuestDef("long_word", 5, 200, (e, ctx) => IsWin(e) && ctx.WordLength >= 6),
            new QuestDef("streak_days", 4, 150, (e, _) => e == QuestEvent.DayPlayed)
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

        public static void EnsureWeek(WeeklyQuestState s, DateTime localNow)
        {
            int week = WeekNumber(localNow);
            if (s.Week >= week && s.Week <= LastWeek && HasValidEntries(s.Entries))
                return;

            s.Entries = SelectEntries(week);
            s.Week = week;
            s.PlayedDays = 0;
            s.ChestClaimed = false;
        }

        public static void Record(WeeklyQuestState s, DateTime localNow, QuestEvent e, QuestContext ctx)
        {
            if (!IsCurrentWeek(s, localNow))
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
                    entry.Progress = Math.Max(0, entry.Progress) + 1;
            }
        }

        public static bool CanClaim(WeeklyQuestState s, DateTime localNow, string id) =>
            FindClaimable(s, localNow, id) != null;

        /// <summary>Marks the quest claimed and returns its coin reward, or zero if unavailable.</summary>
        public static int Claim(WeeklyQuestState s, DateTime localNow, string id)
        {
            var entry = FindClaimable(s, localNow, id);
            if (entry == null)
                return 0;

            entry.Claimed = true;
            return GetDefinition(entry.Id).Reward;
        }

        public static bool WeekChestReady(WeeklyQuestState s, DateTime localNow) =>
            IsCurrentWeek(s, localNow) && !s.ChestClaimed && s.Entries.All(entry => entry.Claimed);

        /// <summary>Marks the chest claimed and returns its rewards, or null if unavailable.</summary>
        public static ChestContent ClaimWeekChest(WeeklyQuestState s, DateTime localNow)
        {
            if (!WeekChestReady(s, localNow))
                return null;

            s.ChestClaimed = true;
            return new ChestContent { Coins = 300, HintTokens = 1 };
        }

        private static bool IsWin(QuestEvent e) =>
            e == QuestEvent.LevelWon || e == QuestEvent.DailySolved || e == QuestEvent.FreePlayWon;

        private static bool IsCurrentWeek(WeeklyQuestState s, DateTime localNow)
        {
            EnsureWeek(s, localNow);
            // A clock rollback must not reopen previously claimed rewards.
            return s.Week == WeekNumber(localNow);
        }

        private static WeeklyQuestEntry FindClaimable(WeeklyQuestState s, DateTime localNow, string id)
        {
            if (!IsCurrentWeek(s, localNow))
                return null;

            var entry = s.Entries.Find(item => item.Id == id);
            return entry != null && !entry.Claimed && entry.Progress >= GetDefinition(id).Target ? entry : null;
        }

        private static bool HasValidEntries(List<WeeklyQuestEntry> entries) =>
            entries?.Count == QuestsPerWeek &&
            entries.All(entry => entry != null && GetDefinition(entry.Id) != null) &&
            entries.Select(entry => entry.Id).Distinct().Count() == QuestsPerWeek;

        private static List<WeeklyQuestEntry> SelectEntries(int week)
        {
            int count = Pool.Count;
            int combinations = count * (count - 1) * (count - 2) / 6;
            // Step 17 visits all 56 unordered trios in the current pool, with a new trio each week.
            int index = (week - 1) * 17 % combinations;

            for (int first = 0; first < count - 2; first++)
                for (int second = first + 1; second < count - 1; second++)
                    for (int third = second + 1; third < count; third++)
                        if (index-- == 0)
                            return new List<WeeklyQuestEntry>
                            {
                                new WeeklyQuestEntry { Id = Pool[first].Id },
                                new WeeklyQuestEntry { Id = Pool[second].Id },
                                new WeeklyQuestEntry { Id = Pool[third].Id }
                            };

            throw new InvalidOperationException("The weekly quest pool did not produce a trio.");
        }
    }
}
