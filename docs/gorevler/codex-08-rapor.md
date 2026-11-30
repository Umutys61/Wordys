# Görev 08 · Kayıt uyumluluğu raporu

Dört sentetik kayıt `SaveSerializer.Deserialize` üzerinden açıldı. Fixture dosyaları test derlemesinin çıktı dizinine kopyalanıyor. Testler dosyaları bu dizine göre buluyor.

| Kayıt | Doğrulanan senaryo |
| --- | --- |
| `v1_eski.json` | `2070b92` şemasıyla yazılan oyun verileri güncel sürüme taşınıyor. Altın, ipucu, reklam kaldırma, Yolculuk ilerlemesi, temalar, Günün Kelimesi ve Serbest Oyun istatistikleri korunuyor. Başarım toplamı önceki galibiyetlerden bir kez dolduruluyor. |
| `v2_sprint1_oncesi.json` | `151ae97` öncesindeki şemayla oluşturulan kayıtta aktif seviye 40, ulaşılan en yüksek seviye 76 ve tamamlanan üç bölüm korunuyor. 1200 altın, iki tema, dokuz günlük seri, arşiv sonuçları, devam eden turlar, başarımlar ve satın alma kaydı da korunuyor. Yeni alanlar varsayılan değerlerle geliyor. |
| `v2_yeni_oyuncu.json` | Hiç tur oynamamış oyuncunun üç ilk açılış bayrağı false kalıyor. Oynamış iki eski oyuncuda bayrakların üçü de true. |
| `bozuk_alanlar.json` | Üst düzey ve iç içe null bölümler yeniden oluşturuluyor. Null arşiv girdisi temizleniyor ve 95 altın korunuyor. |

Dört örnekte de art arda iki `Repair()` çağrısı ve serileştirip tekrar açma işlemi aynı JSON metnini üretti. Sprint 1 öncesi v2 kaydında Sözlüğüm, kazanılmış Günün Kelimelerini sırasıyla ve tekrarsız aldı. Kaybedilen ve devam eden turlar listeye girmedi.

## Bulunan hata

1. İlk v1 şemasında `LastWord` alanı bulunmuyordu. Örnekte `LastWon = true` ve son tahmin `KALEM` olmasına rağmen [Vocabulary.cs, satır 61–62](../../Assets/Scripts/Core/Vocabulary.cs#L61-L62) yalnızca `LastWord` okuyor. [SaveData.cs, satır 245–248](../../Assets/Scripts/Core/SaveData.cs#L245-L248) aktarımı tek seferlik işaretliyor. `VersionOneRecoversDailyWinFromTheFinalGuess` testi beklenen `KALEM` yerine boş liste alarak hatayı yeniden üretti. Kart gereği test gerekçeli `Ignore` ile işaretlendi. Düzeltmede yalnızca kazanılmış ve son tahmini mevcut turlar için bu tahmin yedek kaynak olarak kullanılabilir.

`dotnet test Tests~/Wordys.Core.Tests` sonucu **274 başarılı, 1 gerekçeli atlama, 0 başarısız**.
