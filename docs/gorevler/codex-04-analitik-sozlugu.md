# Görev 04 · Analitik olay sözlüğü ve kural denetimi

**Kime:** Codex · **Dal:** `codex/analitik` · **Ne zaman:** Görev 03 bitince · **Tahmini süre:** 2-3 saat ·
**Gözden geçiren:** Claude

## Bağlam

Oyun Firebase Analytics'e olay gönderiyor: `Services.Analytics?.Log("olay_adi", ("param", değer), …)`.
Altın hareketleri ayrıca `CoinFlow.Moved` üzerinden `earn_virtual_currency` / `spend_virtual_currency` olarak gider
(`Assets/Scripts/Platform/Services.cs`, `FirebaseAnalyticsService.cs`). Olaylar kodun her yerine dağılmış durumda ve
listesi yok. Firebase kuralları bozulursa olay **sessizce düşer**, bunu fark etmeyiz.

Firebase kuralları (özet): olay adı ≤ 40 karakter, harfle başlar, yalnızca harf/rakam/alt çizgi;
`firebase_`, `google_`, `ga_` ön ekleri ve ayrılmış adlar (`app_open`, `session_start`, `first_open`, `user_engagement`,
`screen_view`, `ad_click`, `ad_impression` … — tam listeyi Firebase belgesinden al) kullanılamaz; parametre adı ≤ 40,
aynı kurallar; metin parametre değeri ≤ 100 karakter; bir olayda ≤ 25 parametre; en fazla 500 farklı olay adı.

## Yapılacaklar

1. `tools/check_analytics.py` (Python 3.11+, standart kütüphane): `Assets/Scripts/**/*.cs` içindeki bütün
   `Analytics?.Log(` / `Analytics.Log(` çağrılarını bulur; olay adını, parametre adlarını ve dosya:satırı çıkarır;
   yukarıdaki kuralları denetler. Olay adı sabit değilse (değişken) ayrıca listeler. Hata varsa çıkış kodu 1.
   `CoinFlow` kaynak/hedef adlarını da (`CoinFlow.Earn(…, "level_win")`, `CoinManager.AddCoins(…, "x")`) toplayıp
   ≤ 100 karakter ve boş olmama kuralına bak.
2. Betik çıktısından elle derlenmiş `docs/analitik-olaylar.md`: her olay için ne zaman gönderildiği (bir cümle),
   parametreleri ve örnek değerleri, kaynak dosya. Altın kaynakları/harcamaları ayrı tablo.
   Sonuna `docs/PROJE-PLANI.md` §1 tablosundaki ölçüm olaylarıyla karşılaştırma ekle: planda olup kodda olmayanlar
   (ör. `tutorial_step`, `quest_complete`, `meaning_shown`) — bunları Claude ekleyecek, sen yalnızca listele.
3. Kişisel veri kontrolü: hiçbir parametrede kullanıcının yazdığı tahmin, cevap kelimesi ya da serbest metin
   gönderilmemeli. Şüpheli bir çağrı görürsen rapora yaz (düzeltme Claude'da).

## Dokunulabilecek dosyalar

`tools/check_analytics.py` · `docs/analitik-olaylar.md`

**Başka hiçbir dosyaya dokunma.**

## Kurallar

- Unity'yi açma, batchmode çalıştırma. `main` dalına commit etme; Türkçe commit mesajı.

## Kabul ölçütleri

- Temiz klonda `python tools/check_analytics.py` çalışıyor; bugünkü kodda sonucu belgede yazılı.
- Bilerek bozulmuş bir ad (ör. 41 karakterlik olay adı) çıkış kodunu 1 yapıyor.
- Belgede koddaki bütün olaylar var (betik çıktısıyla sayı tutuyor).
