# Görev 14 · Başarımlar

Dal `codex/basarimlar`. Çekirdeğe 29 yeni başarım eklendi ve toplam 50 oldu. Önceki 21 tanımın kimlik, hedef ve ödülleri korundu. Kayıt sürümü 2.

## Yeni başarımlar

| Kimlik | Ad (TR / EN) | Hedef | Altın | Gizli |
| --- | --- | ---: | ---: | --- |
| `words_1000` | Kelime Avcısı IV / Word Hunter IV | 1000 | 800 | Hayır |
| `solve_one_3` | Keskin Nişancı / Sharpshooter | 3 | 300 | Hayır |
| `clutch_1` | Kıl Payı / Close Call | 1 | 50 | Hayır |
| `clutch_10` | Son Saniye Ustası / Clutch Master | 10 | 150 | Hayır |
| `sharp_streak_10` | İstikrar / Consistency | 10 | 300 | Hayır |
| `no_yellow` | Dosdoğru / Straight Shot | 1 | 60 | Hayır |
| `no_hint_50` | İpucusuz II / No Help Needed II | 50 | 250 | Hayır |
| `all_lengths` | Her Boydan / Every Size | 4 | 300 | Hayır |
| `long_25` | Uzun Soluklu / Long Haul | 25 | 250 | Hayır |
| `streak_50` | Efsane Seri / Legendary Streak | 50 | 800 | Hayır |
| `hard_25` | Zorluk Avcısı II / Challenge Seeker II | 25 | 400 | Hayır |
| `hard_50` | Zorluk Avcısı III / Challenge Seeker III | 50 | 800 | Hayır |
| `chapter_20` | Gezgin / Globetrotter | 20 | 1000 | Hayır |
| `daily_30` | Takvim / Calendar | 30 | 200 | Hayır |
| `daily_streak_100` | Yüz Gün / Hundred Days | 100 | 1500 | Hayır |
| `login_7` | Her Gün Buradayım I / Here Every Day I | 7 | 100 | Hayır |
| `login_30` | Her Gün Buradayım II / Here Every Day II | 30 | 300 | Hayır |
| `weekly_all_1` | Haftanın Yıldızı I / Star of the Week I | 1 | 100 | Hayır |
| `weekly_all_4` | Haftanın Yıldızı II / Star of the Week II | 4 | 400 | Hayır |
| `chests_10` | Sandık Avcısı / Chest Hunter | 10 | 200 | Hayır |
| `themes_5` | Koleksiyoncu II / Collector II | 5 | 200 | Hayır |
| `themes_10` | Koleksiyoncu III / Collector III | 10 | 450 | Hayır |
| `vocab_100` | Sözlük Kurdu I / Word Buff I | 100 | 200 | Hayır |
| `vocab_500` | Sözlük Kurdu II / Word Buff II | 500 | 500 | Hayır |
| `free_25` | Serbest Ruh / Free Spirit | 25 | 200 | Hayır |
| `bilingual` | İki Dilli / Bilingual | 1 | 150 | Hayır |
| `night_owl` | Gece Kuşu / Night Owl | 1 | 50 | Evet |
| `early_bird` | Erkenci / Early Bird | 1 | 50 | Evet |
| `lucky_hard` | Şanslı Gün / Lucky Day | 1 | 150 | Evet |

## Tur sonu bağlantısı

`GameManager.EndRound` içinde, mod istatistikleri ve sözlük işlendiğinde, kayıt diske yazılmadan önce her yeni kazanç veya kayıp için bir kez çağrılır. Bu noktada `result.MaxGuesses` satın alınan veya reklamla alınan ek hakkı içerir.

```csharp
// GameManager.EndRound(RoundResult result), System.Linq ile.
Achievements.RecordRound(Data, new AchievementRound
{
    Won = result.Won,
    Mode = archiveRound != null ? AchievementMode.DailyArchive
        : Mode == PlayMode.Daily ? AchievementMode.Daily
        : Mode == PlayMode.FreePlay ? AchievementMode.FreePlay
        : AchievementMode.Journey,
    Language = result.Language,
    WordLength = result.Word.Length,
    GuessesUsed = result.GuessesUsed,
    MaxGuesses = result.MaxGuesses,
    IsHard = Mode == PlayMode.Journey && CurrentLevel != null && CurrentLevel.IsHard,
    UsedHint = roundHints != null && roundHints.Used,
    SawYellow = gridManager.RowStates.Any(row => row != null && row.Contains(LetterState.WrongPlace)),
    LocalTime = DateTime.Now
});
```

Bağlantı sırasında `OnWin` içindeki eski `RecordWin` çağrısı kaldırılır. Kayıtlı bir günlük sonuç tekrar gösterildiğinde mevcut `ShowStoredDailyResult` akışı kullanılır. Arşiv turları yeni tur koşullarına katılır. Önceki beş galibiyet sayacı arşiv hariç istatistikleri sürdürür. Gizli tanımlarda `AchievementDef.Hidden` işaretlidir. Oyun akışı ve ekran bağlantısı Claude’un görevindedir.

## Kayıt ve sayaçlar

- Dört uzunluk ve iki dillilik Sözlüğüm’den okunur. Uzunluk ilerlemesi ayrıca Serbest Oyun’un uzunluk başına kaydettiği tarihsel galibiyetleri kullanır. Sözlük sayısı, dillerin ayrı tuttuğu tekil kelimelerin toplamıdır.
- Uzun galibiyetlerde Serbest Oyun’un 6+ harfli kayıtlarına diğer modlardaki yeni 6+ harfli galibiyetler eklenir. İlerleme, Sözlüğüm’de bilinen farklı 6+ harfli kelime sayısının altına düşmez. Eski turların tekrarları ve mod bilgisi tam kaydedilmediği için bu tarihsel değer bir alt sınırdır.
- Sandık Avcısı için bölüm sandıkları iki dilin tamamladığı bölümlerden, hafta sandıkları başarılı açılışlardan gelir. Mevcut haftada açık olduğu kayıttan bilinen sandık migrasyonda bir kez sayılır. Giriş sandıkları ve reklamla ikiye katlanan içerikler bu toplama girmez.
- Giriş serisi, takvim ödülünün alındığı art arda yerel günleri sayar. Eski kayıtta bilinen son takvim adımı mevcut serinin alt sınırı olarak alınır. Aynı gün ikinci talep ve geriye alınan cihaz saati seriyi ilerletmez. Kesinti güncel seriyi sıfırlar ve bir sonraki talep yeni seriyi 1’den başlatır.
- İstikrar bütün modlardaki en iyi üç tahminde çözme serisini saklar. Bir kayıp veya dört ve üzeri tahmin güncel seriyi sıfırlar.

## 30 günlük ekonomi ölçümü

```powershell
dotnet run --project 'Tests~/Wordys.EconomySim' -- --days 30 --seed 1
```

Mevcut fiyat ve haftalık görev ödülleriyle, her profil önce 21 eski başarımın ödüllerini alarak, sonra 50 başarımın ödüllerini alarak koşturuldu. Tema günleri altınla satın alımları gösterir.

| Profil | Yeni başarım altını | Önceki toplam gelir | Yeni toplam gelir | İlk tema önce → sonra | Üçüncü tema önce → sonra |
| --- | ---: | ---: | ---: | ---: | ---: |
| Hafif | 1.460 | 8.740 | 10.200 | 3 → 3 | 16 → 15 |
| Orta | 2.460 | 18.203 | 20.663 | 2 → 2 | 9 → 7 |
| Ağır | 5.610 | 33.786 | 39.396 | 1 → 1 | 6 → 6 |

Önerideki ödüllerle tohum 1’de ek gelir sırasıyla 2.175, 3.275 ve 6.575 altındı. Tohum 3’te hafif profilin geliri yaklaşık %30 artıyordu. Erken ustalık ödülleri, ilk hafta sandığı, 30 günlük giriş ve tema koleksiyonunun birikimli etkisini azaltmak için on ödül indirildi. Tüm hedefler korundu. Son değerlerle 1, 2, 3, 4, 5 ve 42 tohumlarında ilk tema en fazla bir gün, üçüncü tema en fazla beş gün öne geldi. Üçüncü temadaki en büyük fark hafif profildeydi (tohum 5, 19 → 14).

Simülasyon her gün mevcut ödülleri toplar. Oyun profilleri Türkçe Yolculuk, Günün Kelimesi ve profil izin verdiğinde günlük arşiv oynar. Yerel saatler eşit olasılıkla seçilir. Model, yanlış tahmin başına %65 sarı olasılığı varsayar. İki dilli ve Serbest Oyun ödülleri bu profillerde kazanılmaz.

## Dosyalar

| Dosya | Değişiklik |
| --- | --- |
| `Assets/Scripts/Core/Achievements.cs` | Yeni tanımlar, tur bağlamı ve ilerleme hesapları |
| `Assets/Scripts/Core/SaveData.cs` | Giriş serisi durumu ve eski kayıtların okunması |
| `Assets/Scripts/Core/LoginCalendar.cs` | Başarılı giriş ödülünde koşullu seri güncellemesi |
| `Assets/Scripts/Core/QuestRewards.cs` | Başarılı hafta sandığı açılışında sayaç artırımı |
| `Tests~/Wordys.Core.Tests/AchievementsTests.cs` | Tur, seri, saat, koleksiyon, giriş ve sandık testleri |
| `Tests~/Wordys.Core.Tests/SaveCompatibilityTests.cs` | Eski kayıttan yeni ilerleme ve sayaç varsayılanları |
| `Tests~/Wordys.EconomySim/EconomySimulation.cs` | Tur bağlamı ve eski/yeni ödül karşılaştırması |
| `Tests~/Wordys.EconomySim/Program.cs` | Gelir ve tema alım günleri tablosu |
| `docs/gorevler/codex-14-rapor.md` | Teslim raporu |

## Çekirdek testleri

`dotnet test Tests~/Wordys.Core.Tests` ile 321 test geçti. Unity açılmadı.
