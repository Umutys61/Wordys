using System;
using System.Globalization;
using System.Linq;
using System.Text;
using Wordys.Core;

namespace Wordys.EconomySim
{
    internal static class Program
    {
        private static readonly Profile[] Profiles =
        {
            new Profile("Hafif", LevelAttempts: 3, DailyInterval: 2, ArchivesPerDay: 0,
                RewardedAds: 0, HintChance: 0.05, ShieldStock: 0),
            new Profile("Orta", LevelAttempts: 8, DailyInterval: 1, ArchivesPerDay: 0,
                RewardedAds: 2, HintChance: 0.20, ShieldStock: 1),
            new Profile("Ağır", LevelAttempts: 20, DailyInterval: 1, ArchivesPerDay: 2,
                RewardedAds: 5, HintChance: 0.35, ShieldStock: 2)
        };

        private static readonly Scenario[] Scenarios =
        {
            new Scenario("A · Mevcut değerler", ThemePricePercent: 100, QuestRewardPercent: 100),
            new Scenario("B · Tema fiyatları ×1,5", ThemePricePercent: 150, QuestRewardPercent: 100),
            new Scenario("C · Görev ödülleri −%25", ThemePricePercent: 100, QuestRewardPercent: 75)
        };

        public static int Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

            if (!TryReadOptions(args, out int days, out int seed))
            {
                Console.Error.WriteLine("Kullanım: dotnet run --project Tests~/Wordys.EconomySim -- --days 30 --seed 1");
                return 2;
            }

            var inputs = new SimulationInputs();
            Console.WriteLine($"Wordys ekonomi simülasyonu | {days} gün | tohum {seed} | başlangıç {EconomySimulation.Start:yyyy-MM-dd}");
            var results = Scenarios.Select(scenario => Profiles
                .Select(profile => new EconomySimulation(profile, inputs, seed, scenario).Run(days)).ToArray()).ToArray();
            var baseline = Profiles.Select(profile => new EconomySimulation(profile, inputs, seed,
                Scenarios[0] with { NewAchievements = false }).Run(days)).ToArray();
            foreach (var result in results[0])
                Print(result, inputs);

            Console.WriteLine();
            Console.WriteLine("| Seçenek | Profil | İlk altın teması | Üçüncü altın teması |");
            Console.WriteLine("| --- | --- | ---: | ---: |");
            for (int index = 0; index < Scenarios.Length; index++)
                foreach (var result in results[index])
                {
                    var purchaseDays = result.ThemeDays.Values.OrderBy(day => day).ToArray();
                    string first = purchaseDays.Length > 0 ? purchaseDays[0].ToString() : "—";
                    string third = purchaseDays.Length > 2 ? purchaseDays[2].ToString() : "—";
                    Console.WriteLine($"| {Scenarios[index].Name} | {result.Profile.Name} | {first} | {third} |");
                }

            Console.WriteLine();
            Console.WriteLine("| Profil | Yeni başarım altını | Toplam gelir önce | Toplam gelir sonra | İlk tema önce | İlk tema sonra | Üçüncü tema önce | Üçüncü tema sonra |");
            Console.WriteLine("| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |");
            for (int index = 0; index < baseline.Length; index++)
            {
                var before = baseline[index];
                var after = results[0][index];
                Console.WriteLine($"| {after.Profile.Name} | {after.NewAchievementCoins} | "
                    + $"{before.Days.Sum(day => day.Earned)} | {after.Days.Sum(day => day.Earned)} | "
                    + $"{ThemeDay(before, 1)} | {ThemeDay(after, 1)} | {ThemeDay(before, 3)} | {ThemeDay(after, 3)} |");
            }

            return 0;
        }

        private static string ThemeDay(SimulationResult result, int purchase) => result.ThemeDays.Count < purchase
            ? "—" : result.ThemeDays.Values.OrderBy(day => day).ElementAt(purchase - 1).ToString(CultureInfo.InvariantCulture);

        private static bool TryReadOptions(string[] args, out int days, out int seed)
        {
            days = 30;
            seed = 1;
            for (int i = 0; i < args.Length; i += 2)
            {
                if (i + 1 >= args.Length || !int.TryParse(args[i + 1], out int value))
                    return false;
                switch (args[i])
                {
                    case "--days": days = value; break;
                    case "--seed": seed = value; break;
                    default: return false;
                }
            }

            return days > 0 && days <= (DateTime.MaxValue.Date - EconomySimulation.Start).Days + 1;
        }

        private static void Print(SimulationResult result, SimulationInputs inputs)
        {
            Console.WriteLine();
            Console.WriteLine($"## {result.Profile.Name}");
            Console.WriteLine();
            Console.WriteLine("| Gün | Kazanılan | Harcanan | Bakiye | Ulaşılan seviye | Alınan / açılan temalar |");
            Console.WriteLine("| ---: | ---: | ---: | ---: | ---: | --- |");
            foreach (var day in result.Days)
            {
                string themes = day.Themes.Length == 0 ? "—" : string.Join(", ",
                    day.Themes.Select(id => inputs.Themes.Get(id).Name(GameLanguage.Turkish)));
                Console.WriteLine($"| {day.Number} | {day.Earned} | {day.Spent} | {day.Balance} | {day.Level} | {themes} |");
            }

            Console.WriteLine();
            Console.WriteLine("| Altın hareketi | Etiket | Toplam |");
            Console.WriteLine("| --- | --- | ---: |");
            long totalEarned = result.Days.Sum(day => day.Earned);
            foreach (var entry in result.Movements.OrderBy(item => item.Key.Direction).ThenBy(item => item.Key.Tag, StringComparer.Ordinal))
                Console.WriteLine($"| {entry.Key.Direction} | {entry.Key.Tag} | {entry.Value} |");
            foreach (string tag in new[] { "quest", "quest_chest" })
                if (!result.Movements.ContainsKey(("Gelir", tag)))
                    Console.WriteLine($"| Gelir | {tag} | 0 |");
            Console.WriteLine($"| Gelir | Toplam | {totalEarned} |");

            Console.WriteLine();
            Console.WriteLine("| İlk koşu günü (tarih) | Oynanan gün | Tamamlanan görev | Sandık |");
            Console.WriteLine("| --- | ---: | ---: | --- |");
            foreach (var week in result.Weeks)
            {
                string chest = week.Doubled ? "2×" : week.Chest ? "1×" : "—";
                Console.WriteLine($"| {week.FirstDay:yyyy-MM-dd} | {week.Days} | {week.Quests} | {chest} |");
            }
            int opened = result.Weeks.Count(week => week.Chest);
            Console.WriteLine($"Sandık açılan hafta: {opened}/{result.Weeks.Count} ({(double)opened / result.Weeks.Count:P1}).");

            Console.WriteLine();
            Console.WriteLine($"Yolculuk galibiyeti {result.LevelWins}/{result.LevelAttempts}, "
                + $"zor seviye denemesi {result.HardAttempts}, kazanılan turlarda ortalama {result.AverageWinGuesses:F2} tahmin.");
            Console.WriteLine($"Günün Kelimesi {result.DailyWins}/{result.DailyAttempts}, "
                + $"arşiv {result.ArchiveVisits} açılış ve {result.ArchiveRounds} yeni tur.");
            Console.WriteLine($"Ödüllü reklam {result.AdsWatched}, ipucu {result.HintsUsed}, kalan Seri Kalkanı {result.ShieldsLeft}.");
            Console.WriteLine();
            Console.WriteLine("| Altın teması | Fiyat | Satın alma günü |");
            Console.WriteLine("| --- | ---: | ---: |");
            foreach (var theme in inputs.CoinThemes)
            {
                string day = result.ThemeDays.TryGetValue(theme.Id, out int number)
                    ? number.ToString(CultureInfo.InvariantCulture)
                    : "Alınmadı";
                Console.WriteLine($"| {theme.Name(GameLanguage.Turkish)} | {theme.CoinPrice} | {day} |");
            }
        }
    }
}
