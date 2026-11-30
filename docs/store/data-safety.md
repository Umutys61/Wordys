# Play Console — Veri güvenliği formu yanıtları

Formdaki veriler iki SDK'dan gelir: **Google AdMob** (reklam; Google'ın AdMob için önerdiği beyan) ve **Google Analytics for Firebase** (adsız oyun olayları, amaç: Analiz). Firebase'e giden veri Google'a hizmet sağlayıcı olarak gider; "paylaşım" sayılmaz, yalnızca "toplanır". Unity IAP yalnızca Google Play Faturalandırma ile konuşur; Unity Gaming Services başlatılmadığı için Unity'ye satın alma verisi gönderilmez.

> Form yayından önce bir kez daha Google'ın güncel AdMob rehberiyle karşılaştırılmalı:
> https://developers.google.com/admob/android/privacy/play-data-disclosure

## Genel sorular
| Soru | Yanıt |
|---|---|
| Uygulama kullanıcı verisi topluyor veya paylaşıyor mu? | **Evet** (AdMob SDK) |
| Tüm veriler aktarım sırasında şifreleniyor mu? | **Evet** (SDK'lar HTTPS kullanır) |
| Kullanıcılar verilerinin silinmesini isteyebilir mi? | Hesap yok; cihazdaki veri uygulama kaldırılınca silinir. Reklam kimliği Android ayarlarından sıfırlanır/silinir. "Hesap oluşturulmuyor" seçilir. |

## Veri türleri (hepsi: Toplanır **ve** Paylaşılır, isteğe bağlı değil, işlenme geçici değil)
| Veri türü | Amaç |
|---|---|
| Konum › Yaklaşık konum (IP'den) | Reklam veya pazarlama, Dolandırıcılığı önleme/güvenlik |
| Uygulama etkinliği › Uygulama etkileşimleri | Reklam veya pazarlama, Analiz |
| Uygulama bilgileri ve performans › Kilitlenme günlükleri, Tanılama | Analiz, Dolandırıcılığı önleme |
| Cihaz veya diğer kimlikler (reklam kimliği, Firebase uygulama örneği kimliği) | Reklam veya pazarlama, Dolandırıcılığı önleme, Analiz |
| Finansal bilgiler › İşlem geçmişi (purchase history) (yalnızca Toplanır; Firebase uygulama içi satın alma olayını otomatik kaydeder) | Analiz |

## Toplanmayanlar
Kişisel bilgiler (ad, e-posta…), ödeme bilgileri (kart vb.; ödemeyi Google Play işler), sağlık, mesajlar, fotoğraf/video, ses, dosyalar, takvim, kişiler, web geçmişi: **toplanmaz**.

## Diğer Play Console formları
- **Hedef kitle:** 13+ (13-15, 16-17, 18+). Çocuklara yönelik değil — "Ailelere Yönelik" programına katılma.
- **Reklam içeriyor mu:** Evet.
- **İçerik derecelendirmesi (IARC):** Oyun; şiddet/cinsellik/kumar/uyuşturucu yok; kullanıcılar arası iletişim yok; konum paylaşımı yok; dijital satın alma **var**. Beklenen sonuç: PEGI 3 / ESRB Everyone.
- **Haber uygulaması:** Hayır. **Devlet uygulaması:** Hayır. **Finansal özellikler:** Yok. **Sağlık:** Yok.
