# İlk yorumlar: sıkı ekonomi + Klasik Aydınlık teması

Tarih: 4 Aralık 2026 · Umut onayladı (sohbette; altın paketleri eklemesiyle).

## Neden
İlk yorumlar: açık ve koyu tema isteniyor; altın çok hızlı kazanılıyor, başta her bölüm ipucuyla geçiliyor.
Klavye boyutu yorumu beklemede (bu işe dahil değil).

## Hedef
- Reklam izlemeyen orta oyuncu yaklaşık 5-6 bölümde bir ipucu alabilsin.
- Parayla alınan altın da çok kolaylık sağlamasın.
- Yeni oyuncu ücretsiz bir açık tema seçebilsin.

Kapsam dışı: klavye boyutu, telefonun açık/koyu ayarını izlemek, mevcut bakiyeleri değiştirmek, gerçek para fiyatları.

## Yaklaşımlar
1. Yalnız fiyatı artır: fiyat göz korkutur, başarım yağmuru hedefi bozar.
2. Gelir ve fiyatı orta düzeyde değiştir: 6 bölüm hedefine yetmez.
3. **Geliri sert kıs, fiyatı da artır (seçildi):** az kazanılan altın kıymetli durur.

Tur başı sert sınır yerine aynı turda artan fiyat (para harcayan engellenmez).

## Rakamlar
| Kalem | Eski | Yeni |
|---|---|---|
| Bölüm ödülü taban / boş satır | 10 / 5 | 5 / 1 |
| Serbest Oyun galibiyeti | 5 | 2 |
| Günün Kelimesi | 50 | 25 |
| Giriş takvimi 1-6 | 20,30,40,50,60,80 | 10,15,20,25,30,40 |
| 7. gün sandığı | 150 | 60 |
| Bölüm sandığı | 100-200 | 40-80 |
| Haftalık görev / hafta sandığı | 150-200 / 300 | 40-50 / 80 |
| Başarımlar | tam | yaklaşık dörtte biri (5'e yuvarlı) |
| Yeni uzunluk hediyesi 5/6/7 | 100/150/200 | 30/40/50 |
| Kelime Zinciri ödülleri | tam | yaklaşık yarısı ya da altı (uygulayan ayarlar) |
| Harf göster | 50 | 120, aynı turda 240, 480 (sonrası 480) |
| Harf ele | 30 | 80, aynı turda 160, 320 (sonrası 320) |
| Altın temaları | 1000/2000/2500/3500/4500/6000 | 400/800/1000/1400/1800/2400 |
| Premium temaların altın fiyatı | 12000 | 6000 |
| Altın paketleri | 1000/3000/8000 | 400/1200/3500 |
| Başlangıç paketi altını | 2000 | 800 |

Sonradan (aynı gün) giderler de uyarlandı: ek tahmin 80 → 150, Seri Kalkanı 300 → 150, arşiv günü 100 → 60. Tema altın fiyatları tema dosyalarındadır.

Değişmeyen: hoş geldin hediyesi 50, zor seviye ×2, seri çarpanı,
reklamlı ipucu (günde 5), ürün kimlikleri (`coins_1000` adı kalır, miktar değişir), gerçek para fiyatları.

İpucu jetonu kaçıncı kullanım olursa olsun bir ipucunu karşılar ve o turun sayacını artırır.
Sayaç tur kaydıyla saklanır (uygulama kapanıp açılınca sıfırlanmaz). Düğme o anki fiyatı gösterir.

## Klasik Aydınlık
Kimlik `klasik_aydinlik`, ücretsiz, Temalar'da Klasik'in yanında. Beyaz zemin, zümrüt yeşili, Klasik'in düğme dili
(açık zemine uyarlanmış), süs yok, kontrast testlerinden geçer. Krem "Aydınlık" ayrıca kalır.

## Doğrulama
Çekirdek testleri; ekonomi simülasyonunda orta profil ilk gün geliri yaklaşık 220-280 altın (reklamsız daha az),
temalar 30-60 günde ulaşılabilir; PC'de açık temanın ekran görüntüsü Umut'a gösterilir.

## Umut'a kalan (yayından önce)
Play Console'da altın paketi ve başlangıç paketi ad/açıklamalarındaki miktarlar; altın paketi ürün görselleri
(`docs/store/final/iap/`) yeniden hazırlanır ve onaylanır; mağaza metnindeki tema sayısı 13.
