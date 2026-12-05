# AdMob ve Play Console: elle yapılacaklar

Hazırlanma: 5 Aralık 2026. Bu listeyi yalnızca Umut yapabilir (hesap ekranları). Sıra önemlidir.
Hesap onayı ile uygulama onayı **ayrı** şeylerdir: önce hesap (A), uygulama onayı ancak üretimden sonra (C).

## A. AdMob hesap onayı (ret sebebini bulmadan yeniden başvurma)
1. [ ] E-posta kutusunda AdMob'dan gelen **"Your application status"** konulu iki e-postayı bul. Ret sebebi oradadır. Ekran görüntüsünü Claude'a ver.
   Kaynak: https://support.google.com/admob/answer/9905175
2. [ ] AdMob › **Politika Merkezi**: hesaba veya uygulamaya yazılmış ihlal var mı? Ekran görüntüsü.
3. [ ] **Yinelenen hesap:** Kullandığın diğer Google hesaplarında (ör. umutys.games@gmail.com ve kişisel Gmail) AdMob veya AdSense hesabı açılmış mı? Google yayıncı başına tek hesaba izin verir; fazlası kapatılmadan yenisi onaylanmaz.
4. [ ] AdMob › Ödemeler › Ödeme bilgileri: **ad soyad, adres, telefon** kimlik belgendekiyle birebir aynı mı (Türkçe karakterler, mahalle/sokak yazımı)? Hesap türü (bireysel/işletme) doğru mu?
5. [ ] AdMob'un istediği kimlik / telefon doğrulaması tamamlandı mı (Ana sayfadaki uyarılar)?
6. [ ] Daha önce **kapatılmış bir AdSense hesabın** var mı? Varsa AdMob'a katılamazsın (https://support.google.com/admob/answer/7356424).
7. [ ] 1-6 düzeldikten sonra **bir kez** yeniden incelemeye gönder. Google sorun giderilmeden gönderilmemesini istiyor.

## B. Geçersiz trafik riskini kapat (hemen)
1. [ ] Telefonundaki Play sürümü (1.0.1 kod 5) **gerçek reklam ister**. Yeni test-ads AAB'si gelene kadar bu sürümde reklam düğmelerine basma, banner'a dokunma.
2. [ ] Testçilere kısa not: "Oyundaki reklamlara tıklamayın." (Yeni test-ads sürümü yüklenince gerek kalmaz.)
3. [ ] AdMob › Ayarlar › Test cihazları: telefonunu ekle (üretim sürümünü kendi telefonunda açacağın gün için).
   Kaynak: https://support.google.com/admob/answer/9388275
4. [ ] Claude'un hazırladığı test-ads AAB'sini (kod 6) **kapalı test** kanalına yükle; kod 5'i kapalı testten kaldır.

## C. Uygulama onayı (app readiness) — üretimden sonra
1. [ ] Play Console › Mağazadaki varlık › Mağaza ayarları › İletişim bilgileri: **Web sitesi = `https://umutys61.github.io`** (app-ads.txt bu alan adında; adres birebir aynı olmalı, `www.` yok).
2. [ ] Kapalı test 12 kişi × 14 gün → Üretime erişim başvurusu.
3. [ ] Üretim için **ayrı** AAB: `build_android.ps1 … -Ads live` (Claude derler). Kapalı testteki test-ads AAB'yi üretime terfi ettirme.
4. [ ] Uygulama Play'de herkese açık olduktan 24-48 saat sonra AdMob › Uygulamalar › Wordys › Uygulama ayarları › **Mağazaya bağla** (paket `com.umutys.wordys`). Google: özel/herkese açık olmayan Play uygulamaları bağlanamaz.
   Kaynak: https://support.google.com/admob/answer/10037806 · https://support.google.com/admob/answer/10564477
5. [ ] İnceleme genelde 2-3 gün. Durum "Hazır" olana kadar reklam sınırlı gelebilir.
6. [ ] AdMob › Uygulamalar › app-ads.txt: Wordys "Doğrulandı" mı? (Tarama 24 saate kadar sürer.)
   Kaynak: https://support.google.com/admob/answer/9363762

## D. AdMob ayarları
1. [ ] Engelleme denetimleri › İçerik derecelendirmesi: en yüksek reklam içerik derecesi **PG** veya **T** (oyun PEGI 3). Karar senin.
2. [ ] Gizlilik ve mesajlaşma: AB/GDPR mesajı yayında (✅ 1 Ara). ABD eyalet gizlilik mesajı gerekiyor mu, oradaki uyarılara bak.
3. [ ] KVKK açısından Türkiye için rıza mesajı kararı: `docs/gizlilik-kvkk-plani.md` (hukukçu görüşünden sonra).

## E. Play Console beyanları (yayından önce son bakış)
1. [ ] Uygulama içeriği › **Hedef kitle**: yalnızca 13+ yaş grupları; 13 yaş altı seçili olmasın, "Ailelere Yönelik" yok.
2. [ ] Uygulama içeriği › **Reklam içeriyor**: Evet.
3. [ ] Uygulama içeriği › **Reklam kimliği**: Evet, amaç Reklam + Analiz (✅ 1 Ara yapıldı, değişmedi).
4. [ ] **Veri güvenliği**: `docs/store/data-safety.md` ile karşılaştır (kilitlenme günlükleri, cihaz kimlikleri, yaklaşık konum, uygulama etkileşimleri, satın alma geçmişi). Google'ın AdMob rehberi: https://developers.google.com/admob/android/privacy/play-data-disclosure
5. [ ] Gizlilik politikası adresi: `https://umutys61.github.io/Wordys/privacy/` (5 Ara'da 200).
6. [ ] Yayın öncesi diğer hatırlatmalar: `docs/release-checklist.md` › "Yayından ve HER SÜRÜM YÜKLEMESİNDEN önce unutma" (Play ürün adlarındaki altın miktarları!).
