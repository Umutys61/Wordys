using NUnit.Framework;
using Wordys.Core;

namespace Wordys.Core.Tests
{
    public class ComfortOptionsTests
    {
        [Test]
        public void LargeKeys_AreTallerAndNoNarrower_AndTheRowStillFits()
        {
            foreach (int letters in new[] { 10, 12 })
            {
                var normal = KeyboardMetrics.Fit(1080, letters, false);
                var large = KeyboardMetrics.Fit(1080, letters, true);
                Assert.That(large.KeyHeight, Is.GreaterThanOrEqualTo(normal.KeyHeight + 20));
                Assert.That(large.KeyWidth, Is.GreaterThan(normal.KeyWidth));
                Assert.That(large.KeyWidth * letters + large.Gap * (letters - 1) + 2 * large.Side, Is.EqualTo(1080).Within(0.01));
            }
        }

        [Test]
        public void NormalKeys_KeepTheOldSizes()
        {
            var m = KeyboardMetrics.Fit(1080, 12, false);
            Assert.That((m.Side, m.Gap, m.KeyHeight), Is.EqualTo((14f, 10f, 1.42f * m.KeyWidth < 110f ? 110f : 1.42f * m.KeyWidth)));
        }

        [Test]
        public void NewPlayerOnALightPhone_StartsInClassicLight_Once()
        {
            var save = new SaveData().Repair();
            Assert.That(StartTheme.Apply(save, true), Is.True);
            Assert.That(save.Themes.Selected, Is.EqualTo("klasik_aydinlik"));

            // The player picks the dark one; the next start must not undo it.
            save.Themes.Selected = "klasik";
            save = SaveSerializer.Deserialize(SaveSerializer.Serialize(save));
            Assert.That(StartTheme.Apply(save, true), Is.False);
            Assert.That(save.Themes.Selected, Is.EqualTo("klasik"));
        }

        [TestCase(false)]
        [TestCase(null)]
        public void DarkOrUnknownPhone_StaysClassic(bool? light)
        {
            var save = new SaveData().Repair();
            StartTheme.Apply(save, light);
            Assert.That(save.Themes.Selected, Is.EqualTo("klasik"));
        }

        [Test]
        public void SomeoneWhoAlreadyPlayed_KeepsTheirTheme()
        {
            var seen = new SaveData().Repair();
            seen.Settings.TutorialSeen = true;
            var levelled = new SaveData().Repair();
            levelled.Journey(GameLanguage.Turkish).Level = 4;
            var picked = new SaveData().Repair();
            picked.Themes.Owned.Add("defter");
            picked.Themes.Selected = "defter";
            var chainOnly = new SaveData().Repair();
            chainOnly.Onboarding.WordChainSeen = true;
            var known = new SaveData().Repair(); // e.g. only daily or free-play rounds: the guide was skipped
            known.Onboarding.GuideDone = true;
            Assert.That(StartTheme.Apply(chainOnly, true) && StartTheme.Apply(known, true), Is.True);
            Assert.That((chainOnly.Themes.Selected, known.Themes.Selected), Is.EqualTo(("klasik", "klasik")));
            foreach (var save in new[] { seen, levelled, picked })
            {
                string before = save.Themes.Selected;
                StartTheme.Apply(save, true);
                Assert.That(save.Themes.Selected, Is.EqualTo(before));
            }
        }

        [Test]
        public void KeyboardSize_IsNormalForOldSaves_AndSurvivesReload()
        {
            var save = SaveSerializer.Deserialize("{\"Settings\":{}}");
            Assert.That(save.Settings.LargeKeys, Is.False);
            save.Settings.LargeKeys = true;
            Assert.That(SaveSerializer.Deserialize(SaveSerializer.Serialize(save)).Settings.LargeKeys, Is.True);
        }
    }
}
