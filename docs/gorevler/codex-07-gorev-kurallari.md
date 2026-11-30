# Görev 07 · Haftalık görevler: ekran için eksik kurallar

**Kime:** Codex · **Dal:** `codex/gorev-kurallari` · **Ne zaman:** hemen (Sprint 3'ün ilk işi, Claude ekranı buna bağlayacak) ·
**Tahmini süre:** yarım gün · **Gözden geçiren:** Claude

## Bağlam

Görev 02'deki `Assets/Scripts/Core/WeeklyQuests.cs` ana dala alındı (`0bca42d`, 259 test geçiyor). Claude Sprint 3'te
görev ekranını ve oyun akışına bağlamayı yazacak. Bunun için çekirdekte dört şey eksik.

## Yapılacaklar

1. **Kilitli göreve düşmeme.** `long_word` (6+ harf) görevi, 6 harfli kelimeleri henüz açmamış oyuncuya gelmemeli
   (`LevelRules.SixLetterUnlock` = 101; açık uzunluklar `LevelRules.UnlockedLengths(highestLevel)`).
   - `QuestDef`'e `MinLevel` ekle (`long_word` için `LevelRules.SixLetterUnlock`, diğerleri 1).
   - `EnsureWeek(WeeklyQuestState s, DateTime localNow, int highestLevel)` aşırı yüklemesi: o hafta seçilirken yalnızca
     `MinLevel <= highestLevel` olan görevler kullanılır. Eski imza `highestLevel = int.MaxValue` gibi davranabilir.
   - Hafta içinde seviye atlayınca seçili üçlü **değişmez** (yalnızca yeni haftada uygulanır).
   - Daraltılmış havuzda da: aynı hafta + aynı havuz = aynı üçlü, art arda iki hafta aynı üçlü gelmez (testle göster).
   - `Record`, `CanClaim` vb. `EnsureWeek`'i içeriden çağırıyor; oralara da `highestLevel` geçir ya da seçimi yalnızca
     `EnsureWeek`'e bırak. Tercihini dosyanın başındaki yorumda bir cümleyle açıkla.
2. **Turdan olaya çeviri.** Oyun akışı tek bir çağrı yapsın:
   ```csharp
   public enum QuestRoundKind { Journey, Daily, DailyArchive, FreePlay }
   public static void RecordRound(WeeklyQuestState s, DateTime localNow, QuestRoundKind kind, bool won,
                                  QuestContext ctx, int highestLevel);
   ```
   - Kazanılan Yolculuk → `LevelWon`; kazanılan bugünün Günün Kelimesi → `DailySolved`; kazanılan Serbest Oyun → `FreePlayWon`.
   - **Arşiv turu hiçbir göreve sayılmaz** (`DayPlayed` dahil değil; altın da vermiyor).
   - Arşiv dışındaki her biten tur (kazanılsın kaybedilsin) → `DayPlayed` (zaten günde bir sayılıyor).
3. **Ekranın soracakları:**
   - `int ClaimableCount(WeeklyQuestState s, DateTime localNow)` → Ana Sayfa'daki rozet (alınabilir görev + hazır sandık).
   - `TimeSpan TimeLeft(DateTime localNow)` → gelecek pazartesi 00:00'a kalan süre ("2 gün 5 sa kaldı").
   - `QuestDef.Progress` benzeri bir şey gerekmez; `WeeklyQuestEntry.Progress` ve `Target` yeterli.
4. **Testler** (`WeeklyQuestsTests.cs`'e ekle): 100. seviyedeki oyuncuya `long_word` hiç gelmez (ör. 200 hafta boyunca),
   101'deki oyuncuya gelebilir; hafta içinde 101'e çıkınca üçlü değişmez; daraltılmış havuzda art arda haftalar farklı;
   `RecordRound` her tür için doğru görevi artırır, arşiv hiçbir şey artırmaz, kayıp tur yalnızca `DayPlayed` sayar;
   `ClaimableCount` sandığı da sayar; `TimeLeft` pazar 23:59'da 1 dakika, pazartesi 00:00'da 7 gün.

## Dokunulabilecek dosyalar

`Assets/Scripts/Core/WeeklyQuests.cs` · `Tests~/Wordys.Core.Tests/WeeklyQuestsTests.cs`

**Başka hiçbir dosyaya dokunma** (SaveData, GameManager, ekranlar, Localization, EconomyConfig Claude'da).
Bir dosyaya dokunman gerekirse dokunma; dal açıklamasına not düş.

## Kurallar

- Unity'yi açma, batchmode çalıştırma. Doğrulama: `dotnet test Tests~/Wordys.Core.Tests`.
- Çekirdekte `UnityEngine` yok; `DateTime.Now` çağrılmaz (zaman parametreyle gelir).
- `main` dalına commit etme; kendi dalında Türkçe commit mesajlarıyla çalış.

## Kabul ölçütleri

- Tüm testler geçiyor (eskiler dahil), yeni durumlar test edildi.
- Kayıtlı eski bir `WeeklyQuestState` (alanlar aynı) bozulmadan okunuyor; yeni kayıt alanı eklemediysen belirt.

Bitince Umut'a dal adını ve test sayısını yaz.
