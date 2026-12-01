# Görev 18 · Kelime Zinciri modları ve ödülleri

Dal `codex/zincir-3`, başlangıç `codex/zincir-2`.

- **Bilgisayara karşı.** Oyuncunun her hamlesi 15 saniye. Bilgisayar düşünürken süre saymaz. Rakip 0,8–1,5 saniye sonra cevap listesinden kullanılmamış bir kelime ekler. Kısa ve sık kelimeleri tercih eder. Seçimlerin yüzde 10'unda mümkünse zor harfle biten kelime arar. Süre biterse, üçüncü hata yapılırsa veya oyuncu maçtan çıkarsa yenilgi yazılır. Rakibin uygun kelimesi kalmazsa oyuncu kazanır. Galibiyet ve yenilgiler mod seçiminde görünür.
- **Günlük Zincir.** Aynı yerel tarih, oyun dili ve kelime listesi aynı başlangıcı verir. Dil değiştirmek ikinci hak açmaz. Hak tur başlarken diske yazılır. Tamamlama veya ekrandan çıkış, puanı ve halka sayısını kaydeder. Aynı gün tekrar seçildiğinde “Yarın yeni zincir” görünür ve sonuç paylaşılabilir. Paylaşımda tarih numarası, halka sayısı, puan ve Play bağlantısı yer alır.
- **Haftalık görev.** Sekiz haftanın birinde üç görevden biri 25 halka toplama görevidir. Ödülü 150 altın. Bilgisayarın kelimeleri oyuncunun halka sayısına eklenmez. Var olan hafta panoları hafta değişene kadar korunur.
- **Başarımlar.** İlk tamamlanan zincir 50, tek turda 10 oyuncu halkası 100, bilgisayara karşı beş galibiyet 150 altın değerinde.
- **İpucu.** Bir jetonla geçerli ve kullanılmamış bir kelimenin ilk iki harfi gösterilir. Uygun kelime bulunmazsa jeton harcanmaz. İpucu Günlük Zincir'de görünmez.

## Ekonomiye etkisi

| Mod | Tur ödülü |
|---|---|
| Klasik | Beş kelimelik zinciri bitirince 15 altın |
| Süreli / Sonsuz | Puanın onda biri, aşağı yuvarlanır ve 40 altınla sınırlıdır |
| Bilgisayara karşı | Galibiyette 25 altın |
| Günlük | En az bir geçerli halka ekleyip süreyi tamamlayınca 30 altın |

Doğrudan zincir turu ödüllerinin toplamı yerel gün başına **120 altın**. Sınırın altında kalan tutar ödenir. Örneğin oyuncu 117 altındayken 15 altınlık tur bitirirse 3 altın alır ve sınır mesajını görür. Kaydedilmiş ödül gününden daha eski bir tarihe dönmek ödül sınırını sıfırlamaz. Haftalık görev ve tek seferlik başarım ödülleri mevcut `quest` ve `achievement` kaynakları üzerinden ödenir.

Standart Yolculuk seviyesinde altı haktan dördünde, seri bonusu olmadan kazanmak **20 altın** verir. Zincirin günlük 120 altın tavanı bu koşuldaki **6 Yolculuk galibiyetine** eşit. Aynı gün bu koşullarda 10 Yolculuk galibiyeti 200 altın getirirse zincir tavanı bunun **%60'ı**. Hesaba sandıklar, seriler ve reklam katlamaları dahil edilmedi.

## Doğrulama ve devir

- `dotnet test Tests~/Wordys.Core.Tests` ile **360 test geçti**. Sabit tohumlu rakip seçimi, kullanılan kelimelerin elenmesi, rakibin hamlesiz kalması, tek günlük hak, süre ve üç hata, ayrı tur ve gün tavanları, kayıttan geri yükleme, görev ilerlemesi ve başarımlar test edildi.
- `python tools/check_analytics.py` sonucu **0 hata**. Başlangıç ve bitiş olayları yeni modları taşır. `won` yalnız bilgisayara karşı sonucunda gönderilir. Günlük paylaşım olayı ve `word_chain` altın etiketi eklendi.
- `Wordys.Core` ve `Assembly-CSharp` Unity 6000.3.8f1 referanslarıyla editör dışında derlendi. Unity açılmadı.
- Claude için cihaz kontrolleri: Bilgisayar düşünürken klavyenin kilitlendiğini, her rakip hamlesinden sonra sürenin 15'e döndüğünü, Günlük denemeden çıkıp uygulamayı yeniden açınca ikinci hakkın açılmadığını ve paylaşım önizlemesinde kelimelerin yer almadığını doğrula.
