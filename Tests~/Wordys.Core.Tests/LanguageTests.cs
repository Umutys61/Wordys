using NUnit.Framework;
using Wordys.Core;

namespace Wordys.Core.Tests
{
    public class LanguageTests
    {
        [TestCase("Turkish", GameLanguage.Turkish)]
        [TestCase("English", GameLanguage.English)]
        [TestCase("German", GameLanguage.English)]
        [TestCase("Unknown", GameLanguage.English)]
        [TestCase("", GameLanguage.English)]
        [TestCase(null, GameLanguage.English)]
        public void FromSystemLanguage(string name, GameLanguage expected) =>
            Assert.That(LanguageInfo.FromSystemLanguage(name), Is.EqualTo(expected));
    }
}
