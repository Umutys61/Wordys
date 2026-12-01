# Görev 17 · Kelime Zinciri 2: oyun klavyesi, süre, can, puan, rekor

**Kime:** Codex · **Dal:** `codex/zincir-2`, **main dalından aç** (Kelime Zinciri ve tema işleri 1 Ara'da main'e alındı) ·
**Ne zaman:** hemen · **Tahmini süre:** 1 gün · **Gözden geçiren:** Claude

## Bağlam

Kelime Zinciri (`Assets/Scripts/AppUI/Screens/WordChainScreen.cs`, çekirdek `Assets/Scripts/Core/WordChainRound.cs`)
artık Ana Sayfa > Oyun Modları penceresinde "KELİME ZİNCİRİ" bölümünden açılıyor (kartın adı 1 Ara'da Serbest Oyun → Oyun Modları oldu; içeride "Serbest Oyun" ve "Kelime Zinciri" bölümleri var). Umut "çok kısa" buldu: başlangıç kelimesi + 4 kelime yazınca bitiyor,
puan, rekor ve ödül yok. Yazım telefon klavyesiyle yapılıyor, bu da I/İ ve Gönder tuşu sorunlarına açık.
Umut tüm önerileri onayladı ve özellikle **süre sınırı** istedi. Bu kart oyunun kendisini derinleştirir. Bilgisayara karşı mod, Günlük Zincir ve ödüller Görev 18'de.

## Yapılacaklar

1. **Oyunun kendi klavyesi.** `TMP_InputField` ve telefon klavyesi kalkar. Yerine oyundaki klavyenin aynı düzeni ve tema stili gelir
   (`KeyboardManager.cs`'e bak: TR'de Ğ Ü Ş İ Ö Ç dahil, I ve İ ayrı tuş, EN'de düz QWERTY).
   `KeyboardManager` ızgaraya bağlı. Onu bozmadan yeniden kullanılabilir bir parça çıkar ya da hafif bir `ChainKeyboard` yaz.
   ENTER = Ekle, ⌫ = sil. Yazılan kelime, klavyenin üstünde karolar hâlinde görünür.
   Yazılan harf sayısı 7'yi geçemez. İlk harf **otomatik dolu gelir** (sıradaki harf). Oyuncu yalnızca devamını yazar.
   Böylece "yanlış harfle başladın" hatası ortadan kalkar.
2. **Üç mod** (ekranın başında seçilir, son seçim kayıtta kalır):
   - **Klasik:** şimdiki gibi başlangıç + 4 kelime. Süre yok.
   - **Süreli:** 90 saniye. Her doğru kelime **+3 sn** ekler. Süre bitince tur biter. Amaç en yüksek puan.
   - **Sonsuz:** süre yok, **3 can**. Listede olmayan kelime veya tekrar 1 can götürür. Can bitince tur biter.
   Süre `Time.unscaledDeltaTime` ile sayılır. **Uygulama arka plana gidince süre durur** (`OnApplicationPause`).
   Ekrandan çıkınca tur biter ve sonuç kaydedilir.
3. **Puan** (çekirdekte, saf C#, `WordChainScoring`): kelime başına harf sayısı, 6 harfe +2, 7 harfe +4.
   **Zor harf bonusu:** kelime, cevap listelerinde az kelimenin başladığı bir harfle bitiyorsa (sonrakini zorlaştırıyorsa) +3.
   Eşik, listeden hesaplanan "o harfle başlayan cevap sayısı"nın alt %20'si olsun. Hesap dile göre yapılsın ve test edilsin.
   TR'de Ğ ile hiçbir kelime başlamaz. Ğ ile biten kelime zinciri kilitler. Bunu ya reddet ("Bu kelimeden sonra devam edilemez")
   ya da bilerek izin verme. Hangisini seçtiğini raporda yaz.
4. **Rekor:** mod ve dil başına en yüksek puan ve en uzun zincir. `SaveData`'ya yeni bir `WordChainState` ekle.
   Eski kayıtlarda `??=` ile boş gelmeli (`SaveData.Normalize` kalıbı). `Tests~/.../Fixtures` eski kayıt testleri geçmeli.
   Sonuç ekranı: puan, zincir uzunluğu, "Yeni rekor!" ve "Tekrar" / "Mod seç" düğmeleri.
5. **Görünüm:** zincir düz yazı yerine küçük karolar olarak gösterilsin. Bağlayan harf (bir kelimenin son harfi ile sonrakinin ilki)
   `accent` renkte olsun. Liste uzayınca son eklenen görünür kalsın (kaydır). Süre ve can üst şeritte dursun.
   Süre son 10 saniyede `danger` rengine dönsün. 540×960 küçük ekranda klavye, giriş karoları ve süre aynı anda görünmeli.
6. **Analitik:** `word_chain_start` ve `word_chain_end` olayları korunur. İkisine `mode` (`classic`/`timed`/`endless`) eklenir.
   `word_chain_end`'e `score` ve `record` (bool) eklenir. Yeni olay adı ekleme.
   `docs/analitik-olaylar.md` güncellenir. `python tools/check_analytics.py` 0 hata vermeli.
7. **Testler** (`Tests~/Wordys.Core.Tests/WordChainTests.cs`): puan (uzunluk ve zor harf), can düşmesi, süre ekleme ve bitişi
   (zamanı dışarıdan veren saf bir sınıfla), rekor güncelleme, eski kayıt uyumluluğu, I/İ. `dotnet test Tests~/Wordys.Core.Tests` geçmeli.

## Dokunulabilecek dosyalar

`WordChainScreen.cs` · `Core/WordChainRound.cs` · yeni `Core/WordChainScoring.cs` / `Core/WordChainState.cs` · `Core/SaveData.cs` (yalnız yeni alan + Normalize) ·
`KeyboardManager.cs` (yalnız yeniden kullanım için ayırma, oyun davranışı değişmeden) · `Localization.cs` (yalnız `word_chain_*`) ·
`docs/analitik-olaylar.md` · testler. **Dokunma:** `GameManager.cs`, tema dosyaları, tema denemesi kodu, `GameModesPopup.cs` (yeni mod düğmesi gerekirse yalnız "KELİME ZİNCİRİ" bölümüne ekle).

## Teslim

`docs/gorevler/codex-17-rapor.md`: ne yaptın, Ğ kararı, puan örnekleri (TR ve EN birer zincir), test sayısı.
Unity açamıyorsan sorun değil. Claude `FeatureTour.cs` ile (`-wordysFeatures`) derleyip ekranları kontrol edecek.
Turdaki `WordChain()` bölümü eski `TMP_InputField`'a bağlı. Onu yeni klavyeye göre güncellersen iyi olur.
