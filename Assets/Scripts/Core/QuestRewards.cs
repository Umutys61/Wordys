using System;

namespace Wordys.Core
{
    /// <summary>
    /// Weekly quest rewards into the save: coins for a quest ("quest"), the week chest ("quest_chest").
    /// The quest state is one per save (not per language), so the unlock level is the highest of any journey.
    /// </summary>
    public static class QuestRewards
    {
        public static int HighestLevel(SaveData d)
        {
            int highest = 1;
            foreach (var j in d.Journeys.Values)
                if (j != null)
                    highest = Math.Max(highest, j.HighestLevel);
            return highest;
        }

        /// <summary>Claims a finished quest and adds its coins. Returns the coins (0 = nothing to claim).</summary>
        public static int ClaimQuest(SaveData d, DateTime localNow, string id)
        {
            int reward = WeeklyQuests.Claim(d.Quests, localNow, id, HighestLevel(d));
            if (reward > 0)
                CoinFlow.Earn(d, reward, "quest");
            return reward;
        }

        /// <summary>Opens the week chest once all three quests are claimed. Returns its content (null = not ready).</summary>
        public static ChestContent ClaimChest(SaveData d, DateTime localNow)
        {
            var chest = WeeklyQuests.ClaimWeekChest(d.Quests, localNow, HighestLevel(d));
            if (chest != null)
                JourneyProgress.ApplyChest(d, chest, "quest_chest");
            if (chest != null) d.Achievements.WeeklyChests++;
            return chest;
        }
    }
}
