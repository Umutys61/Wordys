# Görev 14 · Başarımları çeşitlendir (çekirdek + testler)

**Kime:** Codex · **Dal:** `codex/basarimlar` (kendi worktree'nde) · **Ne zaman:** hemen ·
**Tahmini süre:** 1 gün · **Gözden geçiren:** Claude

## Bağlam

Başarımlar `Assets/Scripts/Core/Achievements.cs` içinde: 21 tane, çoğu "X kelime bul" türünde sayaç.
Test oyuncusu "başarımlar çeşitlensin" dedi. Hedef: **yaklaşık 25 yeni başarımla toplam 45-50**, yeni türlerle
(ustalık, uzunluklar, alışkanlık, koleksiyon, gizli).

Bugün tur sonunda `GameManager.cs:345` yalnızca kazanınca `Achievements.RecordWin(d, guesses, hard, usedHint)` çağırıyor.
İlerleme mümkün olduğunca kayıttan okunuyor (`Achievements.Value`); yalnızca kayıtta olmayanlar için `AchievementState`'te sayaç tutuluyor.
Bu ilke korunacak: **zaten kayıtta olan bir şey için yeni sayaç açma**.

Arayüz (Başarımlar ekranı, kategoriler, gizli başarımın "???" görünümü) ve `GameManager` bağlantısı **Claude'da**.
Sen çekirdeği, kaydı ve testleri yazıyorsun.

## Yapılacaklar

1. **Tur bağlamı:** `RecordWin` yerine her tur sonunda (kazanç **ve** kayıp) çağrılacak `Achievements.RecordRound(SaveData d, AchievementRound r)` yaz.
   `AchievementRound` alanları (en azından): `Won`, `Mode` (Journey/Daily/FreePlay), `Language`, `WordLength`, `GuessesUsed`,
   `MaxGuesses`, `IsHard`, `UsedHint`, `SawYellow` (herhangi bir tahminde sarı harf çıktı mı), `LocalTime` (DateTime, gece/sabah başarımları için).
   Eski `RecordWin` davranışı (WordsFound, SolvedInOne/Two, HardLevelsWon, NoHintWins) aynen korunmalı; `RecordWin`'i kaldırabilirsin,
   Claude çağrı yerini güncelleyecek. Rapor'da yeni çağrının bir örneğini yaz.

2. **Yeni başarımlar.** Aşağıdaki liste öneridir; isim, hedef ve ödülü ekonomiye göre ayarlayabilirsin (gerekçesini rapora yaz).
   **Mevcut 21 başarımın id'si, hedefi ve ödülü değişmez** (kayıtlarda `Claimed`/`Announced` listeleri id ile tutuluyor).

   | id | Ad (TR / EN) | Koşul | Hedef | Ödül |
   |---|---|---|---|---|
   | words_1000 | Kelime Avcısı IV / Word Hunter IV | kelime bul | 1000 | 800 |
   | solve_one_3 | Keskin Nişancı / Sharpshooter | ilk tahminde bul | 3 | 500 |
   | clutch_1 | Kıl Payı / Close Call | son hakta bul | 1 | 75 |
   | clutch_10 | Son Saniye Ustası / Clutch Master | son hakta bul | 10 | 250 |
   | sharp_streak_10 | İstikrar / Consistency | üst üste 10 kelimeyi ≤3 tahminde bul (kayıp ya da 4+ tahmin seriyi sıfırlar) | 10 | 300 |
   | no_yellow | Dosdoğru / Straight Shot | hiç sarı görmeden kazan | 1 | 150 |
   | no_hint_50 | İpucusuz II / No Help Needed II | ipucusuz kazan | 50 | 400 |
   | all_lengths | Her Boydan / Every Size | 4, 5, 6 ve 7 harfli birer kelime bul (herhangi bir mod) | 4 | 300 |
   | long_25 | Uzun Soluklu / Long Haul | 6+ harfli kelime bul | 25 | 250 |
   | streak_50 | Efsane Seri / Legendary Streak | yolculukta seri | 50 | 800 |
   | hard_25 / hard_50 | Zorluk Avcısı II / III | zor seviye geç | 25 / 50 | 400 / 800 |
   | chapter_20 | Gezgin / Globetrotter | bölüm bitir | 20 | 1000 |
   | daily_30 | Takvim / Calendar | Günün Kelimesi oyna (toplam) | 30 | 200 |
   | daily_streak_100 | Yüz Gün / Hundred Days | Günün Kelimesi serisi | 100 | 1500 |
   | login_7 / login_30 | Her Gün Buradayım I / II | üst üste giriş (en iyi seri) | 7 / 30 | 100 / 400 |
   | weekly_all_1 / weekly_all_4 | Haftanın Yıldızı I / II | bir haftanın 3 görevini de bitir (hafta sandığını aç) | 1 / 4 | 150 / 400 |
   | chests_10 | Sandık Avcısı / Chest Hunter | sandık aç (bölüm + hafta) | 10 | 200 |
   | themes_5 / themes_10 | Koleksiyoncu II / III | temaya sahip ol | 5 / 10 | 300 / 800 |
   | vocab_100 / vocab_500 | Sözlük Kurdu I / II | Sözlüğüm'de farklı kelime (`FoundWords`, diller toplamı) | 100 / 500 | 200 / 500 |
   | free_25 | Serbest Ruh / Free Spirit | Serbest Oyun'da kazan | 25 | 200 |
   | bilingual | İki Dilli / Bilingual | hem TR hem EN'de en az bir kelime bul | 1 | 150 |
   | night_owl (gizli) | Gece Kuşu / Night Owl | 00:00-04:59 arasında kazan | 1 | 50 |
   | early_bird (gizli) | Erkenci / Early Bird | 05:00-07:59 arasında kazan | 1 | 50 |
   | lucky_hard (gizli) | Şanslı Gün / Lucky Day | zor seviyeyi ilk tahminde bil | 1 | 300 |

   - `AchievementDef`'e `bool Hidden` ekle (arayüz açılana kadar "???" gösterecek).
   - Ödülü yalnız altın olarak bırak (tema/rozet ödülleri sonraki iş).
   - Giriş serisi, sandık ve hafta görevi gibi değerler kayıtta zaten varsa (`LoginCalendar`, `WeeklyQuestState`, `JourneyProgress.ApplyChest`,
     `QuestRewards.ClaimChest`) oradan oku. Yoksa sayacı **çekirdekteki tek yerde** artır (örn. `ApplyChest` içinde) ve hangi dosyaya
     neden dokunduğunu rapora yaz.

3. **Kayıt uyumu:** Yeni alanlar eski kayıtlarda yoksa 0 / boş başlamalı. `SaveData.Repair()` ve `Tests~/Wordys.Core.Tests/SaveCompatibilityTests.cs`
   kalıbına uy. Eski bir kayıt yüklenince yeni başarımlardan kayıttan okunabilenler (örn. `themes_5`, `chapter_20`) hemen doğru ilerlemeyi göstermeli.
   Sürüm numarasını (`CurrentVersion`) gerekmedikçe artırma.

4. **Ekonomi:** `Tests~/Wordys.EconomySim` ile yeni başarımların hafif/orta/ağır profilde ilk 30 günde kaç altın eklediğini ölç; rapora tablo olarak koy.
   Ödüller ekonomiyi bozuyorsa (örn. ilk temayı 2 günden fazla öne çekiyorsa) ödülleri düşür ve gerekçesini yaz.

5. **Testler:** Her yeni metrik için en az bir test (kazanç/kayıp, son hak, sarı, gece saati sınırları 04:59/05:00/07:59/08:00, sharp streak sıfırlanması,
   eski kayıt yükleme). `dotnet test Tests~/Wordys.Core.Tests` geçmeli.

## Dokunulabilecek dosyalar

`Assets/Scripts/Core/Achievements.cs` · `Assets/Scripts/Core/SaveData.cs` · gerekirse sayaç için `Assets/Scripts/Core/` altındaki
`JourneyProgress.cs`, `QuestRewards.cs`, `LoginCalendar.cs` (yalnızca tek satırlık sayaç artırma) · `Tests~/**` ·
rapor `docs/gorevler/codex-14-rapor.md`

**Dokunma:** `Assets/Scripts/AppUI/**`, `GameManager.cs`, `Localization.cs`, tema dosyaları, `LevelRules.cs` (Claude aynı anda orada çalışıyor).

## Kurallar

- Unity'yi açma, batchmode çalıştırma. Ana proje klasöründe dal değiştirme; kendi worktree'nde çalış.
- `main` dalına commit etme; kendi dalında Türkçe commit mesajlarıyla çalış.

Bitince rapora şunları yaz: dal adı, yeni başarımların son listesi (id, hedef, ödül, gizli mi), `RecordRound` çağrı örneği,
dokunduğun dosyalar ve ekonomi tablosu.
