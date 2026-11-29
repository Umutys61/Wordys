namespace Wordys.Core
{
    public class ChestContent
    {
        public int Coins;
        public int HintTokens;
        /// <summary>Theme unlocked by this chest, or null.</summary>
        public string ThemeId;
    }

    /// <summary>Chest contents (spec §7.2). Deterministic so a chest never changes on reload.</summary>
    public static class Chests
    {
        public const string OrmanThemeId = "orman";
        public const int OrmanChapter = 4;
        public const string OkyanusThemeId = "okyanus";
        public const int OkyanusChapter = 8;

        /// <summary>Themes won from chapter chests (must match the themes' "unlock": { "type": "chapter" }).</summary>
        public static readonly System.Collections.Generic.IReadOnlyDictionary<int, string> ChapterThemes =
            new System.Collections.Generic.Dictionary<int, string> { { OrmanChapter, OrmanThemeId }, { OkyanusChapter, OkyanusThemeId } };

        public static ChestContent ForChapter(int chapter)
        {
            return new ChestContent
            {
                Coins = 100 + (chapter * 37) % 101,
                HintTokens = chapter % 3 == 0 ? 2 : 1,
                ThemeId = ChapterThemes.TryGetValue(chapter, out var theme) ? theme : null
            };
        }

        public static ChestContent ForLoginDay7()
        {
            return new ChestContent { Coins = 150, HintTokens = 1 };
        }

        /// <summary>
        /// The extra half of a doubled chest (rewarded ad after opening): the same coins and hint tokens
        /// once more; a theme is never given twice.
        /// </summary>
        public static ChestContent Bonus(ChestContent chest) =>
            new ChestContent { Coins = chest.Coins, HintTokens = chest.HintTokens, ThemeId = null };
    }
}
