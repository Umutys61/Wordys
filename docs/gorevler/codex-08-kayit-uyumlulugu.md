# Görev 08 · Kayıt uyumluluğu testleri

**Kime:** Codex · **Dal:** `codex/kayit-uyumlulugu` · **Ne zaman:** Görev 07 bitince · **Tahmini süre:** yarım gün ·
**Gözden geçiren:** Claude

## Bağlam

Kapalı testte 12 kişi uygulamayı güncelleyerek kullanacak. Her güncellemede eski kayıt dosyası yeni kodla açılır:
`SaveSerializer.Deserialize(json)` → `SaveData.Repair()`. Son iki sprintte kayda yeni alanlar eklendi
(`Onboarding`, `FoundWords`, `FoundWordsSeeded`, `Quests`, Seri Kalkanı, başlangıç teklifi). Bir hata oyuncunun
altınını, seviyesini ya da serisini silerse geri dönüşü yok. Bu görev bunu testlerle sabitler.

## Yapılacaklar

1. **Eski kayıt örnekleri** `Tests~/Wordys.Core.Tests/Fixtures/` altında, elle yazılmış JSON:
   - `v1_eski.json`: `Version = 1`, yalnızca o sürümde var olan alanlar (git geçmişinden bak: `git log -p -- Assets/Scripts/Core/SaveData.cs`).
   - `v2_sprint1_oncesi.json`: Sprint 1'den önceki alanlar (kalkan, başlangıç teklifi, Onboarding, FoundWords, Quests yok);
     dolu bir oyuncu: 40. seviye, 3 bitmiş bölüm, 1200 altın, iki tema, 9 günlük seri, Günün Kelimesi arşivinde
     kazanılmış ve kaybedilmiş günler, Serbest Oyun istatistikleri, başarımlar.
   - `v2_yeni_oyuncu.json`: ilk açılışta yazılan kayıt (hiç oynamamış).
   - `bozuk_alanlar.json`: bazı bölümleri `null` olan kayıt (`"Journeys": null`, `"Daily": {"tr": null}` gibi).
2. **Testler** (yeni dosya `SaveCompatibilityTests.cs`):
   - Hiçbir veri kaybolmuyor: altın, seviye, seri, temalar, istatistik, başarım ilerlemesi okunduğu gibi kalıyor.
   - Oynamış eski oyuncu ilk açılış deneyimini görmüyor (`Onboarding.LanguageChosen/GuideDone/WelcomeGiven` true);
     yeni oyuncu görüyor (hepsi false).
   - `FoundWords` eski kayıtta kazanılmış Günün Kelimeleriyle dolduruluyor, kaybedilenler girmiyor, tekrar yok.
   - `Repair()` iki kez çalışınca sonuç aynı (`Serialize` çıktısı birebir).
   - Gidiş-dönüş: `Deserialize(Serialize(x))` sonra yine `Serialize` → aynı metin.
   - Bozuk alanlı kayıt çökmeden açılıyor, boş bölümler yeniden oluşuyor.
   - Fixture dosyaları testte proje kökünden göreli yolla okunuyor (`dotnet test` her makinede çalışsın);
     gerekiyorsa `.csproj`'a `CopyToOutputDirectory` ekle.
3. **Rapor** `docs/gorevler/codex-08-rapor.md`: hangi senaryolar denendi, bulunan sorunlar.
   **Bir hata bulursan düzeltme**; testi `[Ignore("HATA: ...")]` ile işaretle ve raporda dosya/satırla anlat. Düzeltmeyi Claude yapar
   (`SaveData.cs` ortak dosya).

## Dokunulabilecek dosyalar

`Tests~/Wordys.Core.Tests/SaveCompatibilityTests.cs` (yeni) · `Tests~/Wordys.Core.Tests/Fixtures/*` (yeni) ·
`Tests~/Wordys.Core.Tests/Wordys.Core.Tests.csproj` (yalnızca fixture kopyalama) · `docs/gorevler/codex-08-rapor.md` (yeni)

**Başka hiçbir dosyaya dokunma.**

## Kurallar

- Unity'yi açma, batchmode çalıştırma. Doğrulama: `dotnet test Tests~/Wordys.Core.Tests`.
- Fixture'larda gerçek kişisel veri yok (kelimeler ve sayılar uydurma).
- `main` dalına commit etme; kendi dalında Türkçe commit mesajlarıyla çalış.

## Kabul ölçütleri

- Yeni testler geçiyor ya da bulunan hata yüzünden gerekçeli `Ignore` ile işaretli; eski testler geçiyor.
- Rapor var.

Bitince Umut'a dal adını, test sayısını ve bulunan hata sayısını yaz.
