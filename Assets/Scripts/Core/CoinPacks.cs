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
    /// A product id always pays the amount it was sold with: a new amount gets a new id, never an old id.
    /// </summary>
    public static class CoinPacks
    {
        /// <summary>The packs on sale in the shop.</summary>
        public static readonly IReadOnlyList<CoinPack> All = new[]
        {
            new CoinPack { ProductId = "coins_400", Coins = 400 },
            new CoinPack { ProductId = "coins_1200", Coins = 1200, Ribbon = "pack_popular" },
            new CoinPack { ProductId = "coins_3500", Coins = 3500, Ribbon = "pack_best" },
        };

        /// <summary>
        /// Sold up to Play version code 5 with these amounts (store titles and shop said 1000 / 3000 / 8000).
        /// No longer shown in the shop, but still registered with the store: an order paid on code 5 can be
        /// delivered after the update (a pending payment, or the app closed before delivery), and it must pay
        /// what was promised when it was bought. Never change these amounts and never remove these ids.
        /// </summary>
        public static readonly IReadOnlyList<CoinPack> Legacy = new[]
        {
            new CoinPack { ProductId = "coins_1000", Coins = 1000 },
            new CoinPack { ProductId = "coins_3000", Coins = 3000 },
            new CoinPack { ProductId = "coins_8000", Coins = 8000 },
        };

        /// <summary>Every pack the store must know: the ones on sale and the legacy ones.</summary>
        public static IEnumerable<CoinPack> Registered => All.Concat(Legacy);

        public static bool IsPack(string productId) => Get(productId) != null;

        public static CoinPack Get(string productId) =>
            All.FirstOrDefault(p => p.ProductId == productId) ?? Legacy.FirstOrDefault(p => p.ProductId == productId);
    }
}
