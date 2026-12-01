using System;
using System.Globalization;

namespace Wordys.Core
{
    public class LoginState
    {
        /// <summary>yyyy-MM-dd of the last claim, or null if never claimed.</summary>
        public string LastClaimDate;
        /// <summary>Calendar day (1..7) claimed last; 0 if never.</summary>
        public int LastClaimedDay;
    }

    public class LoginStatus
    {
        /// <summary>GetStatus: a reward is waiting. Claim: the reward was just granted.</summary>
        public bool CanClaim;
        /// <summary>Calendar day 1..7 that is (or was) claimed today.</summary>
        public int Day;
    }

    /// <summary>
    /// 7-day login calendar (spec §7.2): consecutive days advance, a missed day
    /// restarts at day 1, day 7 is followed by day 1. If the device clock moved
    /// back before the last claim, nothing is granted and nothing resets.
    /// </summary>
    public static class LoginCalendar
    {
        private const string DateFormat = "yyyy-MM-dd";

        public static LoginStatus GetStatus(LoginState s, DateTime today)
        {
            if (!TryParse(s.LastClaimDate, out DateTime last))
                return new LoginStatus { CanClaim = true, Day = 1 };

            int gap = (today.Date - last).Days;

            if (gap <= 0) // already claimed today, or clock moved back
                return new LoginStatus { CanClaim = false, Day = s.LastClaimedDay };

            if (gap == 1)
                return new LoginStatus { CanClaim = true, Day = s.LastClaimedDay % 7 + 1 };

            return new LoginStatus { CanClaim = true, Day = 1 };
        }

        public static LoginStatus Claim(LoginState s, DateTime today)
        {
            var status = GetStatus(s, today);
            if (!status.CanClaim)
                return status;

            if (s is TrackedLoginState tracked) tracked.RecordClaim(TryParse(s.LastClaimDate, out var previous) && (today.Date - previous).Days == 1);
            s.LastClaimDate = today.Date.ToString(DateFormat, CultureInfo.InvariantCulture);
            s.LastClaimedDay = status.Day;
            return status;
        }

        private static bool TryParse(string value, out DateTime date) =>
            DateTime.TryParseExact(value, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
    }
}
