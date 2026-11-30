# Görev 12 · İngilizce anlam denetimi (önce Günün Kelimesi)

**Kime:** Codex · **Dal:** `codex/ingilizce-anlamlar` (kendi worktree'nde) · **Ne zaman:** Görev 11 bitince ·
**Tahmini süre:** yarım gün · **Gözden geçiren:** Claude

## Bağlam

İngilizce anlamlar WordNet'ten (`tools/definitions/build_definitions.py`, `Assets/Resources/Words/en/definitions.txt`).
Kapsam %99,1, ama iki sorun var:
- Günün Kelimesi ilk yıl takviminde **COMET** gününün anlamı yok (`python tools/definitions/daily_audit.py`).
- WordNet'in ilk anlamı her zaman oyunda kastedilen yaygın anlam değil (Türkçede aynı sorun AŞIK, HARDAL, PATATES'te çıktı ve
  `tools/definitions/overrides_tr.txt` ile elle düzeltildi).

## Yapılacaklar

1. COMET neden eksik? Bul ve betikte çöz (WordNet'te kesin var).
2. Seçim kuralını iyileştir: WordNet'te sözcüğün **en sık sense'i** (sense sayısı / `tag_count`, lemma frekansı) seçilsin,
   ilk listelenen değil. İsim + fiil olan sözcüklerde, cevap listelerindeki kullanım (çoğu isim) öncelikli.
3. Günün Kelimesi'nin ilk 365 günündeki İngilizce kelimeleri **tek tek** gözden geçir: anlam garip, teknik, arkaik ya da
   yaygın kullanımla uyuşmuyorsa raporda listele: kelime · şimdiki anlam · önerilen WordNet anlamı (yine WordNet metni).
   Elle metin yazma; Claude `overrides_en.txt` açıp karar verecek.
4. Cinsel/argo filtresi aynen geçerli (`UNSUITABLE_TEXT`).
5. Rapor `docs/gorevler/codex-12-rapor.md`: değişen anlam sayısı, önce/sonra örnekleri, 3. maddedeki liste.

## Dokunulabilecek dosyalar

`tools/definitions/build_definitions.py` · `tools/definitions/daily_audit.py` · `Assets/Resources/Words/en/definitions.txt`
(yalnızca betik çıktısı) · `docs/wordlists/definitions-coverage.md` (betik çıktısı) · `docs/gorevler/codex-12-rapor.md` (yeni)

**Başka hiçbir dosyaya dokunma**: Türkçe veri, `overrides_tr.txt`, kelime listeleri, kod. Türkçe çıktı birebir aynı kalmalı (karşılaştır).

## Kurallar

- Unity'yi açma. Kendi worktree'nde çalış. Doğrulama: betikler + `dotnet test Tests~/Wordys.Core.Tests`.
- `main` dalına commit etme; Türkçe commit mesajları.

Bitince Umut'a dal adını ve değişen anlam sayısını yaz.
