# Wordys ekonomi simülasyonu

`dotnet run --project Tests~/Wordys.EconomySim -- --days 30 --seed 1`

Simülasyon sıfır altınla başlayan üç Türkçe oyuncu profili kullanır. İlk gün 8 Aralık 2026 seçildi, böylece yeni oyuncunun açabileceği yedi geçmiş Günün Kelimesi vardır. Tablodaki günler oyuncunun başlangıcından itibaren sayılır. Çıktıda 30 günün tamamı ve her altın hareketinin kaynak ya da harcama etiketi yer alır.

| Profil | Yolculuk denemesi / gün | Günün Kelimesi | Arşiv / gün | Ödüllü reklam / gün | Yolculukta ipucu deneme oranı |
| --- | ---: | --- | ---: | ---: | ---: |
| Hafif | 3 | İki günde bir | 0 | 0 | %5 |
| Orta | 8 | Her gün | 0 | 2 | %20 |
| Ağır | 20 | Her gün | 2 | 5 | %35 |

Seviye uzunluğu, zor seviyeler, tahmin hakkı, ödüller, seri çarpanı, giriş takvimi, başarımlar ve tema satın alma gerçek çekirdek kodundan gelir. Her tahmin için kullanılan başarı olasılığı bir oyuncu modeli varsayımıdır. Sonraki tahminler ve ipucu olasılığı artırır, uzun ve zor kelimeler düşürür. `--seed` bu davranışı ve cevap seçimini tekrar üretir.

İpucunda önce varsa jeton kullanılır. Orta profil bir, ağır profil iki Seri Kalkanı stoklamaya çalışır. Arşivde açılmamış günlere öncelik verilir. Günlük ücretsiz hakkın ardından önce reklam, sonra altın kullanılır. Yolculuk galibiyetinde kalan reklam hakkı sandık veya tur ödülünü ikiye katlamak için kullanılır. Gün sonunda bütçeye uyan en ucuz alınmamış altın teması alınır. Tema tablosu JSON'da `coins` türündeki altı temayı kapsar.

## 7., 14. ve 30. gün özeti

Kazanılan ve harcanan altın başlangıçtan itibaren birikimlidir. Seviye, gün sonunda açılmış Yolculuk seviyesidir.

| Profil | Gün | Kazanılan | Harcanan | Bakiye | Seviye |
| --- | ---: | ---: | ---: | ---: | ---: |
| Hafif | 7 | 2.087 | 1.050 | 1.037 | 21 |
| Hafif | 14 | 3.814 | 3.050 | 764 | 42 |
| Hafif | 30 | 7.040 | 5.600 | 1.440 | 84 |
| Orta | 7 | 5.114 | 3.590 | 1.524 | 55 |
| Orta | 14 | 8.654 | 6.270 | 2.384 | 106 |
| Orta | 30 | 15.261 | 14.810 | 451 | 215 |
| Ağır | 7 | 8.604 | 8.150 | 454 | 128 |
| Ağır | 14 | 15.419 | 13.030 | 2.389 | 256 |
| Ağır | 30 | 30.683 | 27.170 | 3.513 | 541 |

## Altın temalarının satın alındığı gün

| Tema | Fiyat | Hafif | Orta | Ağır |
| --- | ---: | ---: | ---: | ---: |
| Aydınlık | 1.000 | 4 | 2 | 1 |
| Defter | 2.000 | 12 | 6 | 4 |
| Harf Yağmuru | 2.500 | 22 | 10 | 7 |
| Yıldızlı Gece | 3.500 | — | 18 | 12 |
| Gün Batımı | 4.500 | — | 29 | 18 |
| Uzay | 6.000 | — | — | 27 |

Çizgi, 30 günlük koşuda temanın alınmadığını gösterir.

## Gözlemler

- Hafif profil reklam izlemeden 7.040 altın kazandı ve üç tema aldı. Toplam 5 ipucunun 100 altınlık kısmı bakiyeden ödendi.
- Orta profil beş tema aldı. 42 ipucuna 1.010 altın harcadı, 60 ödüllü reklamdan tur ve sandık bonusu olarak 2.154 altın kazandı. Her gün Günün Kelimesi oynadığı için satın aldığı bir Seri Kalkanı kaldı.
- Ağır profil altı temayı 27. günde tamamladı. 217 ipucuna 7.070 altın harcadı. 150 ödüllü reklam kullandı ve iki Seri Kalkanı gün sonunda stokta kaldı.
- Ağır profil 60 arşiv ziyareti yaptı. İlk yedi geçmiş kelime yeni tura dönüştü, sonraki ziyaretlerde oyun kayıtlı sonucu gösterdi. Arşiv turları çekirdek oyun akışındaki gibi altın vermedi.
- Yolculuk galibiyet oranı bu koşuda hafif profilde %92,2, ortada %89,2 ve ağırda %90,0 oldu. Bu oranlar modelin tek tohumlu çıktısıdır. Kapalı testte oyuncuların galibiyet, reklam ve ipucu kullanım oranları farklıysa satın alma günleri de değişir.

Komut aynı tohumla iki kez çalıştırıldığında çıktılar birebir eşleşti. Tohum 2 günlük satırları değiştirdi. 90 profil-günün hepsinde altın hareketlerinin toplamı bakiyeyle eşleşti. Çekirdek testlerinin 222’si geçti.

## Haftalık görevlerle

`dotnet run --project Tests~/Wordys.EconomySim -- --days 30 --seed 1`
`dotnet run --project Tests~/Wordys.EconomySim -- --days 60 --seed 1`

8 Aralık 2026 Salı günü başlayan koşuda hafta sınırını `WeeklyQuests.WeekNumber` belirliyor. Yolculuk, Günün Kelimesi ve arşiv turları çekirdeğe kaydediliyor. Arşiv ilerleme vermiyor. Profillerde Serbest Oyun oturumu bulunmadığından o görev ilerlemiyor. Oyuncu her günün sonunda tamamlanan görevleri alıyor ve üçü tamamlandığında sandığı açıyor. Orta ve ağır profiller hafta sandığı açılana kadar günün son Yolculuk reklam hakkını gün sonuna ayırıyor. Bu hak hafta sandığında kullanılmazsa bekletilen Yolculuk bonusuna gidiyor. Reklam bütçesi profil başına aynı.

### Kazanılan altın

Hafta sandığının reklam bonusu da `quest_chest` satırına dahil.

| Kaynak | Hafif 30 | Orta 30 | Ağır 30 | Hafif 60 | Orta 60 | Ağır 60 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| achievement | 1.575 | 2.275 | 3.175 | 2.125 | 2.775 | 3.175 |
| ad_double | 0 | 1.411 | 4.100 | 0 | 2.958 | 8.353 |
| chest | 1.021 | 1.823 | 3.773 | 2.072 | 3.713 | 7.677 |
| chest_double | 0 | 635 | 610 | 0 | 1.075 | 1.463 |
| daily_win | 750 | 1.400 | 1.300 | 1.450 | 2.750 | 2.700 |
| level_win | 2.524 | 6.439 | 16.508 | 4.739 | 12.693 | 33.309 |
| login | 1.170 | 1.170 | 1.170 | 2.380 | 2.380 | 2.380 |
| quest | 1.400 | 1.850 | 1.950 | 3.000 | 3.950 | 4.050 |
| quest_chest | 300 | 1.200 | 1.200 | 900 | 3.000 | 3.000 |
| **Toplam** | **8.740** | **18.203** | **33.786** | **16.666** | **35.294** | **66.107** |

### Hafta başına tamamlanan görev

Sayılar hafif / orta / ağır profil sırasındadır. Yıldız o hafta sandık açıldığını gösterir. Orta ve ağır profiller açtıkları tüm hafta sandıklarında 2× kullandı. Orana kısmi haftalar da dahil.

| Hafta başlangıcı | 30 gün | 60 gün |
| --- | --- | --- |
| 7 Ara | 2 / 2 / 2 | 2 / 2 / 2 |
| 14 Ara | 3* / 3* / 3* | 3* / 3* / 3* |
| 21 Ara | 1 / 2 / 2 | 1 / 2 / 2 |
| 28 Ara | 2 / 3* / 3* | 2 / 3* / 3* |
| 4 Oca | 1 / 1 / 1 | 2 / 2 / 2 |
| 11 Oca | — | 3* / 3* / 3* |
| 18 Oca | — | 2 / 3* / 3* |
| 25 Oca | — | 1 / 2 / 2 |
| 1 Şub | — | 3* / 3* / 3* |
| **Sandık açılan hafta** | **1/5 (%20) · 2/5 (%40) · 2/5 (%40)** | **3/9 (%33,3) · 5/9 (%55,6) · 5/9 (%55,6)** |

### Altın temalarının satın alındığı gün

| Tema | Eski 30 gün (H / O / A) | Görevlerle 30 gün (H / O / A) | Görevlerle 60 gün (H / O / A) |
| --- | --- | --- | --- |
| Aydınlık | 4 / 2 / 1 | 3 / 2 / 1 | 3 / 2 / 1 |
| Defter | 12 / 6 / 4 | 9 / 5 / 3 | 9 / 5 / 3 |
| Harf Yağmuru | 22 / 10 / 7 | 16 / 9 / 6 | 16 / 9 / 6 |
| Yıldızlı Gece | — / 18 / 12 | — / 14 / 10 | 31 / 14 / 10 |
| Gün Batımı | — / 29 / 18 | — / 22 / 15 | 48 / 22 / 15 |
| Uzay | — / — / 27 | — / — / 22 | — / 35 / 22 |

### Üç seçenek

Her hücre ilk / üçüncü altın temasının alındığı günü gösteriyor. Sonuçlar 30 ve 60 günlük koşularda aynı. C seçeneğinde tekil görev ödülleri 150 → 112 ve 200 → 150 altın olarak aşağı yuvarlanıyor. Hafta sandığı 300 altın ve 1 ipucu veriyor.

| Seçenek | Hafif | Orta | Ağır |
| --- | ---: | ---: | ---: |
| A · Mevcut değerler | 3 / 16 | 2 / 9 | 1 / 6 |
| B · Altın tema fiyatları ×1,5 | 5 / 28 | 2 / 14 | 1 / 9 |
| C · Görev ödülleri −%25 | 3 / 17 | 2 / 9 | 1 / 6 |

306 çekirdek testi geçti. Her süre için tohum 1 ile yapılan iki koşunun çıktısı birebir eşleşti. Sonuçlar tek tohum ve sabit oyuncu profillerine dayanıyor.

**Öneri A.** Kapalı teste mevcut fiyatlarla başlayalım, çünkü ilk tema hafif oyuncuda yalnızca bir gün öne geliyor ve fiyatları %50 artırmak üçüncü temayı 12 gün geciktiriyor.

## 4 Aralık 2026 · İlk yorumlardan sonra sıkı ekonomi

`dotnet run --project Tests~/Wordys.EconomySim -- --days 60 --seed 1` (rakamlar: `superpowers/specs/2026-12-04-yorumlar-ekonomi-acik-tema-design.md`). Yukarıdaki tablolar eski rakamlarladır.

| Profil | İlk gün altını | 60 günde toplam | İlk altın teması (gün) | Uzay (2400) |
| --- | ---: | ---: | ---: | --- |
| Hafif (reklamsız) | 126 | 6.411 | 3 | alınmadı |
| Orta (günde 2 reklam) | 309 | 13.094 | 4 | 59. gün |
| Ağır | 487 | 24.212 | 7 | alınmadı (altın ipucuna gidiyor) |

Orta oyuncu reklam ikiye katlamaları çıkınca deneme başına yaklaşık 24 altın kazanıyor: 120'lik ipucu yaklaşık 5 bölümde bir.
İlk gün 309, tasarımdaki 220-280 aralığının biraz üstünde (başarım ve görev ödülleri); kapalı test geri bildirimiyle ayarlanır.
