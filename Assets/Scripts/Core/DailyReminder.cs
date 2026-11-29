using System;
using System.Collections.Generic;

namespace Wordys.Core
{
    public struct Reminder
    {
        public DateTime FireTime;
        public string Title;
        public string Text;
    }

    /// <summary>
    /// Local "today's word is ready" reminders. Planned again every time the app goes to the
    /// background: at most three evenings ahead, none today once the daily word is played, and
    /// nothing more after three quiet days, so an absent player is not nagged.
    /// </summary>
    public static class DailyReminder
    {
        public const int Hour = 19;
        public const int MaxReminders = 3;

        /// <param name="streak">Current daily streak (0 if broken).</param>
        public static List<Reminder> Plan(DateTime now, bool playedToday, int streak, GameLanguage lang)
        {
            bool tr = lang == GameLanguage.Turkish;
            var list = new List<Reminder>();
            for (int day = 0; list.Count < MaxReminders && day <= MaxReminders; day++)
            {
                if (day == 0 && playedToday)
                    continue;
                var fire = now.Date.AddDays(day).AddHours(Hour);
                if (fire <= now)
                    continue;

                // The streak still stands at today's reminder (not played yet), and at tomorrow's if
                // today's word is done; any later evening means it has already been lost.
                int alive = day == 0 || (day == 1 && playedToday) ? streak : 0;
                list.Add(Make(fire, alive, list.Count == 0, tr));
            }
            return list;
        }

        private static Reminder Make(DateTime fire, int streak, bool first, bool tr)
        {
            if (streak >= 2)
                return new Reminder
                {
                    FireTime = fire,
                    Title = tr ? $"🔥 {streak} günlük serin var" : $"🔥 {streak}-day streak",
                    Text = tr ? "Serini kaybetme! Günün Kelimesi seni bekliyor." : "Keep it going! Today's word is waiting."
                };
            if (first)
                return new Reminder
                {
                    FireTime = fire,
                    Title = tr ? "Günün Kelimesi hazır" : "Today's word is ready",
                    Text = tr ? "Kaç denemede bulacaksın?" : "How many guesses will you need?"
                };
            return new Reminder
            {
                FireTime = fire,
                Title = tr ? "Wordys seni özledi" : "Wordys misses you",
                Text = tr ? "Yeni bir kelime ve ödüller seni bekliyor." : "A new word and rewards are waiting for you."
            };
        }
    }
}
