using NUnit.Framework;
using Wordys.Core;

namespace Wordys.Core.Tests
{
    public class EconomyRemoteTests
    {
        [TearDown]
        public void Reset() => EconomyConfig.ApplyRemote(null);

        [Test]
        public void ApplyRemote_OverridesNumbersAndArrays()
        {
            Assert.That(EconomyConfig.ApplyRemote("{\"WinBase\":12,\"LoginRewards\":[1,2,3,4,5,6],\"StarterPackTheme\":\"neon\"}"), Is.True);
            var c = EconomyConfig.Default;
            Assert.That(c.WinBase, Is.EqualTo(12));
            Assert.That(c.LoginRewards, Is.EqualTo(new[] { 1, 2, 3, 4, 5, 6 }));
            Assert.That(c.StarterPackTheme, Is.EqualTo("neon"));
            Assert.That(c.DailyWordWin, Is.EqualTo(new EconomyConfig().DailyWordWin));
        }

        [Test]
        public void Default_ReturnsFreshCopies()
        {
            EconomyConfig.ApplyRemote("{\"WinBase\":12}");
            EconomyConfig.Default.WinBase = 99;
            Assert.That(EconomyConfig.Default.WinBase, Is.EqualTo(12));
        }

        [TestCase("{\"Nope\":1}")]
        [TestCase("{\"WinBase\":-5}")]
        [TestCase("{\"WinBase\":\"many\"}")]
        [TestCase("{\"WinBase\":1.5}")]
        [TestCase("{\"LoginRewards\":[]}")]
        [TestCase("[1,2]")]
        [TestCase("not json")]
        public void ApplyRemote_BadText_IsRejectedAndKeepsPreviousValues(string bad)
        {
            EconomyConfig.ApplyRemote("{\"WinBase\":12}");
            Assert.That(EconomyConfig.ApplyRemote(bad), Is.False);
            Assert.That(EconomyConfig.Default.WinBase, Is.EqualTo(12));
        }

        [Test]
        public void ApplyRemote_Empty_ClearsOverrides()
        {
            EconomyConfig.ApplyRemote("{\"WinBase\":12}");
            Assert.That(EconomyConfig.ApplyRemote(""), Is.True);
            Assert.That(EconomyConfig.Default.WinBase, Is.EqualTo(new EconomyConfig().WinBase));
        }
    }
}
