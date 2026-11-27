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
            // Days before the epoch get 0 or negative numbers so each date stays distinct (testing before launch).
            return (localDate.Date - Epoch).Days + 1;
        }

        public static string WordFor(int dayNumber, IReadOnlyList<string> dailyList)
        {
            int n = dailyList.Count;
            return dailyList[((dayNumber - 1) % n + n) % n];
        }
    }
}
