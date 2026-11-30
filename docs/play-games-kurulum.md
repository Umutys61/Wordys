# Sıralama (Google Play Games) kurulumu

Kod hazır ama kapalı (`WORDYS_PGS` tanımı yok, eklenti projede değil). Play Games eklentisi, Play Console'da oyun kimliği
(APP_ID) olmadan eklenirse uygulama açılışta çökebilir; bu yüzden aşağıdaki adımlar bitmeden açılmaz.

## Oyunda ne var
- İki tablo, her dil için ayrı (toplam 4):
  - **En yüksek seviye**: Yolculuk'ta ulaşılan en yüksek seviye.
  - **Bu hafta atlanan seviye**: bu hafta kazanılan Yolculuk seviyesi sayısı. Play Games'in haftalık sıfırlamasıyla
    (pazar 00:00, Pasifik saati) aynı anda sıfırlanır; tabloda "Haftalık" görünümüne bakılır.
- İstatistik > Yolculuk sekmesinde **Sıralama** düğmesi; Play Games'in kendi tablo ekranını açar.
- Skorlar kayıtta tutulur; oyuncu sonradan giriş yapsa da birikmiş skorlar gönderilir.
- Hiç oynanmamış dil tabloya gönderilmez. Olay: `leaderboard_open`.

## Umut'un yapacakları (Play Console)
1. Play Console > Wordys > **Play Games Hizmetleri > Kurulum ve yönetim > Yapılandırma** → "Hayır, oyunum Google API'lerini
   kullanmıyor" → yeni Play Games projesi oluştur.
2. **Kimlik bilgileri** → Android kimlik bilgisi ekle: paket `com.umutys.wordys`, SHA-1 olarak **Uygulama bütünlüğü** sayfasındaki
   *uygulama imzalama anahtarı* SHA-1'i. Telefona elle kurulan APK'lar da çalışsın diye ikinci bir kimlik bilgisi ekle:
   *yükleme anahtarı* SHA-1'i (aynı sayfada). Not: `.dev` paketli test APK'sında Play Games çalışmaz.
3. **Skor tabloları** → 4 tablo oluştur (Puan biçimi: Sayısal, Sıralama: Büyük daha iyi):
   | Ad | Alt sınır | Üst sınır |
   |---|---|---|
   | En yüksek seviye (Türkçe) | 2 | 100000 |
   | Bu hafta atlanan seviye (Türkçe) | 1 | 3000 |
   | Highest level (English) | 2 | 100000 |
   | Levels this week (English) | 1 | 3000 |
   Üst sınırlar bariz hileli skorları Play'in kendisinin atmasını sağlar.
4. **Test kullanıcıları** sekmesine kendi Google hesabını ve kapalı test kişilerini ekle (yayınlanmadan önce yalnızca onlar girebilir).
5. Skor tabloları sayfasındaki **Kaynakları al (Get resources)** → Android XML'ini kopyalayıp Claude'a gönder.

## Claude'un yapacakları (XML gelince)
- Eklentiyi (v2.3.0) EDM klasörü olmadan ekle (AdMob'un EDM'iyle çakışmasın), XML'i kurulum penceresine gir,
  `LeaderboardSync`'teki 4 kimliği doldur, Android için `WORDYS_PGS` tanımını aç.
- Gizlilik politikasına Play Games bölümü, `release-checklist.md`ye veri güvenliği notu.
- Cihazda dene: otomatik giriş, Sıralama düğmesi, skor gönderimi, internetsiz açılış.
