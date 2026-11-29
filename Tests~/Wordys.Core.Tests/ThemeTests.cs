using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Wordys.Core;

namespace Wordys.Core.Tests
{
    public class ThemeTests
    {
        private static string ThemeJson(string id) =>
            File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "Themes", id + ".json"));

        private static ThemeCatalog Shipped() =>
            new ThemeCatalog(new[] { "klasik", "orman", "gece", "neon" }.Select(id => ThemeParser.Parse(ThemeJson(id))));

        [Test]
        public void Rgba_Parse()
        {
            var c = Rgba.Parse("#538D4E");
            Assert.That((c.R, c.G, c.B, c.A), Is.EqualTo(((byte)83, (byte)141, (byte)78, (byte)255)));
            Assert.That(Rgba.Parse("#00000080").A, Is.EqualTo(128));
            Assert.Throws<FormatException>(() => Rgba.Parse("538D4E"));
            Assert.Throws<FormatException>(() => Rgba.Parse("#12"));
        }

        [Test]
        public void Parse_ValidKlasik()
        {
            var t = ThemeParser.Parse(ThemeJson("klasik"));
            Assert.That(t.Id, Is.EqualTo("klasik"));
            Assert.That(t.UnlockType, Is.EqualTo("free"));
            foreach (var role in ThemeParser.RequiredRoles)
                Assert.That(t.Colors.ContainsKey(role), Is.True, role);
            Assert.That(t.Name(GameLanguage.Turkish), Is.Not.Empty);
            Assert.That(t.Name(GameLanguage.English), Is.Not.Empty);
        }

        [Test]
        public void Parse_KeysAndTiles_StartFromButtonsUnlessGiven()
        {
            var klasik = ThemeParser.Parse(ThemeJson("klasik"));
            Assert.That(klasik.Keys.Style, Is.EqualTo("rim"));
            Assert.That(klasik.Tiles.Style, Is.EqualTo("rim"));
            Assert.That(klasik.Keys, Is.Not.SameAs(klasik.Buttons));

            var uzay = ThemeParser.Parse(ThemeJson("uzay"));
            Assert.That(uzay.Buttons.Shape, Is.EqualTo("chamfer"));
            Assert.That(uzay.Keys.Shape, Is.EqualTo("rounded"));
            Assert.That(uzay.Keys.Glow, Is.Zero);
            Assert.That(uzay.Tile.Reveal, Is.EqualTo("scan"));
            Assert.That(uzay.Backdrop, Is.EqualTo("warp"));

            var defter = ThemeParser.Parse(ThemeJson("defter"));
            Assert.That(defter.Tile.Empty, Is.EqualTo("outline"));
            Assert.That(defter.Tile.Strike && defter.Tile.Wobble, Is.True);
            Assert.That(defter.Keys.Shadow, Is.EqualTo("none"));
            Assert.That(defter.Buttons.Shadow, Is.EqualTo("hard"));

            var sunset = ThemeParser.Parse(ThemeJson("gunbatimi"));
            Assert.That(sunset.Background.Middle, Is.EqualTo(Rgba.Parse("#A8436F")));
            Assert.That(klasik.Background.Middle, Is.Null);
        }

        [TestCase("\"tile\": { \"reveal\": \"sparkle\" }")]
        [TestCase("\"tile\": { \"empty\": \"dotted\" }")]
        [TestCase("\"backdrop\": \"fog\"")]
        [TestCase("\"keys\": { \"style\": \"marble\" }")]
        [TestCase("\"tiles\": { \"face\": \"metal\" }")]
        public void Parse_UnknownLookValues_AreRejected(string field)
        {
            var json = ThemeJson("klasik").TrimEnd().TrimEnd('}') + ", " + field + " }";
            Assert.Throws<ThemeFormatException>(() => ThemeParser.Parse(json));
        }

        [Test]
        public void Parse_AllShippedThemes_AreValid()
        {
            var orman = ThemeParser.Parse(ThemeJson("orman"));
            Assert.That(orman.UnlockType, Is.EqualTo("chapter"));
            Assert.That(orman.UnlockChapter, Is.EqualTo(4));
            var neon = ThemeParser.Parse(ThemeJson("neon"));
            Assert.That(neon.UnlockType, Is.EqualTo("premium"));
            Assert.That(neon.CoinPrice, Is.EqualTo(12000));
            Assert.That(neon.ProductId, Is.EqualTo("theme_neon"));
            var gece = ThemeParser.Parse(ThemeJson("gece"));
            Assert.That(gece.UnlockType, Is.EqualTo("coins"));
            Assert.That(gece.CoinPrice, Is.EqualTo(3500));
            Assert.That(gece.Decor, Is.EqualTo("night"));
        }

        [Test]
        public void Klasik_HasNoNightSky() =>
            Assert.That(ThemeParser.Parse(ThemeJson("klasik")).Decor, Is.Not.EqualTo("night"));

        [Test]
        public void CoinTheme_BuyWithCoins()
        {
            var d = new SaveData { Coins = 3500 };
            Assert.That(Shipped().BuyWithCoins(d, "gece"), Is.True);
            Assert.That(d.Coins, Is.EqualTo(0));
            Assert.That(d.Themes.Owned, Does.Contain("gece"));
        }

        [Test]
        public void Parse_MissingRole_Throws()
        {
            string json = ThemeJson("klasik").Replace("\"tileCorrect\"", "\"tileCorrectX\"");
            var ex = Assert.Throws<ThemeFormatException>(() => ThemeParser.Parse(json));
            Assert.That(ex.Message, Does.Contain("tileCorrect"));
        }

        [Test]
        public void Parse_InvalidColor_Throws()
        {
            string json = System.Text.RegularExpressions.Regex.Replace(ThemeJson("klasik"), @"""accent""\s*:\s*""#[0-9A-Fa-f]+""", "\"accent\": \"blue\"");
            Assert.Throws<ThemeFormatException>(() => ThemeParser.Parse(json));
        }

        [Test]
        public void Parse_Garbage_Throws()
        {
            Assert.Throws<ThemeFormatException>(() => ThemeParser.Parse("{ nope"));
            Assert.Throws<ThemeFormatException>(() => ThemeParser.Parse("{\"colors\":{}}"));
        }

        [Test]
        public void Catalog_UnknownId_FallsBackToKlasik() =>
            Assert.That(Shipped().Get("yok-boyle-tema").Id, Is.EqualTo("klasik"));

        [Test]
        public void Catalog_OrderIsFreeChapterCoinsPremium() =>
            Assert.That(Shipped().All.Select(t => t.Id), Is.EqualTo(new[] { "klasik", "orman", "gece", "neon" }));

        [Test]
        public void BuyWithCoins_DeductsAndOwns()
        {
            var cat = Shipped();
            var d = new SaveData { Coins = 12000 };
            Assert.That(cat.CanBuyWithCoins(d, "neon"), Is.True);
            Assert.That(cat.BuyWithCoins(d, "neon"), Is.True);
            Assert.That(d.Coins, Is.EqualTo(0));
            Assert.That(d.Themes.Owned, Does.Contain("neon"));
            Assert.That(cat.BuyWithCoins(d, "neon"), Is.False);
        }

        [Test]
        public void BuyWithCoins_NotEnough_ReturnsFalse()
        {
            var d = new SaveData { Coins = 11999 };
            Assert.That(Shipped().BuyWithCoins(d, "neon"), Is.False);
            Assert.That(d.Coins, Is.EqualTo(11999));
        }

        [Test]
        public void ChapterTheme_CannotBeBought()
        {
            var d = new SaveData { Coins = 100000 };
            Assert.That(Shipped().CanBuyWithCoins(d, "orman"), Is.False);
        }

        [Test]
        public void Select_OnlyOwned()
        {
            var cat = Shipped();
            var d = new SaveData();
            Assert.That(cat.Select(d, "neon"), Is.False);
            Assert.That(cat.Selected(d).Id, Is.EqualTo("klasik"));
            d.Themes.Owned.Add("orman");
            Assert.That(cat.Select(d, "orman"), Is.True);
            Assert.That(cat.Selected(d).Id, Is.EqualTo("orman"));
        }

        [Test]
        public void SelectedTheme_NotOwned_ResolvesToKlasik()
        {
            var d = new SaveData();
            d.Themes.Selected = "neon";
            Assert.That(Shipped().Selected(d).Id, Is.EqualTo("klasik"));
        }
    }
}
