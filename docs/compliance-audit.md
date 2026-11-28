# Wordys 1.0 — Yayın öncesi uyumluluk denetimi

Tarih: 2026-11-28 · Kapsam: Android (Google Play), TR + EN, AdMob + Google Play Billing (Unity IAP 5.6), hesap yok, sunucu yok.
Durum: **PASS** karşılanıyor · **PARTIAL** kısmen · **FAIL** karşılanmıyor · **N/A** geçerli değil · **UNVERIFIED** doğrulanamadı.
Risk: Y = yüksek (yayını engeller / yaptırım), O = orta, D = düşük. Hukuki maddeler hukuki görüş değildir; resmi kaynaktan doğrulanmalı.

Teknik kanıtların çoğu imzalı derlemenin Gradle çıktısından alındı (`Library/Bee/Android/Prj/IL2CPP/Gradle`, 2026-11-28):
birleştirilmiş manifest `launcher/build/intermediates/merged_manifests/release/processReleaseManifest/AndroidManifest.xml`.

## Önce yapılması gerekenler (en riskliden)
1. **Y — Gizlilik politikası ve kullanım koşulları henüz herkese açık değil** (#1, #2, #75). GitHub Pages açılmadan Play gizlilik URL'sini kabul etmez. → Depo › Settings › Pages › `main` / `/docs`.
2. **Y — Wordle benzerliği** (#60, #62). Klasik temanın renkleri (`#538D4E`, `#B59F3B`, `#3A3A3C`) Wordle'ın birebir renkleri; ikon ve tanıtım görseli de bu renkleri kullanıyor. Oyun mekaniği korunmaz ama NYT, Wordle'ın görünümüne çok benzeyen uygulamalara mağazalar üzerinden kaldırma talebi gönderiyor. → Klasik paletini ayırt edici yapmayı öneririm (karar senin).
3. **O — Türkiye'deki kullanıcılar için kişiselleştirilmiş reklam rızası** (#3, #6, #25). UMP rıza formu yalnızca AEA/BK/İsviçre'de çıkıyor; Türkiye'de reklam kimliği açık rıza sorulmadan Google'a (yurt dışına) gidiyor. → Seçenekler: TR'de kişiselleştirilmemiş reklam iste, ya da AdMob'da tüm bölgeler için rıza mesajı yayınla (gelir etkisi var; karar senin).
4. **O — Satın alma doğrulaması yok** (#53). Root'lu cihazda sahte satın alma mümkün. → Unity IAP yerel makbuz doğrulaması (Google Play public key) eklenebilir.
5. **O — AdMob konsolu işleri** (#24, #31): GDPR mesajını yayınla; `app-ads.txt` geliştirici sitesinin **kök** alanında olmalı (`umutys61.github.io` adlı ayrı bir depo gerekir).
6. **O — Tacir durumu** (#78): Reklam + satın alma ile para kazanan geliştirici AB'de büyük olasılıkla "tacir" sayılır; adres/telefon Play'de herkese açık görünür.

## 1. Gizlilik ve yasal uyumluluk
| # | Madde | Durum | Risk | Kanıt / dosya | Çözüm |
|---|---|---|---|---|---|
| 1 | Gizlilik politikası | PARTIAL | Y | `docs/privacy/index.html` (TR+EN, AdMob, IAP, saklama, haklar) | GitHub Pages'i aç; URL: `https://umutys61.github.io/Wordys/privacy/` |
| 2 | Kullanım koşulları | PARTIAL | D | `docs/terms/index.html`; Ayarlar'da menü | Pages ile yayınla |
| 3 | KVKK uyumluluğu | PARTIAL | O | Geliştirici veri toplamıyor (save yalnızca cihazda: `Assets/Scripts/Save/SaveStore.cs`); AdMob reklam kimliği işliyor | Öncelik listesi madde 3 |
| 4 | GDPR uyumluluğu | PARTIAL | O | UMP: `Assets/Scripts/Platform/AdMobAdService.cs` (`ConsentInformation.Update` → `LoadAndShowConsentFormIfRequired` → `CanRequestAds`) | AdMob'da GDPR mesajını yayınla; cihazda AB test cihazıyla dene |
| 5 | KVKK aydınlatma metni | PARTIAL | O | `docs/privacy/index.html#kvkk` | Veri sorumlusu olarak **ad soyad** ekle (KVKK kimlik ister); yayınla |
| 6 | Açık rıza metni | PARTIAL | O | AEA'da UMP; TR'de yok | Öncelik listesi madde 3 |
| 7 | Kullanıcı verilerinin silinmesi | PASS | D | Hesap yok; veri cihazda, kaldırınca silinir; politika bunu söylüyor | — |
| 8 | Rızanın geri alınabilmesi | PARTIAL | D | Ayarlar › "Gizlilik seçenekleri" (`SettingsScreen.cs`, UMP `ShowPrivacyOptionsForm`) yalnızca gerektiğinde görünür | Cihazda AEA test cihazıyla doğrula |
| 9 | Yurt dışına veri aktarımı | PARTIAL | O | Politika ve KVKK metni Google'a (ABD/AB) aktarımı açıklıyor | KVKK m.9 (2024 değişikliği) şartları için hukukçuya danış |
| 10 | VERBİS kaydı | UNVERIFIED | D | Gerçek kişi, çalışan yok, veri işleme ana faaliyet değil → büyük olasılıkla muaf | VERBİS muafiyet kararlarından teyit et |
| 11 | Saklama ve imha süreleri | PASS | D | Politika "Saklama süreleri" bölümü | — |
| 12 | Geliştirici iletişim bilgisi | PASS | D | `umutys.games@gmail.com` politika, koşullar, `docs/store/listing.md`, Ayarlar › İletişim | Play Console'a da gir |

## 2. Cihaz izinleri
Birleştirilmiş manifestteki tüm izinler: `INTERNET`, `ACCESS_NETWORK_STATE`, `VIBRATE`, `com.google.android.gms.permission.AD_ID`, `ACCESS_ADSERVICES_AD_ID`, `ACCESS_ADSERVICES_ATTRIBUTION`, `ACCESS_ADSERVICES_TOPICS`, `com.android.vending.BILLING`, `WAKE_LOCK`, `FOREGROUND_SERVICE` (androidx.work 2.7.0 — AdMob bağımlılığı), `DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION`. Hepsi kurulumda verilen normal izinler; çalışma zamanında sorulan izin yok.

| # | Madde | Durum | Risk | Kanıt | Çözüm |
|---|---|---|---|---|---|
| 13 | Bildirim izni | N/A | — | `POST_NOTIFICATIONS` yok, bildirim yok | — |
| 14 | Reklam kimliği kullanımı | PARTIAL | O | `AD_ID` var (AdMob için gerekli) | Play Console › Uygulama içeriği › "Reklam kimliği" beyanı: Evet, Reklam |
| 15 | Kamera | N/A | — | Manifestte yok | — |
| 16 | Mikrofon | N/A | — | Manifestte yok | — |
| 17 | Konum | N/A | — | Manifestte yok | — |
| 18 | Dosya erişimi | N/A | — | Manifestte yok (kayıt uygulamanın özel klasöründe) | — |
| 19 | Gereksiz izinler | PASS | D | Her izin bir SDK'dan ve kullanılıyor (`VIBRATE` → `Haptics.cs`) | — |
| 20 | İzin reddedilince çalışma | N/A | — | Çalışma zamanı izni yok | — |
| 21 | Birleştirilmiş manifest kontrolü | PASS | D | Yukarıdaki liste; `usesCleartextTraffic` yok, `insecureHttpOption: 0` | Her SDK güncellemesinde tekrarla |

## 3. Reklam sistemi
| # | Madde | Durum | Risk | Kanıt | Çözüm |
|---|---|---|---|---|---|
| 22 | AdMob politikaları | PARTIAL | O | Banner ayrılmış alanda (`HomeScreen.cs`), pencere açıkken gizli; geçiş reklamı yalnızca sonuç ekranından sonra | Cihazda banner'ın alt menüye çok yakın olmadığını kontrol et (yanlışlıkla tıklama kuralı) |
| 23 | Unity Ads | N/A | — | Paket yok, `UnityAdsSettings.m_Enabled: 0` | — |
| 24 | UMP / CMP | PARTIAL | O | `AdMobAdService.cs` | AdMob'da mesajı yayınla; cihazda doğrula |
| 25 | Kişiselleştirilmiş reklam tercihleri | PARTIAL | O | AEA'da UMP | Öncelik listesi madde 3 |
| 26 | Reklam rızasını geri alma | PARTIAL | D | #8 ile aynı | — |
| 27 | Sıklık ve yerleşim | PASS | D | `Core/AdPolicy.cs` + `Tests~/.../AdPolicyTests.cs`: seviye 15 sonrası, 4 seviyede bir, ödüllüden sonra 120 sn yok, Günün Kelimesi'nde hiç; banner yalnızca Ana Sayfa | — |
| 28 | Geliştirmede test reklamları | PASS | D | `Assets/Resources/ads_config.json` Google test kimlikleri; editörde sahte servis | Üretimden önce gerçek kimlikler |
| 29 | Ödüllü reklam kuralları | PASS | D | İsteğe bağlı düğmeler "(reklam)" etiketli; ödül yalnızca `ShowRewarded` kazanıldı geri çağrısında (`AdMobAdService.cs`), bir kez (`RewardedRules`, testli) | — |
| 30 | Çocuklara uygun reklam | N/A | D | Hedef kitle 13+; çocuklara yönelik değil | AdMob'da maks. reklam içerik derecesi "T" veya "PG" önerilir |
| 31 | app-ads.txt | FAIL | O | Yok | Öncelik listesi madde 5 |

## 4. Kullanıcı ve veri güvenliği
| # | Madde | Durum | Risk | Kanıt | Çözüm |
|---|---|---|---|---|---|
| 32 | Oyun içinden hesap silme | N/A | — | Hesap yok | — |
| 33 | Hesap silme web sayfası | N/A | — | Hesap yok (Play bu şartı hesap açılan uygulamalara koyar) | Formda "hesap oluşturulmuyor" |
| 34 | Güvenli şifre saklama | N/A | — | Şifre yok | — |
| 35 | HTTPS | PASS | D | `insecureHttpOption: 0`; kodda yalnızca `https://` ve `mailto:` | — |
| 36 | API anahtarları / tokenlar | PASS | D | Depoda gizli anahtar yok; AdMob kimlikleri herkese açık türden; imza anahtarı `%USERPROFILE%\.wordys` (depo dışı), `Builds/` gitignore'da | Anahtar klasörünü yedekle |
| 37 | Veritabanı güvenliği | N/A | — | Sunucu/veritabanı yok | — |
| 38 | Yerel kayıt dosyası güvenliği | PARTIAL | D | `save.json` uygulamanın özel klasöründe, şifresiz | Root'lu cihazda altın düzenlenebilir — kabul edilmiş risk (spec §13); satın almalar açılışta Google Play'den yeniden alınır |
| 39 | PlayerPrefs | PASS | D | Yeni veri PlayerPrefs'e yazılmıyor; yalnızca eski kayıt bir kez taşınıyor (`Save/LegacyMigration.cs`) | — |
| 40 | Firebase veri toplama | N/A | — | Firebase eklenmedi (`play-services-measurement-sdk-api` yalnızca AdMob'un API bağımlılığı, kendi başına veri toplamaz) | Firebase eklenirse Veri güvenliği formu güncellenir |
| 41 | Analitik veri toplama | PASS | D | `LogAnalytics` yalnızca geliştirme derlemesinde konsola yazar; Unity Analytics kapalı; Unity Engine Diagnostics **kapatıldı** (`ProjectSettings/UnityConnectSettings.asset`) | — |
| 42 | Üçüncü taraf SDK'lar | PARTIAL | O | AdMob 25.5.0 (veri topluyor, `docs/store/data-safety.md`'de beyan), Billing 9.0.0, Unity IAP 5.6.0 (UGS başlatılmıyor) | Formu Google'ın AdMob beyan rehberiyle son kez karşılaştır |
| 43 | Güvenlik açığı / bağımlılık taraması | UNVERIFIED | D | Sürümler güncel (GMA Unity 11.7.0, Billing 9) ama CVE taraması yapılmadı | Yayından önce Play Console "SDK Index" uyarılarına bak |
| 44 | Veri ihlali bildirim süreci | N/A | — | Geliştiricide kişisel veri yok | — |

## 5. Çocuk güvenliği
| # | Madde | Durum | Risk | Kanıt | Çözüm |
|---|---|---|---|---|---|
| 45 | Yaş derecelendirmesi (IARC) | PARTIAL | O | Yanıtlar `docs/store/data-safety.md` | Play Console'da anketi doldur |
| 46 | Hedef kitle | PARTIAL | O | 13+ kararı (spec §14) | Play Console'da beyan et |
| 47 | COPPA | N/A | — | 13 yaş altına yönelik değil | Hedef kitleye 13 altını ekleme |
| 48 | Google Families | N/A | — | Families programında değil | — |
| 49 | Ebeveyn onayı | N/A | — | — | — |
| 50 | Şikâyet / engelleme | N/A | — | Kullanıcılar arası iletişim yok | — |
| 51 | Uygunsuz içerik | PARTIAL | D | Küfür/hakaret listesi süzgeci (LDNOOBW + elle liste, `tools/wordlists/build_wordlists.py`) | `docs/wordlists/tr_answers_review.md` cevap listesini gözden geçir |

## 6. Satın alma ve finans
| # | Madde | Durum | Risk | Kanıt | Çözüm |
|---|---|---|---|---|---|
| 52 | Google Play Billing | PASS | D | `com.android.billingclient:billing:9.0.0` (Unity IAP 5.6.0), dijital ürünler yalnızca Play ile | — |
| 53 | Satın alma doğrulaması | FAIL | O | Makbuz doğrulaması yok (`UnityStoreService.cs`) | Öncelik listesi madde 4 |
| 54 | Fiyatların açık gösterimi | PASS | D | Mağazanın yerel fiyat metni (`UnityStoreService.PriceOf` → `localizedPriceString`), sabit fiyat yok; "₺" yazı tipinde olmadığından "TL" (`PriceText.cs`) | — |
| 55 | Abonelik iptali | N/A | — | Abonelik yok | — |
| 56 | İade ve tüketici hakları | PARTIAL | D | Koşullarda Google Play iade politikası; iade edilen ürün oyunda geri alınmıyor | İsteğe bağlı: iade edilen satın almayı kaldırma |
| 57 | Ücretli loot box olasılıkları | N/A | — | Sandıklar ücretsiz, içerikleri belirli (`Core/Chests.cs`) | — |
| 58 | Vergi | UNVERIFIED | O | — | GVK 20/B (mobil uygulama geliştiriciliği istisnası) ve Play ödemeleri için mali müşavire danış |
| 59 | Ticari faaliyet | UNVERIFIED | O | — | #58 ve #78 ile birlikte değerlendir |

## 7. Telif hakları ve lisanslar
| # | Madde | Durum | Risk | Kanıt | Çözüm |
|---|---|---|---|---|---|
| 60 | Oyun ismi ve marka | UNVERIFIED | Y | "Wordys" için marka araması yapılmadı; Wordle benzerliği | TÜRKPATENT, EUIPO, USPTO ve Play'de ara; öncelik listesi madde 2 |
| 61 | Logo | PASS | D | `tools/make_store_art.py` ile üretildi (OFL yazı tipi) | — (renk kararı madde 2) |
| 62 | Görsel ve sprite'lar | UNVERIFIED | O | Arayüzün çoğu koddan çiziliyor (`SpriteFactory.cs`); sahnede `Assets/Pictures/backspacee.png`, `gri buton.png`, `red button.png`, bir ChatGPT görseli ve `Assets/Textures/BackspaceIcon.png`, `RoundedSquare.png` kullanılıyor | Bu görsellerin kaynağını teyit et (sen mi yaptın, nereden?) |
| 63 | Müzik | N/A | — | Müzik yok | — |
| 64 | Ses efektleri | PASS | D | Koddan sentezleniyor (`Audio/SfxPlayer.cs`) | — |
| 65 | Yazı tipi | PASS | D | Liberation Sans (OFL 1.1), uygulamada atıf | — |
| 66 | Karakter / model | N/A | — | — | — |
| 67 | Asset Store | PASS | D | Asset Store varlığı yok; Coplay yalnızca editör eklentisi (derlemeye girmiyor) | — |
| 68 | Açık kaynak lisansları | PASS | D | Ayarlar › Emeği geçenler ve lisanslar (`CreditsPopup.cs`): kelime kaynakları, yazı tipi, Google Mobile Ads (Apache 2.0), Json.NET (MIT), Unity | — |
| 69 | Yapay zekâ içeriği | PARTIAL | D | Sahnedeki ChatGPT görseli (OpenAI koşulları çıktı haklarını kullanıcıya verir) | #62 ile birlikte teyit |
| 70 | Gerçek kişi/marka isimleri | PASS | D | Kelime listelerinde özel isimler süzülüyor (Zemberek `proper.dict` dışlanıyor) | — |

## 8. Google Play Store
| # | Madde | Durum | Risk | Kanıt | Çözüm |
|---|---|---|---|---|---|
| 71 | Veri güvenliği formu | PARTIAL | O | Yanıtlar `docs/store/data-safety.md` | Play Console'da doldur |
| 72 | Reklam içeriyor beyanı | PARTIAL | D | Evet | Play Console'da işaretle |
| 73 | IARC | PARTIAL | O | #45 | — |
| 74 | Hedef kitle beyanı | PARTIAL | O | #46 | — |
| 75 | Herkese açık gizlilik URL'si | FAIL | Y | Pages kapalı | Öncelik listesi madde 1 |
| 76 | Hassas izin beyanları | PARTIAL | D | Yalnızca reklam kimliği beyanı gerekiyor; `FOREGROUND_SERVICE` tipsiz (tip beyanı istemez) | Play Console sorarsa reklam kimliği formunu doldur |
| 77 | Geliştirici kimlik doğrulaması | UNVERIFIED | O | Hesap senin | Play Console'daki doğrulama adımlarını tamamla |
| 78 | Tacir durumu | UNVERIFIED | O | — | Öncelik listesi madde 6 |
| 79 | Güncel Target API | PASS | D | `targetSdk 36`, `compileSdk 36`, `minSdk 25` (`launcher/build.gradle`) | — |
| 80 | 64-bit | PASS | D | `arm64-v8a` + `armeabi-v7a` | — |
| 81 | 16 KB bellek sayfası | PASS | D | Tüm arm64 `.so` dosyalarında `PT_LOAD` hizalaması 16384 (libunity, libil2cpp, libmain, libgame, libc++_shared, lib_burst_generated, libswappywrapper) | — |
| 82 | Play App Signing | PARTIAL | D | Yükleme anahtarı hazır (`tools/build_android.ps1`) | İlk yüklemede Play App Signing'i kabul et |
| 83 | AAB | PASS | D | `Builds/Wordys-1.0.0-1.aab`, imzalı | — |
| 84 | Kapalı test | PARTIAL | O | Plan `docs/release-checklist.md` §6 | 12 kişi × 14 gün |
| 85 | Üretim erişimi | FAIL | — | Kapalı testten sonra | — |
| 86 | Yanıltıcı açıklama/görsel | PARTIAL | D | Metinler doğru (dil başına ~2000 seviye, internetsiz oynanır) | Ekran görüntüleri gerçek oyundan alınmalı |

## 9. Apple App Store (iOS)
| # | Madde | Durum |
|---|---|---|
| 87–94 | ATT, Privacy Manifest, Required Reason API, Privacy Labels, Apple IAP, Sign in with Apple, Info.plist, Review Guidelines | **N/A** — 1.0 yalnızca Android (spec §15: iOS 1.2+) |

## 10. Oyun içi yasal menüler (Ayarlar ekranı, `Assets/Scripts/AppUI/Screens/SettingsScreen.cs`)
| # | Madde | Durum | Risk | Not |
|---|---|---|---|---|
| 95 | Gizlilik politikası | PARTIAL | Y | Düğme var; sayfa Pages açılınca çalışır |
| 96 | Kullanım koşulları | PARTIAL | D | Düğme var; sayfa Pages açılınca çalışır |
| 97 | Reklam tercihleri | PASS | D | "Gizlilik seçenekleri", UMP gerektirdiğinde görünür (Google'ın önerdiği davranış) |
| 98 | Analitik tercihleri | N/A | — | Analitik veri toplanmıyor |
| 99 | Lisanslar ve üçüncü taraflar | PASS | D | "Emeği geçenler ve lisanslar" |
| 100 | İletişim ve destek | PASS | D | "İletişim ve destek" → e-posta |
