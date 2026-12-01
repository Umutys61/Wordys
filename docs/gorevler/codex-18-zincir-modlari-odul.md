# Görev 18 · Kelime Zinciri: bilgisayara karşı, Günlük Zincir, ödüller

**Kime:** Codex · **Dal:** `codex/zincir-3`, **Görev 17 alındıktan sonra** onun üstünden aç · **Tahmini süre:** 1 gün · **Gözden geçiren:** Claude

## Bağlam

Görev 17 Kelime Zinciri'ne oyun klavyesi, Klasik/Süreli/Sonsuz modlar, puan ve rekor ekler. Bu kart oyuncuyu geri getiren parçaları ekler.

## Yapılacaklar

1. **Bilgisayara karşı (4. mod):** Oyuncu ve oyun sırayla kelime ekler.
   - Oyuncunun her hamlesi için **15 saniye** süre var (Umut süre sınırı istedi). Süre biterse ya da 3 hata yapılırsa oyuncu kaybeder.
   - Oyun, cevap listesinden o harfle başlayan, kullanılmamış bir kelime seçer. Önce 0,8–1,5 sn "düşünür" (gösterge).
   - Zorluk: oyun kolay seviyede kısa ve sık kelimeleri seçer. Ara sıra (%10) bilerek zor harfle biten kelime seçer.
     Uygun kelime bulamazsa oyun kaybeder ve oyuncu kazanır.
   - Kazanma/kaybetme sayısı `WordChainState`'te tutulur. Seçim mantığı çekirdekte, sabit tohumlu `Random` ile test edilir.
2. **Günlük Zincir:** Her gün herkese aynı başlangıç kelimesi verilir. Tarihten tohum alınır, `DailyProgress` gün sayısı kalıbını kullan.
   Süreli kurallarla oynanır, **günde bir deneme**. Sonuç kayda yazılır.
   Paylaşım metni Günün Kelimesi paylaşımının kalıbında olsun (başlık, 🔗 halka sayısı, puan, Play bağlantısı). Cevap kelimeleri paylaşımda yazılmaz.
   Oyun Modları penceresinde değil, Kelime Zinciri ekranının mod seçiminde "Günlük" olarak durur. Bugün oynandıysa "Yarın yeni zincir" yazar.
3. **Ödüller** (Görev 11 ekonomisine uy, `CoinFlow.Earn(d, n, "word_chain")`):
   - Klasik tamamlama 15 altın. Süreli/Sonsuz: puan/10 altın, en fazla 40. Bilgisayarı yenmek 25 altın. Günlük Zincir 30 altın.
   - **Kötüye kullanım sınırı:** zincirden günlük toplam en fazla 120 altın. Sınır kayıtta gün bazlı tutulur ve test edilir.
     Sınır dolunca sonuç ekranı "Bugünlük zincir ödülü doldu" der.
   - Yeni altın etiketi `word_chain`. `docs/analitik-olaylar.md` altın tablosuna ekle.
4. **Haftalık görev ve başarım:** `codex-07/11` kurallarına uyarak bir görev türü ekle: "Kelime Zinciri'nde toplam N halka kur".
   Görev havuzuna düşük ağırlıkla girsin. Üç başarım: ilk tamamlanan zincir, tek turda 10 halka, bilgisayarı 5 kez yen.
   Başarım sayısı ve ödülleri Görev 14'teki dengeyle uyumlu olsun.
5. **İpucu (isteğe bağlı, sona bırak):** 1 ipucu jetonuyla, sıradaki harfle başlayan geçerli bir kelimenin ilk iki harfi gösterilir.
   Günlük Zincir'de kapalı.
6. **Analitik:** `word_chain_start`/`word_chain_end`'de `mode` artık `versus` ve `daily` değerlerini de alır.
   `word_chain_end`'e `won` (yalnız versus) eklenir. Yeni olay: `word_chain_share` (`mode=daily`). Kontrol betiği 0 hata vermeli.
7. **Testler:** bilgisayarın kelime seçimi (kullanılmışı seçmez, bulamayınca kaybeder), günlük tohumun her cihazda aynı olması,
   günde tek deneme, ödül miktarları ve günlük sınır, görev ilerlemesi, başarım koşulları, eski kayıt uyumluluğu.

## Dokunulabilecek dosyalar

Görev 17'nin dosyaları · `Core/WeeklyQuests*.cs` ve `Core/Achievements.cs` (yalnız yeni tür/başarım ekleme) · `Localization.cs` ·
`docs/analitik-olaylar.md` · testler. **Dokunma:** `GameManager.cs`, Yolculuk/Günün Kelimesi akışı, tema dosyaları.

## Teslim

`docs/gorevler/codex-18-rapor.md`: ekonomiye etkisi (oyuncu günde zincirden en fazla ne kazanır, bunun Yolculuk kazancına oranı), test sayısı.
