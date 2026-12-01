# Görev 17 · Kelime Zinciri 2

Dal `codex/zincir-2`, başlangıç dalı `entegrasyon/tema-zincir`.

## Oyuncu akışı

Ana Sayfa → Serbest Oyun → Kelime Zinciri yolunda oyuncu modunu seçer. Son seçim kaydedilir.

| Mod | Tur kuralı |
|---|---|
| Klasik | Başlangıç kelimesine dört farklı kelime eklenince biter. |
| Süreli | 90 saniyeyle başlar. Her kabul edilen kelime 3 saniye ekler. Son 10 saniye tehlike renginde gösterilir. Uygulama arka plandayken sayaç durur. |
| Sonsuz | Üç canla başlar. Bilinmeyen veya tekrarlanan kelime bir can götürür. Son canda yapılan hata turu bitirir. |

Oyun içi klavyede Türkçe I ve İ ayrı tuşlar. İngilizce klavye QWERTY kullanır. Bağlantı harfi otomatik yazılır ve silinemez. Oyuncu 4–7 harflik kelimeyi **Ekle** ile gönderir. Zincirde bağlanan uçlar vurgu renginde gösterilir. Yeni kelime eklenince zincir kayar, klavye, giriş karoları ve üst şerit yerinde kalır.

Tur sonunda puan ve başlangıç kelimesi dahil zincir uzunluğu gösterilir. En yüksek puan ve en uzun zincir her mod ve dil için ayrı tutulur. Ekrandan erken çıkmak da o ana kadarki sonucu işler. Yalnızca başlangıç kelimesi görülen bir tur rekor sayılmaz. Oyuncu sonuçtan aynı modu tekrar oynayabilir veya mod seçimine dönebilir.

## Puan ve Ğ kararı

Başlangıç kelimesi sıfır puandır. Eklenen kelime harf başına bir puan verir. Altı harfte iki, yedi harfte dört ek puan alınır. Zor bitiş için üç puan daha verilir. Her dilde 4–7 harfli benzersiz cevapların başlangıç harfleri sayılır. Sayılar küçükten büyüğe dizilir, alt yüzde 20 sınırındaki sayıya eşit veya bundan küçük sıklıklar bonus alır. Hiç cevabı olmayan harfler eşik hesabına girmez.

Türkçede **Ğ ile biten kelime reddedilir**. Oyuncu “Bu kelimeden sonra devam edilemez” mesajını görür. Can kaybetmez, puan veya süre kazanmaz.

| Dil | Örnek klasik tur | Eklenen kelimelerin puanı | Toplam |
|---|---|---|---|
| TR | KAPI → IRMAK → KABUL → LİMON → NARİN | 5 + 8 + 5 + 5. KABUL, L ile bittiği için +3 alır. | 23 |
| EN | CART → TREE → ENERGY → YELLOW → WATER | 4 + 11 + 8 + 5. ENERGY altı harf ve Y bonusu alır. YELLOW altı harftir. | 28 |

## Doğrulama ve devir

- `dotnet test Tests~/Wordys.Core.Tests` sonucunda 355 test geçti. Çekirdek testleri süre ekleme ve bitişi, can kaybı, Ğ reddi, I/İ, dile bağlı bonus, rekorlar ve eski kayıt yüklemeyi kapsıyor.
- `python tools/check_analytics.py` sonucu 0 hata. Başlangıç ve bitiş olaylarında mod, bitişte ayrıca puan ve rekor bilgisi var.
- `Wordys.Core` ve ekranla birlikte geliştirme turunu içeren `Assembly-CSharp`, Unity 6000.3.8f1 proje referanslarıyla editör dışında derlendi.
- Kartın teslim bölümündeki isteğe göre `FeatureTour.WordChain()` güncellendi. Yeni tur mod seçer, ekrandaki tuşlara basarak bir kelime gönderir ve 540×960 Süreli ekranını yakalar. Unity açılmadığı için tur çalıştırılmadı. Claude, `-wordysFeatures` ile dokunma hedeflerini, küçük ekran görünümünü ve cihazda arka plana alıp dönünce sayacın davranışını kontrol edebilir.
