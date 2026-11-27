using System;
using System.Collections.Generic;

namespace Wordys.Core
{
    /// <summary>
    /// "Günün Kelimesi": everyone gets the same word on the same local date.
    /// Day #1 is 2026-12-01.
    /// </summary>
    public static class DailyWord
    {
        public static readonly DateTime Epoch = new DateTime(2026, 12, 1);

        public static int DayNumber(DateTime localDate)
        {
            int days = (localDate.Date - Epoch).Days + 1;
            return Math.Max(1, days);
        }

        public static string WordFor(int dayNumber, IReadOnlyList<string> dailyList)
        {
            return dailyList[(dayNumber - 1) % dailyList.Count];
        }
    }
}
