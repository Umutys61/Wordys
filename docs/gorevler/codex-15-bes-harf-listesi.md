# Görev 15 · 5 ve 6 harfli cevap listelerinin kalite taraması

**Kime:** Codex · **Dal:** `codex/bes-harf-listesi` (kendi worktree'nde) · **Ne zaman:** hemen (Görev 14 ile aynı anda olabilir) ·
**Tahmini süre:** yarım gün · **Gözden geçiren:** Claude

## Bağlam

5 harfli kelimeler 31. seviye yerine **16. seviyede** açılacak, 6 harf 101 yerine **61.**, 7 harf 251 yerine **151.** seviyede.
Yani oyuncular 5 ve 6 harfli cevaplarla çok daha erken ve sık karşılaşacak. Bu listelerdeki garip kelimeler artık erken seviyelerde görünecek.

Cevap listeleri: `Assets/Resources/Words/{tr,en}/answers_{5,6}.txt`, **en yaygından en nadire sıralı** (dosya sırası = zorluk sırası;
erken seviyeler listenin başından seçer, bkz. `Assets/Scripts/Core/JourneyWordPicker.cs`).
Listeler `tools/wordlists/build_wordlists.py` ile üretiliyor. Engel listeleri: `TR_ANSWER_REVIEW_BLOCK`, `EN_ANSWER_BLOCK`, `EN_ANSWER_REVIEW_BLOCK` vb.
Önceki TR gözden geçirmesi: `docs/wordlists/tr_answers_review.md`.

## Yapılacaklar

1. TR ve EN `answers_5` ile `answers_6` listelerini tara. **İlk 150 kelimeye özellikle dikkat et** (erken seviyelerde bunlar çıkar). Şunları işaretle:
   - uygunsuz, cinsel, hakaret ya da rahatsız edici kelimeler (çocuklar da oynuyor, PEGI 3)
   - çok nadir, eskimiş ya da çoğu oyuncunun bilmeyeceği kelimeler
   - çekimli biçimler (TR: kitabı, evler, geldi; EN: çoğul -s, geçmiş zaman -ed, -ing biçimleri)
   - özel isimler, kısaltmalar, yanlış yazımlar, TR listesinde yabancı kelimeler (yaygın olanlar kalabilir: "pizza" gibi)
   - EN listesinde İngiliz/Amerikan yazım ikilileri (ikisi birden cevap olmasın)
2. Her işaretli kelime için: kelime, dil, uzunluk, listedeki sırası, neden (tek kelimelik kategori) ve öneri (**çıkar** / **sona taşı**).
3. Başta tek tek kontrol edilemeyecek kadar çok sorun çıkarsa, sorunların kalıbını yaz (örn. "TR 5 harfte -lar/-ler ile biten 40 kelime var").
4. Rapor `docs/gorevler/codex-15-rapor.md`. Engel listesine eklenecek kelimeleri **kopyalanabilir bloklar hâlinde** ayrıca ver
   (TR için bir blok, EN için bir blok).

## Dokunulabilecek dosyalar

Yalnızca `docs/gorevler/codex-15-rapor.md`.

**Kelime listelerini, `build_wordlists.py`'yi ve `Assets/**`'ı değiştirme**: Claude raporu okuyup Umut'la birlikte uygulayacak.

## Kurallar

- Unity'yi açma. Ana proje klasöründe dal değiştirme; kendi worktree'nde çalış.
- `main` dalına commit etme; kendi dalında Türkçe commit mesajıyla yalnızca raporu commit et.

Bitince Umut'a dal adını ve kaç kelime işaretlediğini (dil ve uzunluk başına) yaz.
