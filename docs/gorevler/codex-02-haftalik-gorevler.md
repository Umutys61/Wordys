# Görev 02 · Haftalık görevler · çekirdek mantık

**Kime:** Codex · **Dal:** `codex/haftalik-gorevler` · **Ne zaman:** Görev 01 Claude tarafından alındıktan sonra ·
**Tahmini süre:** yarım gün · **Gözden geçiren:** Claude

## Bağlam

Wordys'te her hafta yenilenen 3 görev olacak (örn. "3 zor seviye geç"). Bu kartta **yalnızca oyun motorundan bağımsız
çekirdek mantık ve testleri** yazılır. Ekran, oyun akışına bağlama, ödül animasyonu, bildirimler Claude'da.

Çekirdek kod `Assets/Scripts/Core` altında, `Wordys.Core` ad alanında, **UnityEngine kullanmadan** yazılır
(örnek: `Achievements.cs`, `DailyProgress.cs`, `LoginCalendar.cs`). Kayıt tek dosya: `SaveData.cs` (`SaveData.Repair()` eski /
bozuk kayıtlarda boş alanları doldurur). Testler: `Tests~/Wordys.Core.Tests` (NUnit, `dotnet test` ile çalışır).

## İstenen davranış

- Hafta **pazartesi 00:00** (oyuncunun yerel saati) başlar. Hafta numarası tarihten hesaplanır (yıl dönümünde de doğru).
- Her hafta havuzdan **3 farklı görev** seçilir. Seçim hafta numarasına göre **belirlenimci** olsun (aynı hafta = aynı görevler,
  uygulama yeniden açılınca değişmez). Art arda iki hafta aynı üçlü gelmesin.
- Havuz (en az 8 görev; sayılar öneri):

  | Kimlik | Metin (TR / EN) | Hedef | Ödül |
  |---|---|---|---|
  | `win_levels` | 15 seviye geç / Clear 15 levels | 15 | 150 |
  | `win_hard` | 3 zor seviye geç / Clear 3 hard levels | 3 | 200 |
  | `daily_solve` | 5 Günün Kelimesi çöz / Solve 5 Daily Words | 5 | 200 |
  | `no_hint` | İpucusuz 8 seviye geç / Clear 8 levels without hints | 8 | 200 |
  | `fast_win` | 3 kelimeyi 3 tahminde bul / Solve 3 words in 3 guesses | 3 | 150 |
  | `free_play` | Serbest Oyun'da 5 kelime bul / Find 5 words in Free Play | 5 | 150 |
  | `long_word` | 6+ harfli 5 kelime bul / Find 5 words of 6+ letters | 5 | 200 |
  | `streak_days` | 4 gün oyna / Play on 4 days | 4 | 150 |

- Üç görev de alındığında **hafta sandığı** açılır (ödülü ayrıca: 300 altın + 1 ipucu jetonu).
- Görev ilerlemesi oyun olaylarıyla artar. Önerilen olay tipi:

  ```csharp
  public enum QuestEvent { LevelWon, DailySolved, FreePlayWon, DayPlayed }
  public struct QuestContext { public bool Hard; public bool UsedHint; public int Guesses; public int WordLength; }
  ```
  `DayPlayed` aynı gün içinde yalnızca bir kez sayılır.
- Hedefe ulaşan görev "alınabilir" olur; `Claim` ödülü döndürür ve görevi "alındı" yapar (iki kez alınamaz).
- Hafta değişince ilerleme sıfırlanır; alınmamış ödüller kaybolur (UI bunu önceden söyleyecek).
- Metinler çekirdekte **anahtar** olarak tutulur (`quest_win_levels` gibi); asıl metinleri Claude `Localization.cs`'e ekler.
  Tabloda verilen TR/EN metinleri dosyanın başına yorum olarak koy.

## Önerilen dosyalar ve API (değiştirilebilir, gerekçesini yaz)

- **Yeni:** `Assets/Scripts/Core/WeeklyQuests.cs` (+ `.meta` Unity tarafından oluşur, sen oluşturma)
  - `QuestDef` (Id, TextKey, Target, Reward), `WeeklyQuests.Pool`
  - `static int WeekNumber(DateTime localDate)`
  - `static void EnsureWeek(WeeklyQuestState s, DateTime localNow)` → hafta değiştiyse yeni üçlü
  - `static void Record(WeeklyQuestState s, DateTime localNow, QuestEvent e, QuestContext ctx)`
  - `static bool CanClaim(...)`, `static int Claim(...)`, `static bool WeekChestReady(...)`, `static int ClaimWeekChest(...)`
- **Yeni:** `WeeklyQuestState` sınıfı (aynı dosyada olabilir): hafta numarası, 3 görev kimliği, ilerlemeler, alınanlar,
  son sayılan gün, sandık alındı mı.
- **`SaveData.cs`:** yalnızca `public WeeklyQuestState Quests = new WeeklyQuestState();` alanı ve `Repair()` içinde boşsa
  yeniden oluşturma. `CurrentVersion` **değiştirme** (yeni alan eski kayıtlarda Repair ile dolar).
- **Yeni:** `Tests~/Wordys.Core.Tests/WeeklyQuestsTests.cs`: hafta sınırı (pazar 23:59 → pazartesi 00:00), yıl dönümü,
  belirlenimci seçim, art arda haftalar farklı, ilerleme, hedefte durma, iki kez alınamama, hafta sandığı, hafta değişince sıfırlanma,
  `DayPlayed` günde bir, eski kayıt (alan yok) Repair sonrası çalışıyor.

## Dokunulabilecek dosyalar

`Assets/Scripts/Core/WeeklyQuests.cs` (yeni) · `Assets/Scripts/Core/SaveData.cs` (yalnızca yukarıdaki iki değişiklik) ·
`Tests~/Wordys.Core.Tests/WeeklyQuestsTests.cs` (yeni)

**Başka hiçbir dosyaya dokunma** (GameManager, ekranlar, Localization Claude'da).

## Kurallar

- Unity'yi açma, batchmode çalıştırma. Doğrulama `dotnet test Tests~/Wordys.Core.Tests`.
- `main` dalına commit etme; `codex/haftalik-gorevler` dalında Türkçe commit mesajlarıyla çalış.

## Kabul ölçütleri

- Tüm testler geçiyor (eskiler dahil), yeni testler yukarıdaki durumları kapsıyor.
- Çekirdekte `UnityEngine` yok; `DateTime.Now` doğrudan çağrılmıyor (zaman parametreyle geliyor).

Bitince Umut'a dal adını ve test sayısını yaz.
