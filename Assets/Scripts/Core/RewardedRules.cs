namespace Wordys.Core
{
    /// <summary>Per result screen: which rewarded-ad bonuses were already taken.</summary>
    public class RoundRewardState
    {
        public bool DoubleCoinsClaimed;
    }

    /// <summary>Rewarded-ad bonuses on the result screen (spec §7.4).</summary>
    public static class RewardedRules
    {
        public static bool CanDoubleCoins(int coinsEarned, bool alreadyPlayed, RoundRewardState s) =>
            coinsEarned > 0 && !alreadyPlayed && !s.DoubleCoinsClaimed;

        /// <summary>Adds the round's coins once more. Returns the coins added (0 the second time).</summary>
        public static int ClaimDoubleCoins(SaveData d, int coinsEarned, RoundRewardState s)
        {
            if (!CanDoubleCoins(coinsEarned, false, s))
                return 0;
            s.DoubleCoinsClaimed = true;
            CoinFlow.Earn(d, coinsEarned, "ad_double");
            return coinsEarned;
        }
    }
}
