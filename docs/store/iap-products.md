# Play Console — tek seferlik ürünler

Ürün kimlikleri koddaki kimliklerle birebir aynı olmalıdır. Kimlik oluşturulduktan sonra değişmez ve silinse bile tekrar kullanılamaz.
Play'de "tüketilebilir" seçimi yok, altın paketlerini kod tüketir. Simge isteğe bağlı.

**Kural (5 Ara 2026):** Bir ürün kimliği her zaman satıldığı içeriği verir. Miktar değişirse yeni kimlik açılır, eski kimliğin metni ve miktarı değişmez.
Bunun nedeni şu: kod 5'te ödenmiş ama henüz teslim edilmemiş bir sipariş (bekleyen ödeme ya da teslimden önce kapanan uygulama) kod 6 tarafından teslim edilir ve satın alındığı anda vaat edilen miktarı vermelidir.
Kod: `Assets/Scripts/Core/CoinPacks.cs` (`All` satışta, `Legacy` eski), `Entitlements.StarterPack` / `LegacyStarterPack`. Testler: `Tests~/Wordys.Core.Tests/IapCompatibilityTests.cs`.
Umut 5 Ara'da onayladı: yeni kimlikler, eski kimlikler eski miktarla, başlangıç paketi düzeltmesi, Remote Config `economy` boş.

## Altın ne zaman verilir (5 Ara 2026)
- Altın (paketler ve başlangıç paketinin altını) yalnızca **gerçek satın almada** verilir: Play'in işlem kimliğiyle gelen teslimatta, her işlem kimliği için bir kez. İşlem kimliğinin SHA256 özeti kayıtta tutulur (`DeliveredPurchases`).
- **Geri yükleme** (yeni telefon, yeniden kurulum, "satın alımları geri yükle", her açılıştaki kontrol) yalnızca kalıcı hakları geri verir: reklamsız oyun ve temalar. Altın vermez.
- Eski sürümde ödenmiş ama teslim edilmemiş sipariş Play'de onaylanmamış olarak bekler, kod 6 onu işlem kimliğiyle teslim eder ve vaat edilen altını verir. Önce bir geri yükleme çalışmış olsa da altın kaybolmaz.
- Eski ve yeni başlangıç paketi ayrı satın almalardır; ikisi de alınırsa her biri kendi altınını bir kez verir. Eski paketin ödemesi beklenirken yeni paket satılmaz.

## Çift ödülün sunucusuz sınırları
Wordys'te sunucu yok. Satın alma kaydı yalnızca telefondaki kayıt dosyasında, bu yüzden **kesin garanti verilemez**. Korumalar ve açık kalanlar:
- Play tarafı: altın paketi teslimden sonra tüketilir, başlangıç paketi onaylanır. Tüketilen ya da onaylanan sipariş bir daha "teslim bekleyen" olarak gelmez. Uygulama Play'e onayı ancak kayıt diske yazıldıktan sonra gönderir.
- Kayıt silinirse (yeniden kurulum, verileri temizle, yeni telefon) işlem listesi de gider. Bu durumda geri yükleme altın vermediği için çift ödül oluşmaz. Bedeli: oyuncu başlangıç paketinin altınını, kayıttaki diğer altınlar gibi kaybeder.
- **Açık 1:** Teslim kayda yazıldıktan sonra Play onayı gitmeden kayıt silinirse aynı sipariş yeniden gelir ve altın bir kez daha ödenir. Pencere dar: normalde yazma ile onay arası saniyenin altında. Onay başarısız olursa uygulama sonraki açılışta yeniden dener.
- **Açık 2:** Kayıt dosyasını elle değiştiren kullanıcı (root, yedekten eski dosya) engellenemez. Bu, satın almalar dışında oyundaki her altın için de geçerli.
- Android'in otomatik yedeği kaydı geri getirirse işlem listesi de birlikte gelir. Telefonda doğrulanmadı.
- Kesin çözüm sunucu gerektirir: Play Developer API ile satın alma jetonunu doğrulamak ve teslim kaydını sunucuda tutmak. Şimdilik kapsam dışı.

## Play Console'da yapılacaklar (kod 6 yüklenmeden ÖNCE)

| Kimlik | Durum | Yapılacak | İçerik | TR fiyat | Temel fiyat |
|---|---|---|---|---|---|
| `coins_400` | **YENİ** | Oluştur, etkinleştir | 400 altın | 24,99 TL | ≈ 0,99 USD |
| `coins_1200` | **YENİ** | Oluştur, etkinleştir | 1200 altın | 59,99 TL | ≈ 2,49 USD |
| `coins_3500` | **YENİ** | Oluştur, etkinleştir | 3500 altın | 119,99 TL | ≈ 4,99 USD |
| `starter_pack_v2` | **YENİ** | Oluştur, etkinleştir | Reklamsız + 800 altın + Yıldızlı Gece | 79,99 TL | ≈ 2,99 USD |
| `coins_1000` | eski | **Dokunma**: etkin kalsın, metin 1000 altın kalsın | 1000 altın | aynı | aynı |
| `coins_3000` | eski | **Dokunma**: etkin kalsın, metin 3000 altın kalsın | 3000 altın | aynı | aynı |
| `coins_8000` | eski | **Dokunma**: etkin kalsın, metin 8000 altın kalsın | 8000 altın | aynı | aynı |
| `starter_pack` | eski | **Dokunma**: etkin kalsın, metin 2000 altın kalsın | Reklamsız + 2000 altın + Yıldızlı Gece | aynı | aynı |
| `remove_ads` | değişmedi | — | Reklamsız | 79,99 TL | ≈ 2,99 USD |
| `theme_neon` / `theme_cini` / `theme_kalp` | değişmedi | — | Tema | 49,99 TL | ≈ 1,99 USD |

- Yeni ürünler oluşturulmadan kod 6 yayınlanırsa mağazada altın paketleri ve başlangıç paketi "fiyat yok" görünür ve satın alınamaz.
- Eski ürünler kod 6'da mağazada görünmez. Etkin kalırlar çünkü güncellemeyen kod 5 oyuncuları bunları hâlâ satın alabilir ve vaat edilen miktarı alır. Geç gelen kod 5 siparişleri de böylece teslim edilir.
- Eski ürünleri pasif yapmak için en erken zaman: herkes kod 6 veya sonrasına geçtikten sonra. Pasif yapmak isteğe bağlıdır, silme yok. Kod onları hep tanır.
- Yeni ürün simgeleri (`coins_400` vb.) Umut onayı olmadan Play'e yüklenmez.

## Metinler (ad ≤ 55, açıklama ≤ 200 karakter)

### Yeni ürünler

#### coins_400 / coins_1200 / coins_3500
- TR · 400 Altın — İpuçları ve temalar için kullanabileceğin 400 altın, satın alır almaz hesabına eklenir.
- EN · 400 Coins — 400 coins added to your balance right away, ready to spend on hints and themes.
- `coins_1200` ve `coins_3500` için yalnızca sayı değişir (1200 Altın / 1200 Coins, 3500 Altın / 3500 Coins).

#### starter_pack_v2
- TR · Başlangıç Paketi — Reklamsız oyun, 800 altın ve Yıldızlı Gece teması tek pakette. Yalnızca ilk 72 saat boyunca sunulan tek seferlik teklif.
- EN · Starter Pack — Ad-free play, 800 coins and the Starry Night theme in one bundle. A one-time offer available only during your first 72 hours.

### Eski ürünler (metinleri DEĞİŞMEZ)

#### coins_1000 / coins_3000 / coins_8000
- TR · 1000 Altın — İpuçları ve temalar için kullanabileceğin 1000 altın, satın alır almaz hesabına eklenir.
- EN · 1000 Coins — 1000 coins added to your balance right away, ready to spend on hints and themes.
- 3000 ve 8000 için yalnızca sayı değişir.

#### starter_pack
- TR · Başlangıç Paketi — Reklamsız oyun, 2000 altın ve Yıldızlı Gece teması tek pakette. Yalnızca ilk 72 saat boyunca sunulan tek seferlik teklif.
- EN · Starter Pack — Ad-free play, 2000 coins and the Starry Night theme in one bundle. A one-time offer available only during your first 72 hours.

### Değişmeyen ürünler

#### remove_ads
- TR · Reklamları Kaldır — Banner ve ara reklamlar tamamen kalkar, oyunun keyfini kesintisiz çıkar. Ödüllü reklamlar isteğe bağlı olarak kalır.
- EN · Remove Ads — No more banners or interstitial ads, just uninterrupted play. Optional rewarded ads stay available for extra rewards.

#### theme_neon
- TR · Neon Teması — Koyu zemin üzerinde parlayan neon çizgilerle oyuna gece ışıltısı kat. Bir kez al, her zaman senin olsun.
- EN · Neon Theme — Give the game a glowing night look with bright neon lines on a dark background. Buy it once and keep it forever.

#### theme_cini
- TR · Çini Teması — İznik çinilerinden ilham alan mavi desenler ve yıldız süslemeleriyle oyuna zarif bir görünüm kazandır. Bir kez al, hep senin.
- EN · Iznik Tile Theme — Elegant blue patterns and star motifs inspired by traditional Iznik tiles. Buy it once and keep it forever.

#### theme_kalp
- TR · Pembe Kalp Teması — Pudra pembesi tahtada küçük kalpler süzülür. Kazandığında kalp yağmuru başlar. Bir kez al, hep senin.
- EN · Sweetheart Theme — Little hearts drift across a blush-pink board. Win a round for a shower of hearts. Buy once, keep forever.

## Firebase Remote Config `economy`

**Karar (Umut, 5 Ara): boş bırakılır.** Oyun koddaki kod 6 değerlerini kullanır ve gelecekteki kod değişikliklerini eski bir uzak değer ezmez.
Gerekirse kullanmak için `docs/store/remote-config-economy.json` hazır. Bu dosya kod 6 varsayılanlarıyla birebir aynıdır ve bir test bunu her çalıştırmada doğrular.
- Tek bir bilinmeyen anahtar, negatif sayı ya da yanlış tür bütün metni reddettirir. Bu durumda oyun koddaki değerlerle devam eder.
- `StarterPackCoins` uzaktan değiştirilirse yalnızca `starter_pack_v2` etkilenir. Ancak Play açıklaması 800 dediği için bu değer 800'den farklı yapılmamalı. Eski `starter_pack` her zaman 2000 verir.
- Altın paketlerinin miktarları Remote Config ile değişmez.
