using System.Collections.Generic;
using System.Linq;

namespace Wordys.Core
{
    /// <summary>All themes the game knows, plus the rules for owning, buying and selecting them (spec §8.3).</summary>
    public class ThemeCatalog
    {
        public const string DefaultId = "klasik";
        /// <summary>Themes everyone has without them being in the save's owned list (the save repair keeps them selected).</summary>
        public static readonly ICollection<string> FreeIds = new HashSet<string> { DefaultId, "klasik_aydinlik" };

        private readonly Dictionary<string, ThemeDefinition> byId = new Dictionary<string, ThemeDefinition>();

        public IReadOnlyList<ThemeDefinition> All { get; }

        public ThemeCatalog(IEnumerable<ThemeDefinition> themes)
        {
            foreach (var t in themes)
                byId[t.Id] = t;

            All = byId.Values
                .OrderBy(t => UnlockOrder(t.UnlockType))
                .ThenBy(t => t.UnlockType == "chapter" ? t.UnlockChapter : t.CoinPrice)
                .ThenBy(t => t.Id)
                .ToList();
        }

        private static int UnlockOrder(string type)
        {
            switch (type)
            {
                case "free": return 0;
                case "chapter": return 1;
                case "coins": return 2;
                case "premium": return 3;
                default: return 4;
            }
        }

        /// <summary>The theme with this id, or the default theme (or any theme) if unknown.</summary>
        public ThemeDefinition Get(string id)
        {
            if (id != null && byId.TryGetValue(id, out var t))
                return t;
            if (byId.TryGetValue(DefaultId, out var fallback))
                return fallback;
            return All.Count > 0 ? All[0] : null;
        }

        /// <summary>The theme sold as this store product, or null.</summary>
        public ThemeDefinition ThemeForProduct(string productId)
        {
            if (string.IsNullOrEmpty(productId))
                return null;
            foreach (var t in All)
                if (t.ProductId == productId)
                    return t;
            return null;
        }

        public bool IsOwned(SaveData d, string id) =>
            id == DefaultId || d.Themes.Owned.Contains(id) || (byId.TryGetValue(id, out var t) && t.UnlockType == "free");

        public bool CanTry(SaveData d, string id) =>
            id != null && byId.TryGetValue(id, out var theme) && theme.UnlockType == "premium" &&
            !IsOwned(d, id) && (!d.Themes.Trials.TryGetValue(id, out var trial) || trial?.Completed != true);

        public bool CanBuyWithCoins(SaveData d, string id)
        {
            if (!byId.TryGetValue(id, out var t) || IsOwned(d, id))
                return false;
            bool sellsForCoins = t.UnlockType == "coins" || (t.UnlockType == "premium" && t.CoinPrice > 0);
            return sellsForCoins && d.Coins >= t.CoinPrice;
        }

        public bool BuyWithCoins(SaveData d, string id)
        {
            if (!CanBuyWithCoins(d, id))
                return false;
            CoinFlow.Spend(d, byId[id].CoinPrice, "theme");
            d.Themes.Owned.Add(id);
            return true;
        }

        public bool Select(SaveData d, string id)
        {
            if (id == null || !byId.ContainsKey(id) || !IsOwned(d, id))
                return false;
            d.Themes.Selected = id;
            return true;
        }

        /// <summary>The theme to show: the saved choice if it exists and is owned, else the default.</summary>
        public ThemeDefinition Selected(SaveData d)
        {
            string id = d.Themes.Selected;
            return id != null && byId.ContainsKey(id) && IsOwned(d, id) ? byId[id] : Get(DefaultId);
        }
    }
}
