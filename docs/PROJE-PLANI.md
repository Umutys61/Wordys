# Wordys · Proje planı (1.0'a giden yol)

_Hazırlanma: 30 Kasım 2026 · Proje lideri: Claude (Claude Code) · Sahibi: Umut_

Bu dosya kim neyi, hangi sırayla, hangi kurallarla yapıyor sorusunun tek cevabıdır. Her iş bitince güncellenir.
Günlük durum için `docs/NEREDE-KALDIK.md`, ayrıntılı tasarım kararları için `docs/superpowers/specs/` okunur.

## 1 · Hedef

**1.0 = "seviye atlamış" Wordys** ile kapalı teste (12 kişi × 14 gün), ardından Play Store'a çıkmak.
Kapalı test, aşağıdaki dört özellik bittikten sonra başlar (Umut'un kararı, 29 Kas).

| Özellik | Neden | Ölçtüğümüz şey (Firebase) |
|---|---|---|
| **A. İlk açılış deneyimi** | Oyuncu ilk 2 dakikada kalır ya da gider. | `tutorial_step`, `tutorial_done` · hedef: %80 tamamlar |
| **B. Seri koruma + sandıkta 2× + başlangıç paketi** | Geri gelme sebebi + gelir. | `streak_freeze_used`, `chest_double`, `starter_offer_view` / `_buy` |
| **C. Haftalık görevler** | Her hafta yeni hedef → haftalık geri dönüş. | `quest_complete`, `quest_week_done` |
| **D. Kelime anlamları + Sözlüğüm** | Türkçe kelime oyunları arasında farkımız: "her gün bir kelime öğren". | `meaning_shown`, `dictionary_open` |

Yayın sonrası hedefler (ilk 2 hafta, Firebase'den): 1. gün geri dönüş ≥ %35 · 7. gün ≥ %12 · çökme olmayan kullanıcı ≥ %99,5 ·
oyuncu başına günde ≥ 1,5 ödüllü reklam.

## 2 · Ekip ve kurallar

| Kim | Rolü |
|---|---|
| **Umut** | Ürün sahibi: karar verir, telefonda dener, mağaza ve hesap işlerini yapar. |
| **Claude (Claude Code)** | Proje lideri ve **tek birleştirici**: ekranlar, oyun akışı, ortak dosyalar, gözden geçirme, ana dala alma, derleme. |
| **Codex** | Kendi dalında, dosyaları belli tek bir görev (aşağıdaki görev kartları). |
| **ChatGPT / Gemini** | Kod dışı içerik: mağaza metinleri, davet mesajları, kontrol listeleri. |

**Çakışmayı önleyen kurallar (herkes için):**
1. `main` dalına yalnızca Claude commit eder. Diğer yapay zekâlar kendi dalında çalışır (`codex/<görev-adı>`).
2. Her görev kartı **dokunulabilecek dosyaları** listeler; listede olmayan dosyaya dokunulmaz. Gerekirse not düşülür, Claude yapar.
3. Bu projede **Unity açılmaz / batchmode çalıştırılmaz** (Claude'un derlemeleriyle çakışıyor; 29 Kas'ta takılı kalan süreç bu yüzdendi).
   Doğrulama: `dotnet test Tests~/Wordys.Core.Tests` (çekirdek mantık) ve görev kartındaki betikler.
4. Commit mesajları **Türkçe**. Biten görev için Umut'a "bitti" denir; Claude gözden geçirip alır.
5. Gizli dosyalar depoya girmez: `google-services.json`, keystore, `Packages/firebase/*.tgz`.
6. **Ana proje klasöründe (`Desktop/Unity Projeleri/Wordys`) dal değiştirilmez**: orası Claude'un `main` klasörüdür, Unity
   derlemesi ve ekran turu orada çalışır. Her görev ayrı bir worktree'de yapılır:
   `git worktree add ../Wordys-codex-<görev> -b codex/<görev> main` (ya da `%TEMP%` altında).

## 3 · Takvim

| Sprint | Tarih | Claude | Codex | Sohbet YZ | Umut |
|---|---|---|---|---|---|
| **1** | 30 Kas – 3 Ara | B: seri koruma, sandıkta 2×, başlangıç paketi · yeni test APK | Görev 01: Vikisözlük anlam verisi | Görev S1: mağaza metinleri + test davet mesajı | Test APK'sını oyna · Play Console uygulaması + ürünler · AdMob GDPR mesajı · 12 test kişisini topla |
| **2** | 4 – 8 Ara | ✅ A: ilk açılış deneyimi · ✅ D: anlamları oyuna bağla + Sözlüğüm ekranı · ✅ Görev 01'i al | Görev 02: haftalık görevler çekirdeği | — | Telefonda dene, geri bildirim |
| **3** | 9 – 11 Ara | ✅ C: haftalık görevler ekranı · cihaz hataları · mağaza ekran görüntüleri · yayın AAB'si | ✅ 07 → 08 → 09 → 10 · sırada 11 görev ekonomisi → 12 İngilizce anlamlar → 13 yayın derlemesi | Görev S2: ekran görüntüsü yazıları | Play Console'a yükle, kapalı testi başlat |
| Test | ~12 – 26 Ara | Test geri bildirimleri, Firebase verisiyle ekonomi ayarı | gerekirse yeni kart | — | Testçileri hatırlat |
| Yayın | ~27 Ara | Üretim sürümü | | | Yayına al |

## 4 · Özellik tanımları (öneri — Umut değiştirebilir)

**A · İlk açılış:** telefon diline göre TR/EN önerilir, değiştirilebilir → ilk seviyede ekranda ok ve kısa yazılarla ilk tahmini birlikte yapma
(renklerin anlamı yaşanarak öğrenilir) → 1. seviye bitince "+50 altın, hoş geldin" → 3. seviyeden sonra bildirim izni (zaten var).
"Nasıl oynanır" penceresi yerinde kalır.

**B1 · Seri Kalkanı:** Günün Kelimesi'ni bir gün kaçırınca seri bitmez, bir kalkan harcanır. En fazla 2 kalkan biriktirilir.
Kalkan: günde bir kez ödüllü reklamla ya da 300 altınla. Kalkan harcandığında Ana Sayfa'da "Serin korundu" bildirimi.
**B2 · Sandıkta 2×:** bölüm sandığı açılınca bir kez "Reklam izle, ödülü ikiye katla".
**B3 · Başlangıç paketi** (`starter_pack`, tek seferlik, ≈ 2,99 USD): Reklamsız + 2000 altın + Yıldızlı Gece teması.
İlk açılıştan sonraki 72 saat görünür, Mağaza'da en üstte ve 5. seviye sonunda bir kez pencere olarak.

**C · Haftalık görevler:** her pazartesi 00:00'da (telefon saati) havuzdan 3 görev; her biri altın, üçü bitince küçük sandık.
Örnek: "3 zor seviye geç", "5 Günün Kelimesi çöz", "İpucusuz 10 seviye", "Serbest Oyun'da 6 harfli kelime bul".

**D · Anlamlar + Sözlüğüm:** kaynak Vikisözlük (TR) ve WordNet (EN), açık lisans, Emekçiler ekranında kaynak gösterilir.
Tur sonunda anlam gösterilir (zaten var, veri değişecek). Sözlüğüm: bulunan kelimeler, anlamlarıyla, arama ve dil filtresiyle.

## 5 · "Bitti" tanımı (her özellik için)

- Çekirdek mantık `Assets/Scripts/Core` altında, `dotnet test` ile test edildi.
- Ekran turunda (`DevTools/ScreenshotTour.cs`) görüldü, Klasik + bir açık + bir koyu temada bakıldı.
- Firebase olayları eklendi (yukarıdaki tablo), kişisel veri yok.
- TR + EN metinler `Localization.cs`'de.
- `docs/NEREDE-KALDIK.md` güncellendi, Türkçe commit.

## 6 · Açık kararlar (Umut)

- [x] Başlangıç paketi: Reklamsız + 2000 altın + Yıldızlı Gece, ≈ 2,99 USD, ilk 72 saat (Umut onayladı, 30 Kas). TR fiyat önerileri `release-checklist.md`de.
- [x] Seri Kalkanı: günde 1 reklam ya da 300 altın, en fazla 2 (Umut onayladı, 30 Kas).
- [x] Sözlüğüm: İstatistik ekranında 4. sekme (Umut bana bıraktı, 30 Kas).
- [ ] Hafta sandığında da "reklam izle: 2×" kalsın mı? (şu an var, diğer sandıklar gibi; 600 altın + 2 ipucuna çıkıyor)
- [ ] Altın temaları ucuz mu? (reklamsız hafif oyuncu ilk temayı 4. gün alıyor) → Codex 11'in üç seçeneğiyle karar.
- [ ] Hedef Android API'yi 36'ya sabitleyelim mi? (şu an "kurulu en yüksek", bu makinede 36; öneri: sabitle)

## 6b · Kalan işler (30 Kas itibarıyla, sırayla)

| # | İş | Kim | Bekleyen |
|---|---|---|---|
| 1 | Test APK'sını (30 Kas 11:20) telefonda dene: ilk açılış, haftalık görevler, Sözlüğüm, kelime bildirme, kısa ekran | Umut | — |
| 2 | Telefondan gelen hataları düzelt (tek seferde, sonra tek APK) | Claude | 1 |
| 3 | Açık kararlar (§6) | Umut | 11 için Codex raporu |
| 4 | Görev 11 → 12 → 13 | Codex | — |
| 5 | S1 mağaza metinleri (yapılmadıysa) ve S2 ekran görüntüsü yazıları | Sohbet YZ → Claude | — |
| 6 | Mağaza ekran görüntüleri (8 adet, TR + EN, ekran turundan) | Claude | 2, 5 |
| 7 | Play Console: uygulama, ürünler (`coins_*`, `remove_ads`, `starter_pack`), veri güvenliği, AdMob GDPR mesajı | Umut | — |
| 7b | Play Games: proje + 4 skor tablosu + kaynak XML (`docs/play-games-kurulum.md`) → Claude eklentiyi ekler ve açar | Umut → Claude | 7 |
| 8 | Yayın AAB'si (`build_android.ps1`, denetimli) → dahili test → kapalı test (12 kişi × 14 gün) | Claude → Umut | 2, 6, 7, 13 |

## 7 · Görev kartları

| Kart | Kime | Durum |
|---|---|---|
| [`gorevler/codex-01-vikisozluk.md`](gorevler/codex-01-vikisozluk.md) | Codex | ✅ Alındı (30 Kas) |
| [`gorevler/codex-02-haftalik-gorevler.md`](gorevler/codex-02-haftalik-gorevler.md) | Codex | ✅ Alındı (30 Kas) |
| [`gorevler/codex-03-metin-denetimi.md`](gorevler/codex-03-metin-denetimi.md) | Codex | ✅ Alındı (30 Kas) |
| [`gorevler/codex-04-analitik-sozlugu.md`](gorevler/codex-04-analitik-sozlugu.md) | Codex | ✅ Alındı (30 Kas) |
| [`gorevler/codex-05-anlam-kapsami.md`](gorevler/codex-05-anlam-kapsami.md) | Codex | ✅ Alındı (30 Kas) |
| [`gorevler/codex-06-ekonomi-simulasyonu.md`](gorevler/codex-06-ekonomi-simulasyonu.md) | Codex | ✅ Alındı (30 Kas) |
| [`gorevler/codex-07-gorev-kurallari.md`](gorevler/codex-07-gorev-kurallari.md) | Codex | ✅ Alındı (30 Kas) |
| [`gorevler/codex-08-kayit-uyumlulugu.md`](gorevler/codex-08-kayit-uyumlulugu.md) | Codex | ✅ Alındı (30 Kas) |
| [`gorevler/codex-09-yayin-denetimi.md`](gorevler/codex-09-yayin-denetimi.md) | Codex | ✅ Alındı (30 Kas) |
| [`gorevler/codex-10-anlam-bosluklari.md`](gorevler/codex-10-anlam-bosluklari.md) | Codex | ✅ Alındı (30 Kas) |
| [`gorevler/codex-11-gorev-ekonomisi.md`](gorevler/codex-11-gorev-ekonomisi.md) | Codex | ✅ Alındı (30 Kas) — öneri A |
| [`gorevler/codex-12-ingilizce-anlamlar.md`](gorevler/codex-12-ingilizce-anlamlar.md) | Codex | ❌ Alınmadı (genel sıralama anlamları bozdu) → 12b |
| [`gorevler/codex-12b-ingilizce-anlamlar-duzeltme.md`](gorevler/codex-12b-ingilizce-anlamlar-duzeltme.md) | Codex | ✅ Alındı (30 Kas) |
| [`gorevler/codex-13-yayin-derlemesi.md`](gorevler/codex-13-yayin-derlemesi.md) | Codex | ✅ Alındı (30 Kas) |
| [`gorevler/codex-16-kalp-temasi.md`](gorevler/codex-16-kalp-temasi.md) | Codex | ✅ Alındı (1 Ara) |
| Tema denemesi + tema iyileştirme (`codex/tema-iyilestirme`) · Kelime Zinciri (`codex/kelime-zinciri`) | Codex | 🔶 `entegrasyon/tema-zincir`'de, test edildi, main'e alınmadı |
| [`gorevler/codex-17-kelime-zinciri-2.md`](gorevler/codex-17-kelime-zinciri-2.md) | Codex | Hazır (1 Ara) |
| [`gorevler/codex-18-zincir-modlari-odul.md`](gorevler/codex-18-zincir-modlari-odul.md) | Codex | 17'den sonra |
| [`gorevler/sohbet-02-ekran-goruntusu-yazilari.md`](gorevler/sohbet-02-ekran-goruntusu-yazilari.md) | ChatGPT / Gemini | Hazır |
| [`gorevler/sohbet-01-magaza-metinleri.md`](gorevler/sohbet-01-magaza-metinleri.md) | ChatGPT / Gemini | Hazır |

## 8 · 1.1 planı (yayından sonra)

| # | İş | Kim | Not |
|---|---|---|---|
| 1 | **Bulut kaydı (Play Games Kayıtlı Oyunlar)** — ilerleme (`save.json`) Google hesabına yedeklenir; yeniden kurulumda ve yeni telefonda geri gelir, iki telefon arasında eşleşir | Claude | Umut kararı 30 Kas. Play Games kurulumunun (6b #7b) üstüne gelir. Giriş otomatik ve zorunlu değil → Play "Oturum açma bilgileri" cevabı "Hayır" kalır. Çakışmada (iki cihaz) daha ileri seviyedeki kayıt kazanır, kullanıcıya sorulur. Play Console › Play Games Hizmetleri › Yapılandırma'da "Kayıtlı Oyunlar" açılmalı. |

1.0'da durum: hesap yok; satın alımlar Google Play'den otomatik geri gelir, ilerleme Android otomatik yedeklemesiyle (Google Drive, günde ~1 kez) çoğu zaman geri gelir ama garanti değil.
