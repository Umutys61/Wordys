# Wordys Plan 2 — Tema Sistemi, Yeni Ekranlar ve Efektler — Uygulama Planı

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Spec §8–§10'daki tema sistemini, B tipi ana ekranı, Mağaza/Temalar/İstatistik/Ayarlar ekranlarını, yeni sonuç pencerelerini ve oyun hissini (çevirme, konfeti, ses, titreşim) kurmak; 1.0 temaları Klasik, Orman, Neon.

**Architecture:** Kurallar yine `Wordys.Core`'da (tema tanımı/katalog, merkez özeti, harf eleme ipucu, cihaz dili) ve `dotnet test` ile test edilir. Yeni arayüz **tamamen koddan kurulur**: `AppUI`, sahne yüklenince `[RuntimeInitializeOnLoadMethod]` ile kendi Canvas'ını oluşturur, eski `MainMenuPanel`, kök `StatsPanel`, `CoinText`, `AdBanner` ve eski popup'ları gizler; mevcut `GamePanel` (ızgara + klavye) korunur ve temalanır. Temalar `Resources/Themes/*.json`; görseller (yuvarlak kutu, daire, degrade, dekor) ve sesler **kodla üretilir** — ikili varlık dosyası yok. Sahne YAML'ına dokunulmaz.

**Tech Stack:** Unity 6000.3.8f1, C# 9, uGUI + TextMeshPro (mevcut LiberationSans SDF — Türkçe harfleri içerir), Newtonsoft.Json, NUnit 3 + `dotnet test`.

**Spec:** `docs/superpowers/specs/2026-11-27-wordys-v1-design.md` (§6.2 paylaşım, §7.2 günlük ödül, §7.3 harf ele ipucu, §8, §9, §10). Plan 1: `docs/superpowers/plans/2026-11-27-wordys-plan1-core.md`.

## Global Constraints

- C# 9; `Assets/Scripts/Core/**` içinde `using UnityEngine` yasak.
- Commit mesajları **Türkçe** (`özellik: …`, `düzeltme: …`); Claude/Co-Authored-By satırı **asla** yok. Merge mesajları varsayılan kalabilir.
- Tüm kullanıcı metinleri `Localization.cs` (`L.Get`) üzerinden TR + EN. Emoji yok (font desteklemiyor).
- Tema rolleri (zorunlu, `#RRGGBB` veya `#RRGGBBAA`): `background, surface, surfaceAlt, textPrimary, textSecondary, accent, accentText, coin, danger, tileEmpty, tileBorder, tileFilledBorder, tileText, tileCorrect, tileWrongPlace, tileAbsent, keyDefault, keyText, keyDisabled`.
- Tema açılma türleri: `free`, `chapter` (bölüm sandığı), `coins`, `premium` (satın alma; ayrıca `coins` alanı varsa o kadar altınla da açılır).
- 1.0 temaları: `klasik` (free), `orman` (chapter 4), `neon` (premium, `coins: 6000`, `productId: "theme_neon"`).
- Ekonomi: harf göster 50, harf ele 30 (bir seferde **3** yanlış harf), ipucu jetonu iki ipucunda da kullanılabilir.
- Ekranlar ve alt menü sırası: **Ana Sayfa · Mağaza · Temalar · İstatistik**; ayarlar sağ üstte.
- Android geri tuşu: açık pencereyi kapatır → alt ekrandan Ana Sayfa'ya → oyun ekranından Ana Sayfa'ya → Ana Sayfa'da hiçbir şey yapmaz.
- Satın alma ve reklam düğmeleri bu planda **görünür ama pasif** ("Yakında"); Plan 3 bağlar.
- Her Unity değişikliğinden sonra `python tools/unity_compile_check.py` → `0 Error(s)`; her Core değişikliğinden sonra `dotnet test "Tests~/Wordys.Core.Tests"` → hepsi geçer.

## Review Focus

1. **Bozuk/eksik tema JSON'u** (yanlış renk, eksik rol, bilinmeyen id): oyun çökmez, `klasik`'e düşer → Task 1 `Parse_InvalidColor_Throws`, `Catalog_UnknownId_FallsBackToKlasik`; Task 6 yükleyici hatalı dosyayı atlar.
2. **Seçili tema artık sahip olunmayan/var olmayan tema** (eski kayıt): `klasik` uygulanır → Task 1 `SelectedTheme_NotOwned_ResolvesToKlasik`.
3. **Gece yarısı geçişi** (Ana Sayfa açıkken gün değişir): Günün Kelimesi kartı ve günlük ödül yenilenir, sayaç eksiye düşmez → Task 3 `Daily_SecondsUntilNext_NeverNegative`, Task 8 kart her saniye/odaklanmada yenilenir.
4. **Çevirme animasyonu sırasında hızlı giriş** (Enter'a art arda basma, geri tuşu): ikinci tahmin işlenmez, tur ikiye bölünmez → Task 11 `GridManager` animasyon süresince girişi kilitler.
5. **Harf ele ipucu her şeyi elemişse** (elenecek harf kalmadı): ipucu harcanmaz, düğme pasifleşir → Task 4 `Pick_NothingLeft_ReturnsEmpty`, Task 9 harcamadan önce kontrol.

---

### Task 1: Tema tanımı ve katalog (Core)

**Files:**
- Create: `Assets/Scripts/Core/Themes/ThemeDefinition.cs`, `Assets/Scripts/Core/Themes/ThemeParser.cs`, `Assets/Scripts/Core/Themes/ThemeCatalog.cs`
- Create: `Assets/Resources/Themes/klasik.json`, `orman.json`, `neon.json`
- Test: `Tests~/Wordys.Core.Tests/ThemeTests.cs`

**Interfaces:**
- Produces:
  - `struct Rgba { byte R, G, B, A; static Rgba Parse(string hex); }` — `#RRGGBB` → A=255; geçersiz → `FormatException`.
  - `class ThemeDefinition { string Id; Dictionary<string,string> Names; string UnlockType; int UnlockChapter; int CoinPrice; string ProductId; Dictionary<string,Rgba> Colors; TileStyle Tile; BackgroundStyle Background; string Decor; string WinEffect; string SoundPreset; string Name(GameLanguage); Rgba Color(string role); }`
  - `class TileStyle { string Shape = "rounded"; float Radius = 0.18f; bool Glow; }` (`shape`: `rounded|circle|square`)
  - `class BackgroundStyle { string Type = "solid"; Rgba Top; Rgba Bottom; }` (`type`: `solid|gradient`)
  - `static class ThemeParser { static readonly string[] RequiredRoles; ThemeDefinition Parse(string json); }` — eksik rol/geçersiz renk/boş id → `ThemeFormatException(message)`.
  - `class ThemeCatalog { const string DefaultId = "klasik"; ThemeCatalog(IEnumerable<ThemeDefinition>); IReadOnlyList<ThemeDefinition> All; ThemeDefinition Get(string id); bool IsOwned(SaveData, string id); bool CanBuyWithCoins(SaveData, string id); bool BuyWithCoins(SaveData, string id); bool Select(SaveData, string id); ThemeDefinition Selected(SaveData); }`
    - `Get`: bilinmeyen id → `klasik`. `All`: free → chapter → coins → premium, kendi içinde fiyata göre.
    - `CanBuyWithCoins`: sahip değil ve (`coins` türü veya `premium` + `CoinPrice > 0`) ve `Coins >= CoinPrice`. `BuyWithCoins` altını düşer, `Owned`'a ekler.
    - `Select`: sadece sahip olunan; `Selected`: seçili id sahip olunmuyor/yoksa `klasik`.

- [x] **Step 1: Failing testler** (`ThemeTests.cs`)

```csharp
Rgba_Parse: "#538D4E" → (83,141,78,255); "#00000080" → A 128; "538D4E" ve "#12" → FormatException
Parse_ValidKlasik: Resources/Themes/klasik.json okunur (test dosya yolundan: ../../Assets/Resources/Themes/klasik.json) → Id "klasik", UnlockType "free", tüm RequiredRoles var
Parse_AllShippedThemes_AreValid: klasik, orman, neon üçü de Parse edilir; orman UnlockChapter 4; neon UnlockType "premium", CoinPrice 6000, ProductId "theme_neon"
Parse_MissingRole_Throws: klasik JSON'undan "tileCorrect" silinince ThemeFormatException, mesaj "tileCorrect" içerir
Parse_InvalidColor_Throws: "accent":"blue" → ThemeFormatException
Catalog_UnknownId_FallsBackToKlasik
Catalog_OrderIsFreeChapterCoinsPremium
BuyWithCoins_DeductsAndOwns: coins 6000, neon → true, Coins 0, Owned contains "neon"; tekrar → false
BuyWithCoins_NotEnough_ReturnsFalse: coins 5999 → false, Coins değişmez
ChapterTheme_CannotBeBought: orman → CanBuyWithCoins false
Select_OnlyOwned: Select("neon") sahip değilken false, Selected hâlâ "klasik"
SelectedTheme_NotOwned_ResolvesToKlasik: Themes.Selected="neon", Owned=["klasik"] → Selected(data).Id == "klasik"
```

- [x] **Step 2: `dotnet test` → FAIL (tipler yok)**
- [x] **Step 3: Implement + tema JSON'ları.** Renkler: Klasik = mevcut `LetterCell`/`KeyboardKey` renkleri (doğru `#538D4E`, yanlış yer `#B59F3B`, yok `#3A3A3C`, arka plan `#121213`); Orman ve Neon = `.superpowers/brainstorm/*/content/themes.html` taslaklarındaki renkler. Klasik `tile.shape: rounded`, Orman `circle`, Neon `rounded` + `glow: true`; Orman `decor: leaves`, `winEffect: leaves`, `sounds: wood`; Neon `background: gradient`, `winEffect: sparks`, `sounds: synth`; Klasik `winEffect: confetti`, `sounds: soft`. Test csproj'a `<None Include="../../Assets/Resources/Themes/*.json" CopyToOutputDirectory="PreserveNewest" LinkBase="Themes" />` eklenir; testler dosyaları `Themes/` altından okur.
- [x] **Step 4: `dotnet test` → PASS**
- [x] **Step 5: Commit** — `özellik: tema tanımı, ayrıştırıcı ve katalog; Klasik, Orman, Neon temaları`

---

### Task 2: Ayarlar ve cihaz dili (Core + GameSettings)

**Files:**
- Modify: `Assets/Scripts/Core/Language.cs`, `Assets/Scripts/GameSettings.cs`
- Test: `Tests~/Wordys.Core.Tests/LanguageTests.cs`

**Interfaces:**
- Produces:
  - `LanguageInfo.FromSystemLanguage(string unitySystemLanguageName) → GameLanguage` — `"Turkish"` → Turkish, diğer her şey → English.
  - `GameSettings`: `GameLanguage Language { get; set; }` artık `SaveStore.Instance.Data.Settings.Language` üzerinden (null ise `FromSystemLanguage(Application.systemLanguage.ToString())` ile belirlenip kaydedilir); `bool Sound`, `bool Haptics` aynı şekilde; `event Action<GameLanguage> OnLanguageChanged` korunur; `event Action OnSettingsChanged` eklenir. PlayerPrefs "Language" artık okunmaz (Plan 1 migrasyonu zaten taşıdı).
  - SaveStore henüz yokken (`Instance == null`) `Language` getter cihaz dilini döndürür, setter yok sayar.

- [x] **Step 1: Failing test** — `FromSystemLanguage`: "Turkish"→Turkish; "English","German","Unknown",""→English.
- [x] **Step 2: FAIL → Step 3: Implement (Core + GameSettings) → Step 4: PASS + compile-check**
- [x] **Step 5: Commit** — `özellik: dil ve ayarlar kayıt dosyasına taşındı, ilk açılışta cihaz dili`

---

### Task 3: Ana Sayfa ve İstatistik özetleri (Core)

**Files:**
- Create: `Assets/Scripts/Core/HubSummary.cs`
- Test: `Tests~/Wordys.Core.Tests/HubSummaryTests.cs`

**Interfaces:**
- Produces:
  - `class ChapterProgress { int Chapter; int Done; int Total = 25; int LevelsToChest; }`
  - `class DailyStatus { bool PlayedToday; bool Won; int Streak; int SecondsUntilNext; }`
  - `static class HubSummary { ChapterProgress Chapter(JourneyState j); DailyStatus Daily(DailyState d, DateTime now); int WinPercent(ModeStats s); }`
    - `Chapter`: level L → Chapter `(L−1)/25+1`, Done `(L−1)%25`, LevelsToChest `25−Done`.
    - `Daily`: `PlayedToday = LastPlayedDay == DayNumber(now)`; gösterilen `Streak` = `LastPlayedDay >= today−1 ? Streak : 0`; `SecondsUntilNext` = yerel gece yarısına kalan saniye, en az 0.
    - `WinPercent`: `Played == 0 ? 0 : round(100·Wins/Played)` (AwayFromZero).

- [x] **Step 1: Failing testler**

```csharp
Chapter_Level1: (1, 0, 25, 25); Chapter_Level37: (2, 11, 25, 14); Chapter_Level25: (1, 24, 25, 1); Chapter_Level26: (2, 0, 25, 25)
Daily_NotPlayed / Daily_PlayedToday_Won
Daily_StreakShownZero_AfterMissedDay: LastPlayedDay = today−2, Streak 5 → 0
Daily_SecondsUntilNext: 2026-12-10 23:59:30 → 30; 2026-12-10 00:00:00 → 86400
Daily_SecondsUntilNext_NeverNegative
WinPercent: (0,0)→0; (3,2)→67; (8,1)→13
```

- [x] **Step 2–4: FAIL → Implement → PASS.**
- [x] **Step 5: Commit** — `özellik: ana sayfa için bölüm, günlük kelime ve istatistik özetleri`

---

### Task 4: Harf ele ipucu (Core)

**Files:**
- Create: `Assets/Scripts/Core/EliminateHint.cs`
- Test: `Tests~/Wordys.Core.Tests/EliminateHintTests.cs`

**Interfaces:**
- Produces: `static class EliminateHint { const int Count = 3; List<char> Pick(string target, GameLanguage lang, ICollection<char> alreadyAbsent, Random rng); }` — alfabede olup hedefte olmayan ve `alreadyAbsent`'te olmayan harflerden en fazla 3 tane, rastgele; uygun yoksa boş liste.

- [x] **Step 1: Failing testler**

```csharp
Pick_ReturnsThreeLettersNotInTarget: target "KALEM", tr → 3 farklı harf, hiçbiri K/A/L/E/M değil, hepsi Türkçe alfabede
Pick_SkipsAlreadyAbsent: alreadyAbsent = alfabedeki hedef dışı harflerin 2'si hariç hepsi → dönen liste tam o 2 harf
Pick_NothingLeft_ReturnsEmpty
Pick_English_UsesEnglishAlphabet: "APPLE", en → hiçbiri Ç/Ğ/İ/Ö/Ş/Ü değil
```

- [x] **Step 2–4: FAIL → Implement → PASS.**
- [x] **Step 5: Commit** — `özellik: yanlış harfleri eleyen ipucu kuralı`

---

### Task 5: Kodla üretilen görseller, sesler ve titreşim (Unity)

**Files:**
- Create: `Assets/Scripts/Visual/SpriteFactory.cs`, `Assets/Scripts/Audio/SfxPlayer.cs`, `Assets/Scripts/Audio/Haptics.cs`

**Interfaces:**
- Produces:
  - `static class SpriteFactory { Sprite RoundedRect(float radius01); Sprite Circle(); Sprite VerticalGradient(Color top, Color bottom); Sprite Leaf(); Sprite Star(); Sprite Bubble(); Sprite Confetti(); }` — 128 px dokular, 9-slice kenarlıklı (`Sprite.Create(..., border)`), sonuçlar anahtarla önbelleğe alınır.
  - `enum Sfx { Key, Delete, Invalid, Flip, Win, Lose, Coin, Chest, Button }`
  - `class SfxPlayer : MonoBehaviour { static SfxPlayer Instance; void Play(Sfx s); void SetPreset(string preset); }` — `AudioClip.Create` ile sentezlenmiş kısa sesler (sinüs/üçgen + zarf); preset `soft` (sinüs, yumuşak), `wood` (kısa üçgen, tok), `synth` (kare + hafif detune). `GameSettings.Sound` kapalıysa çalmaz. `AppUI` oluşturur.
  - `static class Haptics { void Light(); void Success(); }` — Android'de `Handheld.Vibrate()` yalnızca `Success`; `GameSettings.Haptics` kapalıysa hiçbir şey.

- [x] **Step 1: Implement** (saf Unity; mantık testi yok — çıktı görsel/işitsel). `python tools/unity_compile_check.py` → `0 Error(s)`.
- [x] **Step 2: Commit** — `özellik: kodla üretilen kutu/arka plan görselleri, tema sesleri ve titreşim`

---

### Task 6: Tema yöneticisi ve temalanan bileşenler (Unity)

**Files:**
- Create: `Assets/Scripts/Themes/ThemeManager.cs`, `Assets/Scripts/Themes/ThemedGraphic.cs`, `Assets/Scripts/Themes/ThemeColors.cs`
- Modify: `Assets/Scripts/UI/LetterCell.cs`, `Assets/Scripts/UI/KeyboardKey.cs`

**Interfaces:**
- Consumes: Task 1 `ThemeCatalog`, Task 5 `SpriteFactory`, `SfxPlayer`.
- Produces:
  - `class ThemeManager : MonoBehaviour { static ThemeManager Instance; ThemeCatalog Catalog; ThemeDefinition Current; event Action<ThemeDefinition> OnThemeChanged; void Apply(string id); void Preview(string id); void EndPreview(); }` — `Resources.LoadAll<TextAsset>("Themes")`; ayrıştırılamayan dosya `Debug.LogError` ile atlanır; hiç tema yüklenemezse koddaki gömülü Klasik kullanılır. Açılışta `Catalog.Selected(save)` uygulanır. `Apply` seçimi kaydeder; `Preview` kaydetmeden uygular.
  - `static class ThemeColors { Color Get(string role); Color ToColor(this Rgba c); }`
  - `class ThemedGraphic : MonoBehaviour { string role; bool tileSprite; }` — `Graphic.color`'ı (Image/TMP) role göre ayarlar; `tileSprite` true ise temanın kutu şeklini (`SpriteFactory`) Image'a koyar; `OnEnable` + `OnThemeChanged`'de yenilenir. Kod: `ThemedGraphic.Attach(GameObject go, string role, bool tileSprite = false)`.
  - `LetterCell` ve `KeyboardKey`: sabit renk alanları kaldırılır, renkler `ThemeColors.Get("tileCorrect")` vb.'den; tema değişince mevcut durum yeniden boyanır; `LetterCell` kutu şekli temadan; Neon `glow` → `Outline` rengi = durum rengi, `effectDistance (3,3)`.

- [x] **Step 1: Implement**, compile-check `0 Error(s)`.
- [x] **Step 2: Commit** — `özellik: tema yöneticisi; ızgara ve klavye temaya göre boyanıyor`

---

### Task 7: Arayüz kiti ve ekran yönlendirici (Unity)

**Files:**
- Create: `Assets/Scripts/AppUI/UIKit.cs`, `Assets/Scripts/AppUI/AppUI.cs`, `Assets/Scripts/AppUI/ScreenBase.cs`, `Assets/Scripts/AppUI/BottomNav.cs`, `Assets/Scripts/AppUI/TopBar.cs`

**Interfaces:**
- Produces:
  - `static class UIKit` — hepsi temalı (`ThemedGraphic`) nesne üretir: `RectTransform Panel(Transform parent, string role, string name)`, `TMP_Text Label(Transform parent, string text, float size, string role = "textPrimary", TextAlignmentOptions align = Center)`, `Button Button(Transform parent, string text, Action onClick, string role = "accent", string textRole = "accentText")`, `RectTransform Card(Transform parent)`, `Image ProgressBar(Transform parent, out Image fill)`, `RectTransform VStack(Transform parent, float spacing, RectOffset padding)`, `RectTransform HStack(...)`, `ScrollRect ScrollList(Transform parent, out RectTransform content)`, `void Stretch(RectTransform rt, float left = 0, float top = 0, float right = 0, float bottom = 0)`; font = mevcut TMP varsayılan font.
  - `enum AppScreen { Home, Shop, Themes, Stats, Settings, Game }`
  - `abstract class ScreenBase : MonoBehaviour { abstract AppScreen Id; abstract void Build(RectTransform root); virtual void OnShow(); virtual void OnHide(); }`
  - `class AppUI : MonoBehaviour { static AppUI Instance; void Show(AppScreen s); void ShowGame(); void ShowHome(); AppScreen Current; PopupHost Popups; }`
    - `[RuntimeInitializeOnLoadMethod(AfterSceneLoad)]` ile kendini oluşturur (Screen Space Overlay Canvas, `CanvasScaler` 1080×1920 match 0.5, `GraphicRaycaster`, sort order 10; EventSystem yoksa oluşturur). `SfxPlayer`, `ThemeManager` de burada eklenir.
    - Eski nesneleri gizler: `Canvas/MainMenuPanel`, kök `Canvas/StatsPanel`, `Canvas/CoinText`, `Canvas/AdBanner`, `Canvas/GamePanel/PopupCanvas`.
    - `ShowGame`: AppUI ekranlarını gizler, `GamePanel`'i açar (oyun ekranı üst çubuğu AppUI içinde kalır — Task 9). `ShowHome`: tersi.
    - Android geri tuşu (Input System `Keyboard.current.escapeKey`): Global Constraints'teki sıra.
  - `class BottomNav` — 4 sekme (Ana Sayfa · Mağaza · Temalar · İstatistik), seçili sekme `accent`, diğerleri `textSecondary`; oyun ekranında gizli.
  - `class TopBar` — sol: altın (coin rengi daire + sayı), seri (`streak_n`); sağ: ayarlar düğmesi ("⚙" yerine metin "AYARLAR"/"SETTINGS" — emoji yok). `CoinManager.OnCoinChange` ile güncellenir.
  - `MainMenuController.ShowMenu()` → `AppUI.Instance.ShowHome()`; `ShowGame()` → `AppUI.Instance.ShowGame()` (GameManager'ın mevcut çağrıları çalışmaya devam eder). Eski geçici düğme bağlama kodu silinir.

- [x] **Step 1: Implement**, compile-check.
- [x] **Step 2: Commit** — `özellik: koddan kurulan arayüz kiti, ekran yönlendirici, alt menü ve üst çubuk`

---

### Task 8: Ana Sayfa ve günlük ödül penceresi (Unity)

**Files:**
- Create: `Assets/Scripts/AppUI/Screens/HomeScreen.cs`, `Assets/Scripts/AppUI/PopupHost.cs`, `Assets/Scripts/AppUI/Popups/DailyRewardPopup.cs`, `Assets/Scripts/AppUI/Popups/FreePlayPopup.cs`
- Modify: `Assets/Scripts/Localization.cs`

**Interfaces:**
- Consumes: Task 3 `HubSummary`, Plan 1 `LoginCalendar`, `Chests.ForLoginDay7`, `GameManager.StartJourney/StartDaily/StartFreePlay`.
- Produces:
  - `class PopupHost : MonoBehaviour { void Show(Popup p); void CloseTop(); bool IsOpen; }`, `abstract class Popup : MonoBehaviour { abstract void Build(RectTransform card); }` — karartma arka planı + ortada kart; geri tuşu `CloseTop`.
  - `HomeScreen` (spec §9 B): logo "WORDYS"; bölüm kartı (`chapter_card` "Bölüm {0}", ilerleme çubuğu `Done/25`, `levels_to_chest` "Sandığa {0} seviye"); büyük `play_level` düğmesi (zor seviyede altında `hard_level_hint`); 2×2 kartlar: Günün Kelimesi (durum: `daily_ready` / `daily_done` + sayaç `daily_next` "Yeni kelime {0:hh\:mm\:ss}"), Günlük Ödül (`login_day` "{0}. gün" / `login_claimed`), Serbest Oyun (açık uzunluklar "4 · 5 · 6"), Başarımlar (`coming_soon`, pasif). Altta banner yeri (`ad_area`, 1.0'da yer tutucu; `AdsRemoved` ise gizli). Kartlar `OnShow`'da ve 1 sn'de bir (sayaç) yenilenir; gün değişince Günün Kelimesi/ödül durumu yeniden hesaplanır.
  - Ana Sayfa ilk kez gösterildiğinde (uygulama açılışı) `LoginCalendar.GetStatus(...).CanClaim` ise `DailyRewardPopup` otomatik açılır: 7 günlük şerit (alınan günler işaretli), "AL" düğmesi → `Claim`; 1–6. gün `economy.LoginRewards[day−1]` altın, 7. gün `Chests.ForLoginDay7()` (`JourneyProgress.ApplyChest`); `SfxPlayer.Play(Coin/Chest)`; kayıt.
  - `FreePlayPopup`: açık uzunluklar için düğmeler → `GameManager.StartFreePlay(n)`; kilitli olanlar pasif ve "Seviye {0}'de açılır".

- [x] **Step 1: Implement**, compile-check.
- [x] **Step 2: Commit** — `özellik: yeni ana sayfa, günlük ödül ve serbest oyun pencereleri`

---

### Task 9: Oyun ekranı ve sonuç pencereleri (Unity)

**Files:**
- Create: `Assets/Scripts/AppUI/GameHud.cs`, `Assets/Scripts/AppUI/Popups/ResultPopup.cs`, `Assets/Scripts/AppUI/Popups/ExtraGuessPopup.cs`, `Assets/Scripts/Platform/ShareService.cs`
- Modify: `Assets/Scripts/PopupController.cs` (içi yeni pencerelere yönlendirilir), `Assets/Scripts/HintManager.cs`, `Assets/Scripts/KeyboardManager.cs`, `Assets/Scripts/GameManager.cs`

**Interfaces:**
- Consumes: Task 4 `EliminateHint`, Task 7 `PopupHost`, Plan 1 `RoundResult`.
- Produces:
  - `GameHud` (AppUI içinde, sadece oyun ekranında görünür): sol üst geri ("<"), orta başlık (yolculukta `level` + bölüm, zor seviyede `danger` renkli `hard_level` "ZOR SEVİYE"), sağ altın; ızgaranın üstünde iki ipucu düğmesi: `hint_reveal` "Harf Göster (50)" ve `hint_eliminate` "Harf Ele (30)"; jeton varsa etiket `hint_token` "{0} jeton". Sahnedeki eski `Hint` ve `BackBtn` gizlenir; `GameLayout/TitleText` ve `LevelText` gizlenir.
  - `KeyboardManager.MarkAbsent(IEnumerable<char> letters)`; `KeyboardManager.KnownAbsent → ICollection<char>`.
  - `HintManager.UseEliminate()`: `EliminateHint.Pick` boşsa hiçbir şey harcamaz ve düğmeyi pasifleştirir; değilse jeton → yoksa 30 altın; `KeyboardManager.MarkAbsent`.
  - `ResultPopup`: kazanma (`congrats`, kelime büyük harfle, altın, seri, sandık satırları; `next_level` / `main_menu`), kaybetme (`you_lost`, kelime; `new_word` / `main_menu`), Günün Kelimesi'nde ayrıca `share` "PAYLAŞ" düğmesi; reklam düğmesi "2× altın (reklam)" görünür ama pasif (`coming_soon`).
  - `ExtraGuessPopup`: Plan 1'deki teklif (80 altın / vazgeç) + pasif "Reklam izle" düğmesi.
  - `PopupController.ShowWin/ShowLose/ShowExtraGuessOffer` imzaları aynı kalır, içleri `AppUI.Instance.Popups.Show(...)` çağırır; `OnContinue/OnMainMenu` korunur.
  - `static class ShareService { void ShareText(string text); }` — Android: `Intent.ACTION_SEND` (`AndroidJavaClass/Object`, `Intent.createChooser`); diğer platformlar: panoya kopyala + `copied` bildirimi. `GameManager.ShowResult`'taki otomatik pano kopyalama kaldırılır.

- [x] **Step 1: Implement**, compile-check.
- [x] **Step 2: Commit** — `özellik: yeni oyun ekranı üst çubuğu, iki ipucu, sonuç pencereleri ve paylaşım`

---

### Task 10: Temalar, Mağaza, İstatistik ve Ayarlar ekranları (Unity)

**Files:**
- Create: `Assets/Scripts/AppUI/Screens/ThemesScreen.cs`, `ShopScreen.cs`, `StatsScreen.cs`, `SettingsScreen.cs`

**Interfaces:**
- Consumes: Task 1 `ThemeCatalog`, Task 2 `GameSettings`, Task 3 `HubSummary.WinPercent`, Task 6 `ThemeManager`.
- Produces:
  - `ThemesScreen`: kaydırılabilir liste; her kart temanın kendi renkleriyle 5 kutuluk mini önizleme (K-A-L-E-M: doğru/yanlış yer/yok karışık), ad (`Name(lang)`), durum: `selected` "SEÇİLİ" / `select` "SEÇ" / `buy_coins` "{0} altın" / `unlock_chapter` "Bölüm {0} ödülü" / premium: `premium` "Mağazada" (Plan 3) + coin fiyatı varsa `buy_coins`. Karta dokunmak 3 sn `Preview`; `BuyWithCoins` + `Apply` + `SfxPlayer.Play(Coin)`.
  - `ShopScreen`: "Reklamları Kaldır" ve "Neon Teması" kartları, fiyat yerine `coming_soon`, pasif; `restore` "Satın almaları geri yükle" pasif.
  - `StatsScreen`: üç bölüm — Yolculuk (seviye, en yüksek seviye, oyun, kazanma %, seri, en iyi seri, 6 çubuklu tahmin dağılımı), Günün Kelimesi (oyun, kazanma %, seri, en iyi seri), Serbest Oyun (uzunluk başına oyun/kazanma). Mevcut dil için.
  - `SettingsScreen` (TopBar'dan açılır, geri ile kapanır): Dil (TÜRKÇE / ENGLISH iki düğme), Ses (aç/kapa), Titreşim (aç/kapa), `privacy` "Gizlilik politikası" (pasif, Plan 3 URL), sürüm `Application.version`; yalnızca `UNITY_EDITOR || DEVELOPMENT_BUILD` iken görünen test düğmesi "+1000 altın" (`CoinManager.AddTestCoins`).

- [x] **Step 1: Implement**, compile-check.
- [x] **Step 2: Commit** — `özellik: temalar, mağaza, istatistik ve ayarlar ekranları`

---

### Task 11: Oyun hissi — animasyonlar, efektler, ses (Unity)

**Files:**
- Create: `Assets/Scripts/Visual/Tween.cs`, `Assets/Scripts/Visual/Effects.cs`, `Assets/Scripts/Visual/DecorLayer.cs`
- Modify: `Assets/Scripts/UI/LetterCell.cs`, `Assets/Scripts/GridManager.cs`, `Assets/Scripts/UI/KeyboardKey.cs`, `Assets/Scripts/AppUI/GameHud.cs`, `Assets/Scripts/AppUI/Popups/ResultPopup.cs`

**Interfaces:**
- Produces:
  - `static class Tween` — coroutine tabanlı, `MonoBehaviour` host ile: `Scale(Transform, Vector3 to, float dur, Ease)`, `Move(RectTransform, Vector2 to, float dur, Ease)`, `Fade(CanvasGroup, float to, float dur)`, `Punch(Transform, float amount, float dur)`; `enum Ease { Linear, OutQuad, OutBack, InOutSine }`.
  - `LetterCell.Pop()` (harf yazılınca 1.0→1.12→1.0, 0.08 sn), `LetterCell.Flip(LetterState state, float delay)` (y ekseninde 1→0 ölçek, ortada renk değişir, 0→1; toplam 0.3 sn), `LetterCell.Bounce(float delay)`.
  - `GridManager.SubmitRow`: durumlar hemen hesaplanır ama kutular `Flip` ile **0.25 sn arayla** sırayla çevrilir; animasyon bitene kadar `inputLocked = true` (AddLetter/RemoveLetter/SubmitRow/ipucu yok sayılır); klavye renkleri ve `GameManager.OnWin/OnLastRowFailed` animasyon **bittikten sonra**. `ReplayGuesses` animasyonsuz kalır. Geçersiz kelimede mevcut sallanma + `SfxPlayer.Play(Invalid)` + `Haptics.Light()` + kısa `toast` "Sözlükte yok"/"Not in word list" (`not_in_list`).
  - `Effects.WinBurst(RectTransform area, ThemeDefinition theme)` — `confetti|leaves|sparks`: 40 parçacık (Image + `SpriteFactory`), rastgele yön/dönüş/yerçekimi, 1.2 sn, sonra yok olur. Kazanınca satır kutuları sırayla `Bounce` + `WinBurst` + `Sfx.Win` + `Haptics.Success`.
  - `Effects.CoinFly(RectTransform from, RectTransform to, int count)` — sonuç penceresinde altın simgeleri üst çubuktaki sayaca uçar, her biri `Sfx.Coin`.
  - `Effects.Toast(string text)` — üstte 1.5 sn görünen yazı (seviye atlama `level_up` "Seviye {0}!", kopyalandı, sözlükte yok).
  - `DecorLayer` — temanın `decor`'una göre (leaves/stars/bubbles; `none` → yok) arka planda yavaş süzülen 8–12 parçacık; `ThemeManager.OnThemeChanged`'de yeniden kurulur; arka plan `Background` (solid/gradient) AppUI'nin en altında.
  - Tuş basımında `Sfx.Key`, silmede `Sfx.Delete`, çevirmede `Sfx.Flip`; düğmelerde `Sfx.Button`.

- [x] **Step 1: Implement**, compile-check.
- [ ] **Step 2: Kullanıcıyla Play modu kontrolü** — (a) açılışta günlük ödül penceresi, AL → altın arttı; (b) Ana Sayfa kartları (bölüm çubuğu, Günün Kelimesi durumu, sayaç) doğru; (c) OYNA → harfler pop, Enter → kutular sırayla çevriliyor, bu sırada yazılamıyor; (d) kazan → zıplama + konfeti + ses + titreşim, sonuç penceresinde altın uçuyor; (e) Harf Ele → 3 tuş griye döndü, 30 altın düştü; (f) Temalar → Neon önizleme 3 sn, 6000 altınla al (test altın düğmesi yok: geçici olarak `AddTestCoins` için Ayarlar'da sadece Editor'da görünen "+1000 altın" düğmesi) → tüm ekran neon; (g) Ayarlar → dil değiştir, ses kapat; (h) Android geri tuşu sırası; (i) Günün Kelimesi bitir → PAYLAŞ.
- [x] **Step 3: Commit** — `özellik: çevirme, zıplama, konfeti, altın uçuşu, dekor ve sesler`

---

## Self-Review notları

- Spec kapsaması: §8.1–8.3 (Task 1, 5, 6, 10), §9 ekranlar (Task 7–10), §10 his (Task 11), §7.2 günlük ödül penceresi (Task 8), §7.3 harf ele (Task 4, 9), §6.2 paylaşım (Task 9). Başarımlar 1.1 (spec §15) — kart "Yakında". Reklam/IAP düğmeleri pasif → Plan 3. Müzik: spec §9 "müzik" ayarı → **bu planda yok** (müzik varlığı yok; Plan 3'te ses varlıklarıyla birlikte değerlendirilir) — Task 10'da sadece Ses ve Titreşim.
- Yazı tipi: tüm temalar mevcut LiberationSans SDF'i kullanır (Türkçe harfler var); tema JSON'unda `font` alanı ileride eklenebilir. Spec §8.1 "yazı tipi" bu planda tema başına değişmez — bilinçli kapsam kararı.
- Eski sahne nesneleri silinmez, gizlenir (Unity açıkken YAML düzenlemesi yok). Kalıcı temizlik: Unity kapalıyken ayrı küçük iş.
