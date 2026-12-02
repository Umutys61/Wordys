using System;
using System.Collections.Generic;

namespace Wordys.Core
{
    public enum WordChainMode { Classic, Timed, Endless, Versus, Daily }

    public sealed class WordChainRecord
    {
        public int Score;
        public int Length;
    }

    public sealed class WordChainState
    {
        public const int DailyCoinLimit = 120;
        public WordChainMode LastMode;
        public int VersusWins, VersusLosses, CompletedChains, LongestPlayerChain;
        public int? DailyDay, RewardDay;
        public int DailyScore, DailyLength, CoinsEarnedToday;
        public bool DailyFinished;

        public bool CanStartDaily(int day) => !DailyDay.HasValue || day > DailyDay.Value;

        public bool StartDaily(int day, WordChainRound round)
        {
            if (round.Mode != WordChainMode.Daily || round.PlayerLinks != 1 || !CanStartDaily(day))
                return false;
            DailyDay = day;
            DailyFinished = false;
            DailyScore = round.Score;
            DailyLength = round.PlayerLinks;
            return true;
        }

        public static string DailyStarter(int day, IReadOnlyList<string> starters)
        {
            // Fixed 32-bit mix: the same local day and language list produce the same result on any runtime.
            unchecked
            {
                uint hash = (uint)day * 0x9e3779b9u;
                hash ^= hash >> 16;
                hash *= 0x85ebca6bu;
                hash ^= hash >> 13;
                return starters[(int)(hash % (uint)starters.Count)];
            }
        }

        public static (int Coins, bool LimitReached, bool Record) Settle(
            SaveData save, WordChainRound round, GameLanguage language, int startDay, DateTime now)
        {
            if (round.Settled)
                return default;
            round.Settled = true;
            var state = save.WordChain;
            int links = round.PlayerLinks;
            var mode = round.Mode;
            if (mode == WordChainMode.Versus)
            {
                if (round.WonVersus)
                    state.VersusWins++;
                else
                    state.VersusLosses++;
            }

            if (mode == WordChainMode.Daily)
            {
                if (links == 0 || state.DailyDay != startDay || state.DailyFinished)
                    return default;
                state.DailyFinished = true;
                state.DailyScore = round.Score;
                state.DailyLength = links;
            }

            if (links > 0)
            {
                if (round.Complete && (mode != WordChainMode.Classic || !round.Blocked))
                    state.CompletedChains++;
                state.LongestPlayerChain = Math.Max(state.LongestPlayerChain, links);
                WeeklyQuests.Record(save.Quests, now, QuestEvent.ChainLinks,
                    new QuestContext { ChainLinks = links }, QuestRewards.HighestLevel(save));
            }
            bool record = state.Record(language, mode, round.Score, round.Words.Count);
            int wanted = mode switch
            {
                WordChainMode.Classic => round.Complete && !round.Blocked ? 15 : 0,
                WordChainMode.Versus => round.WonVersus ? 25 : 0,
                WordChainMode.Daily => round.Seconds <= 0 && links > 0 ? 30 : 0,
                _ => Math.Min(40, round.Score / 10)
            };
            int day = DailyWord.DayNumber(now);
            if (!state.RewardDay.HasValue || day > state.RewardDay.Value)
            {
                state.RewardDay = day;
                state.CoinsEarnedToday = 0;
            }
            int available = day == state.RewardDay ? Math.Max(0, DailyCoinLimit - state.CoinsEarnedToday) : 0;
            int earned = Math.Min(wanted, available);
            state.CoinsEarnedToday += earned;
            if (earned > 0)
                CoinFlow.Earn(save, earned, "word_chain");
            return (earned, wanted > 0 && earned == available, record);
        }

        public Dictionary<string, WordChainRecord> Records = new Dictionary<string, WordChainRecord>();

        private static string Key(GameLanguage language, WordChainMode mode) =>
            LanguageInfo.Code(language) + "_" + mode.ToString().ToLowerInvariant();

        public WordChainRecord Best(GameLanguage language, WordChainMode mode) =>
            Records.TryGetValue(Key(language, mode), out var record) && record != null ? record : new WordChainRecord();

        public bool Record(GameLanguage language, WordChainMode mode, int score, int length)
        {
            if (length < 2)
                return false;
            var best = Best(language, mode);
            if (score <= best.Score && length <= best.Length)
                return false;
            best.Score = Math.Max(best.Score, score);
            best.Length = Math.Max(best.Length, length);
            Records[Key(language, mode)] = best;
            return true;
        }
    }
}
