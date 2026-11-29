# Görev 06 · Ekonomi simülasyonu

**Kime:** Codex · **Dal:** `codex/ekonomi-sim` · **Ne zaman:** Görev 05 bitince · **Tahmini süre:** yarım gün ·
**Gözden geçiren:** Claude

## Bağlam

Altın ekonomisi 30 Kas'ta yeniden ayarlandı (`Assets/Scripts/Core/EconomyConfig.cs`, `RewardCalculator.cs`,
`Chests.cs`, `LoginCalendar.cs`, `Achievements.cs`, `DailyProgress.cs`). Bütün altın giriş/çıkışı `CoinFlow.Earn/Spend`
üzerinden geçer. Kapalı testten önce "bir oyuncu kaç günde ne kadar altın biriktirir, temaları ne zaman alabilir,
ipucuya ne kadar harcar" sorularını **gerçek çekirdek koduyla** cevaplamak istiyoruz (ayrı formüllerle değil).

## Yapılacaklar

1. `Tests~/Wordys.EconomySim/` altında yeni bir .NET konsol projesi (Wordys.Core.Tests'in çekirdek dosyaları nasıl
   derlediğine bak, aynı yolla `Assets/Scripts/Core/*.cs` dosyalarını bağla; **kopyalama**).
   `dotnet run --project Tests~/Wordys.EconomySim -- --days 30 --seed 1` çalışsın.
2. Üç oyuncu profili, her biri günlük bir davranış listesiyle (sayılar betiğin başında, kolay değiştirilebilir):
   - **Hafif:** günde 3 seviye, Günün Kelimesi 2 günde bir, reklam izlemez, ipucu nadiren.
   - **Orta:** günde 8 seviye, her gün Günün Kelimesi, günde 2 ödüllü reklam, seviyelerin %20'sinde bir ipucu.
   - **Ağır:** günde 20 seviye, her gün Günün Kelimesi + 2 arşiv günü, günde 5 ödüllü reklam, %35 ipucu.
   Tahmin sayısı, kazanma oranı ve zor seviyeler gerçek kurallardan (`LevelRules`) gelsin; rastgelelik `--seed` ile.
   Giriş takvimi, başarımlar, bölüm sandıkları, seri çarpanı, Seri Kalkanı alımı (orta ve ağır alır) dahil.
   Oyuncu altını yeterince birikince en ucuz alınmamış coin temasını alsın (`Themes` JSON fiyatları:
   `Assets/Resources/Themes/*.json` → `"unlock": { "type": "coins", "coins": … }`).
3. Çıktı: her profil için gün gün tablo (kazanılan, harcanan, bakiye, ulaşılan seviye, alınan temalar) ve kaynak/harcama
   kırılımı (`CoinFlow.Moved` dinlenerek). `docs/ekonomi-simulasyonu.md` raporu: 7., 14., 30. gün özetleri,
   her coin temasına kaç günde ulaşıldığı, gözlemler. **Öneri yazabilirsin ama `EconomyConfig` değerlerini değiştirme.**

## Dokunulabilecek dosyalar

`Tests~/Wordys.EconomySim/**` (yeni) · `docs/ekonomi-simulasyonu.md`

**Başka hiçbir dosyaya dokunma.** Çekirdekte simülasyon için eksik bir şey varsa (ör. bir fonksiyon `internal`),
değiştirme; rapora "Claude'un yapması gereken" diye yaz ve etrafından dolaş.

## Kurallar

- Unity'yi açma, batchmode çalıştırma. `main` dalına commit etme; Türkçe commit mesajı.

## Kabul ölçütleri

- Temiz klonda tek komutla çalışıyor; aynı `--seed` aynı sonucu veriyor.
- `dotnet test Tests~/Wordys.Core.Tests` hâlâ geçiyor.
- Rapor, Umut'un okuyabileceği sadelikte (tablolar + kısa yorum).
