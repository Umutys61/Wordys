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
