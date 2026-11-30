# Haftalık Görevler Ekranı Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Ana Sayfa'da A1 haftalık görev kartı + görev penceresi + turların görevlere işlenmesi.

**Architecture:** Ödül alma (altın + sandık) çekirdekte `Core/QuestRewards.cs` (test edilir); oyun akışı `GameManager`
tur sonunda `WeeklyQuests.RecordRound` çağırır; kart `AppUI/WeeklyQuestCard.cs`, pencere `AppUI/Popups/WeeklyQuestsPopup.cs`.

**Tech Stack:** Unity 6000.3, C# (UGUI + TMP, kod ile kurulan UI: `UIKit`), NUnit (`dotnet test Tests~/Wordys.Core.Tests`).

**Spec:** `docs/superpowers/specs/2026-11-30-haftalik-gorevler-ekrani-design.md` (taslak: `2026-11-30-haftalik-gorevler-taslak.html`)

## Global Constraints

- Renk **#E2568F** (`new Color32(0xE2, 0x56, 0x8F, 255)`), her temada aynı (diğer kısayollar gibi sabit renk).
- Her `WeeklyQuests` çağrısına `highestLevel` verilir = tüm dillerdeki `Journey.HighestLevel`'ın en büyüğü (görev durumu dilden bağımsız tek kayıt).
- Zaman her zaman `Services.Now` (yerel saat); çekirdekte `DateTime.Now` yok.
- Altın etiketleri: görev `"quest"`, hafta sandığı `"quest_chest"`. Olaylar: `quest_complete` (`quest`=id, `reward`), `quest_week_done`.
- Ödül yalnızca pencereden alınır; karttaki "AL" etiket, dokununca pencere açılır.
- Arşiv turu hiçbir göreve sayılmaz (`QuestRoundKind.DailyArchive`).
- TR + EN metinler `Localization.cs`'de; Türkçe commit mesajları.

## Review Focus

- Hafta pazartesi 00:00'da değişirken Ana Sayfa açık kalırsa: kart bir sonraki `Refresh`'te yeni görevleri gösterir (OnShow/popup kapanışı) → Task 4 testi `OnShow` sonrası yeni hafta.
- Kısa ekran (16:9, 540×960): kart alt menünün altında kalmamalı, sayfa kaydırılabilmeli → Task 4 ekran turu çekimi.
- Aynı ödülü iki kez alma (hızlı çift dokunuş): ikinci `ClaimQuest` 0 döner, altın bir kez eklenir → Task 1 testi.
- Uygulama kapanıp açılınca ilerleme kaybolmaz (kayıt `MarkDirty`) → Task 2'de `EndRound` öncesi kayıt, Task 1 testi gidiş-dönüş.
- Seviye 101'e hafta içinde çıkan oyuncu: üçlü değişmez (Codex 07 testli); kart yeni görevle sürpriz yapmaz.

---

### Task 1: Çekirdek ödül alma

**Files:**
- Create: `Assets/Scripts/Core/QuestRewards.cs`
- Test: `Tests~/Wordys.Core.Tests/QuestRewardsTests.cs`

**Interfaces:**
- Consumes: `WeeklyQuests.Claim/ClaimWeekChest/EnsureWeek` (Codex 07), `CoinFlow.Earn`, `JourneyProgress.ApplyChest(d, chest, source)`.
- Produces:
  - `static int QuestRewards.HighestLevel(SaveData d)` — tüm `d.Journeys` içinde en büyük `HighestLevel` (yoksa 1).
  - `static int QuestRewards.ClaimQuest(SaveData d, DateTime localNow, string id)` — alır, altını `"quest"` ile ekler, ödülü döner (0 = alınamadı).
  - `static ChestContent QuestRewards.ClaimChest(SaveData d, DateTime localNow)` — sandığı alır, `ApplyChest(d, c, "quest_chest")`, içeriği döner (null = hazır değil).

- [ ] **Step 1: Failing tests** — `ClaimQuestAddsCoinsOnce` (ilerlemeyi hedefe getir, `ClaimQuest` → ödül, `Coins` +ödül; ikinci çağrı 0, altın değişmez),
  `ClaimQuestBeforeTargetGivesNothing`, `ClaimChestGives300CoinsAndOneHint` (üç görev alınınca `ClaimChest` → Coins 300, HintTokens 1 eklendi; ikinci çağrı null),
  `HighestLevelTakesMaxAcrossLanguages` (tr 40, en 120 → 120), `ClaimSurvivesSaveRoundTrip` (`SaveSerializer` gidiş-dönüş sonrası `Claimed` true).
- [ ] **Step 2:** `dotnet test Tests~/Wordys.Core.Tests --filter QuestRewards` → FAIL (tip yok).
- [ ] **Step 3:** `QuestRewards.cs` yaz (UnityEngine yok).
- [ ] **Step 4:** `dotnet test Tests~/Wordys.Core.Tests` → hepsi PASS.
- [ ] **Step 5:** Commit `özellik: haftalık görev ödülleri çekirdekte (altın + hafta sandığı)`.

### Task 2: Turları görevlere işle

**Files:**
- Modify: `Assets/Scripts/GameManager.cs` (`OnWin` ~L301, kayıp ~L440, yeni `RecordQuest(bool won, int guesses)`)

**Interfaces:**
- Consumes: `WeeklyQuests.RecordRound(state, now, kind, won, ctx, highestLevel)`, `QuestRewards.HighestLevel`.
- Produces: tur bitince `Data.Quests` güncel.

- [ ] **Step 1:** `RecordQuest` — tür: `archiveRound != null` → `DailyArchive`; `Mode` Journey/Daily/FreePlay → karşılığı. Bağlam: `Hard = Journey && CurrentLevel.IsHard`,
  `UsedHint = roundHints.Used`, `Guesses = guesses`, `WordLength = wordLength`. `HighestLevel` kazanılan seviye işlendikten **sonra** okunur.
- [ ] **Step 2:** `OnWin` ve kayıp yolunda `EndRound`'dan hemen önce (arşiv dalı dahil, tek noktadan) çağır.
- [ ] **Step 3:** `python tools/unity_compile_check.py` → `0 Error(s)`.
- [ ] **Step 4:** Commit `özellik: biten turlar haftalık görevlere işleniyor`.

### Task 3: Metinler ve simgeler

**Files:**
- Modify: `Assets/Scripts/Localization.cs`, `Assets/Scripts/Visual/Icons.cs` (yeni `Icon.Target`, `Icon.Clock`)

- [ ] **Step 1:** Anahtarlar (TR / EN):
  `quest_win_levels` "{0} seviye geç" / "Clear {0} levels" · `quest_win_hard` "{0} zor seviye geç" / "Clear {0} hard levels" ·
  `quest_daily_solve` "{0} Günün Kelimesi çöz" / "Solve {0} Daily Words" · `quest_no_hint` "İpucusuz {0} seviye geç" / "Clear {0} levels without hints" ·
  `quest_fast_win` "{0} kelimeyi 3 tahminde bul" / "Solve {0} words in 3 guesses" · `quest_free_play` "Serbest Oyun'da {0} kelime bul" / "Find {0} words in Free Play" ·
  `quest_long_word` "6+ harfli {0} kelime bul" / "Find {0} words of 6+ letters" · `quest_streak_days` "{0} gün oyna" / "Play on {0} days" ·
  `weekly_title` "HAFTALIK GÖREVLER" / "WEEKLY QUESTS" · `weekly_popup_title` "Haftalık Görevler" / "Weekly Quests" ·
  `weekly_days_left` "{0} gün kaldı" / "{0} days left" · `weekly_last_day` "Son gün!" / "Last day!" ·
  `weekly_new_in` "Yeni görevler pazartesi · {0} gün {1} sa kaldı" / "New quests on Monday · {0}d {1}h left" ·
  `weekly_chest` "Hafta sandığı" / "Weekly chest" · `weekly_chest_hint` "Üç görevi de al: {0} altın + {1} ipucu" / "Claim all three: {0} coins + {1} hint" ·
  `weekly_chest_line` "Hafta sandığı: üçünü de al" / "Weekly chest: claim all three" · `weekly_chest_ready` "Hafta sandığı hazır!" / "Weekly chest ready!" ·
  `weekly_open_chest` "SANDIĞI AÇ" / "OPEN CHEST" · `weekly_claim` "AL" / "CLAIM" · `weekly_chest_done` "Hafta tamam!" / "Week complete!".
- [ ] **Step 2:** `Target` (iç içe iki halka + nokta) ve `Clock` (halka + iki ibre) simgeleri, mevcut SDF şekil yardımcılarıyla.
- [ ] **Step 3:** `python tools/check_localization.py` → Hatalar (0); derleme kontrolü 0 hata. Commit `özellik: haftalık görev metinleri ve simgeleri`.

### Task 4: Ana Sayfa kartı (A1)

**Files:**
- Create: `Assets/Scripts/AppUI/WeeklyQuestCard.cs`
- Modify: `Assets/Scripts/AppUI/Screens/HomeScreen.cs` (Build: Row2'nin altına kart; Refresh: `card.Refresh()`; Ana Sayfa içeriği kaydırılabilir)

**Interfaces:**
- Produces: `static WeeklyQuestCard WeeklyQuestCard.Create(Transform parent, Action onTap)`, `void Refresh(SaveData d, DateTime localNow)`; `HomeScreen.QuestColor`.

- [ ] **Step 1:** Kart: `FlatCard` + `CornerGlow(QuestColor)` + basılınca küçülme (CardButton gibi). Başlık satırı: `IconBadge(Target)` tintli + `weekly_title` + sağda `Clock` + `weekly_days_left` (TimeLeft < 1 gün → `weekly_last_day`, renk "coin").
  3 görev satırı: metin (`L.Get(def.TextKey, def.Target)`) · `ProgressBar` (pembe; hedefte "coin") · `"{p}/{t}"` ya da "AL" hapı (alınmışsa satır %50 soluk, sayı yerine `Check`).
  Alt satır: `Gift` + `weekly_chest_line` / hazırsa `weekly_chest_ready` (coin rengi) / alındıysa `weekly_chest_done` + 3 çentik (alınan sayısı kadar pembe). Alınabilir varsa sağ üstte sarı nokta.
- [ ] **Step 2:** Refresh başında `WeeklyQuests.EnsureWeek(d.Quests, now, QuestRewards.HighestLevel(d))`; nokta `ClaimableCount > 0`.
- [ ] **Step 3:** Ana Sayfa `Stack`'i dikey `ScrollRect` içine al; içerik viewport'tan kısaysa ortada kalsın (Stack `LayoutElement.minHeight` = viewport yüksekliği), uzunsa kaydırılsın.
- [ ] **Step 4:** Derleme kontrolü 0 hata. Commit `özellik: Ana Sayfa'da haftalık görevler kartı`.

### Task 5: Görev penceresi + hafta sandığı

**Files:**
- Create: `Assets/Scripts/AppUI/Popups/WeeklyQuestsPopup.cs`
- Modify: `HomeScreen.cs` (kart dokunuşu → `Popups.Show<WeeklyQuestsPopup>()`)

**Interfaces:**
- Consumes: `QuestRewards.ClaimQuest/ClaimChest`, `ChestPopup.Setup(content, header, title, color, afterOpen)`, `Effects.CoinFly`.

- [ ] **Step 1:** `Accent` = QuestColor, `Badge` = `Icon.Target`. Başlık `weekly_popup_title`, alt başlık `weekly_new_in` (gün, saat).
  Her görev: `surfaceAlt` satır · simge kutusu (görev başına: win_levels Bolt, win_hard Flame, daily_solve Calendar, no_hint Bulb, fast_win Star, free_play Grid, long_word Document, streak_days Check) ·
  metin + bar · sağda ödül (Coin + sayı) ya da "coin" renkli küçük düğme `"{ödül} AL"`; alınmışsa soluk + Check.
- [ ] **Step 2:** "AL": `ClaimQuest` → `CoinFly(satır → CoinTarget)`, `Sfx` + `Haptics.Success`, `quest_complete` olayı, `MarkDirty`, pencereyi yeniden çiz.
- [ ] **Step 3:** Sandık satırı (kesik kenar yerine pembe ince çerçeve, `weekly_chest`, `weekly_chest_hint` 300/1, 3 çentik). Hazırsa altında "coin" `weekly_open_chest`:
  `ClaimChest` → bu pencereyi kapat → `ChestPopup.Setup(content, L.Get("weekly_chest_done"), L.Get("weekly_chest"), QuestColor, L.Get("weekly_new_in", …))`, `quest_week_done` olayı.
- [ ] **Step 4:** `KAPAT` düğmesi. Derleme kontrolü 0 hata. Commit `özellik: haftalık görevler penceresi ve hafta sandığı`.

### Task 6: Doğrulama

**Files:**
- Modify: `Assets/Scripts/DevTools/ScreenshotTour.cs`, `docs/analitik-olaylar.md`, `docs/NEREDE-KALDIK.md`

- [ ] **Step 1:** Ekran turu: kart (yeni hafta 0 ilerleme; bir görev hazır; hepsi alındı + sandık hazır; son gün) Klasik + Aydınlık + Gece; pencere; sandık açılışı;
  Ana Sayfa 540×960'ta (kaydırma) — tur çözünürlüğü değiştirilemiyorsa ayrı çalıştırma `-screen-height 960`.
- [ ] **Step 2:** `check_analytics.py` 0 hata, olay sözlüğüne `quest_complete`, `quest_week_done`, `quest`/`quest_chest` etiketleri; `check_localization.py` 0 hata; `dotnet test` PASS.
- [ ] **Step 3:** Windows tur derlemesi + tur, `errors.txt` "no errors", görüntüleri incele. Commit `doğrulama: haftalık görevler ekran turu, olay sözlüğü`.
