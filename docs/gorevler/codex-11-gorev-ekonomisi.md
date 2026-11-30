# Görev 11 · Haftalık görevler ekonomi simülasyonunda

**Kime:** Codex · **Dal:** `codex/gorev-ekonomisi` (kendi worktree'nde, §2 madde 6) · **Ne zaman:** hemen ·
**Tahmini süre:** yarım gün · **Gözden geçiren:** Claude

## Bağlam

Görev 06'daki simülasyon (`Tests~/Wordys.EconomySim`, rapor `docs/ekonomi-simulasyonu.md`) haftalık görevlerden önce yazıldı.
Haftalık görevler artık oyunda: tur sonunda `WeeklyQuests.RecordRound(...)` (bkz. `GameManager.RecordQuest`), ödüller
`QuestRewards.ClaimQuest` (görev başına 150-200 altın, etiket `quest`) ve `QuestRewards.ClaimChest` (300 altın + 1 ipucu, `quest_chest`).
Hafta sandığı penceresinde diğer sandıklardaki gibi "reklam izle: 2×" var (`Chests.Bonus`).

Önceki raporda reklamsız hafif oyuncu ilk altın temasını 4. gün aldı. Umut'un açık kararı: altın temaları fazla mı ucuz?
Bu görev kararın verisini hazırlar; **oyunun ekonomi değerlerini değiştirmez**.

## Yapılacaklar

1. Simülasyona haftalık görevleri ekle: her tur `RecordRound` ile, gün sonunda alınabilir görevler alınır, üçü alınınca sandık
   açılır; reklam izleyen profiller (orta, ağır) sandıkta 2× kullanır. Simülasyon 8 Aralık 2026 pazartesi değil; hafta sınırını
   çekirdek kural belirlesin (`WeeklyQuests.WeekNumber`).
2. 30 ve 60 günlük koşu (`--days 60` desteği): profil başına kazanılan altının kaynaklara dağılımı (`quest`, `quest_chest`
   ayrı satır), hafta başına tamamlanan görev sayısı, sandık açılan hafta oranı, temaların alındığı gün (eski rapordakiyle yan yana).
3. Rapor `docs/ekonomi-simulasyonu.md`'ye yeni bölüm: "Haftalık görevlerle". Sonuna **üç seçenek** öner (değer değiştirmeden,
   yalnızca simülasyonda deneyerek): (a) değişiklik yok, (b) altın tema fiyatları ×1,5, (c) görev ödülleri −%25 —
   her biri için hafif/orta/ağır profilde ilk ve üçüncü temanın günü. Hangisini önerdiğini bir cümleyle yaz.
4. `dotnet test Tests~/Wordys.Core.Tests` geçmeli; simülasyon aynı tohumla iki kez aynı çıktıyı vermeli.

## Dokunulabilecek dosyalar

`Tests~/Wordys.EconomySim/*` · `docs/ekonomi-simulasyonu.md`

**Başka hiçbir dosyaya dokunma** (`Assets/**`, `EconomyConfig.cs`, tema JSON'ları dahil).

## Kurallar

- Unity'yi açma, batchmode çalıştırma. Ana proje klasöründe dal değiştirme; kendi worktree'nde çalış.
- `main` dalına commit etme; kendi dalında Türkçe commit mesajlarıyla çalış.

Bitince Umut'a dal adını ve önerdiğin seçeneği yaz.
