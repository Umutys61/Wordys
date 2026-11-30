# Görev 12b · İngilizce anlamlar: genel sıralama yerine elle düzeltme

**Kime:** Codex · **Dal:** `codex/ingilizce-anlamlar-2` (yeni worktree, `main`'den) · **Ne zaman:** hemen ·
**Tahmini süre:** yarım gün · **Gözden geçiren:** Claude

## Neden yeniden

Görev 12'nin dalı (`codex/ingilizce-anlamlar`, `dbe4e8c`) **alınmadı**. "İsim okuması fiilin önüne geçsin" genel kuralı
259 anlamı değiştirdi ama çoğunu kötüleştirdi. Örnekler (önce → sonra):

- ABANDON: "Forsake, leave behind." → "The trait of lacking restraint…" (yaygın anlam fiil)
- BUILD: "Make by combining materials and parts." → "Constitution of the human body."
- SLIDE → mikroskop camı, BLAST → "A very long fly ball.", BEAT → "A regular route for a sentry or policeman."

Oyuncu tek kelime görüyor; aklına gelen ilk, en yaygın anlam doğrudur. Fiil mi isim mi olduğu önemli değil.
Raporundaki "Günün Kelimesi için incelenen anlamlar" tablosu ise çok iyi — bu görev onu kullanır.

## Yapılacaklar

1. `build_definitions.py`'de **sıralama kuralını değiştirme** (main'deki hâli kalsın). Yalnızca:
   - COMET düzeltmesi (110 karakter elemesine takılan tek anlam) — dar kapsamlı, sadece bu kayıt için.
   - Türkçedeki gibi elle düzeltme dosyası: `tools/definitions/overrides_en.txt` (biçim `overrides_tr.txt` ile aynı),
     betik bunu `en` için de uygulasın.
2. `overrides_en.txt`'yi doldur:
   - Rapordaki Günün Kelimesi tablosundaki her satır (VILLA, BLAST, PETTY, SHARP, BADGE, … TIGER ve tablonun devamı):
     yaygın anlamı seç. 110 karakteri aşanları (yıldızlılar) anlamı bozmadan kısalt.
   - İlk 365 günün tamamı için kural: tanım, kelimeyi duyan sıradan bir oyuncunun aklına ilk gelen anlam olmalı.
     Özel isim (VILLA → Pancho Villa), spor jargonu, teknik/dar anlam, döngüsel tanım ("Possessing sweep.") olmasın.
3. Günün Kelimesi dışındaki cevap kelimelerine dokunma (sonraki iş).
4. Kontroller: `python tools/definitions/daily_audit.py` → ilk 365 günde eksik 0. Türkçe çıktı bayt düzeyinde aynı.
   `dotnet test Tests~/Wordys.Core.Tests` geçsin.
5. Rapor: `docs/gorevler/codex-12b-rapor.md` — değişen her kelime için önce/sonra tablosu (yalnızca değişenler).

## Dokunulabilecek dosyalar

`tools/definitions/build_definitions.py` · `tools/definitions/overrides_en.txt` (yeni) ·
`Assets/Resources/Words/en/definitions.txt` · `docs/wordlists/definitions-coverage.md` · `docs/gorevler/codex-12b-rapor.md`

## Kurallar

- Unity'yi açma. Ana klasörde dal değiştirme; yeni worktree'de çalış. `main`'e commit etme.
- Eski `codex/ingilizce-anlamlar` dalını silme ya da üzerine yazma.

Bitince Umut'a dal adını ve değişen kelime sayısını yaz.
