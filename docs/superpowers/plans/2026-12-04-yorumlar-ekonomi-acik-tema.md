# Sıkı ekonomi + Klasik Aydınlık Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: superpowers:executing-plans (native; Umut onay sormadan uygulanmasını istiyor).

**Goal:** İlk yorumlardaki iki isteği karşılamak: altın kıymetli olsun, ücretsiz açık tema olsun.

**Architecture:** Rakamlar Core'da ve tema JSON'larında değişir; aynı tur içi artan ipucu fiyatı Core'da saf bir fonksiyon + `RoundHints` sayaçları; yeni tema yalnız veri.

**Tech Stack:** Unity 6000.3.8f1, C#, NUnit (`dotnet test Tests~/Wordys.Core.Tests`).

**Spec:** docs/superpowers/specs/2026-12-04-yorumlar-ekonomi-acik-tema-design.md (rakam tablosu oradadır, aynen uygulanır)

## Global Constraints
- Mevcut bakiyeler, ürün kimlikleri, gerçek para fiyatları, klavye boyutu değişmez.
- Commit mesajları Türkçe; push yok.

## Review Focus
- Eski kayıtta tur ortasında alınmış ipucu: sayaç `Repair` ile en az 1 olur, fiyat 240'tan devam eder.
- Tahmin gönderince `RevealedColumns` temizlenir: sayaç sıfırlanmamalı.
- Uygulamayı kapatıp açmak fiyatı 120'ye döndürmemeli.
- Jetonla alınan ipucu sayacı artırır, altın düşmez.
- Daha önce alınmış tema/başarım: fiyat ve ödül değişimi sahipliği ya da alınmış listesini bozmaz.

### Task 1: Gelir, fiyat ve paket rakamları
**Files:** `Core/EconomyConfig.cs`, `Core/Achievements.cs`, `Core/WeeklyQuests.cs`, `Core/Chests.cs`, `Core/LengthUnlocks.cs`, `Core/WordChainState.cs`, `Core/CoinPacks.cs`, `Resources/Themes/{aydinlik,defter,harf,gece,gunbatimi,uzay,neon,cini,kalp}.json`, `Platform/FakeStoreService.cs` (kimlikler aynı kalır), ilgili testler.
- Başarım ödülü = eski/4, en yakın 5'e (en az 5). Görev: 150→40, 200→50; `ChestCoins` 80. Bölüm sandığı `40 + (chapter * 37) % 41`. 7. gün 60.
- Zincir: istenen ödül formülleri yarıya (aşağı yuvarlı), `DailyCoinLimit` 60.
- Paketler 400/1200/3500; `StarterPackCoins` 800; `PremiumThemeCoinCost` 6000.
- [ ] Sabit değer bekleyen testleri yeni rakamlara güncelle (`ThreePacks_AsAgreed`: `("coins_1000", 400), ("coins_3000", 1200), ("coins_8000", 3500)`), çalıştır: FAIL.
- [ ] Rakamları uygula, `dotnet test Tests~/Wordys.Core.Tests`: PASS. Commit.

### Task 2: Aynı turda artan ipucu fiyatı
**Files:** Create `Core/HintPricing.cs`, `Tests~/Wordys.Core.Tests/HintPricingTests.cs`; Modify `Core/SaveData.cs` (RoundHints), `GameManager.cs`, `HintManager.cs`, `AppUI/GameHud.cs`, `Tests~/Wordys.EconomySim/EconomySimulation.cs`.
**Produces:** `static int HintPricing.Cost(int baseCost, int previousUses)`; `RoundHints.RevealUses`, `RoundHints.EliminateUses` (int); `GameManager.RevealCost`, `GameManager.EliminateCost`.
- [ ] Test: `Cost(120,0..3) == 120,240,480,480`; `Cost(80,1) == 160`; negatif kullanım → taban. `Repair`: `RevealedColumns={1}` ve sayaç 0 → 1; `EliminatedLetters="ABC"` → `EliminateUses` 1; `RevealUses=2` serileştirip geri okununca 2. FAIL gör.
- [ ] Uygula: `baseCost << Clamp(previousUses,0,2)`; `RecordRevealedColumn`/`RecordEliminatedLetters` sayacı artırır; HintManager maliyeti GameManager'dan alır; GameHud düğmede o anki fiyatı yazar ve ipucundan sonra `Refresh()`. Simülasyon tur başına tek ipucu kullandığından taban fiyat yeter.
- [ ] Testler PASS. Commit.

### Task 3: Klasik Aydınlık teması
**Files:** Create `Resources/Themes/klasik_aydinlik.json` (+ Unity .meta); Modify `Tests~/Wordys.Core.Tests/ThemePackTests.cs`, tema adı/sayısı geçen yerler (`docs/store/listing.md` 13 tema).
- [ ] Test: tema listesi 13 ve `klasik_aydinlik` içerir; `UnlockType == "free"`; yeni kayıtta `IsOwned` ve `Select` true; katalog sırasında `klasik`ten hemen sonra; karo yazısı ile `tileCorrect/WrongPlace/Absent` yüzü kontrastı klasik ile aynı eşikte; `accentText/accent >= 2.5` (Klasik'in beyaz-yeşil çifti). FAIL gör.
- [ ] JSON: Klasik'in kopyası; zemin beyaz, yüzeyler açık gri-yeşil, accent `#19B97A`, `buttons.style` "rim" açık zemine uygun dolgu, decor "none". PASS. Commit.

### Task 4: Doğrulama ve teslim
- [ ] `dotnet run --project Tests~/Wordys.EconomySim -- --days 60 --seed 1`: orta profil ilk gün ≈220-280; sapma büyükse başarım/görev rakamlarını ayarla ve spec tablosunu güncelle. Sonucu `docs/ekonomi-simulasyonu.md`ye ekle.
- [ ] `python tools/unity_compile_check.py`, `python tools/check_localization.py`: 0 hata.
- [ ] Unity açık değilse PC derlemesinde açık temanın ekran görüntüsü (önce `%USERPROFILE%\AppData\LocalLow\Umutys\Wordys\save.json*` yedeklenir, sonra geri yüklenir).
- [ ] Bağımsız inceleme (tek), `docs/NEREDE-KALDIK.md`, commit. main'e birleştirme Umut ekranı gördükten sonra.
