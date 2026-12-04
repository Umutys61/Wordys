using System;

namespace Wordys.Core
{
    /// <summary>Hints get dearer within one round: base, double, then four times from the third on.</summary>
    public static class HintPricing
    {
        public static int Cost(int baseCost, int previousUses) => baseCost << Math.Max(0, Math.Min(previousUses, 2));
    }
}
