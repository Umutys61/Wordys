# Wordys 1.0 — Yayın kontrol listesi

Sıra spec §14.1'e göre: önce **dahili test** (boru hattı), sonra **kapalı test** (12 kişi × 14 gün), sonra üretim.
☐ = sen (hesap/tıklama işi), ✅ = kodda hazır.

## Yayından ve HER SÜRÜM YÜKLEMESİNDEN önce unutma (4 Ara 2026 ekonomi + tema değişikliği)
- [ ] Firebase Remote Config `economy` parametresi **boş** (Umut kararı 5 Ara; eski değer yeni dengeyi ezer).
- [ ] **Yayını engeller** (5 Ara kararı, `docs/store/iap-products.md` tablosu): Play Console'da YENİ ürünler `coins_400` / `coins_1200` / `coins_3500` / `starter_pack_v2` oluşturulup etkinleştirilir. Bu yapılmazsa kod 6 mağazasında paketler "fiyat yok" görünür. Eski `coins_1000` / `coins_3000` / `coins_8000` / `starter_pack` **etkin kalır, metinleri değişmez**; kod 6 onları gizler ve geç gelen kod 5 siparişlerini vaat edilen miktarla (1000 / 3000 / 8000, 2000) teslim eder.
- [ ] Yeni ürünlerin görselleri (`coins_400` / `coins_1200` / `coins_3500` / `starter_pack_v2`) hazırlanır, Umut onayı. Eski ürün görselleri değişmez.
- [ ] Mağaza açıklaması (`docs/store/listing.md`, 13 tema + Klasik Aydınlık; metin Umut onaylı 5 Ara) Play'e girilir. Ekran görüntüleri (Klasik Aydınlık, 13 tema yazısı) yenilenir; Umut onayı.
- [ ] İpucu düğmesindeki yeni fiyat (120 / 240 / 480) telefonda gözle kontrol edilir.
- [ ] Telefonda: altın yetmiyor penceresinde reklam ve mağaza düğmeleri; yeni kurulumda açık modda Klasik Aydınlık; Büyük klavye.

## 0. Bir kez karar ver
- ✅ **Paket adı:** `com.umutys.wordys` (onaylandı 2026-11-28; Firebase ve Play Games ayarları da bu ada bağlı). Play'e ilk AAB yüklenince **asla değişmez**.
- ✅ İletişim e-postası: umutys.games@gmail.com (gizlilik politikasına ve mağaza metinlerine işlendi).

## 1. İmza anahtarı
- ✅ `tools/build_android.ps1` ilk çalıştırmada `%USERPROFILE%\.wordys\upload.keystore` ve parolasını (`keystore.txt`) üretir.
- ☐ **`%USERPROFILE%\.wordys` klasörünü yedekle** (USB/bulut). Depoya girmez. Kaybolursa Play App Signing sayesinde Play Console desteğinden yükleme anahtarı sıfırlanabilir ama zaman alır.

## 2. Play Console — uygulama ve dahili test
- ✅ Play Console › Uygulama oluştur: ad "Wordys: Kelime Bulmaca", varsayılan dil Türkçe (tr-TR, Umut kararı 30 Kas), Oyun, Ücretsiz.
- ☐ Mağazadaki varlık › Ana mağaza girişi › Çevirileri yönet › İngilizce (en-US) ekle: "Wordys: Word Puzzle" (metinler `docs/store/listing.md`).
- ☐ Play App Signing: varsayılanı kabul et (Google uygulama imza anahtarını tutar).
- ✅ (30 Kas, 1.0.0 kod 1 yayında) Test › Dahili test › Yeni sürüm › `Builds/Wordys-1.0.0-1.aab` yükle. Kendini test kullanıcısı olarak ekle, katılım bağlantısıyla telefona kur.
- ☐ Telefonda kontrol: açılış, rıza formu (AB dışında çıkmaz), test reklamları (banner Ana Sayfa'da, ödüllü düğmeler), oyun döngüsü.

## 3. Uygulama içi ürünler
- ✅ (1 Ara 2026) Play Console › Para kazanma › Tek seferlik ürünler — 7 ürün oluşturuldu, satın alma seçeneği `buy`, metinler `docs/store/iap-products.md`, simgeler `docs/store/final/iap/`:
  - `remove_ads` — Reklamları Kaldır / Remove Ads — temel fiyat ≈ 2,99 USD
  - `theme_neon` — Neon Teması / Neon Theme — temel fiyat ≈ 1,99 USD
  - `theme_cini` — Çini Teması / Iznik Tile Theme — temel fiyat ≈ 1,99 USD
  - `starter_pack` — Başlangıç Paketi / Starter Pack — temel fiyat ≈ 2,99 USD (tek seferlik: Reklamsız + 2000 altın + Yıldızlı Gece teması;
    kod 1–5'te satıldı). 5 Ara: kod 6'dan itibaren satışta `starter_pack_v2` (800 altın), bu eski ürün yalnızca geç teslimat için durur.
  - Altın paketleri (**tüketilebilir / consumable** olarak oluştur): `coins_1000` ≈ 0,99 USD · `coins_3000` ≈ 2,49 USD · `coins_8000` ≈ 4,99 USD
    (kod 1–5, 1000 / 3000 / 8000 altın). 5 Ara: kod 6'dan itibaren satışta `coins_400` / `coins_1200` / `coins_3500` aynı fiyatlarla.
  - ☐ Kod 6'dan önce yeni 4 ürün: `docs/store/iap-products.md` tablosu.
  - Ülke fiyatlarını **elle** düşür (Türkiye ve düşük alım gücü olan ülkeler); otomatik kura bırakma.
    Türkiye başlangıç önerisi (30 Kas 2026, veriyle sonra ayarlanacak): `remove_ads` 79,99 TL · `starter_pack` 79,99 TL ·
    `theme_neon` / `theme_cini` 49,99 TL · `coins_1000` 24,99 TL · `coins_3000` 59,99 TL · `coins_8000` 119,99 TL.
- ✅ (1 Ara 2026, kaydolundu) Ödeme profili tamamlanınca **%15 hizmet ücreti dilimine kaydol** (kendiliğinden gelmez, yoksa %30): Play Console › Ayarlar › İlişkili geliştirici hesapları › hesap grubu oluştur › İncele ve kaydol.
- ✅ (1 Ara 2026) Lisans testi: Play Console › Ayarlar › Lisans testi'ne kendi Gmail'ini ekle (test satın almaları ücretsiz olur).

## 4. AdMob
- ✅ AdMob uygulaması eklendi (Android). Play'de yayınlanınca AdMob › Uygulama ayarları'ndan mağaza kaydına **bağla**.
- ✅ 3 reklam birimi ve uygulama kimliği `Assets/Resources/ads_config.json`'da.
- ✅ (5 Ara 2026) **Reklam modu derlemede seçilir** (`AdUnitPolicy`): `build_android.ps1 -Ads test` (varsayılan) → `…-test-ads.aab`, yalnızca Google test reklamı (dahili/kapalı test). `-Ads live` → `…-live-ads.aab`, gerçek reklam, **yalnızca üretim**. Gerçek reklam için ayrıca: geliştirme derlemesi değil, paket `com.umutys.wordys`, kimlikler geçerli ve aynı yayıncıya ait olmalı; biri tutmazsa test reklamına düşer. Betik derlemeden sonra AAB'nin içini `tools/check_aab_ads.py` ile okur, mod tutmazsa durur.
- ☐ Kendi telefonunu AdMob › Ayarlar › **Test cihazları**'na ekle (test-ads AAB'de gerek yok ama üretim sürümünü kendi telefonunda açacağın gün için). Gerçek reklama asla tıklama.
- ✅ (1 Ara 2026) AdMob › Gizlilik ve mesajlaşma › GDPR (AB rıza) mesajı yayında.
- ✅ (1 Ara 2026) `app-ads.txt` `https://umutys61.github.io/app-ads.txt` adresinde yayında (5 Ara'da 200 döndüğü görüldü). ☐ Play Console'daki geliştirici web sitesi `https://umutys61.github.io` olmalı; AdMob doğrulaması üretimden sonra gelir.
- Elle yapılacakların tamamı: `docs/admob-play-manuel-kontrol.md`.

## 5. Mağaza sayfası ve politikalar
- ✅ GitHub Pages açık (`main` / `/docs`, 29 Kas 2026): gizlilik https://umutys61.github.io/Wordys/privacy/ · koşullar https://umutys61.github.io/Wordys/terms/ — sayfalar `docs/` değişince push ile güncellenir.
- ☐ Mağaza sayfası: `docs/store/listing.md` metinleri, `docs/store/icon-512.png`, `docs/store/feature-graphic.png`, en az 4 ekran görüntüsü.
- ☐ Uygulama içeriği: gizlilik politikası adresi, reklam içeriyor = evet, hedef kitle 13+, içerik derecelendirmesi, Veri güvenliği → `docs/store/data-safety.md`.

## 6. Kapalı test (14 gün sayacı)
- ☐ Test › Kapalı test › yeni kanal, ≥ 12 test kullanıcısının Gmail adreslerini ekle, aynı AAB'yi (veya yenisini) yayınla.
- ☐ Test kullanıcıları katılım bağlantısıyla kurup **14 gün boyunca** yüklü tutsun.
- ✅ Yeni sürüm (kapalı test, test reklamı): `powershell -ExecutionPolicy Bypass -File tools\build_android.ps1 -VersionName 1.0.1 -VersionCode 6 -LastCode 5` → `Builds/Wordys-1.0.1-6-test-ads.aab` (ilk yükleme için `-LastCode 0`. Sonraki sürümlerde Play Console’da son yüklenen kodu gir ve `VersionCode` değerini artır). Yayın denetimi için Python 3.11+ `python` komutuyla erişilebilir olmalı.

## 7. Üretim
- ☐ **Üretimden ÖNCE:** para kazanan geliştiricinin yasal adresi Play'de herkese açık görünür. Ev adresi yerine sanal ofis / şahıs şirketi adresine geç (mali müşavir; GVK 20/B %15 stopaj hesabı aynı görüşmede), Play Console'da yasal adresi ve herkese açık telefonu güncelle.
- ✅ `ads_config.json` gerçek AdMob kimlikleriyle (29 Kas 2026).
- ☐ 14 gün dolunca Play Console › Üretime erişim başvurusu → üretim sürümü.
- ☐ **Üretim AAB'si ayrı derlenir:** `build_android.ps1 … -Ads live` → `…-live-ads.aab`. Kapalı testteki test-ads AAB'yi üretime **terfi ettirme** (gelir getirmez). Yüklemeden önce `python tools\check_aab_ads.py <aab> --expect live`.

## Kodda bekleyenler
- Firebase Analytics (spec §13): Firebase projesi açıp `google-services.json` dosyasını verirsen eklenir; şimdilik olaylar sadece geliştirme derlemesinde konsola yazılır.
