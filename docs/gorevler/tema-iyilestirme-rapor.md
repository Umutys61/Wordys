# Wordys tema iyileştirmeleri

Dal `codex/tema-iyilestirme`. Çalışma, mevcut tema denemesi dalını içeriyor.

1. **Mağazada deneme.** Pembe Kalp, Neon ve Çini kartlarından deneme başlatılabilir. Mağaza ve Temalar aynı kelimeyi, tahminleri ve tema başına tek hakkı paylaşır. Yarım kalan tur iki ekrandan da sürdürülebilir. Hak tur bittiğinde kapanır. Statik önizleme kartta kalır. Sonuç ekranında “Efekti Göster” kazanırken de kaybederken de kullanılabilir. Geri düğmesi denemenin son başlatıldığı ekrana döner.
2. **Düğme yazıları.** Üç temada vurgu zeminindeki beyaz yazının yerine aşağıdaki renkler kullanıldı. Oranlar tema dosyalarındaki düz zemin ve metin renklerinden hesaplandı.
3. **Kazanma efektleri.** Çini’de mavi, turkuaz ve altın renkli sekiz köşeli yıldızlar yağar. Neon’da pembe ve turkuaz-mavi ışık çizgileri hareket yönünü izler.
4. **Karo işaretleri.** Ayarlar’a “Karo işaretlerini göster” eklendi. Doğru yer için tik, yanlış yer için nokta, kelimede olmayan harf için çarpı kullanılır. Tercih oyun tahtası, öğretici örnekleri ve mağaza/tema kartlarına uygulanır. Eski kayıtlarda işaretler açık kalır. Oyuncu kapatırsa tercih kaydedilir.

| Tema | Vurgu zemini | Yeni yazı | Kontrast (önce → sonra) |
|---|---|---|---|
| Neon | #FF6AD5 | #260C30 | 2.54 → 7.03 |
| Günbatımı | #FF7A45 | #39172A | 2.59 → 6.11 |
| Aydınlık | #2BB37C | #092C20 | 2.68 → 5.63 |

## Doğrulama

`dotnet test Tests~/Wordys.Core.Tests` ile 346 test geçti. Altı yeni test örneği üç kontrast oranını, iki efekt eşlemesini ve işaret tercihinin eski kayıt varsayılanı ile kayıttan geri yüklenmesini kapsıyor. Unity açılmadı. Kart yerleşimi, animasyonların cihazdaki görünümü ve dokunarak gezinme için Play Mode doğrulaması bekliyor.

## Claude için oyun içi kontrol

- Mağazada Pembe Kalp denemesine gir, bir tahmin yazıp çık. Temalar’dan devam et ve aynı tahminin geri geldiğini kontrol et.
- Denemeyi bitir. Başladığın ekrana dönüşü, iki ekranda da deneme düğmesinin kalktığını, statik önizlemenin kaldığını ve diğer premium temaların haklarının açık olduğunu kontrol et.
- Çini ve Neon’da sonuç ekranından efekti oynat. Kaybedilen denemede de düğmeyi kontrol et.
- Karo işaretlerini kapatıp bir tur oyna. Ayarı tekrar aç, oyunu yeniden başlat ve tahtadaki, öğreticideki ve önizlemedeki simgeleri karşılaştır.
