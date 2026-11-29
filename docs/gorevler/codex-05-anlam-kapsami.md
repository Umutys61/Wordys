# Görev 05 · Anlam kapsamını artırma + Günün Kelimesi denetimi

**Kime:** Codex · **Dal:** `codex/anlam-kapsami` · **Ne zaman:** Görev 04 bitince · **Tahmini süre:** yarım gün ·
**Gözden geçiren:** Claude

## Bağlam

Görev 01'de yazdığın `tools/definitions/build_definitions.py` ana dala alındı (Claude bir ekleme yaptı: metninde
"cinsel/sexual" geçen anlamlar etiketsiz olsa da atlanıyor — `UNSUITABLE_TEXT`; bunu koru).
Kapsama: TR 1891/2080 (%90,9), EN 2062/2080. Türkçede anlamı olmayan 189 kelime var (`docs/wordlists/definitions-coverage.md`).
Günün Kelimesi her gün herkese aynı kelimeyi verir ve 1 Aralık 2026'da başladı; o kelimenin anlamı mutlaka olmalı.

## Yapılacaklar

1. **Türkçe kapsamı artır** (hedef ≥ %95), yalnızca Vikisözlük'ten, aynı lisans ve aynı temizlik kurallarıyla:
   - Bulunamayan kelimelerin nedenlerini sınıfla (madde yok / yalnızca gönderme anlamı / şapkalı-şapkasız yazım farkı
     `AŞİKAR`↔`aşikâr`, `ADET`↔`âdet` / büyük harfli eşsesli vb.) ve raporla.
   - Yazım farkı için: `â î û` ↔ `a i u` eşlemesini dene (önce birebir başlık, yoksa şapkalı biçim).
   - Gönderme anlamı ("bkz. X", "X'in eski yazımı"): bir adım takip edip X'in ilk uygun anlamını al.
   - Yine de bulunamayanlar listede kalır; **elle anlam yazma, YZ ile anlam üretme.**
2. **Günün Kelimesi denetimi** (yalnızca rapor, liste dosyalarını değiştirme):
   `Assets/Scripts/Core/DailyWord.cs` takvimine göre her iki dil için 1 Aralık 2026'dan başlayan ilk **365 günün** kelimesini
   hesaplayan küçük bir betik (`tools/definitions/daily_audit.py`; mantığı C# koduyla birebir aynı olmalı — C#'taki
   karıştırma/seçme yöntemini oku ve aynısını uygula; emin olamazsan `Tests~/Wordys.Core.Tests` içine yalnızca
   **okuyan** bir test yazıp kelimeleri bir dosyaya döken yöntemi kullan ve onu da teslim et).
   Raporla: anlamı olmayan günler (tarih + kelime), aynı kelimenin 365 gün içinde iki kez gelmesi.
3. `docs/wordlists/definitions-coverage.md` dosyasını yeniden üret; sonuna Günün Kelimesi bölümü ekle.

## Dokunulabilecek dosyalar

`tools/definitions/**` · `Assets/Resources/Words/tr/definitions.txt` · `Assets/Resources/Words/en/definitions.txt` ·
`docs/wordlists/definitions-coverage.md` · `docs/wordlists/definitions-license.md` ·
(yalnızca 2. maddedeki seçenek için) `Tests~/Wordys.Core.Tests/DailyAuditDump.cs` (yeni dosya, `[Explicit]` test)

**Başka hiçbir dosyaya dokunma.** Kelime listeleri (`answers_*.txt`, `daily_5.txt`) değişmez.

## Kurallar

- Unity'yi açma, batchmode çalıştırma. `main` dalına commit etme; Türkçe commit mesajı.
- Döküm dosyaları depoya girmez (`tools/definitions/cache/` zaten yok sayılıyor).

## Kabul ölçütleri

- Tek komutla yeniden üretiliyor; TR kapsama ≥ %95 ya da nedenleriyle neden olmadığı raporda.
- Yeni eklenen anlamlardan rastgele 30 tanesi raporun sonunda (elle okunmuş: kaba/yanlış/boş yok).
- `dotnet test Tests~/Wordys.Core.Tests` geçiyor.
