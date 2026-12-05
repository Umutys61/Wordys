# Nerede kaldık?

Bu dosya her oturumda güncellenir. Yeni bir oturuma başlarken önce bunu oku.
Ayrıntılı kararlar: `docs/superpowers/specs/2026-11-27-wordys-v1-design.md`, yayın adımları: `docs/release-checklist.md`.

_Son güncelleme: 2026-12-05_

**İşe dönünce önce `docs/PROJE-PLANI.md`yi oku (sprintler, kim ne yapıyor, görev kartları `docs/gorevler/`). Eski inceleme: `docs/YOL-HARITASI.md`.**

## 5 Ara (2) · IAP uyumluluğu: eski ürün kimlikleri eski miktarla, yeni miktarlar yeni kimlikle (Umut onayladı, main'de, push'landı)
- Önceki adım `8f16a17` (test reklamı modu + kod 5 kayıt uyumluluk testi `CodeFiveSaveKeepsEveryStoredValue`, fikstür `v2_kod5_odeyen.json`; testler kalıcı).
  Kod 6 AAB derlemesi başlatılmıştı, IAP şartı gelince DURDURULDU: AAB yok, release-log değişmedi. `ProjectSettings.asset`'teki kod 6 / preloadedAssets farkı o derlemeden kaldı, commit'e girmedi.
- Risk: kod 6 aynı kimliklerle daha az veriyordu (`coins_1000/3000/8000` → 400/1200/3500, `starter_pack` 2000 → 800). Kod 5'te ödenip kod 6'da teslim edilen sipariş eksik alırdı.
- Umut'un kararları (5 Ara): yeni kimlikler; eski kimlikler eski miktarla; başlangıç paketi geri yüklemede altın vermesin; Remote Config `economy` BOŞ; mağaza açıklaması onaylı.
- Yapılan (ekonomi değerleri DEĞİŞMEDİ):
  - `CoinPacks.All` = `coins_400` / `coins_1200` / `coins_3500` (mağazada). `CoinPacks.Legacy` = `coins_1000/3000/8000` → 1000/3000/8000 (gizli, mağazaya kayıtlı, asla silinmez).
  - `Entitlements.StarterPack` = `starter_pack_v2` (800, `EconomyConfig`). `LegacyStarterPack` = `starter_pack` (2000 + gece, sabit).
  - Altın yalnızca işlem kimliğiyle gelen gerçek satın almada, işlem başına bir kez. Geri yükleme yalnızca reklamsız + tema verir. Eski paket ödeme beklerken yeni paket "bekliyor" görünür.
  - Sunucusuz sınırlar `docs/store/iap-products.md` › "Çift ödülün sunucusuz sınırları": kesin garanti YOK. Açıklar: kayıt + onay arası silinme penceresi, elle düzenlenen kayıt.
  - Testler: `IapCompatibilityTests` (+22) + `EconomyFeaturesTests` başlangıç testi güncellendi. Mutasyonlar yakalandı (eski miktar, eski başlangıç ekonomiye bağlı, geri yüklemede altın, kayıt başına tek altın).
  - Belgeler: `docs/store/iap-products.md` (Play tablosu, metinler, kurallar), `docs/store/remote-config-economy.json` (yedek, kullanılmıyor), `listing.md` (Klasik Aydınlık), `release-checklist.md`.
- Doğrulama: 471/471 test. Derleme kontrolü telefon / telefon+live / editör 0 hata. 9 kod 5 kaydı yeni Core ile: değişen değer yalnız beklenen tema (yeni kayıtta açık tema). Unity'de açılmadı, telefonda satın alma denenmedi.
- Sırada: **Umut Play Console'da `coins_400` / `coins_1200` / `coins_3500` / `starter_pack_v2`'yi oluşturur, eski 4 ürüne dokunmaz, "hazır" der.** Ancak ondan sonra AAB 1.0.1 kod 6 test-ads (`-VersionCode 6 -LastCode 5 -Ads test`).
  Telefonda: yeni paket fiyatları görünüyor mu, lisans testçisiyle bir altın paketi + başlangıç paketi satın alma, "geri yükle" altın vermiyor mu.

## 5 Ara · AdMob hesabı 2. kez reddedildi → denetim + test reklamı modu (`8f16a17`'de commit'lendi)
- Umut: "Hesabınız onaylanmadı. AdMob program politikalarının şartlarını karşılayın." (2. ret). Denetim: ret sebebi koddan bilinemez,
  AdMob'un "Your application status" e-postasında / Politika Merkezi'nde. Kodda ihlal bulunmadı. Uygulama onayı ise kapalı testte zaten bloke
  (Google: herkese açık olmayan Play uygulaması bağlanamaz). Ayrıntı: `docs/compliance-audit.md` §11.
- Yapılanlar (Umut kabul etti; mekanik/ekonomi/reklam sıklığı DEĞİŞMEDİ):
  - `Core/AdUnitPolicy.cs` (+26 test): gerçek reklam yalnızca `-Ads live` derlemesi + geliştirme değil + paket `com.umutys.wordys` + kimlikler geçerli ve aynı yayıncı. Aksi her durumda Google test birimleri.
  - `AdsConfig` bu kurala bağlandı; logcat'e "Ads: Test/Live units (sebep; WORDYS_ADS_BUILD=…)" yazar.
  - `BuildScript` `-ads test|live` (varsayılan test; `WORDYS_LIVE_ADS` yalnızca o derlemeye girer, ProjectSettings'ten silinir), AAB adı `…-test-ads.aab` / `…-live-ads.aab`.
  - `build_android.ps1 -Ads test|live`; derlemeden sonra `tools/check_aab_ads.py` AAB içinden modu okur, tutmazsa durur. `check_release.py --ads`: bayrak ProjectSettings'e sızarsa HATA.
  - Banner ile alt menü / kartlar arasında 48 birim boş şerit (`HomeScreen.BannerGap`).
  - Gizliyken banner: eklenti `hide` = INVISIBLE + `pause()` (aar'dan okundu), AdMob gösterimi 1 piksel görününce sayar → risk düşük. Gizliyken gösterim olursa logcat uyarısı eklendi.
  - Belgeler: `docs/admob-play-manuel-kontrol.md` (Umut'un listesi), `docs/gizlilik-kvkk-plani.md` (hukukçuya 4 soru; metin DEĞİŞMEDİ), `compliance-audit.md` güncellendi, `release-checklist.md` AdMob + derleme komutları.
- Doğrulama: 448/448 test; Unity derleme kontrolü 0 hata (editör; ayrıca geçici varyantla telefon, telefon+live, editör+BuildScript hepsi 0 hata);
  `build_android.ps1 -DryRun` 17 TAMAM / 0 HATA; ProjectSettings'e sızdırılmış bayrak denemesi HATA verdi; eski AAB 1.0.1-5 "işaretsiz" tanındı.
  Unity'de açılmadı, AAB derlenmedi, telefonda denenmedi (banner boşluğu ve logcat cihazda bakılacak; PC'de banner görünmez).
- ⚠ Play'deki kod 5 GERÇEK reklam istiyor: Umut ve testçiler reklama dokunmasın.
- Sırada: Umut değişiklikleri onaylar → commit → AAB 1.0.1 **kod 6 test-ads** (`-VersionCode 6 -LastCode 5`) → kapalı teste. Umut: manuel liste A (ret e-postası!).
  Not: Unity açılınca `Wordys.Core.csproj` yeni dosyayı listeler (eski csproj ile editör derlemesi "AdServingMode yok" der, gerçek hata değil).

## 4 Ara (7) · Altın dengesi giderlere de uygulandı + bağımsız inceleme (Umut onayladı, main'de)
- Ek tahmin 150, Seri Kalkanı 150, arşiv günü 60. Tema satın alma / deneme sonu / kalkan / arşiv / ek tahmin: altın yetmeyince "Mağazaya git". Nasıl oynanır'da artan ipucu fiyatı.
- Opus incelemesi (bugünkü tüm kod): kritik hata yok; düzeltilen 3: yalnız günlük/zincir oynamış oyuncunun teması açığa dönüyordu, ek tahminde mağaza yoktu, hiç okunmayan `PremiumThemeCoinCost` kaldırıldı.
- Yayın öncesi listeye: Remote Config `economy` boş olmalı; Play ürün adlarındaki altın miktarları yayını engeller.
- Doğrulama (PC): 422 test, derleme / yerelleştirme 0 hata, ekran turu hatasız, PC kaydı geri yüklendi. "Mağazaya git" düğmelerine turda basılmadı. Telefonda denenmedi.
- Açık (Umut seçmedi): zincirde jetonsuz oyuncuya ipucu penceresi, Defter sarı başlığı, "1 jeton" yazısı.
- ⚠ HER SÜRÜM YÜKLEMESİ / YAYIN ÖNCESİ Umut'a hatırlat: `docs/release-checklist.md` › Yayından önce unutma (Play ürün adları!). Push yok.

## 4 Ara (6) · Altın yetmiyor penceresi + Büyük klavye + açık modda açık tema (Umut onayladı, main'de)
- Umut: "hepsini yapalım sırayla". Tasarım: `docs/superpowers/specs/2026-12-04-ipucu-penceresi-klavye-tema-design.md`.
- `NoCoinsPopup` (reklam +1 ipucu / mağaza), Ayarlar › Klavye Normal/Büyük (kelime oyunu + zincir), yeni kayıtta telefon açık moddaysa Klasik Aydınlık, `hint_no_coins` olayları + ayar rehberi (`docs/analitik-olaylar.md`).
- Düzeltme: ipucu fiyatı açık düğmede sarı yazıyla okunmuyordu → yazı rengi (altın simgesi sarı). Bu son düzeltme ekranda görülmedi.
- Doğrulama (PC): 422 test, derleme 0 hata, yerelleştirme/analitik 0 hata, ekran turu hatasız, PC kaydı geri yüklendi. Telefonda denenmedi (açık mod algılama yalnız cihazda çalışır; reklam düğmesi PC'de sönük).
- APK/AAB en son (Umut). Sırada: telefonda deneme (reklam, satın alma, zincir, açık mod), veriyle ekonomi ayarı testçi verisi gelince. Push yok.

## 4 Ara (5) · İlk yorumlar uygulandı ve main'e alındı (`ba1c767`, 415 test)
- Umut onayladı: geliri sert kıs + fiyatı artır + altın paketleri de dengelensin. Tasarım/plan: `docs/superpowers/{specs,plans}/2026-12-04-yorumlar-ekonomi-acik-tema*.md`.
- Ödüller kısıldı; ipucu 120/80, aynı turda 2× ve 4×; temalar 400-2400, premium 6000; paketler 400/1200/3500; başlangıç paketi 800.
- Yeni ücretsiz tema `klasik_aydinlik`. Düzeltme: kayıt onarımı ücretsiz tema seçimini Klasik'e döndürecekti.
- Doğrulama (PC): 415 test, derleme 0 hata, yerelleştirme 0 hata, ekran turu hatasız, PC kaydı geri yüklendi. İpucu düğmesinde yeni fiyat ekranda görülmedi (turda jeton vardı). Bağımsız inceleme yapılmadı. Telefonda denenmedi.
- Umut onayladı. APK/AAB şimdi derlenmeyecek: önce geliştirme sürecek, derleme en son. Mağaza görsel/açıklama/Play metinleri yayın öncesi (`docs/release-checklist.md` › Yayından önce unutma). Klavye boyutu beklemede. Push yok.

## 4 Ara (4) · Mağaza görselleri onaylandı → AAB 1.0.1 kod 5
- Umut `Builds/StoreDraft-1.0.1/` görsellerini onayladı.
- ✅ AAB `Builds/Wordys-1.0.1-5.aab` (`6b571d2`, yayın denetimi 15 TAMAM / 0 HATA). Kod 4 yerine bunu yükle. Telefonda denenmedi.
- Umut Play'de: kapalı test (Alpha) sürümü 1.0.1 (kod 5; taslaktaki kod 2 paketi çıkarılacaktı), Türkiye, "Wordys test" listesi; onaylı görselleri mağaza girişine yükledi.
- Sırada (Umut): Yayın özetinde incelemeye gönderimi kontrol et, onaydan sonra katılım bağlantısını testçilere yolla, telefonda zincir/reklam/satın alma, kapalı test 12 kişi × 14 gün, üretimden önce yasal adres.

## 4 Ara (3) · Zincirde bilgisayarın harfleri renkli + temalı mağaza görselleri
- Umut: bilgisayarın kelimelerinde ilk/son harf görünmüyordu (beyazdı) → yeşil olmalı; mağaza görselleri tek tema olmasın, Neon öne çıksın,
  bir sayfada 3 tema (tanıtım videosundaki gibi: `umutys-media/src/videos/wordys/ThemesScene.tsx`).
- `WordChainScreen.AddDuelRow`: iki tarafta da vurgu rengi; yeni `ThemeColors.TintedInk` (3:1, renk tonunu koruyup koyulaştırır/açar).
  Okyanus'ta turuncu 4,4 kontrastla eskiden oyuncunun harfleri de beyaza düşüyordu; açık temalarda (Aydınlık/Defter/Kalp) siyaha düşüyordu.
- `ScreenshotTour` mağaza çekimi: sahne başına tema (`UseTheme`, çekim için sahiplik verir, Temalar ekranından önce geri alır):
  oyun Neon, zincir Klasik, günlük Günbatımı, sandık Uzay, anlam Orman, serbest oyun Çini, ipucu Neon; + aynı tahta Klasik/Kalp/Neon.
  `compose_store.py themes_trio`: 6. görsel 3 telefon yelpaze (ortada Neon), Temalar listesi yerine.
- Çekim `Builds/StoreShots-tema/`, taslak `Builds/StoreDraft-1.0.1/` (ozet_tr/ozet_en). Önceki tek temalı taslak `StoreDraft-1.0.1-tek-tema`. UMUT ONAYI BEKLİYOR.
- Doğrulama: 402/402 test, derleme 0 hata, yerelleştirme 0 hata; çekim hatasız; PC kaydı geri yüklendi (2450). Açık temalardaki koyulaşmış renk ekranda görülmedi.
- AAB 1.0.1-4 bu düzeltmeyi İÇERMİYOR → görsel onayından sonra AAB kod 5.

## 4 Ara (2) · RAY düzeltmesi + Klasik zincir kaldırıldı → AAB 1.0.1 kod 4 (commit'li: 3962b2b)
- Umut: zincirde RAY kabul edilmiyor; Klasik zincir saçma → kaldır; oyunu yayına hazırla.
- Kök neden: Zemberek `abbreviations.dict` "Ray", "Tıp", "Tema"… içeriyor, derleyici bunları her listeden atıyordu.
  `build_wordlists.py`: `TR_ABBREV_OK` (AB AK AR AÇ AŞ UN KAP POS RAM RAY ROM TAB TIP TİM MİT PER DİSK TEMA) → tahmin/zincir kelimesi olur, cevap OLMAZ (cevap listeleri değişmedi).
  Sonuç: chain_extra +16, allowed_4 +TEMA. Test eklendi (RAY, TIP). 402/402.
- Klasik: Oyun Modları'ndan çıktı (Süreli | Bilgisayara karşı, altında Sonsuz), İstatistik'te Klasik rekoru gösterilmiyor; enum Core'da duruyor (eski kayıtlar).
  FeatureTour Klasik yerine Sonsuz'a basıyor, ReleaseTour sadece Sonsuz.
- `docs/store/listing.md` 11 tema → 12 tema. Mağaza görseli 7 (Oyun Modları) "Klasik" gösteriyor → yeniden çekilecek.
- Doğrulama (PC): 402/402 test, derleme 0 hata, yerelleştirme 0 hata; ReleaseTour 2 çalıştırma 58 PASS / 0 FAIL;
  FeatureTour 3 çalıştırma 52 PASS / 0 FAIL (50.000 altınlı geçici kayıtla; gerçek kayıtta 2450 altın Neon'u alamayınca deneme penceresi açık kalıyor,
  zincir saati o yüzden duruyor → bilinen tur sınırı, oyun hatası değil). PC kaydı geri yüklendi (2450 altın).
- Mağaza görselleri yeniden çekildi: `Builds/StoreDraft-1.0.1/` (ozet_tr/ozet_en; 7. görselde Klasik yok). Eski taslak `StoreDraft-1.0.1-eski`. UMUT ONAYI BEKLİYOR.
- ✅ AAB `Builds/Wordys-1.0.1-4.aab` (15 TAMAM / 0 HATA). Kod 3 yerine bunu yükle. Telefonda denenmedi.
- Sırada (Umut): görsel onayı → Play'e yükleme (dahili/kapalı test), telefonda zincir/reklam/satın alma, kapalı test 12 kişi × 14 gün, üretimden önce yasal adres.

## 4 Ara · Açılış ekranı + dil sorusu kaldırıldı (commit'li)
- Umut kararı: dil sorulmaz, telefonun diliyle başlar, Ayarlar'dan değişir; köşe TR/EN düğmesi yok. `LanguagePopup` silindi.
- Yeni `AppUI/LaunchScreen.cs` + `Resources/Brand/logo_w.png`: W işareti, WORDYS kutuları, KELİME BULMACA / WORD PUZZLE; ~2 sn, dokununca geçer. Banner, başarım ve kayıt uyarıları ekran gidince.
- PC'de görüntülendi (temiz kayıtta Ana Sayfa'ya pencere olmadan geçiyor), 400/400 test, PC kaydı geri yüklendi. Telefonda denenmedi; Android simge ekranından geçiş orada bakılacak.
- Yeni test APK derlendi: `Builds/Wordys-Test.apk` (4 Ara 00:27, açılış ekranı dahil). Umut telefonda deneyecek; commit edildi (`f769ced`), push yok. AAB en son.

## 3 Ara (gece, 23:50) · Test APK derlendi
- `Builds/Wordys-Test.apk` (`6a34076`, derleme 0 hata). `.dev` satırı geri alındı. Sırada (Umut): telefonda zincir, açılış hızı, ödüllü reklam; sorun yoksa AAB kararı.

## 3 Ara (gece) · Kelime Zinciri düzeltmeleri oyun içinde doğrulandı (commit'li)
- Kapatılan: Ğ (TR) ve X (EN düello) ile tek hamlede kazanma, Ğ ile günlük hakkın yanması (`DeadEnding`: can götürmez, sayılmaz).
- Yeni: rekor satırı, ortada açılan sonuç penceresi (`Popups/ChainResultPopup.cs`), zincir ekranında ⚙ yok.
- Turda bulunup düzeltilen: süre bitince sayaç "1 sn"de kalıyordu; "Kelimeyi Bildir" bildirimi sonuç penceresinin üstüne biniyordu.
- Doğrulama (PC): 400/400 test; geçici QA turu zincir 18, tema 96, serbest oyun 24 PASS; ReleaseTour (2 çalıştırma) 60 PASS, 0 FAIL.
  Genel akış turu 560 sn sınırında yarıda kesildi (256 PASS; zor seviyede ek satır beklentisi yanlıştı, normal seviyede ayrıca geçti; bir kez görülen 4 harf serbest oyun FAIL'i 24 tekrarda çıkmadı).
- PC kaydı yedekten geri yüklendi. Geçici `TempQaTour.cs` projeden çıkarıldı.
- Açık: Defter temasında sonuç pencerelerinin sarı başlığı beyazda zor okunuyor (kelime oyununda da öyle) → Umut'a soruldu.
- Sırada: AAB kararı en sona bırakıldı (Umut). AAB 1.0.1-3 bu değişiklikleri İÇERMİYOR (yeni AAB gerekirse kod 4 olabilir, kod 3 Play'e yüklendiyse). Telefonda denenmedi.

## 3 Ara (akşam) · Mağaza görsellerine Kelime Zinciri, dal main'e, AAB 1.0.1 kod 3
- Umut sordu: zincir yeni mağaza görsellerinde yoktu (çekim listesi zincirden önceki 8 sahneydi). `ScreenshotTour` mağaza çekimine 9. sahne eklendi:
  bilgisayara karşı düello, 4 hamle + yarım yazılmış kelime; rakip ve başlangıç kelimesi sabit tohumla (her çekim aynı, TR SÜRE…KALAY / EN MEAN…YOUNG).
  `compose_store.py`: zincir 2. görsel ("Kelime Zinciri'nde yarış" / "Play Word Chain"); Play en fazla 8 telefon görseli aldığı için Haftalık görevler çıktı (çekimde duruyor).
  Yeni taslak `Builds/StoreDraft-1.0.1/` (ozet_tr / ozet_en) → UMUT ONAYI BEKLİYOR.
- Dal incelemesi (Claude): 1.0.0 cevap sırası 8 listede de ön ek olarak aynı, daily_5 değişmedi, 393/393 test. Engel yok.
  Umut `tr_yeni_cevaplar.md` listesine bakmadı; "eksik yoksa AAB" dedi → main'e alındı, AAB derlendi.
- ✅ AAB `Builds/Wordys-1.0.1-3.aab` (main `8cfb193`, 15 TAMAM / 0 HATA). Sırada (Umut): görsel onayı, kapalı/dahili teste yükleme, telefonda zincir/reklam/satın alma, Play'de theme_neon/cini/kalp.

## 3 Ara (öğleden sonra) · Kelime haznesi: Task 5 bitti, sırada bağımsız inceleme
- Dal `kelime-haznesi` (main'e ALINMADI). Plan: `docs/superpowers/plans/2026-12-03-kelime-haznesi.md`, ledger: `.superpowers/sdd/2026-12-03-kelime-haznesi/progress.md` (git'te yok).
- Task 1-5 bitti: TR cevap 819/1700/1385/1000 (≈4.900, eski sıra korunuyor), türev tahminler, zincir rakibi her uzunluktan; anlamlar 4606/4905 (%93,9), 66 elle düzeltme (HİSAR, MİSKET, BANJO dahil).
- Denetimler: 393/393 test, check_localization hata yok, FeatureTour 3 çalıştırma 0 FAIL (altın yetmeyen kayıtta tema satın alma adımları düşer; altınlı geçici kayıtla 35 PASS), ReleaseTour 2 çalıştırma 0 FAIL.
  check_release `--last-code 2` tek HATA: ProjectSettings kodu 2; AAB `-versionCode 3` ile derlenirken geçer.
- Ek düzeltme: tema denemesi sonuç penceresindeki altın fiyat düğmesinde simge yazı rengini alıyordu (Aydınlık/Klasik'te siyah); `iconRole: "coin"` verildi, turda sarı görüldü.
- **PC kaydı yolu `%USERPROFILE%\AppData\LocalLow\Umutys\Wordys\save.json*`** (DefaultCompany eski). İlk tur yanlış klasörü yedekledi, gerçek kayıt 2 Ara 22:42 yedeğinden geri yüklendi (2450 altın, bölüm 32).
- Sırada: (1) bütün dalın bağımsız incelemesi + bulguların düzeltilmesi, (2) Umut `docs/wordlists/tr_yeni_cevaplar.md` listesine göz gezdirir ve onaylar, (3) main'e birleştirme, (4) AAB 1.0.1 kod 3.
- Ayrıca bekleyen: mağaza görselleri onayı (`Builds/StoreDraft-1.0.1/ozet_tr.png`, `ozet_en.png`), Play'de theme_neon/cini/kalp ürün kontrolü.

## 3 Ara · Test edilen iş commit'lendi
- Umut istedi: 2 Ara işi commit'lendi (387/387 test, `.dev` bundleId geri alındı). AAB 1.0.1 **kod 3** henüz derlenmedi.
- Sırada (Umut): kelime haznesini genişletme (yasaklı kelime / özel isim kuralı korunacak), sonra mağaza görselleri (onaysız Play'e gitmez).
- Mağaza görsel taslağı hazır: `Builds/StoreDraft-1.0.1/` (özet: `ozet_tr.png`, `ozet_en.png`), hepsi Klasik, 12 tema yazısı. UMUT ONAYI BEKLİYOR; onaylı eskiler `docs/store/final/` duruyor.
  Düzeltme (commit'siz): `ScreenshotTour` mağaza çekiminde Klasik artık seçiliyor (Temalar ekranından çıkınca PC kaydının teması sızıyordu); `compose_store.py` 12 tema. PC kaydı geri yüklendi.
- Kelime haznesi: Umut'a neden/ne istediği soruldu. Tespit: ALYA/REMZİ hiçbir listede yok (özel isimler kapalı); cevap havuzunda yedek aday çok ama gözden geçirilmemiş.

## 2 Ara (gece) · Son görsel kontrol: kapalı teste aday, Umut'un telefon onayı bekleniyor
- Güncel koddan: 387/387 test, Windows tur + mağaza derlemesi başarılı, ReleaseTour (2 aşama) 0 FAIL, ekran turu 70 kare ve mağaza çekimi hatasız. PC kaydı geri yüklendi.
- Görseller Umut'a sunuldu: `Builds/SonDurum/` (7 sayfa + `magaza_ham/`). Test APK `Builds/Wordys-Test.apk` (2 Ara 21:16) güncel kodu içeriyor.
- Sıra: Umut telefonda dener → onay → `AndroidResolverDependencies.xml` .dev satırı geri al → commit → AAB 1.0.1 **kod 3** (yerel AAB kod 2 eski) → kapalı test.
- Açık: telefonda Kelime Zinciri / reklam / satın alma doğrulanmadı; Play'de `theme_neon`, `theme_cini`, `theme_kalp` ürünleri teyit edilecek; yeni mağaza görselleri Umut onayı olmadan Play'e gitmez.
- Küçük görsel notlar (engel değil): TR ipucu "1 jeton" fiyat gibi okunabiliyor; Orman ipucu düğme yazısı ve Defter "Bugünkü kelime hazır" yazısı soluk.

## 2 Ara (akşam) · Claude: Codex'in yeni işini test ediyor (AAB öncesi)
- Girdi: `docs/claude-test-devir-raporu.md` (commit'siz: Neon klavye, düello arayüzü, Günlük Zincir çıkış onayı, zincir rekorları, Başarımlar).
- Umut: önce test, onayı kendisi verecek; commit / AAB / Play yüklemesi onaydan SONRA. Telefon bağlı değil → PC testi.
- PC testi bitti: 387/387 test; yeni `DevTools/ReleaseTour.cs` (`-wordysRelease <klasör>`, 2 çalıştırma) 57 PASS; ekran turu 70 kare hatasız;
  FeatureTour yeni Günlük davranışına güncellendi (altın yetmeyen kayıtta satın alma adımı düşer; "clock not reset" eşiği zamanlamaya bağlı).
- Düzeltilen 2 görsel hata: düello "Bu harfle başla" üstüne harf biniyordu; EN Ana Sayfa görev kartında "CLAIM" sığmıyordu.
- AAB kuru denetim 1.0.1 / kod 3 (LastCode 2): 15 TAMAM. Güncel test APK derleniyor → Umut telefonda bakacak.
- Açık küçük notlar: zincir sonuç ekranı başlangıç kelimesini sayıyor ("4 kelime"), İstatistik saymıyor ("3"); Aydınlık'ta "Al" düğmelerinde altın simgesi siyah.

## 2 Ara · GPT işi alındı: zincir sözlüğü, sözlük denetimi, Klasik düzeltmesi
- GPT'nin commit'siz işi (Kelime Zinciri: her uzunlukta kelime + `chain_extra.txt`, çıkmaz kuralı `Blocked`, ipucu tekrarı, tema süsleri/efektleri) tek commit'te alındı.
- **Sözlük denetimi:** engelleme tam kelime eşleştiriyordu → türevler geçiyordu (FUCKED, WHORES, PORNOS…; TR: BOK, ZENCİ, SPERM…). 255 kelime (EN 220, TR 35) listelerden çıktı,
  `build_wordlists.py` içine `TR_AUDIT_BLOCK` / `EN_AUDIT_BLOCK` eklendi. Yolculuk cevabı `HELL` çıktı. Otomatik tarama, tek tek okuma değil.
- **Klasik geri alındı (Umut kararı):** düz siyah zemin + decor none (GPT'nin gradyan/ışık lekesi kalktı); "yanlış yerde" işareti yeniden ⇄ (nokta `bd74e8d`'de gelmişti).
  Hâlâ açık: Klasik `accentText` koyu yeşil (#07291E) — Umut'a sorulacak. Diğer temalardaki GPT değişiklikleri (efektler, süsler) Umut'ça görülmedi.
- Ekran turu/mağaza çekimi bilgisi: tur (`-wordysTour`) Orman temasıyla çeker, Klasik için `-wordysStore` kullan. Windows derlemesi hedefi Android'den çevirir.
- Hâlâ yapılmadı: Kelime Zinciri telefonda denenmedi (122 bin kelimelik sözlük açılışı yavaşlatabilir).

## 1 Ara (7) · Crashlytics + Remote Config + API 36 (commit'li, Android test derlemesi başarılı)
- Umut "yapalım" dedi. Yapılanlar (ayrı commit; GPT'nin işi commit'e GİRMEDİ). Test derlemesi: 0 hata, Crashlytics + Remote Config gradle'a girdi:
  `Packages/manifest.json` + `tools/get_firebase.ps1` → crashlytics + remote-config 14.2.0 (tgz'ler `Packages/firebase/`, git'te yok);
  `Platform/RemoteEconomy.cs` (anahtar `economy`, JSON; 12 saatte bir çeker, bir sonraki açılışta etkin; hepsi ya da hiçbiri);
  `EconomyConfig.ApplyRemote` + `Default` artık güncel kopya döndürüyor (GameManager/DailyRewardPopup önbelleği kaldırıldı) + 10 test;
  Crashlytics toplama rıza durumuna bağlı (`ApplyConsent`); gizlilik politikasına TR+EN bölüm; `BuildScript` + `ProjectSettings` hedef API 36 sabit.
- Umut Play veri güvenliği + Reklam Kimliği beyanını ve AdMob GDPR'ı yaptı/doğruladı (Avrupa tüzüğü mesajı yayında). Kalan: Crashlytics sembol yüklemesi (IL2CPP) AAB 1.0.1'de denenecek;
  Remote Config `economy` parametresi Umut'ta isteğe bağlı. Test derlemesi `AndroidResolverDependencies.xml`'e `.dev` bundleId yazar → commit'ten önce geri alınmalı.

## 1 Ara (6) · Genel eksik incelemesi (Umut sordu)
- Ana klasörde (main) **kimin olduğu belli olmayan, commit'lenmemiş iş** var (27 dosya + `chain_extra.txt` TR 13.9k / EN 122k kelime):
  zincirde her uzunlukta kelime (EN'de tek harfli A / I dahil), "çıkmaz" kuralı → `Blocked`, tema kazanma efektleri (gece "moonlight" vb.),
  `accentText` koyulaştırma, **Klasik'e yeniden gradyan zemin + "glow" süsü** (Umut 29 Kas'ta REDDETMİŞTİ). `dotnet test`: 364/365, `ThemeTests` 1 hata.
  Umut'a soruldu: bu iş kimin, alınacak mı. Karar gelene kadar dokunulmadı.
- Yayına kalan engeller + öneriler Umut'a liste olarak sunuldu (reklam/IAP cihaz teşhisi, AAB 1.0.1, Crashlytics, zor mod vb.).

## 1 Ara (5) · Codex 17+18 birleşti, mod seçimi Oyun Modları'nda (karar A)
- `codex/zincir-3` (ce2a6fa, 17'yi içerir) → yerel dal `entegrasyon/zincir-17-18`, çakışmasız. 360 test, derleme 0 hata, analitik 0 hata. **main'e ALINMADI** (Umut onayı bekliyor).
- **Karar A (Umut):** zincir modları ayrı lobi ekranında değil, doğrudan Oyun Modları penceresinin KELİME ZİNCİRİ bölümünde:
  Günlük Zincir (oynandıysa "· Yarın yeni zincir", basınca sonuç + Paylaş), Klasik / Süreli / Sonsuz / Bilgisayara karşı (2×2).
  `WordChainScreen.Open(mode)` turu hemen başlatır; ekrandaki mod menüsü kaldırıldı, kurallar tur başında ipucu satırında; sonuçta "Mod seç" → Ana Sayfa + Oyun Modları penceresi.
- Düzeltmeler: ödül hakkı olmayan turda sınır mesajı çıkmıyor (`Settle` LimitReached); zincir başlığındaki dev geri düğmesi diğer ekranlar gibi.
- FeatureTour zincir bölümü yeni akışa göre yazıldı: rakip düşünürken klavye kilitli, rakip hamlesi sonrası süre 15'e dönüyor, maçtan çıkış yenilgi,
  Günlük hak tur başında diske yazılıyor, ikinci basışta sonuç + Paylaş, paylaşımda kelime yok. Tur 3 çalıştırmada FAIL yok.
- Telefonda denenecek: klavye hissi, Günlük'ü uygulamayı kapatıp açınca tekrar açılmaması, paylaşım önizlemesi.

## 1 Ara (4) · Deneme sonu satın alma, analitik, Akıcılık, Codex 17-18
- ✅ Umut onayıyla `entegrasyon/tema-zincir` main'e alındı (`964fa03`, 350 test, derleme 0 hata). Telefonda henüz denenmedi.
- `entegrasyon/tema-zincir`'e eklendi: deneme sonucunda "X senin olsun mu?" + altın / mağaza fiyatı düğmeleri (alınca tema seçilir, başlanan ekrana dönülür);
  olaylar theme_trial_start/end/buy_tap/bought, free_play_pick, word_chain_start/end (sözlük güncel, denetim 0 hata);
  Serbest Oyun kartında "Yeni: Kelime Zinciri" (zincir bir kez açılana dek); Akıcılık 30 / 60 / 120 (ekran üst hızı en fazla 120, "Hz" yok).
  Tur 3 çalıştırmada temiz, kayıt farkı yok.
- ✅ Kart adı Umut kararıyla **Oyun Modları** (EN Game Modes): kart "4 · 5 · 6 harf · Zincir", pencere `GameModesPopup` içinde "SERBEST OYUN" ve "KELİME ZİNCİRİ" bölümleri
  (haftalık görev "Serbest Oyun'da…" metni geçerli kalır). Mağaza açıklaması taslağı (`docs/store/listing.md`) güncellendi — Play'e göndermeden önce Umut onayı. Mağaza ekran görüntülerinde eski kart adı var, 1.0.1 ile yeniden çekilecek.
- Codex kartları: 17 (zincir 2: oyun klavyesi, Klasik/Süreli/Sonsuz, puan, rekor) → 18 (bilgisayara karşı, Günlük Zincir, ödül/görev/başarım).

## 1 Ara (3) · Codex: tema denemesi + Kelime Zinciri incelendi
- Dallar `codex/tema-denemesi` (b3b7ab9) ve `codex/kelime-zinciri` (3c3c38b) çakışmasız birleşiyor; testler 340 / 342 / birleşik 344 geçti.
- Birleşik yerel dal `test/birlesik` (main'e ALINMADI) + geliştirici turu `FeatureTour.cs` (`-wordysFeatures <klasör>`, 3 kez çalıştır).
  Windows derlemesinde: deneme süreç öldürülünce kayıtta kalıyor, devam ediyor, kazan/kaybet hakkı tüketiyor, tema geri geliyor,
  kayıt farkı (altın/istatistik/görev/başarım) SIFIR. Zincir: I/İ, tekrar reddi, Yeni Zincir, küçük ekran, EN tamam.
- Bulgu: deneme kelimesi 10 kolay kelimeden rastgele → iki deneme aynı kelimeyi verdi (BÜYÜK). Codex'e bildirilecek.
- Telefon bağlı değildi: telefon klavyesi Gönder tuşu cihazda denenmedi.
- Sonra: Codex `codex/tema-iyilestirme` (bd74e8d; tema-denemesi'ni içerir + Mağaza'dan deneme, 3 temada koyu düğme yazısı,
  Çini yıldız / Neon ışık çizgisi efekti, karo işaretleri ✓ ● × + Ayarlar anahtarı). Yeni dal `entegrasyon/tema-zincir`
  = main + tema-iyilestirme + kelime-zinciri + tur + benim düzeltmelerim (Umut isteği: Kelime Zinciri ana sayfadan çıktı,
  Serbest Oyun penceresinde "Diğer oyunlar" altında; deneme kelimesi diğer denemelerinkini tekrar etmez). 350 test, tur temiz,
  kayıt farkı yok. main'e ALINMADI. Zincir geliştirme fikirleri Umut'a sunuldu (kendi klavyemiz, sonsuz mod/can/rekor, bilgisayara karşı, günlük zincir).

## 1 Ara (2) · Telefon denemesi geri bildirimi (sürüm 2 listesi)
- Hatalar: mağaza (IAP) entegrasyonu, reklamlar düzgün çalışmıyor, Başarımlar'da altın toplarken takılma,
  altın paketlerinde "En popüler / En avantajlı" etiket arka planı düzgün değil, Reklamları Kaldır simgesi yerine "ads/" yazısı.
- İstek: 4 harften 5'e ne zaman geçileceği görünsün (şu an 5 harf 31. seviyede — 30 seviye 4 harf, uzun) → etap etap yol göstergesi.
- İstek: başarımlar çeşitlensin + yeni özellik önerileri. Öneriler Umut'a sunuldu; "4. bölüm (yeni modlar vb.) sonra karar".
- ✅ Başarım takılması (`293be63`): tek satır + özet yeniden kuruluyor, kayıt 1,2 sn sonra yazılıyor.
- ✅ Etiketler (`254d918`): düz, ortalı kapsül (ekran turunda kontrol edildi).
- Reklam: Umut "izin sorulmadı, hiç reklam görmedim, izle'ye basınca izlemiş gibi oluyor" dedi. Kod doğru görünüyor
  (ödül yalnızca earned=true ile). İzin penceresi Türkiye'de zaten çıkmaz (UMP yalnızca AB/İngiltere). Hangi yapının
  kurulu olduğu soruldu (.dev test APK'sı mı, Play dahili test mi) — mağaza/reklam teşhisi buna bağlı. Telefon bağlanınca logcat.
- ✅ "ads/" = oyundaki Reklamları Kaldır rozeti (video + beyaz çizgi). Yeni `Icon.NoAds` (`6361e44`).
- ✅ Umut "bütün daireler/kapsüller En Popüler etiketi gibi olsun" dedi → UIKit.Tag + Pill/IconBadge/bildirim/sayaç düz (`6361e44`), turda kontrol edildi.
- AdMob durumu "İnceleme gerekli" (1 Ara): uygulama Play'e bağlanıp onaylanana kadar gerçek reklam yok; herkese açık olmadığı için onay muhtemelen üretimde.
  Ara çözüm: telefonu AdMob test cihazı yap. ✅ app-ads.txt: `Umutys61/umutys61.github.io` deposu açıldı (Umut izniyle, git kimlik bilgisiyle API), dosya + Wordys'e yönlendiren index yayında. Umut'a kalan: Play'de web sitesi = https://umutys61.github.io, AdMob'da app-ads.txt kontrolü. AdMob mağaza bağlama: "bulunamadı" → üretimde. Ödüllü reklam: ödülsüz kalmıyor, sorun yok. IAP: telefonda fiyat görünüyor mu, sorulacak/denenecek.
- Umut Play dahili test sürümünü kullanıyor (gerçek reklam kimlikleri). Teşhis için USB + logcat istendi; AdMob tarafı (uygulama Play'e bağlı mı, onay, test cihazı) kontrol edilecek.
- ✅ Eşikler 16 / 61 / 151 (`LevelRules`), testler güncellendi.
- ✅ Ana Sayfa uzunluk yolu (4-5-6-7 + "X harfe N seviye") ve "Yeni: X harf!" kutlaması + altın (`0d94151`, `LengthUnlocks`).
  Eski kayıt eski eşikle gördüğü uzunluk için kutlanmaz (`JourneyState.CelebratedLength`). Turda kontrol edildi.
- ✅ EN "Reveal ×1" ana dalda (`hint_reveal_token`).
- Codex'e verildi: görev 14 (başarımlar çekirdeği), görev 15 (5-6 harf liste taraması). Gelince: bağla + Başarımlar ekranı + listeler.
- Not: ekran turu bazen tema adımlarında Haftalık Görevler penceresi açık kalınca "GridArea inactive" yazıyor; tekrar çalıştırınca geçiyor (tur aksaklığı).

## 1 Ara
- Dahili test 1.0.0 (kod 1) yayında; telefonda "öğe bulunamadı" (yeni uygulama yayılma gecikmesi sanılıyor, PC'de katılım sayfası açılıyor). Ödeme profili + %15 dilim + 7 ürün + lisans testi tamam. Sıradaki: Umut telefonda dener, hatalar → sürüm 2 (EN "Reveal ×1" düzeltmesi hazır, EN 1. görsel yeniden çekilecek). Üretimden önce: herkese açık adres (sanal ofis) + GVK 20/B hesabı.

## 30 Kas akşamı
- Play Console'da uygulama oluşturuldu ("Wordys: Kelime Bulmaca", tr-TR). Uygulama içeriği: gizlilik politikası, oturum açma (Hayır), reklam (Evet), içerik derecelendirmesi (PEGI 3; Brezilya 14+), veri güvenliği (gönderildi) TAMAM. Kalan: hedef kitle, resmi kurum/finans/sağlık, tüccar durumu, kategori+iletişim, mağaza girişi.
- AAB 1.0.0 (kod 1) derlendi (`Builds/Wordys-1.0.0-1.aab`, sürüm günlüğü `Builds/release-log.md`), Umut dahili teste yükleyecek. Codex 11, 12b, 13 alındı. İkon: şerit W kalıyor.
- Mağaza görselleri: `tools/store/compose_store.py` (AI arka plan `docs/store/ai/` + gerçek ekran turu `Builds/StoreShots`) → Umut 30 Kas'ta ONAYLADI; onaylı kopyalar `docs/store/final/` (Play'e yüklenecekler). Sonraki sürüme giren düzeltme: EN ipucu düğmesi "1 tokens" → "Reveal ×1" (EN 1. görsel o sürümden yeniden çekilecek).
- Bulut kaydı 1.1'e planlandı (`PROJE-PLANI.md` §8). Sıradaki: Umut "Dahili test › Yeni sürüm" ekranına gelince yayın AAB'si derlenecek. Tüccar durumu kararı Umut'ta.

## Bitenler (commit'li)
- Oyun çekirdeği, tek yol ilerleme, bölümler + sandıklar, Günün Kelimesi, giriş takvimi.
- TR + EN kelime listeleri gözden geçirildi; 21 başarım; temalar: Klasik (siyah, zümrüt ışıklı kenar), Aydınlık, Defter, Harf, Orman, Okyanus, Yıldızlı Gece, Gün Batımı, Uzay, Neon, Çini.
- Altın paketleri (coins_1000/3000/8000).
- Uygulama ikonu + mağaza tanıtım görseli (şerit monogram, `df97512`).
- Her temaya kendi düğme stili (`8fae8fe`). Not: bu commit'e Codex'in başka işleri de karıştı
  (Entitlements, satın alma teslimi, SaveData, GameManager, PurchaseTests). Testler geçiyor.
- `codex-yarim` dalı: Codex'in ilk yarım işi ve onaylanmamış ikon denemesi kenarda duruyor (ana dala alınmadı).

- Codex'in 29 Kas gecesi yaptığı düzeltmeler gözden geçirilip commit'lendi: kayıt yedeği/kurtarma,
  satın almada "onay bekliyor", Günün Kelimesi sabit takvimi (1 Aralık 2026'dan başlar, cevap kayda yazılır),
  renk körü işaretleri (✓ / ⇄ / ✕), uyarlanabilir banner, yolculukta 7. tahmin satırı istatistikte ayrı.
  Benim düzeltmem: bozuk kayıt + yedek yok → oyun artık sonsuza kadar kaydetmemezlik yapmıyor, baştan başlıyor
  (bozuk dosya `save.json.corrupt` olarak saklanır).
- Codex bir test APK'sı derledi: `Builds/Wordys-Android-Test.apk` (paket `com.umutys.wordys.dev`, telefona
  gerçek sürümün yanına kurulabilir). Derleme betiği depoya girmedi, proje ayarları gerçek pakete geri alındı.

- Paylaşım mesajı dolu hâle geldi (başlık, 🏆 skor, 🔥 seri, kareler, Play bağlantısı) ve kare hızı ayarı eklendi
  (Android varsayılan 30 FPS'ti → artık 60; Ayarlar'da 30 / 60 / ekranın en yüksek Hz'i) — `fead45c`.

- Ayarlar ekranı taslak C (profil başlıklı) ile yenilendi, Türkçe klavye tam Q düzeni (Q W X soluk) — `ff941df`.

## 29 Kas akşam oturumu (yol haritası sırası: Codex → tasarım → Firebase → cihaz testi → seri koruma/başlangıç paketi/sandıkta 2× → kelime anlamları → Play Console)
- ✅ 1. adım: Codex işi commit'lendi: ödüllü ipucu günlük sınırı ("Hak doldu"), bildirim izni / telefonda kapalı satırları,
  Serbest Oyun'da 5 harf baştan açık (kullanıcı onayladı), 7 günlük Günün Kelimesi arşivi (ücretsiz; Günün Kelimesi kartı arşiv
  penceresini açar; benim düzeltmem: 1 Aralık öncesi günler listelenmez), kelime anlamı altyapısı (~130 kelime, YZ metni —
  6. adımda doğrulanmış kaynakla değişecek). Codex'in Ana Sayfa yeniden tasarımı ALINMADI (kullanıcı kararı).
- Tasarım parçaları SEÇİLDİ: Düğme A · Işıklı kenar, Kart A · Düz, Kısayol B · Köşeden renk sızan, Zemin B · Hafif ışıma
  (zemini bana bıraktı).
- 2. adım kodu yazıldı (commit'li, GÖRSEL KONTROL BEKLİYOR — takılı Unity yüzünden ekran görüntüsü alınamadı):
  UIKit.Card/FlatCard = düz yüzey + ince kenar çizgisi (yazı renginde %7, açık temalarda koyu çizgi);
  UIKit.CornerGlow = sol üst köşeden renk sızan ışıma (Mask ile yuvarlak köşeye kırpılır) → Ana Sayfa kısayolları
  ve Mağaza ürün/altın kartları (kendi rengi olan kutular); bilgi kartları ve pencereler tamamen düz (renk = rozet).
  Düz kutu basılınca %97'ye küçülür (PressSink). ThemeBackground: sol üstte ana renk, sağ altta "glow" rengi
  ışıması — SONRA KALDIRILDI (aşağıya bak).
  Ekran geçişi: yeni ekran 0,2 sn solarak 36 birim yükselir (oyun ekranı hariç).
  Ekran turuyla bakıldı (tour3). Kullanıcı zemin ışımasını BEĞENMEDİ → kaldırıldı, Klasik düz #09090C + süssüz.
  Hap/oval seçim vurguları köşeli dikdörtgene çevrildi (sekmeler, alt menü). Kenar çizgisi 0.016 (Linear renk uzayı).
  Altın simgeli düğmelerde simge artık sarı (ButtonSkin yalnızca yazı rengindeki simgeyi boyar).
  Sıradaki: kullanıcı onayı → 3. adım Firebase (kullanıcı projeyi açacak).
- Firebase: kullanıcı henüz projeyi açmadı (sırası gelince adımları yazacağım).
- Not: Codex'in 13:54'te başlattığı batchmode Unity (PID 31452) takılı kaldı ve Library/ScriptAssemblies'i yarım bıraktı
  (TextMeshPro DLL'i yok). Kapatma izni verilmedi; kullanıcı kapatıp Unity'de projeyi bir kez açmalı. Derleme kontrolü
  MiniFootballManager'ın DLL'leri ödünç alınarak yapıldı (bildirim paketi hariç her şey temiz; bildirim API'leri kaynaktan doğrulandı).

## Şu an
- Yeni tasarım dili uygulandı (kullanıcı bar stili A'yı seçti; her tema kendi renkleriyle):
  bar "A · Kanal" + RoundFit, kategorili Başarımlar (Hepsini Al, kademe etiketleri), renkli Ana Sayfa kartları,
  sekmeli İstatistik, renkli Mağaza kartları — `d345733`, `3cda6a4`. Aynı kelime iki kez tahmin edilemiyor.
- Henüz yeni dile geçmeyenler: popup'lar (Sonuç, Sandık, Günlük Ödül, Ekstra Tahmin, Serbest Oyun) —
  Codex bu dosyalarda çalıştığı için bekletiliyor. Temalar ekranı zaten tema renkleriyle zengin, dokunulmadı.

- Gerçek AdMob kimlikleri bağlandı (`a30718c`); editör/geliştirme derlemeleri otomatik test reklamı gösterir.
  GitHub Pages yayında: https://umutys61.github.io/Wordys/privacy/ (bildirim/değerlendirme bölümleri eklendi).
  Kullanıcıda kalan: AdMob'da gizlilik URL'sini girip GDPR rıza mesajını yayınlamak, test cihazı, app-ads.txt.

- Boyut/açılış/çökme (`0f43bb5`): telefona inen ~36 MB (önce ~55), Unity splash kapalı, AAB'de
  hata ayıklama sembolleri (Play Console Android vitals; Firebase yerine — kullanıcı isterse 1.1'de Firebase).
- Codex 13:07'den beri çalışıyor, commit'lenmedi: GameHud (ödüllü ipucu limiti), SettingsScreen +
  NotificationScheduler (bildirim izni/engelli satırları), HomeScreen YENİDEN TASARIM (kısayollar tek kartta,
  bölüm kartında eğik harfler, renkler soluk) — kullanıcının onayladığı tasarımı değiştiriyor, kullanıcıya soruldu.
- BAŞTAN TASARIM (29 Kas): kullanıcı "butonlar oturmamış, premium/akıcı olsun, çok renkli olmasın ama B kadar sade de değil" dedi.
  Taslaklar (scratchpad): design_directions.html (A/B/C), design_mix.html (D/E), premium_current.html = MEVCUT YAPI + premium dil
  (yumuşak derinlikli kartlar, tek tip düğme: birincil zümrüt / ikincil koyu / ödül altın çerçeve, renkli küçük simge rozetleri,
  ince barlar, başlık Baloo 2 + metin Inter) → kullanıcı BEĞENMEDİ ("düğmeler/kartlar olmadı, hâlâ şablon gibi").
  Kullanıcı ruhu seçti: CANLI VE EĞLENCELİ. Yeni taslak fun_drafts.html: F · Jöle (kalın kenarlı parlak "basılası"
  düğmeler, mor gece zemini, açık paneller) ve G · Çıkartma (siyah çerçeve + sert gölge, sarı noktalı zemin). Emoji yok,
  çizilmiş simgeler. Seçim bekleniyor; sonra UIKit tasarım sistemi + tüm ekranlar.
- Mağaza ekran görüntüleri: kullanıcı "çok sonra, tasarım daha değişecek" dedi.

## Sıradaki işler (kullanıcıyla anlaşılan sıra)
A. ✅ Codex'in işi commit'lendi (`4316155`): Serbest Oyun'da yarım tur, kelime bildirme, güvenli ödüllü reklam.
B. ✅ Pencereler yeni dilde (`4747aba`): renkli kart + üst kenarda yuvarlak rozet, sandık bölüm renginde.
C. ✅ Günlük yerel bildirim (`c80fd0d`), 19:00, en fazla 3 gün; izin 3. seviyeden sonra.
D. ✅ Uygulama içi puan isteme (`b83d486`), 12. ve 60. seviyeden sonra. Cihazda denenmedi.
E. ✅ Ses/dokunma cilası: durum sesli kutu açılışı, yükselen melodi, yankı, Android tık titreşimleri. Önizleme: Builds/SfxPreview/*.wav. Cihazda denenmedi. Bulut kayıt 1.1'e. APK/AAB en son.

1. `Builds/Wordys-Test.apk` (29 Kas 13:09, `BuildScript.BuildTestApk`) telefona kurulup deneniyor — kullanıcının geri bildirimi bekleniyor.
   Codex 13:07'den beri GameHud/SettingsScreen/NotificationScheduler/Localization'da çalışıyor (commit'lenmedi).
2. Denemede çıkan sorunları düzelt.
3. Yeni AAB derle (`tools/build_android.ps1`), Play Console dahili test.
4. Kullanıcının yapacakları: `docs/release-checklist.md` (Play Console, AdMob gerçek kimlikleri, GitHub Pages, 12 test kullanıcısı, `%USERPROFILE%\.wordys` yedeği).
5. 1.0 sonrası: başka diller (ES/FR/DE/PT) için dil paketi altyapısı.

## 29 Kas gece: Firebase + tema yenileme
- ✅ 3. adım Firebase Analytics (14.2.0) bağlandı: FirebaseAnalyticsService (yalnızca Android cihaz; analitik izni açık,
  reklam izinleri kapalı), gizlilik politikasına Firebase bölümü eklendi (GitHub Pages'e push edilince yayına girer).
  SDK paketleri (60 MB) ve google-services.json git'te YOK: yeni makinede `tools/get_firebase.ps1` çalıştır
  (json yedeği %USERPROFILE%\.wordys\google-services.json). AdMob'un Unity EDM'i ile çakışmasın diye
  Packages/com.google.external-dependency-manager boş yer tutucu paket. Test APK derlendi (test paketi .dev olduğu için
  orada Firebase sessizce kapalı kalır; gerçek veri yalnızca yayın sürümünden gelir).
  Kullanıcıya kalan: Play Console veri güvenliği formunda "Uygulama etkileşimleri / cihaz kimliği (analitik)" işaretlenecek.
- Tema yenileme taslakları (scratchpad theme_revamp.html, 10 tema) kullanıcı TARAFINDAN BEĞENİLDİ — uygulanacak.
  Plan: tema JSON'da "keys" ve "tiles" için ayrı stil, boş kutucuk "outline" görünümü, açılma efektleri
  (highlighter/flicker/shine/scan), Defter çizik + eğri kutucuk, yeni süsler (neon ızgara, gün batımı, su ışığı,
  çini gül deseni, güneş), renkler taslağa göre.
- ✅ Tema yenileme uygulandı (10 tema, Klasik hariç). Tema JSON'da yeni alanlar: "keys"/"tiles" (düğmeden ayrı stil),
  tile.empty "outline", tile.reveal (highlighter/flicker/shine/scan), tile.strike, tile.wobble, background.middle,
  "backdrop" (sunlight/neonGrid/sunset/caustics/rosette/warp → Visual/ThemeBackdrop.cs). Ekran turu artık her temada
  bir tahmin yapıp kutucukları gösteriyor (tour6). Kontrast testleri koyu dolgulu stilleri gerçek dolguya göre ölçüyor.
  Sıradaki: kullanıcı telefonda/ekran görüntülerinde temalara baksın; sonra 4. adım cihaz testi.

## 30 Kas: proje planı
- Proje lideri olarak plan yazıldı: `docs/PROJE-PLANI.md` (kapsam A-D, sprintler, ekip kuralları, KPI'lar, açık kararlar).
- Görev kartları: Codex 01 (Vikisözlük/WordNet anlam verisi, dal `codex/anlamlar`), Codex 02 (haftalık görevler çekirdeği,
  dal `codex/haftalik-gorevler`, 01'den sonra), Sohbet S1 (mağaza metinleri + test davet mesajı).
- Sıradaki (Claude, Sprint 1): B — Seri Kalkanı, sandıkta 2×, başlangıç paketi; sonra yeni test APK'sı.

## 30 Kas: ekonomi + Sprint 1 B
- ✅ Ekonomi gözden geçirildi ve uygulandı (`151ae97`): CoinFlow ile tüm altın giriş/çıkışı Firebase'e gidiyor,
  Günün Kelimesi 50, premium tema 12000, seri çarpanı 1.1/1.25/1.5, Seri Kalkanı / arşiv / başlangıç paketi çekirdeği + testler.
- ✅ Sprint 1 B arayüzü (`1390d63`): Günün Kelimesi penceresinde Seri Kalkanı satırı (2 yuva, "KALKAN AL" →
  300 altın ya da günde 1 reklam), arşivde günde 1 gün bedava, sonrası 100 altın / reklam (UnlockPopup);
  sandık açılınca "Reklam izle: 2× ödül" (altın + ipucu, tema değil); başlangıç paketi mağazada en üstte kart
  + 5. seviyeden sonra Ana Sayfa'ya dönünce bir kez açılan pencere (geri sayımlı); kalkan seriyi kurtarınca
  Ana Sayfa'da bildirim. Ekran turu: tour7 (19_daily_archive, 20_unlock_shield, 21_starter_pack).
  Windows'ta mağaza/reklam olmadığı için 2× düğmesi ve fiyat orada görünmez — cihazda denenecek.
- GitHub Pages ana sayfası eklendi (`aecadae`, docs/index.html). PUSH EDİLMEDİ: kullanıcı onayı bekleniyor
  (push edilince Firebase'li gizlilik metni de yayına girer).
- Codex kart 01'i kendi dalında commit'ledi (`codex/anlamlar` @ `bc9c097`, Vikisözlük/WordNet anlamları) — inceleme sırada.
- ✅ Codex 01 incelendi ve main'e birleştirildi (`a858bf4`): TR %90,9 (1891/2080), EN %99,1. Benim ekim: etiketsiz cinsel
  anlamlar da atlanıyor (`385a056`), Emekçiler penceresine Vikisözlük/WordNet/Firebase atfı (`7160418`).
- ✅ Yeni test APK: `Builds/Wordys-Test.apk` (30 Kas 00:17) — Sprint 1 B + anlamlar. Kullanıcı telefonda deneyecek.
- Sıradaki: Codex 02 (haftalık görevler çekirdeği, `codex/haftalik-gorevler`) Codex'e verilebilir; Claude: Sprint 2
  (A ilk açılış deneyimi, D sonuç ekranında anlam + İstatistik'te Sözlüğüm sekmesi).
- ✅ main GitHub'a push edildi (30 Kas, `3acb18d`): site ana sayfası + Firebase'li gizlilik metni yayında.
- Codex görev listesi yazıldı (sırayla, her biri kendi dalında): 02 haftalık görevler (verildi) → 03 metin anahtarı
  denetimi → 04 analitik olay sözlüğü → 05 anlam kapsamı + Günün Kelimesi denetimi → 06 ekonomi simülasyonu.
  Hepsi araç/veri/test işi; Sprint 2'de Claude'un dokunduğu ekran dosyalarına girmiyor.

## 30 Kas: Sprint 2 (A + D) bitti
- ✅ A · İlk açılış: dil penceresi (telefon dili önde, iki dilli metin), 1. seviyede rehber (FirstRoundGuide:
  renkleri gösteren bir ilk tahmin önerir + gönder tuşu parlar → renklerin anlamı → "ipuçları yukarıda"),
  tur bitince bir kez +50 "Hoş geldin hediyesi" (Sonuç penceresinde). Daha önce oynamış kayıtlar bunu hiç görmez.
  Olaylar: `tutorial_step`, `tutorial_done`. Çekirdek: Core/Onboarding.cs + testler.
- ✅ D · Sözlüğüm: İstatistik'te 4. sekme; çözülen kelimeler anlamlarıyla, en yeni üstte, arama (Türkçe İ/ı doğru),
  öbür dilde kelime varsa dil seçici, en çok 120 kart. Sonuç penceresinde "Sözlüğüne eklendi". Eski kayıtlar
  çözülmüş Günün Kelimeleriyle dolduruluyor. Olaylar: `meaning_shown`, `dictionary_open`. Çekirdek: Core/Vocabulary.cs.
- Düzeltme: FollowRect gölgesi pivotu ortada olmayan kutularda tek yöne taşıyordu (rehber balonunda gri şerit).
- Ekran turu tour9 (01_first_language, 23-26 rehber + hoş geldin, 27-29 Sözlüğüm Klasik/Gece), hata yok. 232 test geçiyor.
- Sıradaki: Codex dallarını (metin-denetimi, analitik, anlam-kapsami, ekonomi-sim, oyun-icerigi) gözden geçirip almak;
  Codex 02 haftalık görevler dalı henüz yok; yeni test APK'sı (Sprint 2 cihazda denensin).
- ✅ Kelime bildirme düzeltildi: "Sözlükte yok" toast'ındaki "Kelimeyi Bildir" düğmesi ezilip daireye dönüyordu
  (UIKit.Button'ın kendi genişliği yok; içeriğe göre boyutlanan yatay toast ona 0 veriyordu → yazı taşıyor, dokunma alanı
  minicik). Artık yazısının genişliğini alıyor. Ekran turuna adım eklendi (13_word_report_toast, 14_word_report_popup):
  düğme genişliği ve üstünü örten bir şey var mı kontrol ediliyor. E-posta taslağı (Android SENDTO) cihazda denenecek.
- ✅ Codex görevleri 02-06 gözden geçirilip main'e alındı:
  02 haftalık görevler çekirdeği (dal `oyun-icerigi`, 27 yeni test → toplam 259) · 03 `tools/check_localization.py` (254 anahtar,
  0 hata) · 04 `docs/analitik-olaylar.md` + `tools/check_analytics.py` (Sprint 2 olaylarıyla güncellendi; 17 olay, 0 hata) ·
  05 TR anlam kapsamı %94,2 (+68), Günün Kelimesi denetimi (ilk yıl tekrar yok; anlamı eksik gün TR 19, EN 1) ·
  06 ekonomi simülasyonu (`dotnet run --project Tests~/Wordys.EconomySim -- --days 30 --seed 1`).
  Benim eklerim: `streak_freeze_used` olayı (planda vardı, gönderilmiyordu); 9 Türkçe anlam elle düzeltildi
  (AŞIK, HARDAL, KAST, ADETA, CİHAZ…) → `tools/definitions/overrides_tr.txt`, üretici betik her seferinde uygular.
- Sprint 3 notu (haftalık görev ekranı): `long_word` (6+ harf) görevi 6 harf kilidi açılmamış oyuncuya gelmemeli.
- Ekonomi notu: simülasyonda reklamsız hafif oyuncu ilk altın temasını 4. gün, üçüncüsünü 22. gün alıyor —
  altın paketlerine ihtiyaç düşük olabilir; kapalı test verisiyle karar verilecek (şimdilik değişiklik yok).
- ✅ Yeni test APK: `Builds/Wordys-Test.apk` (30 Kas 10:17, paket `.dev`) — Sprint 2 (ilk açılış, Sözlüğüm), kelime bildirme
  düzeltmesi, yeni anlamlar. Kullanıcı telefonda deneyecek. İlk açılışı görmek için uygulama verisini silip açmak gerekir.
- Sıradaki (Sprint 3): C haftalık görevler ekranı + oyun akışına bağlama, cihaz hataları, mağaza ekran görüntüleri, yayın AAB'si.
- Codex'e yeni kartlar (sırayla, her biri kendi dalında): 07 haftalık görev kuralları (kilitli `long_word` gelmesin,
  `RecordRound`, rozet sayısı, kalan süre — Sprint 3 ekranı buna bağlı, ÖNCE bu) → 08 eski kayıt uyumluluğu testleri →
  09 `tools/check_release.py` yayın öncesi denetim → 10 Türkçe anlam boşlukları (Günün Kelimesi önce).
  Codex'e verilecek mesaj: "docs/gorevler/codex-07-gorev-kurallari.md kartını oku ve uygula; bitince 08, 09, 10."
- ✅ main GitHub'a push edildi (30 Kas, `c2ffc85`): Sprint 2, Codex 02-06, kartlar 07-10 uzakta. Codex'e 07 verilebilir.

## 30 Kas: Sprint 3 başladı
- Haftalık görevler tasarımı: Umut **A1 · Detaylı kart**ı seçti (Ana Sayfa'da 2×2'nin altında tam genişlik, pembe #E2568F,
  3 görev satırı + hafta sandığı çentikleri; dokununca pencere). Belge: `docs/superpowers/specs/2026-11-30-haftalik-gorevler-ekrani-design.md`
  (+ taslak html yanında). Umut'un belge onayı bekleniyor; sonra plan + uygulama.
- ✅ Codex 07 (görev kuralları: `MinLevel`, `RecordRound`, `ClaimableCount`, `TimeLeft`) ve 08 (eski kayıt uyumluluğu, 4 fixture)
  alındı. 08'in bulduğu hata düzeltildi: v1 kayıtta `LastWord` yok → kazanılan son tahmin Sözlüğüm'e alınıyor. 288 test geçiyor.
- DİKKAT: Codex 08'i ana proje klasöründe yaptı (klasör `codex/kayit-uyumlulugu` dalında kaldı). Ben main'i
  `C:/Users/Umut/AppData/Local/Temp/Wordys-claude-main` worktree'sinde tutuyorum. Codex'ten kendi worktree'sini kullanması istenecek;
  Unity derlemesi/ekran turu ana klasörde yapıldığı için ana klasör main'e dönmeli.
- ✅ C · Haftalık görevler ekranı (plan `docs/superpowers/plans/2026-11-30-haftalik-gorevler-ekrani.md`, 6 görev):
  Ana Sayfa'da A1 kartı (2×2'nin altında, pembe), görev penceresi (ödül yalnızca burada, altın sayaca uçar), hafta sandığı
  (300 altın + 1 ipucu, sandık animasyonu), biten turlar `GameManager.EndRound`'da görevlere işleniyor (arşiv sayılmaz),
  olaylar `quest_complete`/`quest_week_done`, altın etiketleri `quest`/`quest_chest`. Ana Sayfa artık kaydırılabilir
  (16:9'da kart sığıyor, uzun telefonda ortalı ve sabit). Ekran turu tour15 (32-41 haftalık, 64-65 kısa ekran), 293 test.
  Gece yarısı düzeltmesi: Ana Sayfa açık kalsa da kart gün değişince (Son gün!, yeni hafta) kendini yeniler (tour16 42_weekly_home_next_week).
- Unity derlemesi/turu şimdilik `C:/Users/Umut/AppData/Local/Temp/Wordys-claude-main` worktree'sinde (kendi Library'si var,
  git'e girmeyen Firebase/StreamingAssets dosyaları kopyalandı). Ana klasör Codex'te (`codex/anlam-bosluklari`).
- Sıradaki: Codex 09 (`codex/yayin-denetimi`, bitti) ve 10'u gözden geçir; yeni test APK; mağaza görselleri; yayın AAB'si.

- ✅ Codex 09 (`tools/check_release.py`: 15 TAMAM / 1 UYARI hedef SDK otomatik (API 36) / 0 HATA) ve 10 (TR anlam %98,65,
  Günün Kelimesi ilk yıl TR 0 eksik; EN'de COMET günü eksik) alındı. 93 yeni anlam okundu; PATATES ve BENZİN elle düzeltildi
  (`overrides_tr.txt`, toplam 11). Codex 10'u kendi worktree'sinde yaptı (kurala uydu).
- ✅ Ana klasör yeniden `main`'de (geçici worktree kaldırıldı). Yeni test APK: `Builds/Wordys-Test.apk` (30 Kas 11:20) —
  haftalık görevler, gece yarısı düzeltmesi, Codex 07-10. Kullanıcı telefonda deneyecek.
- Sıradaki: telefondan gelen geri bildirim → düzeltmeler; mağaza ekran görüntüleri; yayın AAB'si (önce `python tools/check_release.py --last-code N`).
- Yeni görev listesi (30 Kas): PROJE-PLANI §6b kalan işler + §6 üç açık karar; Codex kartları 11 (görev ekonomisi) → 12 (İngilizce anlamlar) → 13 (denetimli yayın derlemesi); Sohbet S2 (ekran görüntüsü yazıları). APK artık yalnızca istenince ya da toplu düzeltmeden sonra.
- ✅ Android ön taraması: Sözlüğüm arama kutusu Android'de klavye üstünde ikinci yazı kutusu açmıyor (`shouldHideMobileInput`).
- ✅ Mağaza ekran görüntüsü modu: `BuildScript.BuildWindowsStore` (geliştirme derlemesi değil → filigran yok, `WORDYS_STORE_SHOTS`)
  + `Builds/WinStore/Wordys.exe -screen-width 540 -screen-height 1170 -screen-fullscreen 0 -wordysStore <klasör>` →
  TR + EN 8 sahne (+ Sözlüğüm alternatifi), 1080×2160 (Play sınırı 2:1). Son çekim: `Builds/StoreShots/` (git'te yok).
  Yazılar (S2) gelince üstlerine eklenecek. Tur artık odak kaybında durmuyor (`runInBackground`).
  Not: İngilizce anlamlarda PLANT = "fabrika binaları", LIGHT = fizik tanımı → Codex 12 bunu çözecek.

## 30 Kas öğle: telefonda açılış çökmesi + Göster düzeltmesi
- Kullanıcı 11:20 APK'sini eskinin üstüne kurdu: oyun yarım açıldı (eski sahne, REKLAM ALANI, sürekli NullReference).
  Kök neden: `0f43bb5`'teki Medium kod budaması Newtonsoft'un yansımayla çağırdığı koleksiyon kurucusunu sildi →
  var olan HER kayıt `ArgumentNullException` ile okunamadı (JsonException olmadığı için SaveStore çöktü). Temiz kurulumda
  okunacak kayıt olmadığından görünmüyordu. Budanmış DLL'lerle bilgisayarda yeniden üretildi.
- Düzeltme: `Assets/link.xml` Newtonsoft.Json'u korur; `SaveFile.Read` beklenmeyen okuma hatasında çökmez, dosyayı korur,
  yazmayı kapatır, `LastError` günlüğe yazılır. Yeni budanmış DLL'lerle 4 test kaydı + gerçek kayıt okundu.
- Göster: önceki tahminde zaten yeşil olan sütunu açıyordu (ADAM → A). `Core/RevealHint.Candidates` bilinen sütunları
  atar; yeni harf kalmadıysa altın alınmaz, "Gösterilecek yeni harf kalmadı" uyarısı. Testler 296/296.
- Yeni test APK: `Builds/Wordys-Test.apk` (30 Kas 13:20) — iki düzeltme de içinde (global-metadata ile doğrulandı).

## 30 Kas akşam: internetsiz mağaza
- ✅ Fiyatı gelmemiş satın alma düğmeleri (Mağaza, altın paketleri, Temalar, Başlangıç Paketi, Geri yükle) artık basılabiliyor ve
  nedenini söylüyor: telefonda internet yoksa "İnternet yok" etiketi + "İnternet bağlantısı yok. Satın almak için internete bağlan.",
  varsa "Mağazaya şu an ulaşılamıyor. Biraz sonra tekrar dene." Satın alma internet yüzünden düşerse aynı mesaj. Ödüllü reklam
  internetsizken "İnternet bağlantısı yok, reklam yüklenemiyor." diyor (`L.Offline`, `L.StoreUnavailableMessage`). Cihazda denenecek.
- Paylaşım mesajı: kullanıcı "kareler paylaşılıyor ama renk olarak sadece…" dedi (cümle yarım). Kod 🟩/🟨/⬛ üretiyor;
  ne gördüğü soruldu.
- Saati ileri alma: 1.0'da dokunulmuyor (öneri). Sıralama tablosu: 1.1 fikri, kullanıcıya nasıl olacağı anlatıldı.
- ✅ Paylaşım (Umut onayladı): Günün Kelimesi harfsiz kalıyor; Yolculuk ve Serbest Oyun sonuç penceresinde harfli paylaşım
  ("Wordys · Seviye 42", her satır "🟩🟩🟨⬛🟩 → KALEM", kaybedince "Kelime: X"). Paylaş düğmesi Ana Sayfa'nın yanında (pencere uzamıyor).
  `ShareText.BuildRound` + 2 test. Ekran turunda bakıldı (koyu + açık tema).
- ✅ Sıralama kodu (Umut "yapalım" dedi): her dilde 2 Play Games tablosu — en yüksek seviye + bu hafta atlanan seviye
  (Play'in haftalık sıfırlamasıyla aynı: pazar 00:00 Pasifik). Core/Leaderboards.cs (+8 test, 306 toplam), kayıtta `WeeklyClimbs`,
  Platform/ILeaderboardService + PlayGamesLeaderboardService (`WORDYS_PGS` ile KAPALI; gerçek eklenti v2.3.0 kaynağına karşı
  ayrıca derlendi, 0 hata) + LeaderboardSync (4 tablo kimliği BOŞ), İstatistik > Yolculuk'ta "Sıralama" düğmesi
  (yalnızca editör/Windows turunda görünür; telefonda Play Games açılana kadar gizli), olay `leaderboard_open`.
  Açılması için Umut'un Play Console adımları: `docs/play-games-kurulum.md` (eklenti APP_ID olmadan çökebilir, EDM'siz eklenecek).
- ✅ Haftalık görev "AL" düğmesi (Umut: şekli garipti; "Dolu altın düğme"yi seçti): `UIKit.ClaimButton` — düz yuvarlak köşeli
  altın dikdörtgen (hap/kabartma yok), koyu yazı + kehribar altın simgesi, hafif nabız (`ClaimPulse`). Ana Sayfa kartında ve görev
  penceresinde aynı. Tur bir hata yakaladı: panel zemini dokunma almıyordu (raycastTarget) → düzeltildi. Sıralama düğmesi
  İstatistik'te turda görüldü.

## 1 Ara (3): Codex 14 bağlandı, tema ürünleri, Görev 16
- ✅ Codex 14 (50 başarım) main'de. GameManager her tur sonunda (kazanç + kayıp, arşiv dahil) `Achievements.RecordRound` çağırıyor.
  Başarımlar ekranında yeni kategoriler var: Ustalık, Alışkanlık, Koleksiyon, Gizli. Gizli olanlar açılana kadar "???" ve kilit simgesiyle görünüyor. Turda görüldü (c5db1fa).
- Umut, Play Console'da tema ürünlerini (`theme_neon`, `theme_cini`) açmayı unutmuş. Metinler `docs/store/iap-products.md`'de.
- Görev 16 kartı Codex'e verildi: pembe kalp teması `kalp` / `theme_kalp` (`docs/gorevler/codex-16-kalp-temasi.md`). Bittiğinde: derleme, tur, birleştirme, Play'de `theme_kalp` ürünü.
- Sırada: Codex 15 kelime listesinin Umut onayına sunulması, ardından AAB 1.0.1 (code 2).
- ✅ Codex 15: Umut hepsini onayladı.
  - 32 kelime cevaplardan çıktı, 83 kelime sona taşındı (`TR_ANSWER_LATE` / `EN_ANSWER_LATE`).
  - Çıkarılanların yerine gelen uygunsuz kelimeler de engellendi: FONDİP GAYRİ RACIST PALMER LEARNT TUCKER.
  - Takvimden 15 gün silindi (8. gün ve sonrası kaydı); hash testi güncellendi.
  - Yeni cevapların anlamları eklendi, ŞEBEKE ve TROPİK elle düzeltildi.
- ✅ Codex 16 Pembe Kalp teması birleşti; altın rengi düzeltildi. Turda görüldü.
  - Play'de `theme_kalp` ürünü açılmalı (49,99 TL, metin `docs/store/iap-products.md`'de).
- ✅ Ayarlar'a "Bizi değerlendir" satırı eklendi; Play sayfasını açıyor.
- Sırada: AAB 1.0.1 (code 2).

- 2 Ara: Klasik düğme yazısı eskisi gibi beyaz (#FFFFFF). Beyaz/yeşil kontrastı 2.5 (WCAG 4.5 altı); ThemePackTests Klasik için 2.5 eşiği kullanıyor. İstenirse accent koyulaştırılır.
