using System;

namespace Wordys.Core
{
    /// <summary>
    /// The one way coins enter or leave the save, so every movement can be measured (analytics listens
    /// to Moved) and the economy can be tuned with real numbers. Sources and sinks are short ids:
    /// level_win, daily_win, free_play_win, login, chest, chest_double, achievement, ad_double, coin_pack,
    /// starter_pack, quest, length_unlock · hint_reveal, hint_eliminate, extra_guess, theme, streak_shield, archive_day.
    /// </summary>
    public static class CoinFlow
    {
        /// <summary>Raised after every change: the signed amount (+ earned, − spent) and its source or sink.</summary>
        public static event Action<int, string> Moved;

        public static void Earn(SaveData d, int amount, string source)
        {
            if (d == null || amount <= 0)
                return;
            d.Coins += amount;
            Moved?.Invoke(amount, source);
        }

        /// <summary>False (and nothing spent) when the amount is negative or not affordable.</summary>
        public static bool Spend(SaveData d, int amount, string sink)
        {
            if (d == null || amount < 0 || d.Coins < amount)
                return false;
            d.Coins -= amount;
            if (amount > 0)
                Moved?.Invoke(-amount, sink);
            return true;
        }
    }
}
