# Wordys Plan 1 — Çekirdek Oyun Kuralları ve Kayıt — Uygulama Planı

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Seviye yolculuğu, Serbest Oyun, Günün Kelimesi, ekonomi, günlük ödül/sandık, reklam kuralları ve tek dosyalık kayıt sistemini; Unity'den bağımsız, testli bir çekirdek kütüphane olarak kurmak ve mevcut sahneye bağlayıp oynanabilir hâle getirmek.

**Architecture:** Oyun kuralları `Assets/Scripts/Core/` altında **UnityEngine'e bağımlı olmayan saf C#** (`Wordys.Core` asmdef, `noEngineReferences: true`). Bu sayede testler Unity açıkken bile `dotnet test` ile çalışır (`Tests~/` klasörü Unity tarafından yok sayılır). Unity katmanı (`Assets/Scripts/*.cs`) çekirdeği çağırır; kayıt `persistentDataPath/save.json`. Yeni arayüz Plan 2'de; bu plan mevcut sahneyi geçici olarak yeniden bağlar.

**Tech Stack:** Unity 6000.3.8f1, C# 9 (Unity sınırı), uGUI/TMP, Input System, Newtonsoft.Json (`com.unity.nuget.newtonsoft-json`), NUnit 3 + .NET 9 SDK (`dotnet test`).

**Spec:** `docs/superpowers/specs/2026-11-27-wordys-v1-design.md` (§5, §6, §7.1–7.4, §11 yükleme kuralları, §13)

**Plan dizisi:** Plan 1 (bu) → Plan 2 Arayüz/Tema/Efekt → Plan 3 Reklam/IAP/Yayın. Plan 4 Kelime listeleri paralel yürür.

## Global Constraints

- C# 9: `record`, `init`, file-scoped namespace, global using **yok** (Unity derleyicisi). Çekirdek kod `namespace Wordys.Core { ... }`.
- `Assets/Scripts/Core/**` içinde `using UnityEngine` **yasak**; asmdef `noEngineReferences: true` bunu zorlar.
- Dil kodları: Türkçe `"tr"`, İngilizce `"en"`. Türkçe büyük harf `tr-TR`; İngilizce `InvariantCulture`.
- Kelime uzunlukları: 4, 5, 6, 7. Normal deneme hakkı 6, zor seviyede 5.
- Ekonomi başlangıç değerleri (spec §7): seviye kazanma `10 + 5 × kullanılmayan satır`; zor ×2; seri çarpanı 3→×1.2, 5→×1.5, 10→×2 (üst sınır ×2); Serbest Oyun 5; Günün Kelimesi 30; ipucu harf 50; harf ele 30; +1 deneme 80; premium tema 6000; giriş takvimi 20,30,40,50,60,80, 7. gün sandık.
- Reklam kuralları (spec §7.4): geçiş reklamı seviye 15'ten sonra, 4 seviyede bir, son 120 sn içinde ödüllü izlendiyse yok, Günün Kelimesi'nde asla, Reklamları Kaldır varsa asla; bedava ipucu reklamı günde en fazla 5.
- Günün Kelimesi: 5 harf, günde tek deneme, dil başına ayrı; Gün #1 = **2026-12-01** (yerel tarih).
- Her Unity tarafı değişiklikten sonra `python tools/unity_compile_check.py` → `0 Error(s)`.
- Commit mesajları İngilizce, sonunda `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`. Dal: `wordys-v1`.

## Review Focus

1. **Cihaz saati geri alınırsa** (bugün < son talep tarihi): günlük ödül verilmez, takvim sıfırlanmaz, çökme yok → Task 7 testi `Claim_WhenClockMovedBack_DoesNothing`.
2. **Bir uzunluğun kelime havuzu biterse** (2000+ seviye): seçici yine kelime döndürür, son kullanılanlardan kaçınır → Task 4 testi `Pick_WhenPoolExhausted_ReturnsWordNotInRecent`.
3. **Bozuk/yarım kayıt dosyası**: oyun boş kayıtla açılır, bozuk dosya `.bak` olarak saklanır → Task 9 testleri `Deserialize_Garbage_ReturnsNull` ve SaveStore adımı.
4. **Seviye ortasında dil değiştirme**: her dilin yolculuğu ve o anki kelimesi ayrı kalır → Task 9 testi `Journeys_AreIndependentPerLanguage`.
5. **Türkçe i/İ, ı/I**: küçük harfli liste ve fiziksel klavye girişi doğru büyür ("kedi"→"KEDİ", "ılık"→"ILIK") → Task 2 testi `Parse_Turkish_UppercasesDottedAndDotlessI`.

---

### Task 1: Test altyapısı, Core assembly, puanlamanın çekirdeğe taşınması

**Files:**
- Create: `Assets/Scripts/Core/Wordys.Core.asmdef`
- Create: `Assets/Scripts/Core/LetterState.cs`, `Assets/Scripts/Core/Language.cs`, `Assets/Scripts/Core/GuessScorer.cs`
- Create: `Tests~/Wordys.Core.Tests/Wordys.Core.Tests.csproj`, `Tests~/Wordys.Core.Tests/GuessScorerTests.cs`
- Create: `tools/unity_compile_check.py`
- Modify: `Packages/manifest.json` (ekle `"com.unity.nuget.newtonsoft-json": "3.2.1"`)
- Modify: `Assets/Scripts/GameSettings.cs` (enum `GameLanguage` ve `LanguageInfo` çıkar → Core), `Assets/Scripts/UI/LetterCell.cs` (enum `LetterState` çıkar → Core), `Assets/Scripts/WordManager.cs` (`CheckGuess` → `GuessScorer.Score`), `.gitignore` (ekle `Tests~/**/bin/`, `Tests~/**/obj/`)

**Interfaces:**
- Produces:
  - `enum LetterState { None = 0, NotInWord = 1, WrongPlace = 2, Correct = 3 }` (değerler aynı kalır; KeyboardKey `<` karşılaştırması buna dayanır)
  - `enum GameLanguage { Turkish = 0, English = 1 }`
  - `static class LanguageInfo { CultureInfo Culture(GameLanguage); IReadOnlyCollection<char> Alphabet(GameLanguage); bool IsInAlphabet(char, GameLanguage); string Code(GameLanguage); string ToUpper(string, GameLanguage); char ToUpper(char, GameLanguage) }`
  - `static class GuessScorer { LetterState[] Score(string guess, string target) }` (ikisi de önceden büyük harfli kabul edilir)
- Unity tarafındaki tüm dosyalar `using Wordys.Core;` ekler.

- [ ] **Step 1: asmdef ve test projesi**

`Wordys.Core.asmdef`: `{"name":"Wordys.Core","rootNamespace":"Wordys.Core","noEngineReferences":true,"overrideReferences":true,"precompiledReferences":["Newtonsoft.Json.dll"],"autoReferenced":true}`.
Test csproj: `net9.0`, `LangVersion 9.0`, `<Compile Include="../../Assets/Scripts/Core/**/*.cs" />`, paketler `Microsoft.NET.Test.Sdk 17.11.1`, `NUnit 3.14.0`, `NUnit3TestAdapter 4.6.0`, `Newtonsoft.Json 13.0.3`.

- [ ] **Step 2: Failing test yaz** (`GuessScorerTests.cs`)

```csharp
[TestCase("KALEM", "KALEM", "CCCCC")]
[TestCase("ARMUT", "KALEM", "WNWNN")]   // A yanlış yer, M yanlış yer
[TestCase("KAPAK", "KALEM", "CCNNN")]   // ikinci A ve K zaten kullanıldı
[TestCase("AABBB", "XAAXX", "WCNNN")]   // tekrar eden harf: hedefte 2 A
[TestCase("ELELE", "LEVEL", "WWWWN")]   // tam eşleşme yok; 2 E ve 2 L yanlış yerde, 3. E fazlalık
public void Score_MatchesWordleRules(string guess, string target, string expected) // C/W/N → Correct/WrongPlace/NotInWord
```

- [ ] **Step 3: Çalıştır, FAIL gör**

Run: `dotnet test Tests~/Wordys.Core.Tests` → Expected: derleme hatası (`GuessScorer` yok).

- [ ] **Step 4: Core tiplerini oluştur, `WordManager.CheckGuess`'i `GuessScorer.Score` çağrısına indir**

Puanlama algoritması mevcut `WordManager.CheckGuess`'in birebir taşınmasıdır.

- [ ] **Step 5: `tools/unity_compile_check.py` yaz**

Davranış: `Assembly-CSharp.csproj`'u okur, tüm `<Compile>` ve `<Analyzer>` öğelerini siler, `<Compile Include="Assets\Scripts\**\*.cs" />` ekler, `Library/PackageCache/com.unity.nuget.newtonsoft-json*/Runtime/Newtonsoft.Json.dll` referansını ekler, csproj içindeki Unity editör yolunu kurulu `C:\Program Files\Unity\Hub\Editor\6000.3.8f1` ile değiştirir, `Temp/obj/_check` ara klasörüyle `dotnet build` eder (çıktı geçici klasöre), sonra geçici csproj ve obj'yi siler. Çıktıdaki `Error(s)` satırını ve hata satırlarını yazdırır; hata varsa çıkış kodu 1.

- [ ] **Step 6: Doğrula**

Run: `dotnet test Tests~/Wordys.Core.Tests` → Expected: `Passed! ... 5`
Run: `python tools/unity_compile_check.py` → Expected: `0 Error(s)` (Newtonsoft paketi Unity'de henüz indirilmediyse önce Unity'nin projeyi yenilemesi gerekir; dll bulunamazsa script bunu açıkça söyler ve Newtonsoft referansı olmadan derler — bu taskta Newtonsoft henüz kullanılmıyor).

- [ ] **Step 7: Commit** — `feat: add Wordys.Core assembly with dotnet test harness and guess scorer`

---

### Task 2: Kelime listesi ayrıştırıcı

**Files:**
- Create: `Assets/Scripts/Core/WordListParser.cs`, `Tests~/Wordys.Core.Tests/WordListParserTests.cs`
- Modify: `Assets/Scripts/WordManager.cs` (`ReadList` → `WordListParser.Parse`)

**Interfaces:**
- Produces: `static class WordListParser { ParseResult Parse(string text, GameLanguage lang, int length) }`, `class ParseResult { List<string> Words; int Skipped; }` — **dosya sırası korunur** (sıra = yaygınlık sırası), tekrarlar ilk görülen yerde kalır, `#` ile başlayan satırlar yorumdur.

- [ ] **Step 1: Failing testler**

```csharp
Parse_Turkish_UppercasesDottedAndDotlessI:  "kedi\nılık" (tr, 4) → ["KEDİ","ILIK"]
Parse_KeepsFileOrderAndRemovesDuplicates:   "MASA\nKAPI\nmasa\nOKUL" → ["MASA","KAPI","OKUL"]
Parse_SkipsWrongLengthAndForeignLetters:    tr,5: "KALEM\nDEFTER\nQUEEN\nKİTAP" → ["KALEM","KİTAP"], Skipped == 2
Parse_English_RejectsTurkishLetters:        en,5: "APPLE\nÇANTA" → ["APPLE"], Skipped == 1
Parse_IgnoresBlankLinesCommentsAndCRLF:     "# yorum\r\nKALEM\r\n\r\n" → ["KALEM"], Skipped == 0
```

- [ ] **Step 2: Run → FAIL.** `dotnet test Tests~/Wordys.Core.Tests --filter WordListParserTests`
- [ ] **Step 3: Implement**, `WordManager` artık `Parse` sonucunu kullanır; `answers` listesi dosya sırasını korur.
- [ ] **Step 4: Run → PASS**; `python tools/unity_compile_check.py` → `0 Error(s)`
- [ ] **Step 5: Commit** — `feat: ordered word list parser with language filtering`

---

### Task 3: Seviye kuralları

**Files:**
- Create: `Assets/Scripts/Core/LevelRules.cs`, `Tests~/Wordys.Core.Tests/LevelRulesTests.cs`

**Interfaces:**
- Produces:
  - `class LevelSpec { int Level; int WordLength; bool IsHard; int MaxGuesses; int Chapter; int LevelInChapter; }`
  - `static class LevelRules { const int LevelsPerChapter = 25; LevelSpec Get(int level); IReadOnlyList<int> UnlockedLengths(int highestLevelReached); }`

Uzunluk kuralı (spec §5.1): 1–30 → 4; 31–100 → 5; 101–250 → ağırlıklı {4:20, 5:30, 6:50}; 251+ → {4:10, 5:30, 6:30, 7:30}. Karışık bantlarda seçim **deterministik**: `h = (uint)(level * 2654435761u) % 100`, kümülatif ağırlıkla eşlenir. Zor: `level % 10 == 0` → `MaxGuesses = 5`, değilse 6. Açılma: 4 her zaman; 5 → ≥31; 6 → ≥101; 7 → ≥251.

- [ ] **Step 1: Failing testler**

```csharp
Get_Bands: Get(1).WordLength==4, Get(30)==4, Get(31)==5, Get(100)==5
Get_MixedBands_OnlyAllowedLengths: 101..250 hepsi {4,5,6} içinde ve en az bir 6; 251..600 hepsi {4,5,6,7} içinde ve en az bir 7
Get_IsDeterministic: Get(377).WordLength == Get(377).WordLength
Get_HardEveryTenth: Get(10).IsHard && Get(10).MaxGuesses==5; !Get(11).IsHard && Get(11).MaxGuesses==6
Get_Chapters: Get(1) → (1,1); Get(25) → (1,25); Get(26) → (2,1)
UnlockedLengths: 1→[4]; 31→[4,5]; 101→[4,5,6]; 251→[4,5,6,7]
Get_LevelBelowOne_Throws: ArgumentOutOfRangeException
```

- [ ] **Step 2: Run → FAIL.** · **Step 3: Implement.** · **Step 4: Run → PASS.**
- [ ] **Step 5: Commit** — `feat: level rules for length bands, hard levels and chapters`

---

### Task 4: Yolculuk kelime seçici

**Files:**
- Create: `Assets/Scripts/Core/JourneyWordPicker.cs`, `Tests~/Wordys.Core.Tests/JourneyWordPickerTests.cs`

**Interfaces:**
- Consumes: Task 2 sıralı listeler.
- Produces: `class JourneyWordPicker { JourneyWordPicker(IReadOnlyList<string> rankedAnswers); string Pick(ICollection<string> used, Random rng); }`
  - Kullanılmamış kelimelerden **sıradaki ilk 10'u** arasından `rng` ile seçer (yaygın kelimeler önce tükenir → zorluk doğal artar).
  - Hepsi kullanıldıysa: listenin **zor yarısından** (sıranın ikinci yarısı), `used` içindeki **son 100 kelimede olmayan** bir kelime seçer (`used` ekleme sırasını koruyan liste olarak verilir; son 100 = sondaki 100 öğe). Liste 100'den küçükse son `Count/2`.
  - Boş listede `InvalidOperationException`.
- Seçilen kelimeyi `used`'a **eklemez** — çağıran (Task 10) seviye bittiğinde veya kaybedildiğinde ekler.

- [ ] **Step 1: Failing testler**

```csharp
Pick_ChoosesFromFirstTenUnused: 50 kelimelik listede used=ilk 5 → sonuç index 5..14 aralığında (1000 farklı seed ile)
Pick_NeverReturnsUsedWhileUnusedExist
Pick_WhenPoolExhausted_ReturnsWordNotInRecent: 300 kelime, used = hepsi (sırayla) → sonuç zor yarıda (index ≥150) ve son 100 used öğesinde değil
Pick_SameSeed_SameWord
Pick_EmptyList_Throws
```

- [ ] **Step 2–4: FAIL → Implement → PASS.**
- [ ] **Step 5: Commit** — `feat: journey word picker with rarity progression and exhaustion fallback`

---

### Task 5: Ekonomi ve ödül hesabı

**Files:**
- Create: `Assets/Scripts/Core/EconomyConfig.cs`, `Assets/Scripts/Core/RewardCalculator.cs`, `Tests~/Wordys.Core.Tests/RewardCalculatorTests.cs`

**Interfaces:**
- Produces:
  - `class EconomyConfig` — Global Constraints'teki tüm sayılar alan olarak, varsayılanlarla (`WinBase=10, WinPerUnusedRow=5, HardMultiplier=2, FreePlayWin=5, DailyWordWin=30, HintRevealCost=50, HintEliminateCost=30, ExtraGuessCost=80, PremiumThemeCoinCost=6000, LoginRewards={20,30,40,50,60,80}, MaxFreeHintAdsPerDay=5, InterstitialMinLevel=15, InterstitialEvery=4, InterstitialRewardedCooldownSeconds=120`). Tek yerden ayarlanır (spec §7). `static EconomyConfig Default`.
  - `static class RewardCalculator { int LevelWin(EconomyConfig c, int maxGuesses, int guessesUsed, bool isHard, int streakAfterWin); double StreakMultiplier(int streak); }` — `(base + perRow × (maxGuesses − guessesUsed)) × (isHard ? 2 : 1) × StreakMultiplier`, sonuç `Math.Round(x, MidpointRounding.AwayFromZero)`.

- [ ] **Step 1: Failing testler**

```csharp
LevelWin_FirstTryNormal: (6 hak, 1 deneme, normal, seri 1) → 35
LevelWin_LastTry: (6, 6, normal, 1) → 10
LevelWin_Hard: (5, 2, hard, 1) → (10+15)×2 = 50
StreakMultiplier: 1→1.0, 2→1.0, 3→1.2, 4→1.2, 5→1.5, 9→1.5, 10→2.0, 50→2.0
LevelWin_WithStreak: (6, 3, normal, 5) → (10+15)×1.5 = 37.5 → 38
```

- [ ] **Step 2–4: FAIL → Implement → PASS.**
- [ ] **Step 5: Commit** — `feat: economy config and level reward calculator`

---

### Task 6: Günün Kelimesi ve paylaşım metni

**Files:**
- Create: `Assets/Scripts/Core/DailyWord.cs`, `Assets/Scripts/Core/ShareText.cs`, `Tests~/Wordys.Core.Tests/DailyWordTests.cs`, `Tests~/Wordys.Core.Tests/ShareTextTests.cs`

**Interfaces:**
- Produces:
  - `static class DailyWord { static readonly DateTime Epoch = new DateTime(2026,12,1); int DayNumber(DateTime localDate); string WordFor(int dayNumber, IReadOnlyList<string> dailyList); }` — `DayNumber` = `(localDate.Date − Epoch).Days + 1`; Epoch'tan önceki tarihler 1 döner. `WordFor` = `dailyList[(dayNumber − 1) % Count]`.
  - `static class ShareText { string Build(GameLanguage lang, int dayNumber, IReadOnlyList<LetterState[]> rows, bool won, int maxGuesses); }`
    - Başlık TR: `Wordys Günün Kelimesi #{gün} {sonuç}/{maxGuesses}`; EN: `Wordys Daily #{gün} {sonuç}/{maxGuesses}`; `sonuç` = kazandıysa satır sayısı, kaybettiyse `X`.
    - Satırlar: Correct `🟩`, WrongPlace `🟨`, NotInWord `⬛`; satırlar `\n` ile.

- [ ] **Step 1: Failing testler**

```csharp
DayNumber_Epoch_IsOne: 2026-12-01 → 1;  2026-12-02 23:59 → 2;  2026-11-15 → 1
WordFor_WrapsAround: 3 kelimelik listede gün 4 → liste[0]
Build_Turkish_Win: gün 128, 2 satır, kazandı, 6 → "Wordys Günün Kelimesi #128 2/6\n⬛🟨⬛⬛⬛\n🟩🟩🟩🟩🟩"
Build_English_Loss: gün 3, 6 satır, kaybetti → başlık "Wordys Daily #3 X/6"
```

- [ ] **Step 2–4: FAIL → Implement → PASS.**
- [ ] **Step 5: Commit** — `feat: daily word selection and emoji share text`

---

### Task 7: Günlük giriş takvimi ve sandıklar

**Files:**
- Create: `Assets/Scripts/Core/LoginCalendar.cs`, `Assets/Scripts/Core/Chests.cs`, `Tests~/Wordys.Core.Tests/LoginCalendarTests.cs`, `Tests~/Wordys.Core.Tests/ChestsTests.cs`

**Interfaces:**
- Produces:
  - `class LoginState { string LastClaimDate; int LastClaimedDay; }` (`LastClaimDate` = `yyyy-MM-dd` veya null; `LastClaimedDay` 0..7)
  - `static class LoginCalendar { LoginStatus GetStatus(LoginState s, DateTime today); LoginStatus Claim(LoginState s, DateTime today); }`, `class LoginStatus { bool CanClaim; int Day; }` (`Day` 1..7 = bugün alınacak/alınan gün)
    - Bugün zaten alındı → `CanClaim=false`, `Day=LastClaimedDay`.
    - Son talep dün → `Day = LastClaimedDay % 7 + 1`.
    - Daha eski veya hiç → `Day = 1`.
    - **Bugün < son talep** (saat geri alındı) → `CanClaim=false`, durum değişmez.
    - `Claim` uygunsa `s`'yi günceller; değilse hiçbir şey yapmaz. Ödül miktarı çağıranda: gün 1–6 `config.LoginRewards[day−1]`, gün 7 → sandık.
  - `class ChestContent { int Coins; int HintTokens; string ThemeId; }`
  - `static class Chests { ChestContent ForChapter(int chapter); ChestContent ForLoginDay7(); }` — bölüm: coin `100 + ((chapter * 37) % 101)` (100–200 arası, deterministik), ipucu jetonu `chapter % 3 == 0 ? 2 : 1`, `chapter == 4` → `ThemeId = "orman"`. Giriş 7. gün: 150 coin + 1 jeton.

- [ ] **Step 1: Failing testler**

```csharp
FirstEverClaim_IsDayOne
ConsecutiveDays_Advance: 1→2→...→7→1
MissedDay_ResetsToOne: son talep 2 gün önce gün 4 → Day 1
SameDayTwice_CannotClaim
Claim_WhenClockMovedBack_DoesNothing: son talep 2026-12-10, bugün 2026-12-08 → CanClaim false, state aynı
ForChapter_CoinsInRange: 1..200 için 100 ≤ Coins ≤ 200
ForChapter_FourGivesOrman: ForChapter(4).ThemeId == "orman"; ForChapter(5).ThemeId == null
```

- [ ] **Step 2–4: FAIL → Implement → PASS.**
- [ ] **Step 5: Commit** — `feat: daily login calendar and chest rewards`

---

### Task 8: Reklam kuralları (SDK'sız)

**Files:**
- Create: `Assets/Scripts/Core/AdPolicy.cs`, `Tests~/Wordys.Core.Tests/AdPolicyTests.cs`

**Interfaces:**
- Produces:
  - `class AdState { int LevelsSinceInterstitial; long LastRewardedUnixSeconds; string FreeHintAdsDate; int FreeHintAdsToday; }`
  - `static class AdPolicy { bool ShouldShowInterstitial(EconomyConfig c, AdState s, int completedLevel, bool isDailyMode, bool adsRemoved, long nowUnixSeconds); void OnLevelCompleted(AdState s); void OnInterstitialShown(AdState s); void OnRewardedWatched(AdState s, long nowUnixSeconds); bool CanWatchFreeHintAd(EconomyConfig c, AdState s, DateTime today); void OnFreeHintAdWatched(AdState s, DateTime today); }`
  - `ShouldShowInterstitial`: `adsRemoved || isDailyMode || completedLevel <= 15` → false; `now − LastRewarded < 120` → false; `LevelsSinceInterstitial >= 4` → true. (Çağıran sırası: önce `OnLevelCompleted`, sonra `ShouldShow...`, gösterildiyse `OnInterstitialShown` sayacı 0'lar.)

- [ ] **Step 1: Failing testler**

```csharp
NoInterstitial_UpToLevel15
Interstitial_EveryFourthLevel_After15: yeni AdState, seviye 1..24 her biri için OnLevelCompleted → ShouldShow → gösterildiyse OnInterstitialShown; gösterimler tam olarak seviye 16, 20, 24'te (sayaç seviye 1'den itibaren sayar)
NoInterstitial_WhenAdsRemoved / _InDailyMode / _Within120sOfRewarded
FreeHintAds_CapFivePerDay_ResetsNextDay
```

- [ ] **Step 2–4: FAIL → Implement → PASS.**
- [ ] **Step 5: Commit** — `feat: ad frequency policy`

---

### Task 9: Kayıt modeli, serileştirme ve kayıt deposu

**Files:**
- Create: `Assets/Scripts/Core/SaveData.cs`, `Assets/Scripts/Core/SaveSerializer.cs`, `Tests~/Wordys.Core.Tests/SaveSerializerTests.cs`
- Create: `Assets/Scripts/Save/SaveStore.cs` (Unity), `Assets/Scripts/Save/LegacyMigration.cs` (Unity)

**Interfaces:**
- Produces (Core):
  - `class SaveData { int Version = 1; int Coins; int HintTokens; bool AdsRemoved; Dictionary<string, JourneyState> Journeys; Dictionary<string, Dictionary<int, ModeStats>> FreePlay; Dictionary<string, DailyState> Daily; LoginState Login; AdState Ads; ThemeState Themes; SettingsState Settings; JourneyState Journey(GameLanguage); ModeStats FreePlayStats(GameLanguage, int length); DailyState DailyFor(GameLanguage); }` — erişim metotları eksik girdiyi oluşturur.
  - `class ModeStats { int Played; int Wins; int Streak; int BestStreak; int[] GuessDistribution = new int[6]; }`
  - `class JourneyState : ModeStats { int Level = 1; int HighestLevel = 1; Dictionary<int, List<string>> UsedWords; string CurrentWord; }`
  - `class DailyState : ModeStats { int LastPlayedDay; bool LastWon; List<string> LastGuesses; }`
  - `class ThemeState { List<string> Owned = {"klasik"}; string Selected = "klasik"; }`, `class SettingsState { GameLanguage? Language; bool Sound = true; bool Music = true; bool Haptics = true; }`
  - `static class SaveSerializer { string Serialize(SaveData); SaveData Deserialize(string json); }` — Newtonsoft; bozuk/boş metin → `null`; `Version > 1` → `null` değil, okunabildiği kadar okunur (ileri uyumluluk).
- Produces (Unity):
  - `class SaveStore : MonoBehaviour { static SaveStore Instance; SaveData Data; event Action OnChanged; void Save(); void MarkDirty(); }` — `Awake`'te `persistentDataPath/save.json` okunur; yoksa `LegacyMigration.FromPlayerPrefs()`; bozuksa dosya `save.json.bak` olarak kopyalanır ve yeni `SaveData`. Yazma atomik: `save.json.tmp` yaz → `File.Replace`/move. `MarkDirty` aynı karede birden fazla çağrıyı tek yazmaya indirir (LateUpdate'te kaydet). `OnApplicationPause(true)` ve `OnApplicationQuit`'te kaydet.
  - `static class LegacyMigration { SaveData FromPlayerPrefs(); }` — `PlayerCoins` → `Coins`; Türkçe yolculuk `Level` = `Stats_tr_{4..7}` JSON'larındaki ve `Level_{4..7}` anahtarlarındaki en yüksek seviye (yoksa 1). *(Plan kararı.)*

- [ ] **Step 1: Failing testler**

```csharp
RoundTrip_PreservesEverything: coin, jeton, iki dilde yolculuk (farklı seviye ve CurrentWord), UsedWords, login, ads, temalar
Journeys_AreIndependentPerLanguage: Journey(Turkish).Level=5 → Journey(English).Level hâlâ 1
Deserialize_Garbage_ReturnsNull: "{not json", "", null
Deserialize_FutureVersion_StillReadsKnownFields: {"Version":2,"Coins":40,"NewThing":1} → Coins == 40
Defaults_NewSave: Themes.Owned == ["klasik"], Selected == "klasik", Coins == 0
```

- [ ] **Step 2–4: FAIL → Implement Core → PASS.**
- [ ] **Step 5: SaveStore + LegacyMigration** — `python tools/unity_compile_check.py` → `0 Error(s)`.
- [ ] **Step 6: Commit** — `feat: versioned save data with atomic save store and legacy migration`

---

### Task 10: Oyun akışını çekirdeğe bağlama ve geçici menü

**Files:**
- Modify: `Assets/Scripts/GameManager.cs` (yeniden yazılır), `Assets/Scripts/GridManager.cs`, `Assets/Scripts/WordManager.cs`, `Assets/Scripts/CoinManager.cs`, `Assets/Scripts/HintManager.cs`, `Assets/Scripts/MainMenuController.cs`, `Assets/Scripts/StatsPanelUI.cs`, `Assets/Scripts/StatisticsController.cs`, `Assets/Scripts/PopupController.cs`, `Assets/Scripts/Localization.cs`, `Assets/Scenes/GameScene.unity`
- Delete: `Assets/Scripts/StatsManager.cs` (+ sahnedeki bileşeni; yerine `SaveStore` aynı GameObject'e)
- Create: `Assets/Resources/Words/{tr,en}/daily_5.txt` (geçici: ilgili `answers_5.txt` kopyası; Plan 4 gerçeğini koyar)

**Interfaces:**
- Consumes: Task 2–9'daki tüm Core API'leri, `SaveStore.Instance.Data`.
- Produces (Plan 2 bunları kullanacak):
  - `enum PlayMode { Journey, FreePlay, Daily }`
  - `GameManager`: `void StartJourney()`, `void StartFreePlay(int length)`, `void StartDaily()`, `void ReturnToMenu()`, `void ContinueAfterPopup()`, `bool TryBuyExtraGuess()`, `PlayMode Mode`, `LevelSpec CurrentLevel`, `event Action<RoundResult> OnRoundEnded`
  - `class RoundResult { PlayMode Mode; bool Won; string Word; int GuessesUsed; int MaxGuesses; int CoinsEarned; int Streak; bool ChapterCompleted; ChestContent Chest; string ShareText; }`
  - `GridManager.SetupGrid(int columns, int rows)`; `int MaxRows`; kaybetmeden önce `GameManager.OnLastRowFailed()` çağrılır ve satır 1 kez artırılabilir: `GridManager.AddRow()`
  - `WordManager`: `LoadWords(GameLanguage, int length)`, `IReadOnlyList<string> Answers`, `LoadDailyList(GameLanguage)`, `void SetTarget(string word)`
  - `CoinManager` aynı genel API (`GetCoins/AddCoins/SpendCoins/OnCoinChange`) ama değer `SaveData.Coins`'te.

Davranış (spec §5.3, §6):
- **Yolculuk:** `LevelRules.Get(level)`; `JourneyState.CurrentWord` boşsa `JourneyWordPicker.Pick(UsedWords[len], new Random())` ile seçilip kaydedilir (geri gelince aynı kelime). Kazanınca: kelime `UsedWords`'e, `Level++`, `HighestLevel` güncellenir, coin `RewardCalculator.LevelWin`, seri++, `CurrentWord=null`; bölüm son seviyesiyse `Chests.ForChapter` uygulanır (coin, jeton, tema `Themes.Owned`'a). Kaybedince: kelime `UsedWords`'e (görüldü), `CurrentWord=null`, seri 0, seviye aynı.
- **Son satır başarısız olunca** (seviye başına bir kez): popup `ExtraGuessOffer` — "80 coin ver" (`TryBuyExtraGuess`) veya "Vazgeç" → kaybetme. Reklam seçeneği Plan 3'te eklenir.
- **Serbest Oyun:** sadece `LevelRules.UnlockedLengths(HighestLevel)` içindeki uzunluklar; rastgele cevap; kazanma 5 coin; `FreePlayStats` güncellenir.
- **Günün Kelimesi:** `DailyWord.DayNumber(DateTime.Now)`; bugün oynandıysa sonuç popup'ı tekrar gösterilir (yeni oyun yok); kazanma 30 coin; `ShareText.Build` sonucu `RoundResult.ShareText`'te (paylaş düğmesi Plan 2'de, şimdilik `GUIUtility.systemCopyBuffer`'a kopyala).
- İpucu jetonu varsa ipucu coin yerine jeton harcar. Coin/jeton/seviye değişiminden sonra `SaveStore.MarkDirty()`.
- Dil değişince: her dil kendi `Journey`'sini kullanır (aktif tur menüye dönünce kapanır; `CurrentWord` korunur).
- **Geçici menü** (Plan 2'de silinecek): sahnedeki `Btn_4` → `StartJourney` ("OYNA · Seviye N"), `Btn_5` → `StartDaily` ("GÜNÜN KELİMESİ"), `Btn_6` ve `Btn_7` → `StartFreePlay(5)` / `StartFreePlay(4)` ("SERBEST 5 / 4 HARF"); açılmamış uzunluk düğmesi pasif. Sahne düzenlemesi YAML ile: önce sahneyi yedekle, Wordys Unity'de açıksa önce kullanıcıya kapatmasını/kaydetmesini söyle, sonra referans bütünlüğünü doğrula (mevcut 69 "stripped" uyarısı normaldir).
- Yeni metinler `Localization.cs`'e TR/EN olarak eklenir (`play_level`, `daily_word`, `free_play_n`, `extra_guess_offer`, `give_up`, `chest_opened`, `copied`, `already_played_today`).

- [ ] **Step 1: Core'a ince akış yardımcısı + test** — `Assets/Scripts/Core/JourneyProgress.cs`: `static class JourneyProgress { RoundOutcome ApplyWin(SaveData d, GameLanguage lang, LevelSpec spec, string word, int guessesUsed, EconomyConfig c); void ApplyLoss(SaveData d, GameLanguage lang, LevelSpec spec, string word); }`, `class RoundOutcome { int Coins; bool ChapterCompleted; ChestContent Chest; }`. Testler:

```csharp
ApplyWin_AdvancesLevelAddsCoinsAndMarksWordUsed: seviye 1, 1 denemede → Level 1→2, Coins 35, UsedWords[4] contains word, CurrentWord null, Streak 1
ApplyWin_OnLevel25_GivesChapterChest: ChapterCompleted, Coins = ödül + chest.Coins, HintTokens arttı
ApplyWin_OnLevel100_GivesOrmanTheme: Themes.Owned contains "orman"
ApplyLoss_KeepsLevelResetsStreakMarksWordSeen: Level aynı, Streak 0, UsedWords contains word, CurrentWord null
ApplyWin_UpdatesHighestLevelAndDistribution
```

- [ ] **Step 2: FAIL → Implement → PASS** (`dotnet test Tests~/Wordys.Core.Tests`)
- [ ] **Step 3: Unity akışını yaz** (GameManager, GridManager satır sayısı/AddRow, WordManager, CoinManager, HintManager, Popup'a teklif paneli — mevcut kaybetme popup'ı içinde metin + iki düğme olarak). `python tools/unity_compile_check.py` → `0 Error(s)`.
- [ ] **Step 4: Sahneyi yeniden bağla** (StatsManager bileşeni → SaveStore, menü düğmeleri, popup teklif düğmeleri). Bütünlük kontrolü: kırık referans 0, çift kimlik 0.
- [ ] **Step 5: Kullanıcıyla Play modu kontrolü** — kullanıcıdan şu listeyi denemesini iste: (a) OYNA → 4 harfli kelime, kazan → Seviye 2, coin arttı; (b) uygulamayı kapat-aç → seviye ve coin korunmuş; (c) 10. seviyede 5 satır; (d) son satır yanlış → 80 coin teklifi; (e) GÜNÜN KELİMESİ → bitir → paylaşım metni panoda, tekrar basınca "bugün oynandı"; (f) dil değiştir → İngilizce yolculuk Seviye 1, geri dön → Türkçe seviye korunmuş.
- [ ] **Step 6: Commit** — `feat: wire journey, free play and daily modes to core rules and save store`

---

## Self-Review notları

- Spec kapsaması: §5 (Task 3, 4, 10), §6.1–6.2 (Task 6, 10), §7.1–7.4 (Task 5, 7, 8, 10; reklam/IAP SDK → Plan 3), §11 yükleme kuralları (Task 2), §13 kayıt (Task 9). §8–10 arayüz/tema/efekt → Plan 2. §7.4–7.5 SDK, §14 → Plan 3. §11 içerik → Plan 4. Analitik → Plan 3.
- Bilinçli erteleme: ödüllü reklam düğmeleri (coin 2×, +1 deneme reklamı, bedava ipucu) Plan 3'te `AdPolicy` üzerine bağlanır.
