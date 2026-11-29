# Nerede kaldık?

Bu dosya her oturumda güncellenir. Yeni bir oturuma başlarken önce bunu oku.
Ayrıntılı kararlar: `docs/superpowers/specs/2026-11-27-wordys-v1-design.md`, yayın adımları: `docs/release-checklist.md`.

_Son güncelleme: 2026-11-29_

## Bitenler (commit'li)
- Oyun çekirdeği, tek yol ilerleme, bölümler + sandıklar, Günün Kelimesi, giriş takvimi.
- TR + EN kelime listeleri gözden geçirildi; 21 başarım; temalar: Klasik (siyah, zümrüt ışıklı kenar), Aydınlık, Defter, Harf, Orman, Okyanus, Yıldızlı Gece, Gün Batımı, Uzay, Neon, Çini.
- Altın paketleri (coins_1000/3000/8000).
- Uygulama ikonu + mağaza tanıtım görseli (şerit monogram, `df97512`).
- Her temaya kendi düğme stili (`8fae8fe`). Not: bu commit'e Codex'in başka işleri de karıştı
  (Entitlements, satın alma teslimi, SaveData, GameManager, PurchaseTests). Testler geçiyor.
- `codex-yarim` dalı: Codex'in ilk yarım işi ve onaylanmamış ikon denemesi kenarda duruyor (ana dala alınmadı).

- Codex'in 29 Kas gecesi yaptığı düzeltmeler gözden geçirilip commit'lendi: kayıt yedeği/kurtarma,
  satın almada "onay bekliyor", Günün Kelimesi sabit takvimi (1 Aralık 2026'dan başlar, cevap kayda yazılır),
  renk körü işaretleri (✓ / ⇄ / ✕), uyarlanabilir banner, yolculukta 7. tahmin satırı istatistikte ayrı.
  Benim düzeltmem: bozuk kayıt + yedek yok → oyun artık sonsuza kadar kaydetmemezlik yapmıyor, baştan başlıyor
  (bozuk dosya `save.json.corrupt` olarak saklanır).
- Codex bir test APK'sı derledi: `Builds/Wordys-Android-Test.apk` (paket `com.umutys.wordys.dev`, telefona
  gerçek sürümün yanına kurulabilir). Derleme betiği depoya girmedi, proje ayarları gerçek pakete geri alındı.

- Paylaşım mesajı dolu hâle geldi (başlık, 🏆 skor, 🔥 seri, kareler, Play bağlantısı) ve kare hızı ayarı eklendi
  (Android varsayılan 30 FPS'ti → artık 60; Ayarlar'da 30 / 60 / ekranın en yüksek Hz'i) — `fead45c`.

- Ayarlar ekranı taslak C (profil başlıklı) ile yenilendi, Türkçe klavye tam Q düzeni (Q W X soluk) — `ff941df`.

## Şu an
- Codex paralel çalışıyor (29 Kas 11:45'ten beri): serbest oyunda yarım turu sürdürme, popup'lar
  (Chest/ExtraGuess/FreePlay/Result), GameManager, SaveData.FreePlayState. Bunlar commit'lenmedi —
  Codex bitince gözden geçirilip commit'lenecek. Aynı dosyalara dokunmadan önce Codex'in bitmesini bekle.
- Yeni tasarım dili uygulandı (kullanıcı bar stili A'yı seçti; her tema kendi renkleriyle):
  bar "A · Kanal" + RoundFit, kategorili Başarımlar (Hepsini Al, kademe etiketleri), renkli Ana Sayfa kartları,
  sekmeli İstatistik, renkli Mağaza kartları — `d345733`, `3cda6a4`. Aynı kelime iki kez tahmin edilemiyor.
- Henüz yeni dile geçmeyenler: popup'lar (Sonuç, Sandık, Günlük Ödül, Ekstra Tahmin, Serbest Oyun) —
  Codex bu dosyalarda çalıştığı için bekletiliyor. Temalar ekranı zaten tema renkleriyle zengin, dokunulmadı.

- Gerçek AdMob kimlikleri bağlandı (`a30718c`); editör/geliştirme derlemeleri otomatik test reklamı gösterir.
  Kullanıcıda kalan: AdMob GDPR rıza mesajı, kendi telefonunu test cihazı yapmak, app-ads.txt.

## Sıradaki işler (kullanıcıyla anlaşılan sıra)
A. Codex'in yarım işi (Serbest Oyun'da yarım turu sürdürme) gözden geçir + commit.
B. Popup'ları yeni tasarıma çevir (Sonuç, Sandık, Günlük Ödül, Ekstra Tahmin, Serbest Oyun).
C. Günlük yerel bildirim ("Bugünün kelimesi hazır", seri hatırlatma).
D. Uygulama içi puan isteme (Google In-App Review).
E. Ses/dokunma cilası. Bulut kayıt 1.1'e. APK/AAB en son.

1. `Builds/Wordys-Android-Test.apk`'yı telefona kurup oyna (oyun hiç cihazda denenmedi).
2. Denemede çıkan sorunları düzelt.
3. Yeni AAB derle (`tools/build_android.ps1`), Play Console dahili test.
4. Kullanıcının yapacakları: `docs/release-checklist.md` (Play Console, AdMob gerçek kimlikleri, GitHub Pages, 12 test kullanıcısı, `%USERPROFILE%\.wordys` yedeği).
5. 1.0 sonrası: başka diller (ES/FR/DE/PT) için dil paketi altyapısı.
