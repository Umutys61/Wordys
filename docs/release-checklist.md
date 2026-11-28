# Wordys 1.0 — Yayın kontrol listesi

Sıra spec §14.1'e göre: önce **dahili test** (boru hattı), sonra **kapalı test** (12 kişi × 14 gün), sonra üretim.
☐ = sen (hesap/tıklama işi), ✅ = kodda hazır.

## 0. Bir kez karar ver
- ☐ **Paket adını onayla:** `com.umutys.wordys` — Play'e ilk AAB yüklenince **asla değişmez**. Farklı istiyorsan ilk yüklemeden önce söyle.
- ✅ İletişim e-postası: umutys.games@gmail.com (gizlilik politikasına ve mağaza metinlerine işlendi).

## 1. İmza anahtarı
- ✅ `tools/build_android.ps1` ilk çalıştırmada `%USERPROFILE%\.wordys\upload.keystore` ve parolasını (`keystore.txt`) üretir.
- ☐ **`%USERPROFILE%\.wordys` klasörünü yedekle** (USB/bulut). Depoya girmez. Kaybolursa Play App Signing sayesinde Play Console desteğinden yükleme anahtarı sıfırlanabilir ama zaman alır.

## 2. Play Console — uygulama ve dahili test
- ☐ Play Console › Uygulama oluştur: ad "Wordys", varsayılan dil Türkçe, Oyun, Ücretsiz.
- ☐ Play App Signing: varsayılanı kabul et (Google uygulama imza anahtarını tutar).
- ☐ Test › Dahili test › Yeni sürüm › `Builds/Wordys-1.0.0-1.aab` yükle. Kendini test kullanıcısı olarak ekle, katılım bağlantısıyla telefona kur.
- ☐ Telefonda kontrol: açılış, rıza formu (AB dışında çıkmaz), test reklamları (banner Ana Sayfa'da, ödüllü düğmeler), oyun döngüsü.

## 3. Uygulama içi ürünler
- ☐ Play Console › Para kazanma › Uygulama içi ürünler (ilk AAB yüklendikten sonra açılır):
  - `remove_ads` — Reklamları Kaldır / Remove Ads — temel fiyat ≈ 2,99 USD
  - `theme_neon` — Neon Teması / Neon Theme — temel fiyat ≈ 1,99 USD
  - `theme_cini` — Çini Teması / Iznik Tile Theme — temel fiyat ≈ 1,99 USD
  - Altın paketleri (**tüketilebilir / consumable** olarak oluştur): `coins_1000` ≈ 0,99 USD · `coins_3000` ≈ 2,49 USD · `coins_8000` ≈ 4,99 USD
  - Ülke fiyatlarını **elle** düşür (Türkiye ve düşük alım gücü olan ülkeler); otomatik kura bırakma.
- ☐ Lisans testi: Play Console › Ayarlar › Lisans testi'ne kendi Gmail'ini ekle (test satın almaları ücretsiz olur).

## 4. AdMob
- ☐ AdMob › Uygulamalar › Uygulama ekle (Android, Play'de yayınlanmış: henüz hayır → sonra bağla).
- ☐ 3 reklam birimi: **Ödüllü**, **Geçiş**, **Banner**. Uygulama kimliğini ve 3 birim kimliğini bana gönder → `Assets/Resources/ads_config.json`'a ben koyarım (şu an Google **test** kimlikleri var; kapalı testte test kimlikleri kalabilir).
- ☐ AdMob › Gizlilik ve mesajlaşma › GDPR (AB rıza) mesajını oluştur ve yayınla (rıza formu bu mesajdan gelir).
- ☐ `app-ads.txt`: AdMob'un verdiği satırı geliştirici web sitesine koy (GitHub Pages ile aynı yere koyabiliriz).

## 5. Mağaza sayfası ve politikalar
- ☐ GitHub › depo › Settings › Pages › Kaynak: `main` dalı, `/docs` klasörü. Adres: `https://umutys61.github.io/Wordys/privacy/` (depo herkese açık olmalı ya da Pages ücretli planla).
- ☐ Mağaza sayfası: `docs/store/listing.md` metinleri, `docs/store/icon-512.png`, `docs/store/feature-graphic.png`, en az 4 ekran görüntüsü.
- ☐ Uygulama içeriği: gizlilik politikası adresi, reklam içeriyor = evet, hedef kitle 13+, içerik derecelendirmesi, Veri güvenliği → `docs/store/data-safety.md`.

## 6. Kapalı test (14 gün sayacı)
- ☐ Test › Kapalı test › yeni kanal, ≥ 12 test kullanıcısının Gmail adreslerini ekle, aynı AAB'yi (veya yenisini) yayınla.
- ☐ Test kullanıcıları katılım bağlantısıyla kurup **14 gün boyunca** yüklü tutsun.
- ✅ Yeni sürüm: `powershell -ExecutionPolicy Bypass -File tools\build_android.ps1 -VersionName 1.0.1 -VersionCode 2` (her yüklemede VersionCode bir artar).

## 7. Üretim
- ☐ `ads_config.json` gerçek AdMob kimlikleriyle (ben güncellerim) → yeni AAB.
- ☐ 14 gün dolunca Play Console › Üretime erişim başvurusu → üretim sürümü.

## Kodda bekleyenler
- Firebase Analytics (spec §13): Firebase projesi açıp `google-services.json` dosyasını verirsen eklenir; şimdilik olaylar sadece geliştirme derlemesinde konsola yazılır.
