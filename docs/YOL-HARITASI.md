# Wordys · İnceleme ve yol haritası

_29 Kasım 2026 · kod, ayarlar ve derlemeler incelenerek hazırlandı._

## Kısa durum

Oyunun **iskeleti sağlam**: tek yol ilerleme (bölümler, sandıklar, zor seviyeler), Günün Kelimesi, serbest oyun, 21 başarım,
11 tema, günlük ödül takvimi, bildirimler, ödüllü/geçiş/banner reklam, satın almalar (reklam kaldır, temalar, altın paketleri),
kayıt yedeği, TR+EN, 190 otomatik test. Telefona inen boyut ~36 MB.

**Eksik olanlar üç başlıkta:** (1) tasarım hâlâ "oturmamış", (2) yayından önce ölçüm ve gerçek cihaz testi yok,
(3) oyuncuyu uzun süre tutacak ve geliri artıracak "ikinci katman" özellikler zayıf.

---

## 1 · Yayına engel olanlar (kapalı testten önce)

| # | Eksik | Neden önemli | Kim |
|---|---|---|---|
| 1.1 | **Tasarım kararı** | Düğme/kart/kutucuk/zemin parçaları seçilmeli (Parça seçimi görseli). Karar gelmeden ekran işi yapılmamalı. | Sen seç → ben uygularım |
| 1.2 | **Gerçek cihaz testi** | Oyun hiç telefonda baştan sona oynanmadı. Bildirim, titreşim, reklam, puan isteme, çentikli ekran, düşük RAM'li telefon denenmedi. | Sen (test APK) + ben (düzeltme) |
| 1.3 | **Analitik yok** | Analitik şu an yalnızca test derlemesinde konsola yazıyor; yayında **hiç veri yok**. Hangi seviyede oyuncu bırakıyor, ipucu/altın dengesi doğru mu, reklam kaç kez izleniyor — bilemeyiz. | Firebase projesi (sen) → Analytics bağlarım (ben) |
| 1.4 | **AdMob GDPR mesajı** | Avrupa'da reklam gösterebilmek için zorunlu. Gizlilik adresi hazır. | Sen (AdMob) |
| 1.5 | **Play Console + ürünler** | Uygulama, satın alma ürünleri (remove_ads, theme_neon, theme_cini, coins_1000/3000/8000), içerik derecelendirme, veri güvenliği formu. | Sen (adımlar `release-checklist.md`'de) |
| 1.6 | **Mağaza görselleri** | 4+ ekran görüntüsü. Tasarım bitince. | Ben |
| 1.7 | **app-ads.txt** | Reklam gelirinin bir kısmı bu dosya olmadan kesilir. Kök adreste olmalı (`umutys61.github.io` deposu). | Birlikte |

## 2 · Oyunu üst seviyeye taşıyacaklar

### 2a · Oynanış ve içerik
| Öncelik | Özellik | Not |
|---|---|---|
| ★★★ | **Kelime anlamları** | Tur sonunda "KALEM: yazı yazmaya yarayan araç". Codex başladı ama yalnızca ~130 kelime var ve metinler yapay zekâ ile yazılmış — 2.000 cevap kelimesinin hepsi için **doğrulanmış, lisansı uygun** kaynak lazım (TDK verisi izinsiz kullanılamaz; açık lisanslı sözlük araştırılacak). |
| ★★★ | **Geçmiş Günün Kelimesi arşivi** | Codex başladı. Kaçırılan günleri oynamak (reklam/altınla) hem tutundurur hem gelir getirir. |
| ★★☆ | **Haftalık görevler** | "Bu hafta 3 zor seviye geç", "5 günlük kelime çöz" → altın/sandık. Başarımlardan farklı olarak her hafta yenilenir. |
| ★★☆ | **Seri koruma (freeze)** | Günün Kelimesi'ni 1 gün kaçırınca seri bitmesin: reklam veya altınla koru. Sektörde en çok tutundurma sağlayan özelliklerden. |
| ★★☆ | **Etkinlik temaları** | F · Jöle ve G · Çıkartma tasarımları + mevsimlik (kış, bayram) temalar; sınırlı süre satış. |
| ★☆☆ | **Kelime koleksiyonu** | Bulunan kelimelerin anlamlarıyla birlikte saklandığı "sözlüğüm" ekranı. |
| ★☆☆ | **Liderlik / arkadaşla yarış** | Google Play Games gerektirir; 1.1+. |

### 2b · Gelir
| Öncelik | Özellik | Not |
|---|---|---|
| ★★★ | **Başlangıç paketi** | İlk 3 gün tek seferlik "Reklamsız + 1000 altın + tema" indirimli paket. Satın alan oranını en çok artıran şey. |
| ★★☆ | **Sandıkta 2× ödül (reklam)** | Bölüm sandığı açılınca "reklam izle, ödülü ikiye katla". |
| ★★☆ | **Ekonomi ayarı** | İpucu 50 / Ele 30 / Ekstra tahmin 80, galibiyet 10+5/satır. Analitik gelmeden kör ayar; 1.3 sonrası veriyle ayarlanmalı. |
| ★☆☆ | **Uzaktan ayar (Remote Config)** | Fiyat/ödül değerlerini güncelleme yayınlamadan değiştirmek (Firebase ile gelir). |

### 2c · His ve kalite
| Öncelik | Özellik | Not |
|---|---|---|
| ★★★ | **Tasarım sistemi** | Seçilen parçalarla: 3 düğme tipi, 1 kart stili, sabit aralıklar, tüm ekran ve pencerelerde aynı. |
| ★★☆ | **Ekran geçiş animasyonları** | Ekranlar şu an anında değişiyor; kısa kayma/solma "akıcı" hissin büyük kısmı. |
| ★★☆ | **Müzik** | Kodla üretilen müzik yerine kısa, telifsiz (CC0) bir döngü. |
| ★★☆ | **İlk açılış deneyimi** | Dil seçimi → kısa etkileşimli öğretici (ilk tahmini birlikte yapma) → ilk seviye. Şu an sadece "Nasıl oynanır" penceresi var. |
| ★☆☆ | **Tablet düzeni** | Telefon dikey için tasarlandı; tablette ortalanmış dar sütun yeterli. |

## 3 · Teknik ve kalite

| # | Konu | Durum / öneri |
|---|---|---|
| 3.1 | **Çökme raporu** | Play Console Android vitals + sembol dosyaları hazır. Firebase gelince Crashlytics de eklenebilir. |
| 3.2 | **Testler** | 190 çekirdek testi var. Oynanış akışı için **cihazsız uçtan uca test** yok (ekran görüntüsü turu kısmen karşılıyor). |
| 3.3 | **Paralel çalışma** | Codex ile aynı dosyalarda çakışma oluyor. Öneri: bir işi bir ajan yapsın; Codex işi bitince haber ver, ben gözden geçirip commit'leyeyim. |
| 3.4 | **Kod budama** | Medium seviyede; satın almalar cihazda doğrulanınca High denenebilir (−2–3 MB). |
| 3.5 | **Eski sahne arayüzü** | GameScene'de gizli eski menü/panel nesneleri duruyor; tasarım işinde temizlenmeli. |

## 4 · Codex'in commit'lenmemiş işleri (29 Kas, 13:58 itibarıyla)

- Ödüllü ipucu günlük sınırı ("Hak doldu") · bildirim izni satırları → **iyi, alınmalı**.
- Kelime anlamları (~130 kelime, yapay zekâ metni) → **altyapı alınabilir, içerik doğrulanmalı**.
- Geçmiş Günün Kelimesi arşivi penceresi → **incelenecek**.
- Ana Sayfa yeniden tasarımı → **tasarım kararı gelince ya alınır ya bırakılır**.
- Serbest oyunda 5 harf baştan açık (LevelRules) → **senin kararın**: eskiden 5 harf ilerleyince açılıyordu.

## 5 · Önerilen sıra

1. **Codex işlerini gözden geçir + commit** (yukarıdaki liste, senin 2 kararınla).
2. **Tasarım kararı** (Parça seçimi) → tasarım sistemi → tüm ekranlar + geçiş animasyonları.
3. **Firebase Analytics** (+ Crashlytics) — senin Firebase projesini açmanla.
4. **Gerçek cihaz testi turu** → bulunan hataların düzeltilmesi.
5. **Seri koruma + başlangıç paketi + sandıkta 2×** (tutundurma + gelir, hızlı kazançlar).
6. **Kelime anlamları kaynağı** araştırması → tüm cevaplara anlam.
7. **Play Console / AdMob / mağaza görselleri** → kapalı test (12 kişi × 14 gün).
8. Kapalı test sırasında: haftalık görevler, etkinlik temaları, arşiv, ekonomi ayarı (veriyle).

## 6 · Senden gerekenler

- [ ] Parça seçimi: Düğme ?, Kart ?, Kutucuk ?, Zemin ?
- [ ] Serbest oyunda 5 harf baştan açık mı olsun?
- [ ] Firebase projesi + `google-services.json`
- [ ] AdMob GDPR mesajını yayınla
- [ ] Test APK'sıyla oyna, gördüklerini yaz
- [ ] Play Console adımları (`docs/release-checklist.md`)
