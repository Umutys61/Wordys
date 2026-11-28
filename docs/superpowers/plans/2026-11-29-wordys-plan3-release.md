# Wordys Plan 3 — Reklamlar, Satın Almalar ve Yayın Hazırlığı — Uygulama Planı

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Spec §7.4 (reklamlar), §7.5 (satın almalar), §13 (analitik) ve §14 (yayın hazırlığı) maddelerini kurmak; sonunda imzalı bir AAB çıkıp Play dahili test kanalına yüklenmeye hazır olmak.

**Architecture:** Kurallar `Wordys.Core`'da kalır (satın alma hakları, ödüllü reklam kuralları; `AdPolicy` Plan 1'den hazır) ve `dotnet test` ile test edilir. Reklam, mağaza ve analitik arayüzlerin (`IAdService`, `IStoreService`, `IAnalytics`) arkasındadır; `Services` açılışta platforma göre gerçeğini (AdMob, Unity IAP) ya da sahtesini (Editor) seçer. Böylece Plan 2 ekranlarındaki pasif düğmeler Editor'da sahte servisle denenebilir, cihazda gerçek SDK ile çalışır. Android derlemesi batchmode'dan çağrılabilen bir editor betiğiyle yapılır.

**Tech Stack:** Unity 6000.3.8f1, C# 9, Google Mobile Ads Unity eklentisi (OpenUPM `com.google.ads.mobile`, UMP dahil) + External Dependency Manager, Unity IAP (`com.unity.purchasing` 5.x), NUnit 3 + `dotnet test`.

**Spec:** `docs/superpowers/specs/2026-11-27-wordys-v1-design.md` (§7.4, §7.5, §13, §14, §14.1). Önceki planlar: `2026-11-27-wordys-plan1-core.md`, `2026-11-27-wordys-plan2-ui.md`.

## Global Constraints

- C# 9; `Assets/Scripts/Core/**` içinde `using UnityEngine` yasak.
- Commit mesajları **Türkçe**; Claude/Co-Authored-By satırı **asla** yok.
- Tüm kullanıcı metinleri `L.Get` üzerinden TR + EN; emoji yok.
- Ürün kimlikleri: `remove_ads` (Reklamları Kaldır, tüketilmez), `theme_neon` (Neon teması, tüketilmez; `neon.json` içindeki `productId`).
- Fiyat **asla sabit yazılmaz**; mağazanın yerelleştirilmiş fiyat metni gösterilir; mağaza hazır değilse düğme pasif + `coming_soon` yerine `store_unavailable`.
- Reklam kuralları (spec §7.4): ödüllü = 2× altın, +1 deneme, bedava ipucu (günde en fazla 5); geçiş = seviye 15'ten sonra 4 seviyede bir, yalnızca seviye sonu penceresinden sonra, son 2 dakikada ödüllü izlendiyse yok, Günün Kelimesi'nde asla; banner yalnızca Ana Sayfa'nın altında. `AdsRemoved` → geçiş + banner kapalı, ödüllü kalır. Reklam hazır değilse ödüllü düğme pasif; oyun reklamı **asla beklemez**.
- Editor'da her zaman sahte servis (gerçek SDK çağrılmaz); gerçek AdMob yalnızca cihazda ve `ads_config.json` içindeki kimliklerle. Varsayılan kimlikler Google'ın **test** kimlikleridir.
- Paket adı `com.umutys.wordys` (kullanıcı ilk Play yüklemesinden önce onaylar), şirket adı `Umutys`, IL2CPP, ARM64 + ARMv7, min API 25, hedef API = kurulu en yüksek, çıktı AAB.
- İmza anahtarı ve parolaları **depoya girmez**; `%USERPROFILE%\.wordys\` altında durur, derleme betiği ortam değişkenlerinden okur.
- Her Unity değişikliğinden sonra `python tools/unity_compile_check.py` → `0 Error(s)`; her Core değişikliğinden sonra `dotnet test "Tests~/Wordys.Core.Tests"` → hepsi geçer. Paket eklenen görevlerde ayrıca Unity batchmode açılışı hatasız olmalı.

## Review Focus

1. **Aynı ödülün iki kez alınması** (2× altın düğmesine reklam bitmeden tekrar basmak, pencere kapanıp açılması): ödül bir kez verilir → Task 2 `ResultPopup` bayrağı + düğme ilk basışta pasif; Task 1 `RewardedRules_DoubleCoins_OnlyOnce`.
2. **Satın almanın iki kez işlenmesi / geri yüklemede tekrar** (açılışta mağaza eski satın almayı bildirir): hak bir kez eklenir, altın vs. çoğalmaz → Task 1 `Apply_Twice_NoDuplicate`.
3. **Reklam yüklenemedi / internet yok**: ödüllü düğmeler pasif, geçiş reklamı atlanır, oyun akışı hemen devam eder → Task 2 sahte servis `Unavailable` modu ile; Task 3 yükleme hatasında üstel bekleme ile yeniden deneme.
4. **Rıza (UMP) reddedildi veya form açılamadı**: reklamlar kişiselleştirilmemiş olarak ya da hiç gösterilmez, oyun çökmez → Task 3 rıza akışı `CanRequestAds` false ise reklam yüklenmez.
5. **Günün Kelimesi sonrasında geçiş reklamı**: asla gösterilmez → Plan 1 `AdPolicy` testleri + Task 2 çağrı yerinde `isDailyMode` geçilir.

---

### Task 1: Satın alma hakları ve ödüllü reklam kuralları (Core)

**Files:**
- Create: `Assets/Scripts/Core/Entitlements.cs`, `Assets/Scripts/Core/RewardedRules.cs`
- Modify: `Assets/Scripts/Core/Themes/ThemeCatalog.cs`
- Test: `Tests~/Wordys.Core.Tests/PurchaseTests.cs`

**Interfaces:**
- Produces:
  - `static class Entitlements { const string RemoveAds = "remove_ads"; static bool Apply(SaveData d, ThemeCatalog catalog, string productId); }` — `remove_ads` → `AdsRemoved = true`; `productId`'si eşleşen tema → `Themes.Owned`'a eklenir; değişiklik olduysa `true`, bilinmeyen ürün veya zaten sahip → `false`.
  - `ThemeCatalog.ThemeForProduct(string productId) → ThemeDefinition` (yoksa `null`).
  - `class RoundRewardState { bool DoubleCoinsClaimed; }`, `static class RewardedRules { static bool CanDoubleCoins(int coinsEarned, bool alreadyPlayed, RoundRewardState s); static int ClaimDoubleCoins(SaveData d, int coinsEarned, RoundRewardState s); }` — ikinci çağrı 0 döner ve altın eklemez.

- [ ] **Step 1: Failing testler** — `Apply_RemoveAds_SetsFlag`, `Apply_NeonProduct_OwnsNeon` (gerçek `neon.json` ile), `Apply_Unknown_ReturnsFalse`, `Apply_Twice_NoDuplicate` (Owned'da tek `neon`, ikinci çağrı `false`), `ThemeForProduct_Unknown_Null`, `RewardedRules_DoubleCoins_OnlyOnce` (ilk çağrı +N, ikinci 0), `RewardedRules_NoCoins_CannotDouble`, `RewardedRules_AlreadyPlayed_CannotDouble`.
- [ ] **Step 2: `dotnet test` → FAIL**
- [ ] **Step 3: Implement**
- [ ] **Step 4: `dotnet test` → PASS**
- [ ] **Step 5: Commit** — `özellik: satın alma hakları ve ödüllü reklam kuralları`

---

### Task 2: Servis arayüzleri, sahte servisler ve arayüz bağlantıları (Unity)

**Files:**
- Create: `Assets/Scripts/Platform/IAdService.cs`, `IStoreService.cs`, `IAnalytics.cs`, `Services.cs`, `FakeAdService.cs`, `FakeStoreService.cs`, `LogAnalytics.cs`
- Modify: `AppUI.cs`, `HomeScreen.cs`, `ShopScreen.cs`, `ThemesScreen.cs`, `ResultPopup.cs`, `ExtraGuessPopup.cs`, `GameHud.cs`, `PopupController.cs`, `GameManager.cs`, `Localization.cs`

**Interfaces:**
- Consumes: Task 1 `Entitlements`, `RewardedRules`; Plan 1 `AdPolicy`.
- Produces:
  - `interface IAdService { void Initialize(); bool RewardedReady { get; } void ShowRewarded(Action<bool> onDone); bool InterstitialReady { get; } void ShowInterstitial(Action onClosed); void SetBanner(bool visible); bool PrivacyOptionsRequired { get; } void ShowPrivacyOptions(); event Action OnStateChanged; }` — `onDone(true)` yalnızca ödül kazanıldıysa; geri çağrılar ana iş parçacığında.
  - `interface IStoreService { void Initialize(); bool Ready { get; } string PriceOf(string productId); void Buy(string productId, Action<bool> onDone); void Restore(Action<bool> onDone); event Action OnStateChanged; event Action<string> OnEntitlement; }` — `OnEntitlement(productId)` satın almada **ve** açılışta/geri yüklemede bulunan her eski satın almada.
  - `interface IAnalytics { void Log(string eventName, params (string key, object value)[] p); }`
  - `static class Services { static IAdService Ads; static IStoreService Store; static IAnalytics Analytics; static void Init(); }` — `AppUI.Awake` çağırır; Editor → `FakeAdService`/`FakeStoreService`; cihaz → Task 3/4 gerçekleri (`#if WORDYS_ADMOB` / `#if WORDYS_IAP`), yoksa reklamsız/mağazasız `FakeAdService(unavailable: true)`. `Services` `Store.OnEntitlement`'ı `Entitlements.Apply` + `MarkDirty` + `ThemeManager.Refresh` + `Analytics.Log("purchase")`'a bağlar.
  - `FakeAdService`: ödüllü/geçiş 1 sn sonra biter ve üstte `test_ad` bildirimi gösterir; `unavailable` modunda hiçbir şey hazır değildir. `FakeStoreService`: fiyatlar `"₺49,99"` gibi örnek metinler, `Buy` başarılı.
  - Bağlantılar: `ResultPopup` "2× altın" → `RewardedRules.ClaimDoubleCoins` (düğme ilk basışta pasif, reklam hazır değilse pasif); `ExtraGuessPopup` "Reklam izle" → `GameManager.GrantExtraGuessFree()` (altın harcamadan `AddRow`); `GameHud` üçüncü düğme `hint_free_ad` "Bedava ipucu (reklam)" → `AdPolicy.CanWatchFreeHintAd` ise reklam, sonunda `HintTokens++` + `OnFreeHintAdWatched`; her ödüllüde `AdPolicy.OnRewardedWatched`. `PopupController.OnContinue/OnMainMenu`: yolculuk seviyesi bittiyse `AdPolicy.ShouldShowInterstitial(..., completedLevel, isDailyMode, AdsRemoved, now)` → göster, kapanınca `OnInterstitialShown` ve devam; hazır değilse hemen devam. `HomeScreen`: `OnShow` → `SetBanner(!AdsRemoved)`, `OnHide` → `SetBanner(false)`; yer tutucu yalnızca Editor'da. `ShopScreen`: ürün kartları `PriceOf` ile, `Buy`; sahipse `owned` "SAHİPSİN"; `restore` → `Restore`. `ThemesScreen`: premium tema düğmesi mağaza fiyatıyla satın alır (altın seçeneği yanında kalır). Analitik olayları: `level_end` (level, won, guesses), `daily_end` (won), `ad_rewarded` (kind), `ad_interstitial`, `purchase` (product).

- [ ] **Step 1: Implement**, compile-check `0 Error(s)`.
- [ ] **Step 2: Commit** — `özellik: reklam ve mağaza servis arayüzleri, sahte servisler ve düğme bağlantıları`

---

### Task 3: AdMob ve UMP rıza formu (Unity)

**Files:**
- Modify: `Packages/manifest.json` (OpenUPM kayıt defteri `https://package.openupm.com`, kapsamlar `com.google.ads.mobile`, `com.google.external-dependency-manager`)
- Create: `Assets/Scripts/Platform/AdMobAdService.cs`, `Assets/Resources/ads_config.json`, `Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset` (eklentinin kendi ayarı; Android uygulama kimliği)

**Interfaces:**
- Consumes: Task 2 `IAdService`.
- Produces: `class AdMobAdService : IAdService` (`#if WORDYS_ADMOB && UNITY_ANDROID && !UNITY_EDITOR`; `WORDYS_ADMOB` Android scripting define'ı). Sıra: `ConsentInformation.Update` → `ConsentForm.LoadAndShowConsentFormIfRequired` → `CanRequestAds` ise `MobileAds.Initialize` → ödüllü + geçiş yükle (hata → 5, 10, 20… en fazla 120 sn bekleyip tekrar) → banner `AdSize.Banner`, `AdPosition.Bottom`, yalnızca `SetBanner(true)` iken. `ads_config.json`: `{ "appId": "ca-app-pub-3940256099942544~3347511713", "rewarded": "ca-app-pub-3940256099942544/5224354917", "interstitial": "ca-app-pub-3940256099942544/1033173712", "banner": "ca-app-pub-3940256099942544/6300978111" }` (Google test kimlikleri; kullanıcı gerçek kimlikleri yayından önce koyar). `SettingsScreen`: `PrivacyOptionsRequired` ise `privacy_options` "Gizlilik seçenekleri" düğmesi → `ShowPrivacyOptions`.

- [ ] **Step 1: Paketleri ekle**, Unity batchmode açılışı hatasız; eklentinin API'si `Library/PackageCache` içinden doğrulanır.
- [ ] **Step 2: Implement**, compile-check + batchmode.
- [ ] **Step 3: Commit** — `özellik: AdMob reklamları ve UMP rıza formu`

---

### Task 4: Unity IAP ile satın almalar (Unity)

**Files:**
- Modify: `Packages/manifest.json` (`com.unity.purchasing`)
- Create: `Assets/Scripts/Platform/UnityStoreService.cs`

**Interfaces:**
- Consumes: Task 2 `IStoreService`, Task 1 `Entitlements.RemoveAds`.
- Produces: `class UnityStoreService : IStoreService` (`#if WORDYS_IAP && !UNITY_EDITOR`) — iki tüketilmez ürün (`remove_ads`, `theme_neon`); bağlanınca ürünleri ve mevcut satın almaları çeker (her biri `OnEntitlement`); `PriceOf` = ürünün yerelleştirilmiş fiyat metni, yoksa `null`; satın alma onaylanınca (`Confirm`) `OnEntitlement`; `Restore` = satın almaları yeniden çek. Bağlantı koparsa `Ready = false`, 30 sn sonra yeniden bağlan.

- [ ] **Step 1: Paketi ekle**, batchmode hatasız; API `Library/PackageCache` içinden doğrulanır.
- [ ] **Step 2: Implement**, compile-check + batchmode.
- [ ] **Step 3: Commit** — `özellik: Unity IAP ile Reklamları Kaldır ve Neon satın alması`

---

### Task 5: Android derleme hattı (Unity + araçlar)

**Files:**
- Create: `Assets/Editor/BuildScript.cs`, `tools/build_android.ps1`, `Assets/Textures/AppIcon.png` (koddan/betikten üretilmiş 1024 px ikon)
- Modify: `ProjectSettings/ProjectSettings.asset` (yalnızca Unity API'si ile, `BuildScript.ApplyPlayerSettings`), `.gitignore` (`Builds/`)

**Interfaces:**
- Produces: `Wordys.EditorTools.BuildScript.BuildAndroid()` — `-executeMethod` ile; `ApplyPlayerSettings()` (Global Constraints'teki değerler + `bundleVersion` / `AndroidBundleVersionCode` komut satırından `-versionName`, `-versionCode`), `EditorUserBuildSettings.buildAppBundle = true`, imza bilgisi ortam değişkenlerinden: `WORDYS_KEYSTORE`, `WORDYS_KEYSTORE_PASS`, `WORDYS_KEY_ALIAS`, `WORDYS_KEY_PASS`; çıktı `Builds/Wordys-{versionName}-{versionCode}.aab`; hata olursa `EditorApplication.Exit(1)`. `tools/build_android.ps1`: anahtar yoksa Unity'nin OpenJDK `keytool`'u ile `%USERPROFILE%\.wordys\upload.keystore` üretir (parola rastgele, `%USERPROFILE%\.wordys\keystore.txt`), ortam değişkenlerini kurar, Unity'yi batchmode çalıştırır.

- [ ] **Step 1: Implement**, compile-check.
- [ ] **Step 2: `powershell tools/build_android.ps1 -VersionName 1.0.0 -VersionCode 1`** → `Builds/Wordys-1.0.0-1.aab` oluşur, log'da `Build succeeded`.
- [ ] **Step 3: Commit** — `özellik: imzalı Android AAB derleme betiği ve uygulama ikonu`

---

### Task 6: Yayın belgeleri ve emeği geçenler (belgeler + Unity)

**Files:**
- Create: `docs/privacy/index.html` (TR + EN gizlilik politikası; AdMob, UMP, analitik, kişisel veri toplanmaz), `docs/store/listing.md` (TR + EN kısa/uzun açıklama), `docs/store/data-safety.md` (Play Veri güvenliği yanıtları), `docs/release-checklist.md` (kullanıcının Play Console / AdMob adımları sırasıyla)
- Modify: `SettingsScreen.cs` (`credits` "Emeği geçenler" penceresi: `docs/wordlists/SOURCES.md`'deki atıf metni; `privacy` düğmesi `Application.OpenURL(PrivacyUrl)`), `Localization.cs`

**Interfaces:**
- Produces: `const string PrivacyUrl` (`SettingsScreen` içinde; GitHub Pages adresi `https://umutys61.github.io/Wordys/privacy/` — kullanıcı Pages'i açınca geçerli olur).

- [ ] **Step 1: Belgeleri yaz; Ayarlar'a emeği geçenler + gizlilik bağlantısı**, compile-check.
- [ ] **Step 2: Commit** — `belge: gizlilik politikası, mağaza metinleri, veri güvenliği ve yayın kontrol listesi`

---

### Kullanıcıya kalanlar (kodla yapılamaz)

- Paket adını onaylamak (`com.umutys.wordys`); Play Console'da uygulamayı oluşturmak, Play App Signing'i açıp `upload.keystore` ile ilk AAB'yi **dahili test**'e yüklemek.
- AdMob'da uygulama + 3 reklam birimi oluşturup kimlikleri `ads_config.json` ve `GoogleMobileAdsSettings`'e koymak (ben koyarım, kimlikleri vermesi yeter); AdMob'da UMP mesajını (GDPR) yayınlamak.
- Play Console'da `remove_ads` ve `theme_neon` ürünlerini oluşturup ülke bazında fiyat girmek.
- GitHub Pages'i açmak (gizlilik politikası adresi), içerik derecelendirmesi ve Veri güvenliği formunu `docs/store/data-safety.md`'ye göre doldurmak, 12 test kullanıcısını eklemek.
- Firebase Analytics (spec §13) için Firebase projesi + `google-services.json` — dosya gelince `IAnalytics` için Firebase uygulaması eklenir; o zamana kadar `LogAnalytics`.

## Self-Review notları

- Spec kapsaması: §7.4 → Task 1–3; §7.5 → Task 1, 2, 4; §13 analitik → Task 2 arayüz + olaylar, Firebase kullanıcı dosyasına bağlı (yukarıda); §14 → Task 3 (UMP), 5 (AAB, imza, hedef API), 6 (gizlilik, mağaza, veri güvenliği, kontrol listesi); §14.1 boru hattı sürümü → Task 5 çıktısı.
- Kelime listesi atıfları (CC BY, CC BY-SA) uygulama içinde gösterilmeli → Task 6 "Emeği geçenler".
- Müzik ayarı yine kapsam dışı (müzik varlığı yok).
