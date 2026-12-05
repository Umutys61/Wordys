# Gizlilik politikası ve KVKK: eksikler ve çözüm planı

Hazırlanma: 5 Aralık 2026 · Kapsam: `docs/privacy/index.html` (yayında: https://umutys61.github.io/Wordys/privacy/), uygulamadaki rıza akışı.
**Bu belge hukuki görüş değildir.** Aşağıda yalnızca resmî kaynakların söylediği aktarıldı. "Hukukçuya sor" yazan maddelerde karar, bir avukat ya da KVKK danışmanının görüşünden sonra verilmeli. Gizlilik metninde henüz hiçbir şey değiştirilmedi.

## Bulgular

| # | Konu | Şu anki durum | Resmî kaynak ne diyor | Açık soru |
|---|---|---|---|---|
| K1 | Veri sorumlusunun kimliği | "Wordys geliştiricisi (gerçek kişi)" + e-posta (`docs/privacy/index.html` KVKK bölümü). Ad soyad yok. | Aydınlatma Rehberi: veri sorumlusu kimliğini ortaya koyan bilgileri ve kendisine farklı yollarla kolayca ulaşılabilecek iletişim bilgilerini açıklamalı. Gerçek kişi için ad soyad ve iletişim bilgileri (telefon, e-posta, adres gibi) örnek veriliyor. | Ad soyad + hangi adres (ev mi, sanal ofis mi) yazılacak? Play'deki "tacir" adresiyle aynı mı olacak? |
| K2 | Türkiye'de kişiselleştirilmiş reklam için rıza | Rıza formu (UMP) yalnızca AB/İngiltere/İsviçre'de çıkıyor. Türkiye'de AdMob reklam kimliğiyle kişiselleştirilmiş reklam istiyor. Metinde hukuki sebep "meşru menfaat; gerektiğinde açık rıza" yazıyor. | Aydınlatma Rehberi: aydınlatma, açık rızadan ve diğer işleme şartlarından bağımsız bir yükümlülüktür. Hangi işleme şartının (açık rıza / meşru menfaat) bu işleme uyduğunu kaynaklar tek başına belirlemiyor. | Reklam kimliğiyle kişiselleştirilmiş reklam için Türkiye'de açık rıza şart mı? Hukukçuya sor. |
| K3 | Yurt dışına aktarım dayanağı | Metin, verilerin Google tarafından ABD/AB'de işlendiğini ve "yurt dışına aktarıldığını" söylüyor. Hangi dayanağa göre aktarıldığını söylemiyor. | KVKK m.9, 7499 sayılı Kanun'la değişti (Resmî Gazete 12.3.2024). Yeni sistem: yeterlilik kararı → uygun güvenceler (ör. Kurul'un ilan ettiği standart sözleşme, Kurum'a bildirim gerekir) → istisnai haller. KVKK duyurusu, değişik maddenin 1.6.2024'te yürürlüğe girdiğini anıyor. Uygulama Yönetmeliği: Resmî Gazete 10.7.2024, sayı 32598. | Google SDK'larıyla aktarım hangi dayanağa oturuyor, metinde nasıl anlatılmalı? Hukukçuya sor. |
| K4 | VERBİS kaydı | Eski raporda "büyük olasılıkla muaf" diye geçiyordu, doğrulanmadı. | Muafiyet Kurul kararlarına bağlı; bu belgede doğrulanmadı. | Hukukçuya sor ya da kvkk.gov.tr'deki muafiyet kararlarından teyit et. |
| K5 | Başvuru yolu ve cevap süresi | Haklar (m.11) ve e-posta yazıyor. Başvuru usulü ve cevap süresi yazmıyor. | Bu belgede ayrıca doğrulanmadı (Veri Sorumlusuna Başvuru Usul ve Esasları Hakkında Tebliğ'e bakılmalı). | Metne başvuru usulü eklenmeli mi? Hukukçuya sor. |
| K6 | Rızayı geri alma | AB'de Ayarlar › "Gizlilik seçenekleri" var (UMP). Türkiye'de yalnızca "reklam kimliğini Android ayarlarından sıfırla/sil" yazıyor. | K2'nin cevabına bağlı. | K2 ile birlikte. |
| K7 | Çocuklar | Hedef kitle 13+, Ailelere Yönelik program yok (`docs/store/data-safety.md`). | — | Play'deki hedef kitle beyanının 13+ kaldığını kontrol et (manuel listede). |

Uygun görülenler (değişiklik gerekmiyor): metin TR+EN, AdMob / Firebase Analytics / Crashlytics / Remote Config / bildirimler / satın alma bölümleri var. İşlenen veriler, amaç, toplama yöntemi ve m.11 hakları yazıyor. AB'de Crashlytics ve Analytics rızaya bağlı (`WordysPrivacy.androidlib`, `FirebaseAnalyticsService.ApplyConsent`).

## Çözüm planı (sıra)

1. **Hukukçu / KVKK danışmanı görüşmesi** (Umut). Bu dört soruyu götür: K2 (açık rıza gerekiyor mu), K3 (aktarım dayanağı ve metindeki anlatım), K4 (VERBİS), K5 (başvuru usulü). Görüşmeye bu belgeyi ve yayındaki gizlilik sayfasını götür. Tacir adresi ve GVK 20/B sorusu (`docs/release-checklist.md` §7) aynı görüşmede konuşulabilir.
2. **K1 kararı** (Umut): metinde ad soyad + hangi iletişim adresi yazılacak? Karar gelince Claude metne ekler (TR + EN), Umut onaylar, push ile yayına girer.
3. **K2'nin cevabına göre teknik seçenek** (Claude uygular, Umut seçer):
   - (a) Değişiklik yok: hukukçu meşru menfaati yeterli bulursa yalnızca metin netleşir.
   - (b) Türkiye'de kişiselleştirilmemiş reklam: her reklam isteğine `npa=1` eklenir. Google bu ayarın kalıcı olmadığını, her istekte gönderilmesi gerektiğini söylüyor (https://support.google.com/admanager/answer/7678538). Gelir düşer, ne kadar düşeceği bilinmiyor.
   - (c) Türkiye'de de rıza sorulur: AdMob'un mesaj türlerinden Türkiye'ye uygun hangisinin kullanılabileceği AdMob › Gizlilik ve mesajlaşma ekranında Umut'la birlikte kontrol edilir. Kod tarafı (UMP) zaten var.
4. **Metin güncellemesi** (Claude yazar, Umut onaylar): hukuki sebep, aktarım dayanağı, başvuru usulü, rızayı geri alma (K2-K6). Değişiklik tarihi metnin başına yazılır. Play'deki gizlilik adresi aynı kalır.
5. **Doğrulama:** `tools/check_release.py --online` (gizlilik sayfası 200 ve başlıklar). Telefonda Ayarlar › Gizlilik politikası açılıyor mu.

## Kaynaklar
- Aydınlatma Yükümlülüğünün Yerine Getirilmesi Rehberi (KVKK): https://kvkk.gov.tr/SharedFolderServer/CMSFiles/a569a068-c079-4189-b134-f57bc727af7d.pdf
- Aydınlatma Yükümlülüğünün Yerine Getirilmesinde Uyulacak Usul ve Esaslar Hakkında Tebliğ: https://www.kvkk.gov.tr/Icerik/4132/aydinlatma-yukumlulugunun-yerine-getirilmesinde-uyulacak-usul-ve-esaslar-hakkinda-teblig
- Kurul kararı 2020/71 (aydınlatmayı kim yapar): https://www.kvkk.gov.tr/Icerik/6874/2020-71
- 7499 sayılı Kanun (Resmî Gazete 12.3.2024): https://www.resmigazete.gov.tr/eskiler/2024/03/20240312-1.htm
- Kişisel Verilerin Yurt Dışına Aktarılması Rehberi (KVKK yayın no 48): http://www.kvkk.gov.tr/Icerik/8142/Kisisel-Verilerin-Yurt-Disina-Aktarilmasi-Rehberi
- Standart sözleşme ve BCR taslakları duyurusu (Kurul kararı 2024/763): https://www.kvkk.gov.tr/Icerik/7909/Standart-Sozlesme-ve-Baglayici-Sirket-Kurallarina-Iliskin-Taslak-Dokumanlar-Hakkinda-Kamuoyu-Duyurusu
- Google, reklam kişiselleştirme ayarları (npa): https://support.google.com/admanager/answer/7678538
