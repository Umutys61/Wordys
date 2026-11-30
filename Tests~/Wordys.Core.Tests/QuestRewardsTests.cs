using System;
using NUnit.Framework;
using Wordys.Core;

namespace Wordys.Core.Tests
{
    public class QuestRewardsTests
    {
        private static readonly DateTime Monday = new DateTime(2026, 12, 28, 10, 0, 0);

        private static SaveData NewSave(int highestLevel = 20)
        {
            var d = new SaveData().Repair();
            d.Journey(GameLanguage.Turkish).HighestLevel = highestLevel;
            WeeklyQuests.EnsureWeek(d.Quests, Monday, QuestRewards.HighestLevel(d));
            return d;
        }

        private static WeeklyQuestEntry Complete(SaveData d, int index)
        {
            var entry = d.Quests.Entries[index];
            entry.Progress = WeeklyQuests.GetDefinition(entry.Id).Target;
            return entry;
        }

        [Test]
        public void ClaimQuestAddsCoinsOnce()
        {
            var d = NewSave();
            var entry = Complete(d, 0);
            int reward = WeeklyQuests.GetDefinition(entry.Id).Reward;
            int before = d.Coins;

            Assert.That(QuestRewards.ClaimQuest(d, Monday, entry.Id), Is.EqualTo(reward));
            Assert.That(d.Coins, Is.EqualTo(before + reward));
            Assert.That(QuestRewards.ClaimQuest(d, Monday, entry.Id), Is.EqualTo(0));
            Assert.That(d.Coins, Is.EqualTo(before + reward));
        }

        [Test]
        public void ClaimQuestBeforeTargetGivesNothing()
        {
            var d = NewSave();
            var entry = d.Quests.Entries[0];
            int before = d.Coins;

            Assert.That(QuestRewards.ClaimQuest(d, Monday, entry.Id), Is.EqualTo(0));
            Assert.That(d.Coins, Is.EqualTo(before));
            Assert.That(entry.Claimed, Is.False);
        }

        [Test]
        public void ClaimChestGives300CoinsAndOneHint()
        {
            var d = NewSave();
            Assert.That(QuestRewards.ClaimChest(d, Monday), Is.Null, "not ready before the quests");
            for (int i = 0; i < WeeklyQuests.QuestsPerWeek; i++)
                QuestRewards.ClaimQuest(d, Monday, Complete(d, i).Id);
            int coins = d.Coins, hints = d.HintTokens;

            var chest = QuestRewards.ClaimChest(d, Monday);

            Assert.That(chest, Is.Not.Null);
            Assert.That(chest.Coins, Is.EqualTo(300));
            Assert.That(chest.HintTokens, Is.EqualTo(1));
            Assert.That(d.Coins, Is.EqualTo(coins + 300));
            Assert.That(d.HintTokens, Is.EqualTo(hints + 1));
            Assert.That(QuestRewards.ClaimChest(d, Monday), Is.Null);
            Assert.That(d.Coins, Is.EqualTo(coins + 300));
        }

        [Test]
        public void HighestLevelTakesMaxAcrossLanguages()
        {
            var d = new SaveData().Repair();
            d.Journey(GameLanguage.Turkish).HighestLevel = 40;
            d.Journey(GameLanguage.English).HighestLevel = 120;
            Assert.That(QuestRewards.HighestLevel(d), Is.EqualTo(120));
            Assert.That(QuestRewards.HighestLevel(new SaveData().Repair()), Is.EqualTo(1));
        }

        [Test]
        public void ClaimSurvivesSaveRoundTrip()
        {
            var d = NewSave();
            var entry = Complete(d, 1);
            QuestRewards.ClaimQuest(d, Monday, entry.Id);

            var restored = SaveSerializer.Deserialize(SaveSerializer.Serialize(d));

            Assert.That(restored.Quests.Entries[1].Claimed, Is.True);
            Assert.That(QuestRewards.ClaimQuest(restored, Monday, entry.Id), Is.EqualTo(0));
        }
    }
}
