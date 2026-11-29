# Görev 01 · Kelime anlamları verisi (Vikisözlük + WordNet)

**Kime:** Codex · **Dal:** `codex/anlamlar` · **Tahmini süre:** yarım gün · **Gözden geçiren:** Claude

## Bağlam

Wordys bir Unity kelime tahmin oyunu (Türkçe + İngilizce). Tur bitince bulunan kelimenin kısa anlamı gösteriliyor.
Bunu okuyan kod hazır: `Assets/Scripts/WordDefinitions.cs`, `Resources/Words/{tr,en}/definitions.txt` dosyasını okur.
Dosya biçimi: her satırda `KELİME<TAB>anlam` (kelime büyük harf, Türkçe büyük harf kurallarıyla: i → İ, ı → I).

Şu anki `definitions.txt` dosyalarında yapay zekâ ile yazılmış ~130 kelime var; **bunların hepsi silinip**
açık lisanslı kaynaktan üretilen veriyle değiştirilecek:

- **Türkçe:** Vikisözlük (tr.wiktionary.org), lisans CC BY-SA 4.0.
  Döküm: `https://dumps.wikimedia.org/trwiktionary/latest/trwiktionary-latest-pages-articles.xml.bz2`
- **İngilizce:** Princeton WordNet 3.x (izin verici lisans, kaynak gösterilerek). Python'da `nltk` ile ya da doğrudan veri dosyalarından.

TDK verisi **kullanılmaz** (izinsiz kullanılamıyor).

## Yapılacaklar

1. `tools/definitions/build_definitions.py` yaz (Python 3, tek komutla çalışsın; dökümü `tools/definitions/cache/` altına indirsin).
2. Anlam aranacak kelimeler: her dil için `Assets/Resources/Words/<dil>/answers_4.txt … answers_7.txt` ve `daily_5.txt`
   dosyalarındaki kelimelerin birleşimi (yaklaşık TR 2.000+, EN benzeri).
3. Türkçe için: sayfanın `==Türkçe==` bölümündeki **ilk uygun anlamı** al (`# ` ile başlayan satırlar).
   - Viki biçimlendirmesini temizle: `[[a|b]]` → `b`, `[[a]]` → `a`, `{{...}}` şablonlarını kaldır (etiket şablonlarını yok say),
     `''` / `'''` işaretlerini sil, HTML etiketlerini sil.
   - Şu anlamları **atla**, sonrakine geç: "…'in çoğulu", "…'in hâli" gibi yalnızca başka kelimeye gönderme yapanlar; boş kalanlar;
     *argo, kaba, müstehcen, hakaret* etiketli anlamlar.
   - İngilizce için WordNet'te kelimenin en sık anlamını al (ilk synset'in tanımı); aynı kurallar.
4. Anlamı tek satır, **en fazla 110 karakter** olacak şekilde kısalt (cümle ortasından kesme; gerekiyorsa ilk noktalı virgülde dur).
   İlk harf büyük, sonda nokta.
5. Çıktılar:
   - `Assets/Resources/Words/tr/definitions.txt` ve `Assets/Resources/Words/en/definitions.txt` (alfabetik, `KELİME<TAB>anlam`).
   - `docs/wordlists/definitions-coverage.md`: her dil için kaç kelimenin anlamı bulundu, bulunamayanların listesi.
   - `docs/wordlists/definitions-license.md`: kaynak ve lisans metni (Emekçiler ekranına konacak 2-3 satırlık kısa sürüm dahil).
6. `.gitignore` dosyasına yalnızca şu satırı ekle: `/tools/definitions/cache/`

## Dokunulabilecek dosyalar

`tools/definitions/**` · `Assets/Resources/Words/tr/definitions.txt` · `Assets/Resources/Words/en/definitions.txt` ·
`docs/wordlists/definitions-coverage.md` · `docs/wordlists/definitions-license.md` · `.gitignore` (tek satır)

**Başka hiçbir dosyaya dokunma.** Oyun kodu, ekranlar ve Emekçiler penceresi Claude'da.

## Kurallar

- Unity'yi açma, batchmode çalıştırma.
- `main` dalına commit etme; `codex/anlamlar` dalında Türkçe commit mesajlarıyla çalış.
- Döküm dosyalarını depoya ekleme.

## Kabul ölçütleri

- Betik temiz bir klonda tek komutla çalışıyor, çıktıyı yeniden üretiyor.
- Türkçe kapsama ≥ %80, İngilizce ≥ %90 (bulunamayanlar raporda).
- Rastgele 30 Türkçe anlam elle okunduğunda bariz yanlış / kaba / boş yok (bu 30'u raporun sonuna yaz).
- `dotnet test Tests~/Wordys.Core.Tests` hâlâ geçiyor.

Bitince Umut'a dal adını ve kapsama oranlarını yaz.
