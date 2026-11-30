# Görev 10 · Türkçe anlam boşlukları (önce Günün Kelimesi)

**Kime:** Codex · **Dal:** `codex/anlam-bosluklari` · **Ne zaman:** Görev 09 bitince · **Tahmini süre:** yarım gün ·
**Gözden geçiren:** Claude

## Bağlam

Görev 05 ana dala alındı: TR kapsamı %94,2 (1959/2080). Günün Kelimesi takviminin ilk yılında **19 Türkçe gün** anlamsız
(`python tools/definitions/daily_audit.py`). O gün herkes aynı kelimeyi görür; anlamın olmaması en çok orada göze batar.

`docs/wordlists/definitions-coverage.md`'deki eksiklerin bir kısmı şüpheli: "küçük harfli anlam uygun değil, büyük harfli
eşsesli atlandı" satırında KÖPEK, BİBER, PİZZA, SALATA, LİMAN gibi Vikisözlük'te kesin anlamı olan sıradan kelimeler var.
Büyük olasılıkla ayrıştırma bu sayfalarda yanlış bölüme bakıyor.

Claude bir ekleme yaptı (`7b671a4`): `tools/definitions/overrides_tr.txt` elle düzeltilmiş anlamları tutar ve
`build_definitions.py` en son onu uygular. **Bu dosyaya ekleme yapma** (elle yazılan anlam Claude'un işi); yalnızca koru.

## Yapılacaklar

1. **Günün Kelimesi önce:** ilk 365 gündeki 19 anlamsız günün her biri için nedenini bul ve Vikisözlük'ten çöz.
   Çözülemeyenleri raporda kelime kelime gerekçesiyle listele (Claude elle ekleyecek).
2. **Şüpheli 32 kelime:** neden atlandıklarını bul; ayrıştırma hatasıysa düzelt.
3. **Kalanlar:** 110 karakter sınırı yüzünden düşen anlamlar için ilk cümle/ilk virgüllü öbek gibi kısaltma kuralı,
   anlamı bozmuyorsa. Hedef TR ≥ %97 ve Günün Kelimesi ilk yıl 0 eksik.
4. Temizlik kuralları aynen geçerli: Vikisözlük dışında kaynak yok, yapay zekâ metni yok, cinsel içerik filtresi
   (`UNSUITABLE_TEXT`) korunuyor, etiketli argo/kaba anlamlar atlanıyor, oyunda kastedilen yaygın anlam seçiliyor
   (ör. AŞIK için "aşık kemiği" değil).
5. `definitions.txt` ve `docs/wordlists/definitions-coverage.md` betikle yeniden üretilir; elle düzenleme yok.
   Eklenen her anlamın listesi (kelime → anlam) rapora: `docs/gorevler/codex-10-rapor.md`. Claude bu listeyi tek tek okuyacak.

## Dokunulabilecek dosyalar

`tools/definitions/build_definitions.py` · `tools/definitions/daily_audit.py` · `Assets/Resources/Words/tr/definitions.txt`
(yalnızca betik çıktısı) · `docs/wordlists/definitions-coverage.md` (betik çıktısı) · `docs/gorevler/codex-10-rapor.md` (yeni)

**Başka hiçbir dosyaya dokunma** (`overrides_tr.txt` dahil; kelime listeleri, İngilizce anlamlar, kod).

## Kurallar

- Unity'yi açma, batchmode çalıştırma. Doğrulama: betikler + `dotnet test Tests~/Wordys.Core.Tests`.
- `main` dalına commit etme; kendi dalında Türkçe commit mesajlarıyla çalış.

## Kabul ölçütleri

- Günün Kelimesi ilk yıl eksik anlam 0 (ya da kalanlar raporda gerekçeli).
- TR kapsama ≥ %97 ya da neden ulaşılamadığı raporda.
- `overrides_tr.txt`'deki 9 düzeltme çıktıda aynen duruyor.

Bitince Umut'a dal adını ve yeni kapsama oranını yaz.
