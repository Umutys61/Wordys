# Wordys 1.0 — Yayın öncesi uyumluluk denetimi

İlk sürüm: 2026-11-28 · **Güncelleme: 2026-12-05** (AdMob hesap reddi sonrası denetim; değişen satırlarda "5 Ara" yazar).
Kapsam: Android (Google Play), TR + EN, AdMob + Google Play Billing (Unity IAP 5.6) + Firebase (Analytics, Crashlytics, Remote Config), hesap yok, sunucu yok.
Durum: **PASS** karşılanıyor · **PARTIAL** kısmen · **FAIL** karşılanmıyor · **N/A** geçerli değil · **UNVERIFIED** doğrulanamadı.
Risk: Y = yüksek (yayını engeller / yaptırım), O = orta, D = düşük. Hukuki maddeler hukuki görüş değildir; resmi kaynaktan doğrulanmalı.

Teknik kanıtlar (5 Ara): Play'deki AAB `Builds/Wordys-1.0.1-5.aab` açılarak okundu (`base/manifest/AndroidManifest.xml`, oyun verisi).
İlk sürümün kanıtı imzalı derlemenin Gradle çıktısıydı (`Library/Bee/Android/Prj/IL2CPP/Gradle`, 28 Kas).
İlgili belgeler: elle yapılacaklar `docs/admob-play-manuel-kontrol.md`, gizlilik/KVKK planı `docs/gizlilik-kvkk-plani.md`.

## Önce yapılması gerekenler (en riskliden, 5 Ara)
1. **Y — AdMob hesabı onaylanmadı (2 kez)** (#101-#104). Ret sebebi yalnızca AdMob'un "Your application status" e-postasında ve Politika Merkezi'nde; koddan bilinemez. Sebep bulunmadan yeniden başvurulmaz. → `docs/admob-play-manuel-kontrol.md` A.
2. **Y — Play'deki 1.0.1 (kod 5) gerçek reklam istiyor, testçiler tanıdık** (#28, #105). Geçersiz trafik riski. → 5 Ara: derlemede reklam modu eklendi; kapalı test için test-ads AAB (kod 6) yüklenecek.
3. **O — Türkiye'de kişiselleştirilmiş reklam rızası, veri sorumlusunun adı, yurt dışı aktarım dayanağı** (#3, #5, #6, #9, #25). → Hukukçu görüşü: `docs/gizlilik-kvkk-plani.md`.
4. **O — Banner alt menüye bitişikti** (#22). → 5 Ara: 48 birimlik boş şerit eklendi; telefonda gözle kontrol edilecek.
5. **O — Satın alma doğrulaması yok** (#53). Root'lu cihazda sahte satın alma mümkün. → Unity IAP yerel makbuz doğrulaması (Google Play public key) eklenebilir.
6. **O — Tacir durumu** (#78): Reklam + satın alma ile para kazanan geliştirici AB'de büyük olasılıkla "tacir" sayılır; adres/telefon Play'de herkese açık görünür. Üretimden önce.
- Kapananlar: gizlilik ve koşullar sayfaları yayında (5 Ara: ikisi de HTTP 200); `app-ads.txt` kökte yayında; AB GDPR mesajı yayında (1 Ara); Klasik tema artık Wordle renklerini kullanmıyor (5 Ara: `Assets/Resources/Themes` içinde `#538D4E/#B59F3B/#3A3A3C` yok — marka araması #60 hâlâ yapılmadı).

## 1. Gizlilik ve yasal uyumluluk
| # | Madde | Durum | Risk | Kanıt / dosya | Çözüm |
|---|---|---|---|---|---|
| 1 | Gizlilik politikası | PASS | D | 5 Ara: `https://umutys61.github.io/Wordys/privacy/` HTTP 200; TR+EN, AdMob, Firebase (Analytics/Crashlytics/Remote Config), bildirimler, IAP | Metin değişiklikleri KVKK planına bağlı |
| 2 | Kullanım koşulları | PASS | D | 5 Ara: `https://umutys61.github.io/Wordys/terms/` HTTP 200; Ayarlar'da menü | — |
| 3 | KVKK uyumluluğu | PARTIAL | O | Geliştirici veri toplamıyor (save yalnızca cihazda); AdMob ve Firebase cihaz kimliği işliyor | `docs/gizlilik-kvkk-plani.md` K1-K7 |
| 4 | GDPR uyumluluğu | PASS | O | UMP: `Assets/Scripts/Platform/AdMobAdService.cs` (`ConsentInformation.Update` → `LoadAndShowConsentFormIfRequired` → `CanRequestAds` → `MobileAds.Initialize`); AB mesajı yayında (1 Ara); Firebase reklam izinleri hep kapalı, analitik AB'de rızaya bağlı (`FirebaseAnalyticsService.ApplyConsent`) | Cihazda AB test coğrafyasıyla bir kez dene |
| 5 | KVKK aydınlatma metni | PARTIAL | O | `docs/privacy/index.html#kvkk`: veri sorumlusu "Wordys geliştiricisi (gerçek kişi)", ad soyad yok | KVKK planı K1 (Umut kararı) |
| 6 | Açık rıza metni | PARTIAL | O | AEA'da UMP; TR'de yok | KVKK planı K2 (hukukçu) |
| 7 | Kullanıcı verilerinin silinmesi | PASS | D | Hesap yok; veri cihazda, kaldırınca silinir; politika bunu söylüyor | — |
| 8 | Rızanın geri alınabilmesi | PARTIAL | D | Ayarlar › "Gizlilik seçenekleri" (`SettingsScreen.cs`, UMP `ShowPrivacyOptionsForm`) yalnızca gerektiğinde görünür | Cihazda AEA test cihazıyla doğrula |
| 9 | Yurt dışına veri aktarımı | PARTIAL | O | Politika ve KVKK metni Google'a (ABD/AB) aktarımı açıklıyor; aktarım dayanağı yazmıyor | KVKK planı K3 (m.9, 7499 sayılı Kanun) — hukukçu |
| 10 | VERBİS kaydı | UNVERIFIED | D | Doğrulanmadı | KVKK planı K4 |
| 11 | Saklama ve imha süreleri | PASS | D | Politika "Saklama süreleri" bölümü | — |
| 12 | Geliştirici iletişim bilgisi | PASS | D | `umutys.games@gmail.com` politika, koşullar, `docs/store/listing.md`, Ayarlar › İletişim | Play Console'a da gir |

## 2. Cihaz izinleri
5 Ara, AAB 1.0.1-5 manifestindeki izinler: `INTERNET`, `ACCESS_NETWORK_STATE`, `VIBRATE`, `com.google.android.gms.permission.AD_ID`, `ACCESS_ADSERVICES_AD_ID`, `ACCESS_ADSERVICES_ATTRIBUTION`, `ACCESS_ADSERVICES_TOPICS`, `com.android.vending.BILLING`, `WAKE_LOCK`, `FOREGROUND_SERVICE` (AdMob bağımlılığı), `POST_NOTIFICATIONS` (günlük bildirim), `BIND_GET_INSTALL_REFERRER_SERVICE` (Firebase), `DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION`. Kamera, mikrofon, konum, dosya, rehber izni yok. Çalışma zamanında yalnızca bildirim izni sorulur (3. seviyeden sonra).

| # | Madde | Durum | Risk | Kanıt | Çözüm |
|---|---|---|---|---|---|
| 13 | Bildirim izni | PASS | D | `POST_NOTIFICATIONS` (Unity Mobile Notifications); izin 3. seviyeden sonra, bir kez soruluyor; gizlilikte "bildirimler" bölümü | — |
| 14 | Reklam kimliği kullanımı | PASS | O | `AD_ID` var (AdMob için gerekli); Play "Reklam kimliği" beyanı yapıldı (1 Ara) | — |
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
| 22 | AdMob yerleşim politikaları | PARTIAL | O | Banner yalnızca Ana Sayfa'da, pencere açıkken gizli; geçiş reklamı yalnızca yolculuk sonuç ekranından sonra. 5 Ara: banner ile alt menü arasında ve banner ile kartlar arasında 48 birimlik boş, tıklanamaz şerit (`HomeScreen.BannerGap`); önceden alt menüye bitişikti | Telefonda gözle kontrol (PC'de banner görünmüyor) |
| 23 | Unity Ads | N/A | — | Paket yok, `UnityAdsSettings.m_Enabled: 0` | — |
| 24 | UMP / CMP | PASS | O | `AdMobAdService.cs`; AB mesajı yayında (1 Ara); Ayarlar › Gizlilik seçenekleri (UMP gerektirdiğinde) | — |
| 25 | Kişiselleştirilmiş reklam tercihleri | PARTIAL | O | AEA'da UMP; TR'de yok | KVKK planı K2 |
| 26 | Reklam rızasını geri alma | PARTIAL | D | #8 ile aynı | — |
| 27 | Sıklık ve yerleşim | PASS | D | `Core/AdPolicy.cs` + `AdPolicyTests.cs`: seviye 15 sonrası, 4 seviyede bir, ödüllüden sonra 120 sn yok, Günün Kelimesi'nde hiç; banner yalnızca Ana Sayfa (5 Ara: değişmedi) | — |
| 28 | Test ve gerçek reklam ayrımı | PASS | O | 5 Ara: `Core/AdUnitPolicy.cs` (+ 26 test). Gerçek birimler yalnızca `-Ads live` ile derlenen (`WORDYS_LIVE_ADS`), geliştirme olmayan, paketi `com.umutys.wordys` olan ve kimlikleri geçerli + aynı yayıncıya ait derlemede; aksi her durumda Google test birimleri. Varsayılan derleme test. `check_release.py` bayrağın ProjectSettings'e sızmasını HATA sayar; `check_aab_ads.py` AAB içinden modu okur. ⚠ Play'deki kod 5 bu sistemden önce: gerçek reklam istiyor | Kapalı teste test-ads AAB (kod 6); üretimde ayrı live AAB |
| 29 | Ödüllü reklam kuralları | PASS | D | İsteğe bağlı düğmeler "(reklam)" etiketli; ödül yalnızca kazanıldı geri çağrısında (`AdMobAdService.ShowRewarded`), bir kez; ipucu reklamı günde en fazla 5 | — |
| 30 | Çocuklara uygun reklam | N/A | D | Hedef kitle 13+; çocuklara yönelik değil | AdMob'da maks. reklam içerik derecesi "T" veya "PG" (manuel liste D1) |
| 31 | app-ads.txt | PASS | O | 5 Ara: `https://umutys61.github.io/app-ads.txt` HTTP 200, satır doğru (`google.com, pub-8768835915949156, DIRECT, f08c47fec0942fa0`) | Play web sitesi = `https://umutys61.github.io`; AdMob doğrulaması üretimden sonra |
| 31a | Banner gizliyken gösterim | PASS | D | 5 Ara: eklentinin Android köprüsü (`googlemobileads-unity.aar`, `Banner.hide`) görünümü INVISIBLE yapıp `pause()` ediyor → gizliyken yenilenmez. AdMob gösterimi "en az bir piksel ekranda görününce" sayar (AdMob sözlüğü); aracı ağ (mediation) kullanılmıyor. Yine de banner yüklenirken gizli: `AdMobAdService` artık gizliyken kaydedilen gösterimi logcat'e "banner impression recorded while HIDDEN" diye yazar | Telefonda logcat ile bir kez bak |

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
| 40 | Firebase veri toplama | PASS | O | 5 Ara: Firebase Analytics, Crashlytics, Remote Config 14.2.0 (Android). Crashlytics rıza kontrolüne kadar kapalı (`WordysPrivacy.androidlib` manifesti), Analytics AB'de rızaya bağlı; gizlilikte bölümleri var; veri güvenliği notunda kilitlenme günlükleri ve uygulama örneği kimliği var | Play formunun nota uyduğunu kontrol et (manuel liste E4) |
| 41 | Analitik veri toplama | PASS | D | Firebase Analytics adsız oyun olayları (`docs/analitik-olaylar.md`); Unity Analytics kapalı | — |
| 42 | Üçüncü taraf SDK'lar | PARTIAL | O | AdMob (GMA Android 25.5.0, UMP 4.0.0), Firebase (Analytics/Crashlytics/Remote Config), Billing 9.0.0 / Unity IAP 5.6.0 (UGS başlatılmıyor), Play Review 2.0.2, Unity Mobile Notifications 2.4.2 | Veri güvenliği formunu Google'ın AdMob beyan rehberiyle son kez karşılaştır |
| 43 | Güvenlik açığı / bağımlılık taraması | UNVERIFIED | D | 5 Ara: GMA Unity 11.7.0 GitHub'daki en son sürüm; CVE taraması yapılmadı | Yayından önce Play Console "SDK Index" uyarılarına bak |
| 44 | Veri ihlali bildirim süreci | N/A | — | Geliştiricide kişisel veri yok | — |

## 5. Çocuk güvenliği
| # | Madde | Durum | Risk | Kanıt | Çözüm |
|---|---|---|---|---|---|
| 45 | Yaş derecelendirmesi (IARC) | PASS | D | Play'de dolduruldu (30 Kas): PEGI 3 | — |
| 46 | Hedef kitle | UNVERIFIED | O | 13+ kararı (spec §14); Play'de girildiği yazılı kayıtta yok | Manuel liste E1: 13 yaş altı seçili olmasın |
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
| 71 | Veri güvenliği formu | PARTIAL | O | Gönderildi (30 Kas), Firebase sonrası güncellendi (1 Ara); yanıtlar `docs/store/data-safety.md` | Manuel liste E4 |
| 72 | Reklam içeriyor beyanı | PASS | D | Evet (30 Kas) | — |
| 73 | IARC | PASS | D | #45 | — |
| 74 | Hedef kitle beyanı | UNVERIFIED | O | #46 | — |
| 75 | Herkese açık gizlilik URL'si | PASS | D | 5 Ara HTTP 200 | — |
| 76 | Hassas izin beyanları | PARTIAL | D | Yalnızca reklam kimliği beyanı gerekiyor; `FOREGROUND_SERVICE` tipsiz (tip beyanı istemez) | Play Console sorarsa reklam kimliği formunu doldur |
| 77 | Geliştirici kimlik doğrulaması | UNVERIFIED | O | Hesap senin | Play Console'daki doğrulama adımlarını tamamla |
| 78 | Tacir durumu | UNVERIFIED | O | — | Öncelik listesi madde 6 |
| 79 | Güncel Target API | PASS | D | `targetSdk 36`, `compileSdk 36`, `minSdk 25` (`launcher/build.gradle`) | — |
| 80 | 64-bit | PASS | D | `arm64-v8a` + `armeabi-v7a` | — |
| 81 | 16 KB bellek sayfası | PASS | D | Tüm arm64 `.so` dosyalarında `PT_LOAD` hizalaması 16384 (libunity, libil2cpp, libmain, libgame, libc++_shared, lib_burst_generated, libswappywrapper) | — |
| 82 | Play App Signing | PARTIAL | D | Yükleme anahtarı hazır (`tools/build_android.ps1`) | İlk yüklemede Play App Signing'i kabul et |
| 83 | AAB | PASS | D | Play'de `Builds/Wordys-1.0.1-5.aab` (gerçek reklam, işaretsiz eski sistem). Sonraki: `-test-ads` / `-live-ads` adlı AAB'ler | Kapalı teste kod 6 test-ads |
| 84 | Kapalı test | PARTIAL | O | Kapalı test (Alpha) 1.0.1 kod 5, Türkiye (4 Ara) | 12 kişi × 14 gün |
| 85 | Üretim erişimi | FAIL | — | Kapalı testten sonra | — |
| 86 | Yanıltıcı açıklama/görsel | PARTIAL | D | Metinler doğru (dil başına ~2000 seviye, internetsiz oynanır) | Ekran görüntüleri gerçek oyundan alınmalı |

## 9. Apple App Store (iOS)
| # | Madde | Durum |
|---|---|---|
| 87–94 | ATT, Privacy Manifest, Required Reason API, Privacy Labels, Apple IAP, Sign in with Apple, Info.plist, Review Guidelines | **N/A** — 1.0 yalnızca Android (spec §15: iOS 1.2+) |

## 10. Oyun içi yasal menüler (Ayarlar ekranı, `Assets/Scripts/AppUI/Screens/SettingsScreen.cs`)
| # | Madde | Durum | Risk | Not |
|---|---|---|---|---|
| 95 | Gizlilik politikası | PASS | D | Düğme var; sayfa yayında |
| 96 | Kullanım koşulları | PASS | D | Düğme var; sayfa yayında |
| 97 | Reklam tercihleri | PASS | D | "Gizlilik seçenekleri", UMP gerektirdiğinde görünür (Google'ın önerdiği davranış) |
| 98 | Analitik tercihleri | PARTIAL | D | AB'de UMP rızası Firebase'i de yönetiyor; TR'de ayrı tercih yok (KVKK planı K2) |
| 99 | Lisanslar ve üçüncü taraflar | PASS | D | "Emeği geçenler ve lisanslar" |
| 100 | İletişim ve destek | PASS | D | "İletişim ve destek" → e-posta |

## 11. AdMob hesap ve uygulama onayı (5 Ara)
Hesap onayı ile uygulama onayı ayrıdır. Ret sebebi kesin bilinmiyor: Google sebebi "Your application status" e-postasında ve Politika Merkezi'nde verir (https://support.google.com/admob/answer/9905175). Aşağıdakiler tahmin değil, kontrol edilecek noktalardır.

| # | Madde | Durum | Risk | Kanıt | Çözüm |
|---|---|---|---|---|---|
| 101 | Hesap: ret e-postası ve Politika Merkezi | UNVERIFIED | Y | 2 ret ("Hesabınız onaylanmadı. AdMob program politikalarının şartlarını karşılayın.") | Manuel liste A1-A2 |
| 102 | Hesap: yinelenen AdMob/AdSense hesabı | UNVERIFIED | Y | Google yayıncı başına tek hesaba izin verir | Manuel liste A3, A6 |
| 103 | Hesap: ödeme profili bilgileri kimlikle aynı mı | UNVERIFIED | Y | Google "eksik veya doğrulanamaz bilgi"yi ret sebebi sayar | Manuel liste A4-A5 |
| 104 | Hesap: sebep bilinmeden yeniden başvuru | — | O | Google sorun giderilmeden gönderilmemesini istiyor | Manuel liste A7 |
| 105 | Geçersiz trafik (kendi/testçi cihazlarında gerçek reklam) | PARTIAL | O | Kod 5 gerçek reklam istiyor; test cihazı listesi boş (`GoogleMobileAdsSettings.asset`). 5 Ara: test-ads derleme modu hazır (#28). Retle bağlantısı kanıtlanmadı | Kod 6 test-ads AAB; manuel liste B |
| 106 | Uygulama: mağazaya bağlama ve inceleme | FAIL (beklenen) | O | Google: uygulama yayınlanmış ve herkese açık olmalı, özel Play uygulamaları bağlanamaz (https://support.google.com/admob/answer/10564477, https://support.google.com/admob/answer/10037806). Kapalı testte → "İnceleme gerekli". Hesap doğrulanmadan uygulamalar "Hazırlanıyor"da kalır | Üretimden sonra bağla (manuel liste C) |
| 107 | Paket kimliği eşleşmesi | PASS | D | `com.umutys.wordys`: ProjectSettings ve AAB manifesti aynı | Bağlarken aynı paketi seç |
| 108 | AdMob SDK ve uygulama kimliği | PASS | D | GMA Unity 11.7.0; AAB manifestinde `APPLICATION_ID` `…~7436738820` = `ads_config.json` = `GoogleMobileAdsSettings.asset` | — |
