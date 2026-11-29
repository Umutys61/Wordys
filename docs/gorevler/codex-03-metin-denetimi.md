# Görev 03 · Metin anahtarı denetimi (yerelleştirme)

**Kime:** Codex · **Dal:** `codex/metin-denetimi` · **Ne zaman:** Görev 02 bitince · **Tahmini süre:** 2-3 saat ·
**Gözden geçiren:** Claude

## Bağlam

Oyundaki bütün yazılar `Assets/Scripts/Localization.cs` içindeki sözlükte durur:
`{ "anahtar", new[] { "Türkçe", "English" } }`. Kod `L.Get("anahtar", arg0, arg1…)` ile çağırır.
Anahtar yoksa `L.Get` hata vermez, **anahtarın kendisini ekrana yazar** (örn. "shield_title"). Bu hata türü
derlemede yakalanmıyor; bunu yakalayan bir denetim betiği istiyoruz.

## Yapılacaklar

1. `tools/check_localization.py` (Python 3.11+, yalnızca standart kütüphane, tek komut: `python tools/check_localization.py`).
   Betik `Assets/Scripts/**/*.cs` dosyalarını okur ve şunları raporlar:
   - **Eksik anahtar:** kodda `L.Get("x"…)` ile çağrılan ama `Localization.cs`'de olmayan anahtarlar (dosya:satır ile).
   - **Kullanılmayan anahtar:** sözlükte olup kodda hiç geçmeyenler (yalnızca uyarı; aşağıdaki dinamik anahtarlara dikkat).
   - **Dinamik anahtarlar:** `L.Get("theme_desc_" + id)`, `L.Get(pack.Ribbon)` gibi sabit olmayan çağrılar ayrı listelenir;
     bunların ön ekiyle (`theme_desc_`) başlayan anahtarlar "kullanılmayan" sayılmaz. Bilinen dinamik kaynakları
     (ör. `CoinPacks.cs` içindeki `Ribbon` değerleri, tema kimlikleri) betikte açıkça bir listeye yaz.
   - **Boş çeviri:** TR ya da EN metni boş olanlar.
   - **Yer tutucu uyuşmazlığı:** TR ve EN metinlerinde `{0}`, `{1}`… kümeleri farklıysa
     (ör. TR `{0}` kullanıp EN kullanmıyorsa). Bir dilin bir yer tutucuyu bilerek atlaması mümkündür
     (ör. `shield_used` yalnızca `{1}` kullanır): bu durumda kodun verdiği argüman sayısı ≥ en büyük indeks + 1 olmalı;
     yalnızca bu kural bozulursa hata say.
   - **Yinelenen anahtar:** aynı anahtar iki kez tanımlanmışsa.
2. Çıkış kodu: eksik anahtar, boş çeviri, yinelenen anahtar ya da argüman sayısı hatası varsa `1`, yoksa `0`
   (kullanılmayan anahtarlar yalnızca uyarı).
3. Betiği bugünkü kodda çalıştır. Bulduğun gerçek hataları **düzeltme**, `docs/gorevler/codex-03-rapor.md` dosyasına yaz
   (Localization.cs ortak dosya, düzeltmeyi Claude yapar).

## Dokunulabilecek dosyalar

`tools/check_localization.py` · `docs/gorevler/codex-03-rapor.md`

**Başka hiçbir dosyaya dokunma.**

## Kurallar

- Unity'yi açma, batchmode çalıştırma. `main` dalına commit etme; Türkçe commit mesajı.
- C# ayrıştırmak için tam bir derleyici gerekmez; düzenli ifade yeterli, ama yorum satırlarını (`//`) ve
  `nameof`/sabit dizeleri yanlış yakalamamaya dikkat et. Çok satıra bölünmüş `L.Get(` çağrılarını da yakala.

## Kabul ölçütleri

- Temiz klonda `python tools/check_localization.py` çalışıyor, rapor okunaklı (bölüm başlıkları, dosya:satır).
- Bilerek eklenen bir hata (ör. kodda `L.Get("yok_boyle_anahtar")`) çıkış kodunu 1 yapıyor — bunu raporda göster.
- Rapor dosyasında bugünkü kodun sonucu var.
