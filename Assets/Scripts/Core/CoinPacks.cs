using System.Collections.Generic;
using System.Linq;

namespace Wordys.Core
{
    public class CoinPack
    {
        public string ProductId;
        public int Coins;
        /// <summary>Label key for a ribbon ("most popular", "best value"), or null.</summary>
        public string Ribbon;
    }

    /// <summary>
    /// Coins for real money (consumable store products). Unlike themes and Remove Ads they are not
    /// restored on a new device: each purchase adds its coins exactly once, then the store consumes it.
    /// </summary>
    public static class CoinPacks
    {
        public static readonly IReadOnlyList<CoinPack> All = new[]
        {
            new CoinPack { ProductId = "coins_1000", Coins = 1000 },
            new CoinPack { ProductId = "coins_3000", Coins = 3000, Ribbon = "pack_popular" },
            new CoinPack { ProductId = "coins_8000", Coins = 8000, Ribbon = "pack_best" },
        };

        public static bool IsPack(string productId) => Get(productId) != null;

        public static CoinPack Get(string productId) => All.FirstOrDefault(p => p.ProductId == productId);
    }
}
