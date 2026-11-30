# Haftalık görevler · ekran ve oyuna bağlama (Sprint 3, C)

_30 Kasım 2026 · Umut onayı bekliyor · Taslak: `2026-11-30-haftalik-gorevler-taslak.html` (A1 seçildi)_

## Neden

Haftalık geri dönüş sebebi (PROJE-PLANI §1 C). Ölçüm: `quest_complete`, `quest_week_done`.
Kurallar çekirdekte hazır (`Core/WeeklyQuests.cs`, Codex 02); eksik kurallar Codex 07'de (kilitli görev, `RecordRound`,
`ClaimableCount`, `TimeLeft`).

## Yaklaşımlar

| | Ne | Durum |
|---|---|---|
| **A · Ana Sayfa'da tam genişlik kart + pencere** | İlerleme her açılışta görünür | **Seçildi**; kart biçimi **A1 · Detaylı** (Umut, 30 Kas) |
| B · 5. kısayol kartı + pencere | Sade ama ilerleme görünmez, 2×2 bozulur | Elendi |
| C · Alt menüde sekme | 3 görev için fazla yer, 5 sekme kalabalık | Elendi |

A içinde A2 (kompakt halka) de gösterildi; Umut A1'i seçti.

## Tasarım

**Ana Sayfa kartı (A1)** — 2×2 kısayolların altında, tam genişlik, düz kart + köşeden pembe ışıma (`CornerGlow`),
renk **#E2568F** (diğer kısayollar gibi sabit, her temada aynı).
- Başlık: rozet (hedef simgesi) + "HAFTALIK GÖREVLER", sağda saat simgesi + "3 gün kaldı" (son gün: "Son gün!", sarı).
- 3 satır: görev metni · ilerleme çubuğu (pembe; bitince sarı) · "9/15" ya da sarı "AL" etiketi; alınmışsa soluk + ✓.
- Alt satır: hediye simgesi + "Hafta sandığı: üçünü de al" + 3 çentik (alınan görev sayısı kadar dolu);
  üçü alınınca "Hafta sandığı hazır!" ve sarı.
- Alınabilir bir şey varsa sağ üstte sarı nokta.
- Kartın tamamı dokunulabilir → pencere. (Benim kararım: "AL" yalnızca işaret; ödül tek yerden, pencereden alınır.)

**Pencere (`WeeklyQuestsPopup`)** — diğer pencerelerin dili: üstte pembe rozet, başlık, alt başlık
"Yeni görevler pazartesi · 3 gün 5 sa kaldı".
- Her görev bir satır: renkli simge kutusu · metin + çubuk · sağda ödül (altın) ya da "200 AL" düğmesi (sarı çerçeveli satır).
  Alınca altın sayaca uçar (`Effects.CoinFly`), satır soluklaşır, `quest_complete` olayı.
- Altta kesik çizgili hafta sandığı satırı (300 altın + 1 ipucu, 3 çentik). Hazırsa "SANDIĞI AÇ" →
  mevcut `ChestPopup.Setup(content, header, title, pembe, …)` ile açılış animasyonu, `quest_week_done` olayı.
- "KAPAT".

**Oyuna bağlama** (Codex 07 alındıktan sonra)
- `GameManager` tur bitince: `WeeklyQuests.RecordRound(state, Services.Now, tür, kazandı, bağlam, enYüksekSeviye)`.
  Bağlam: zor seviye mi, ipucu kullanıldı mı, tahmin sayısı, kelime uzunluğu. Arşiv turu sayılmaz.
- Ana Sayfa açılınca `EnsureWeek(..., enYüksekSeviye)`; kalan süre `TimeLeft`, nokta `ClaimableCount`.
- Altın: `CoinFlow.Earn(d, ödül, "quest")` ve `"quest_chest"`; ipucu jetonu sandıkla.

**Metinler** — `quest_*` anahtarları TR/EN (görev kartı 02'deki tablo), `weekly_*` başlık/kalan süre/sandık metinleri.

## Kapsam dışı

Görev bildirimi (push), görev yenileme (reklamla değiştir), geçmiş haftalar, görev başarımları.

## Bitti tanımı

Ekran turunda: kart (yeni hafta, bir görev hazır, hepsi alındı + sandık hazır, son gün), pencere, sandık açılışı —
Klasik + Aydınlık + Gece. Firebase olayları + `check_analytics.py` 0 hata, `check_localization.py` 0 hata, `dotnet test` geçer.
