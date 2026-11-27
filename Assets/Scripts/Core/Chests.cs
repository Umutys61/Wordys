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

        public static ChestContent ForChapter(int chapter)
        {
            return new ChestContent
            {
                Coins = 100 + (chapter * 37) % 101,
                HintTokens = chapter % 3 == 0 ? 2 : 1,
                ThemeId = chapter == OrmanChapter ? OrmanThemeId : null
            };
        }

        public static ChestContent ForLoginDay7()
        {
            return new ChestContent { Coins = 150, HintTokens = 1 };
        }
    }
}
