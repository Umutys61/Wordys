# Görev 16 · Pembe Kalp

Dal `codex/kalp-temasi`. Pembe Kalp / Sweetheart, `theme_kalp` ürününe bağlı premium temadır. Tema kataloğundaki altın bedeli 12.000, Play Console için TR fiyatı 49,99 TL’dir.

| Kullanım | Renk |
| --- | --- |
| Zemin, yüzey, ikinci yüzey | #FFF0F5, #FFFAFC, #F9DFE9 |
| Ana ve ikincil yazı | #360F24, #733950 |
| Vurgu ve üzerindeki yazı | #FF4F8B, #300B20 |
| Altın, uyarı | #AD6300, #AB2143 |
| Boş karo, çerçeve, dolu çerçeve | #FFFAFC, #AE728D, #873354 |
| Karo ve tuş harfi | #300B20 |
| Doğru, yanlış yer, bulunmayan | #D85A86, #FFB84E, #EDE5E9 |
| Tuş zemini, devre dışı tuş | #FFE3EE, #EDE5E9 |

Ana yazının pudra zemindeki kontrastı 15.22:1. Karo harfinin doğru, yanlış yer ve bulunmayan durumlarındaki kontrastları sırasıyla 4.79:1, 10.23:1 ve 14.22:1. Gül pembesinden altın sarısına ve soluk gri-pembeye geçerken parlaklık da artar.

Kalbin üst lobları iki daireden, alt ucu 45 derece döndürülmüş bir kareden oluşur. İmzalı uzaklıkların minimumu tek bir siluet üretir. Dekorda yedi küçük kalp %10–16 opaklıkta yavaşça yükselir. Zaferde aynı önbelleğe alınmış simge 1,2 saniye boyunca yağar.

## Doğrulama

`dotnet test Tests~/Wordys.Core.Tests` ile 338 test geçti. Tema JSON’u test projesinin mevcut joker karakterli kopyalama kuralıyla çıktı dizinine taşındı. Ürün eşlemesi, premium türü, renklerin ayrıştırılması ve harf kontrastları doğrulandı. Unity açılmadı. Ekran turu ve cihazdaki görünüm Claude’un doğrulamasına, Play Console ürün girişi Umut’a kaldı.

## Değişen dosyalar

- `Assets/Resources/Themes/kalp.json`
- `Assets/Resources/Themes/kalp.json.meta`
- `Assets/Scripts/Visual/Icons.cs`
- `Assets/Scripts/Visual/DecorLayer.cs`
- `Assets/Scripts/Visual/Effects.cs`
- `Assets/Scripts/Platform/UnityStoreService.cs`
- `Assets/Scripts/Localization.cs`
- `Assets/Scripts/DevTools/ScreenshotTour.cs`
- `Tests~/Wordys.Core.Tests/ThemePackTests.cs`
- `docs/store/iap-products.md`
- `docs/gorevler/codex-16-rapor.md`
