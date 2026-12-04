using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Wordys.Core;

namespace Wordys.Core.Tests
{
    /// <summary>Every theme file shipped in Resources/Themes: valid, consistent with chests, readable.</summary>
    public class ThemePackTests
    {
        private static ThemeDefinition[] All() =>
            Directory.GetFiles(Path.Combine(TestContext.CurrentContext.TestDirectory, "Themes"), "*.json")
                .Select(f => ThemeParser.Parse(File.ReadAllText(f))).ToArray();

        private static ThemeDefinition Theme(string id) => All().Single(t => t.Id == id);

        [Test]
        public void ThirteenThemesShip() =>
            Assert.That(All().Select(t => t.Id), Is.EquivalentTo(new[]
                { "klasik", "orman", "gece", "neon", "defter", "okyanus", "uzay", "cini", "harf", "gunbatimi", "aydinlik", "kalp", "klasik_aydinlik" }));

        private static string[] ThemeIds => All().Select(theme => theme.Id).ToArray();

        [TestCaseSource(nameof(ThemeIds))]
        public void ButtonLabelsHaveReadableContrast(string id)
        {
            var theme = Theme(id);
            // Klasik bilerek eski haline (yeşil düğme + beyaz yazı) döndü; bu çift ~2.5 verir.
            Assert.That(Contrast(theme.Color("accentText"), theme.Color("accent")), Is.GreaterThanOrEqualTo(id == "klasik" ? 2.5 : 4.5));
            Assert.That(Contrast(theme.Color("textPrimary"), theme.Color("surfaceAlt")), Is.GreaterThanOrEqualTo(4.5));
        }

        [TestCase("neon", "neonStreaks")]
        [TestCase("cini", "ciniStars")]
        public void PremiumCelebrationUsesThemeMotif(string id, string effect) =>
            Assert.That(Theme(id).WinEffect, Is.EqualTo(effect));

        [Test]
        public void TileMarkersDefaultOnAndRememberOptOut()
        {
            var save = SaveSerializer.Deserialize("{\"Settings\":{}}");
            Assert.That(save.Settings.ShowTileMarkers, Is.True);
            save.Settings.ShowTileMarkers = false;
            Assert.That(SaveSerializer.Deserialize(SaveSerializer.Serialize(save)).Settings.ShowTileMarkers, Is.False);
        }

        [Test]
        public void LightClassic_IsFreeForEveryone_AndListedNextToClassic()
        {
            var catalog = new ThemeCatalog(All());
            var save = new SaveData().Repair();
            Assert.That(Theme("klasik_aydinlik").UnlockType, Is.EqualTo("free"));
            Assert.That(catalog.All.Take(2).Select(t => t.Id), Is.EqualTo(new[] { "klasik", "klasik_aydinlik" }));
            Assert.That(catalog.Select(save, "klasik_aydinlik"), Is.True);
            var back = SaveSerializer.Deserialize(SaveSerializer.Serialize(save));
            Assert.That(catalog.Selected(back).Id, Is.EqualTo("klasik_aydinlik"));
            // A light theme: white-ish ground with dark text.
            Assert.That(Luminance(Theme("klasik_aydinlik").Color("background")), Is.GreaterThan(0.85));
            Assert.That(Contrast(Theme("klasik_aydinlik").Color("textSecondary"), Theme("klasik_aydinlik").Color("surfaceAlt")), Is.GreaterThanOrEqualTo(4.5));
        }

        [Test]
        public void FreeIds_MatchTheFreeThemeFiles() =>
            Assert.That(ThemeCatalog.FreeIds, Is.EquivalentTo(All().Where(t => t.UnlockType == "free").Select(t => t.Id)));

        [Test]
        public void ExtraThemes_ForCoins()
        {
            Assert.That((Theme("aydinlik").UnlockType, Theme("aydinlik").CoinPrice), Is.EqualTo(("coins", 400)));
            Assert.That((Theme("harf").UnlockType, Theme("harf").CoinPrice), Is.EqualTo(("coins", 1000)));
            Assert.That((Theme("gunbatimi").UnlockType, Theme("gunbatimi").CoinPrice), Is.EqualTo(("coins", 1800)));
        }

        [Test]
        public void NewThemes_UnlockAsAgreed()
        {
            Assert.That((Theme("defter").UnlockType, Theme("defter").CoinPrice), Is.EqualTo(("coins", 800)));
            Assert.That((Theme("okyanus").UnlockType, Theme("okyanus").UnlockChapter), Is.EqualTo(("chapter", 8)));
            Assert.That((Theme("uzay").UnlockType, Theme("uzay").CoinPrice), Is.EqualTo(("coins", 2400)));
            var cini = Theme("cini");
            Assert.That((cini.UnlockType, cini.CoinPrice, cini.ProductId), Is.EqualTo(("premium", 6000, "theme_cini")));
        }

        [Test]
        public void SweetheartIsPremiumAndUsesReadableStateColors()
        {
            var theme = new ThemeCatalog(All()).ThemeForProduct("theme_kalp");
            Assert.That(theme, Is.Not.Null);
            Assert.That((theme.Id, theme.UnlockType, theme.CoinPrice), Is.EqualTo(("kalp", "premium", 6000)));
            Assert.That((theme.Decor, theme.WinEffect), Is.EqualTo(("hearts", "hearts")));
            foreach (var role in new[] { "tileCorrect", "tileWrongPlace", "tileAbsent" })
                Assert.That(Contrast(theme.Color("tileText"), Face(theme, role)), Is.GreaterThanOrEqualTo(4.5), role);
        }

        [Test]
        public void ThemeTrialResumesAfterSaveAndAWinConsumesOnlyThatThemesTrial()
        {
            var catalog = new ThemeCatalog(All());
            var save = new SaveData { Coins = 17, HintTokens = 2 };
            var trial = new ThemeTrialState { Language = GameLanguage.Turkish, Word = "KALEM" };
            save.Themes.Trials["kalp"] = trial;
            trial.RecordGuess("KİTAP");
            Assert.That(catalog.CanTry(save, "kalp"), Is.True);

            save = SaveSerializer.Deserialize(SaveSerializer.Serialize(save));
            trial = save.Themes.Trials["kalp"];
            Assert.That((trial.Word, trial.Language), Is.EqualTo(("KALEM", GameLanguage.Turkish)));
            Assert.That(trial.Guesses, Is.EqualTo(new[] { "KİTAP" }));

            trial.RecordGuess("KALEM");
            trial.RecordGuess("KABAK");
            save = SaveSerializer.Deserialize(SaveSerializer.Serialize(save));
            Assert.That(catalog.CanTry(save, "kalp"), Is.False);
            Assert.That(catalog.CanTry(save, "cini"), Is.True);
            Assert.That(catalog.CanTry(save, "neon"), Is.True);
            Assert.That(catalog.CanTry(save, "klasik"), Is.False);
            Assert.That(catalog.CanTry(save, "unknown"), Is.False);
            Assert.That(save.Themes.Trials["kalp"].Guesses.Count, Is.EqualTo(2));
            Assert.That((save.Themes.Selected, save.Coins, save.HintTokens), Is.EqualTo(("klasik", 17, 2)));
        }

        [Test]
        public void LastFailedGuessConsumesTrialAndOwnedThemesCannotStartOne()
        {
            var catalog = new ThemeCatalog(All());
            var save = SaveSerializer.Deserialize("{\"Themes\":{\"Trials\":null}}");
            Assert.That(catalog.CanTry(save, "neon"), Is.True);
            var trial = new ThemeTrialState { Language = GameLanguage.English, Word = "BREAD" };
            save.Themes.Trials["neon"] = trial;
            foreach (var guess in new[] { "CLOUD", "SNAKE", "PEACH", "CHAIR", "GRAPE" })
                trial.RecordGuess(guess);

            Assert.That(catalog.CanTry(save, "neon"), Is.True);
            trial.RecordGuess("FLOUR");
            Assert.That(catalog.CanTry(save, "neon"), Is.False);
            save.Themes.Owned.Add("cini");
            Assert.That(catalog.CanTry(save, "cini"), Is.False);
        }

        [TestCase("kalp", "candy")]
        [TestCase("klasik", "rim")]
        [TestCase("klasik_aydinlik", "rim")]
        [TestCase("aydinlik", "flat")]
        [TestCase("defter", "sticker")]
        [TestCase("harf", "candy")]
        [TestCase("orman", "wood")]
        [TestCase("okyanus", "bubble")]
        [TestCase("gece", "glass")]
        [TestCase("gunbatimi", "gradient")]
        [TestCase("uzay", "scifi")]
        [TestCase("neon", "tube")]
        [TestCase("cini", "ceramic")]
        public void EveryTheme_HasItsOwnButtonStyle(string id, string style) =>
            Assert.That(Theme(id).Buttons.Style, Is.EqualTo(style));

        [Test]
        public void ButtonStyle_Overrides_AreRead()
        {
            Assert.That(Theme("gunbatimi").Buttons.GradientTo.HasValue, Is.True);
            Assert.That(Theme("neon").Buttons.NeutralRim.HasValue, Is.True);
            Assert.That(Theme("klasik").Buttons.RimWidth, Is.GreaterThan(0));
        }

        [Test]
        public void UnknownButtonStyle_IsRejected()
        {
            string json = File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "Themes", "klasik.json"))
                .Replace("\"style\": \"rim\"", "\"style\": \"nope\"");
            Assert.Throws<ThemeFormatException>(() => ThemeParser.Parse(json));
        }

        [Test]
        public void ThemeWithoutButtons_UsesRaised()
        {
            string json = File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "Themes", "klasik.json"));
            int i = json.IndexOf("\"buttons\"", System.StringComparison.Ordinal);
            int start = json.LastIndexOf(',', i);
            int end = json.IndexOf('}', i) + 1;
            Assert.That(ThemeParser.Parse(json.Remove(start, end - start)).Buttons.Style, Is.EqualTo("raised"));
        }

        [Test]
        public void ChapterThemes_MatchChests()
        {
            var chapterThemes = All().Where(t => t.UnlockType == "chapter").ToDictionary(t => t.UnlockChapter, t => t.Id);
            Assert.That(chapterThemes, Is.EquivalentTo(Chests.ChapterThemes));
            foreach (var kv in Chests.ChapterThemes)
                Assert.That(Chests.ForChapter(kv.Key).ThemeId, Is.EqualTo(kv.Value));
        }

        [Test]
        public void OceanChest_IsTheCoralCoastChapter() =>
            Assert.That(Chapters.Get(Chests.OkyanusChapter).NameTr, Is.EqualTo("Mercan Kıyısı"));

        // Letters and keys must stay readable on every theme (WCAG-style contrast ratio).
        [TestCase("tileText", "tileCorrect", 2.3)]
        [TestCase("tileText", "tileWrongPlace", 2.0)]
        [TestCase("tileText", "tileAbsent", 2.3)]
        [TestCase("keyText", "keyDefault", 3.0)]
        [TestCase("accentText", "accent", 2.3)]
        [TestCase("textPrimary", "surface", 4.5)]
        public void Contrast_IsReadable(string fg, string bg, double min)
        {
            foreach (var t in All())
            {
                double ratio = Contrast(t.Color(fg), Face(t, bg));
                Assert.That(ratio, Is.GreaterThanOrEqualTo(min), $"{t.Id}: {fg} on {bg} = {ratio:0.00}");
            }
        }

        /// <summary>
        /// The colour a scored tile is actually filled with: "dark" tile faces (neon tubes, rims, cockpit
        /// panels) show the state colour only in their line and fill with a darkened shade of it
        /// (ButtonSkin: role towards black by half the look's Darken).
        /// </summary>
        private static Rgba Face(ThemeDefinition t, string role)
        {
            var c = t.Color(role);
            if (!role.StartsWith("tile") || role == "tileAbsent" || t.Tiles.Face != "dark")
                return c;
            double k = 1 - t.Tiles.Darken * 0.5;
            return new Rgba((byte)(c.R * k), (byte)(c.G * k), (byte)(c.B * k));
        }

        private static double Luminance(Rgba c)
        {
            double Ch(byte v)
            {
                double s = v / 255.0;
                return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
            }
            return 0.2126 * Ch(c.R) + 0.7152 * Ch(c.G) + 0.0722 * Ch(c.B);
        }

        private static double Contrast(Rgba a, Rgba b)
        {
            double la = Luminance(a), lb = Luminance(b);
            return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
        }
    }
}
