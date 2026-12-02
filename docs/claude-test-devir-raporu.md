# Wordys test devir raporu

**2 Aralık 2026 · Unity 6000.3.8f1 · Android**

Bu rapor, Neon ekran görüntülerinden gelen geri bildirimlerle başlayan değişiklikleri ve Günlük Zincir düzeltmesini kapsıyor. Claude için öncelik, çalışma ağacındaki güncel sürümü test etmek ve Android’de hangi senaryoların geçtiğini cihaz ve sürüm bilgisiyle raporlamak.

## Test edilecek sürüm

- İnceleme sırasında dal `main`, son commit `d6ff470` idi. Bu rapordaki değişiklikler çalışma ağacında. Claude ayrı bir çalışma kopyası kullanacaksa değişikliklerin tamamını, yeni `DailyChainExitPopup.cs` ve `.meta` dosyası dahil, o kopyada görmeli.
- Eldeki `Builds/Wordys-1.0.1-2.aab`, yayın günlüğünde `d6ff470` ile eşleşiyor ve bu rapordaki değişikliklerden önce oluşturuldu. Güncel Android davranışı için yeni aday paket gerekiyor. Play’e yeni bir paket yüklenecekse gerçek son yüklenen sürüm kodu Play Console’dan teyit edilmeli ve yeni kod bunu aşmalı.
- `ProjectSettings/ProjectSettings.asset` içindeki Android sürüm adı ve kodu değişiklikleri ile `ProjectSettings/AndroidResolverDependencies.xml` durumu bu çalışmadan önce de çalışma ağacındaydı. Devir sırasında mevcut yerel ayarları koruyun.

## Yapılan değişiklikler ve kabul senaryoları

### 1. Neon klavye, oyun başlığı ve yardım

- Neon klavyesindeki varsayılan tuş metni `#F8F5FF` oldu. Harfler, gönderme ve silme daha açık görünüyor. Tahmin sonrası renkler ve elenen tuşların soluk görünümü oyun durumunu göstermeye devam ediyor.
- Yolculuk başlığı **Bölüm 1 · Seviye 10** düzeninde ve genişliğe göre küçülüyor. Oyunun içinden açılan **Nasıl oynanır?** penceresi mevcut turun tahmin hakkını gösteriyor. Ayarlar’dan açılan genel yardım standart hakkı gösteriyor.
- **Test.** Neon’da boş klavyeyi, doğru ve yanlış tahminden sonraki tuşları ve **Ele** ipucunu karşılaştır. Seviye 10’da yardımın 5, normal turda 6 hak söylediğini kontrol et. Varsa satın alınmış ekstra tahminli bir tura dönüp yeni toplamı kontrol et. Uzun seviye numaralarıyla başlığı TR ve EN olarak dar ekranda dene.

### 2. Kelime listeleri

- `TACİZ` ve `AZGIN` Türkçe geçerli tahmin listesinden çıkarıldı. Liste oluşturucunun engel listesine `AZGINCA`, `AZGINLIK`, `TACİZCİ` ve `TACİZCİLİK` de eklendi. Otomatik test, dağıtılan Türkçe cevap, tahmin, ek zincir ve günlük listelerinde bu altı biçimi arıyor.
- **Test.** Beş harf Serbest Oyun’da `TACİZ` ve `AZGIN` reddedilmeli. Kelime Zinciri’nde uygun ilk harf geldiğinde bu kelimeler ve türevleri kabul edilmemeli. Türkçe `i` ve `ı` kullanan normal kelimeler kabul edilmeli. Eski kayıtta artık geçersiz kalan bir Serbest Oyun hedefi varsa tur yeni bir geçerli hedefle açılmalı.
- `ENAYİ`, `MORON` ve `UCUBE` gibi kalan örneklerin gözden geçirilmesi yayın incelemesinde ayrı iş olarak kaydedildi. Bu değişikliğin kapsamı yukarıdaki altı biçim.

### 3. Kelime Zinciri rekorları

- **İstatistikler → Zincir** sekmesinde Süreli, Klasik, Sonsuz ve Günlük modların puan ve kelime rekorları görünüyor. Kelime rekoru oyuncunun eklediği kelimeleri sayıyor. Daha önce kaydedilmiş zincir uzunlukları başlangıç kelimesini de içerdiğinden ekranda bir çıkarılıyor. Rekorlar oyun diline ve moda göre okunuyor.
- **Test.** Süreli’de örneğin üç geçerli kelime ekle ve turu bitir. Yeni kayıtta kelime rekoru 3 olmalı. Daha uzun ve daha yüksek puanlı ayrı turlarla iki rekorun bağımsız güncellendiğini kontrol et. Uygulamayı kapatıp aç ve dil değiştirerek aynı kaydın başka dile taşınmadığını doğrula. Rekorsuz modda boş durum mesajına bak.

### 4. Bilgisayara Karşı modu

- Bilgisayar, kendi cevap listesindeki kullanılmamış kelimelerle oynuyor. Genel oyuncu sözlüğüne başvurma kaldırıldı. Bilgisayar ilgili harfle kelime bulamazsa oyuncu kazanıyor.
- Yeni arayüzde başlangıç kelimesi ortada, oyuncu hamleleri solda, bilgisayar hamleleri sağda. Bağlantı harfleri, oyuncunun sırası, süre ve canlar görünür. İlk harf giriş alanında ve boş klavyede vurgulanıyor. Bilgisayar düşünürken sayaç duruyor ve klavye pasifleşiyor. Sonuç kartı son hamleleri ekranda tutuyor ve puanı, oyuncunun eklediği kelime sayısını ve maçın bitiş nedenini gösteriyor.
- **Test.** Bir geçerli hamle gir, karşı hamle sırasında klavyeyi ve süreyi kontrol et. Karşı hamleden sonra yeni harf vurgusu gelmeli. Galibiyet, sürenin dolması ve can kaybıyla bitişi ayrı ayrı dene. **Tekrar** ile yeni maç açılmalı. Ardından Süreli, Klasik, Sonsuz ve Günlük modlara girip her modun kendi klavye ve sonuç akışını kontrol et.
- Windows testinde galibiyet için kontrollü örnek `GERİ → İADE → ESKİ → İBLAĞ` kullanıldı. Bu örnekte `ESKİ` bilgisayar hamlesi ve oyuncunun kelime sayısı 2. Canlı oyunda başlangıç kelimesi ve bilgisayarın cevabı değişebilir.

### 5. Ana sayfa ve Başarımlar

- Yolculuk kartında sandık simgesi ilerleme çubuğunun sonunda. Kalan mesafe aynı satırda **Sandığa 5 seviye** gibi yazıyor.
- Başarımlar’da özetin altında **Alınabilir ödüller** var. Tek tek toplama ve **Hepsini al** bu bölümde çalışıyor. Alınan satırlar kendi kategorilerine dönüyor. Son ödül alındığında bölüm gizleniyor. Kelime Zinciri başarımları kendi kategorisinde. Toplama sırasında ilgili satırlar güncelleniyor.
- **Test.** Sandığa 1 seviye kalmış ve yeni bölüme geçmiş kayıtlarla sayaç ve kart yerleşimini kontrol et. Başarımlar’da bir ödülü tek başına, kalanları toplu al. Altın artışını ödül toplamıyla karşılaştır. Hızlı çift dokunmada ikinci ödeme olmamalı. Satırların doğru sırada döndüğünü, bekleyen ödül bölümü gizlendikten sonra yeni ödülle tekrar göründüğünü ve uygulama yeniden açıldığında ödüllerin tekrar alınamadığını doğrula. Telefonda toplu alma sırasında takılmaya özellikle bak.

### 6. Günlük Zincir hakkı ve çıkış onayı

- İlk geçerli kelime günlük hakkı kullanır ve sonucu diske yazar. İlk hamleden önce geri dönmek, geçersiz kelime yazmak veya sürenin dolması hakkı korur. Boş turda süre dolarsa yeniden deneme düğmesi gösterilir.
- İlk geçerli hamleden sonra ekranın geri düğmesi veya Android geri tuşu **Oynamaya devam et** ve **Denemeyi bitir** seçeneklerini açar. Onay açıkken süre durur. Devam et veya sistem geri tuşu aynı tura döner. Denemeyi bitirmek sonucu kaydeder ve aynı gün yeniden oynamayı engeller.
- **Test.** Günlük Zincir’i aç ve ilk hamleden önce geri dön, ardından aynı gün yeniden gir. Bunu bir geçersiz kelimeden sonra ve sıfır geçerli kelimeyle süreyi doldurarak tekrarla. Sonra bir geçerli kelimeyle onayı aç, birkaç saniye bekle, iptal et ve sayacın kaldığı yerden sürdüğünü kontrol et. İkinci açışta çıkışı onayla ve aynı gün yeniden dene. Sonuç doğru skor ve kelime sayısıyla açılmalı. İlk geçerli kelimeden sonra uygulamayı sonlandırıp tekrar açarak hakkın cihazda saklandığını da doğrula.

## Doğrulama kanıtı

- Son çalıştırmada `dotnet test 'Tests~/Wordys.Core.Tests/Wordys.Core.Tests.csproj' --no-restore --nologo` ile **387 test geçti**. Yeni regresyon kontrolleri arasında yasaklı kelime dosyaları, bilgisayarın sözlüğü tükendiğinde oyuncunun kazanması, Günlük Zincir’de boş çıkış ve boş süre dolması var.
- Android derleme tanımları ve Unity referanslarıyla `Wordys.Core` ile `Assembly-CSharp` C# derlemesi geçti. Yerelleştirme denetimi 385 anahtarda hata ve yer tutucu farkı bulmadı.
- Ayrı kayıtla açılan Windows geliştirme oynatıcısında güncel kodla Günlük Zincir, düello ve Süreli moda dönüş akışlarından **20 kontrol geçti**. Yerel kanıt `.utmp/duel-validation/daily-confirmed/checks.txt` içinde. `.utmp` başka çalışma kopyasına aktarılmayabilir.
- Yayın incelemesindeki yerel denetimde **15 kontrol geçti**. Eldeki eski `1.0.1 / kod 2` AAB’de imza, hedef API 36, `PAGE_ALIGNMENT_16K`, ARM32 ve ARM64 paketleri ve 16 ARM64 kütüphanenin ELF hizalaması doğrulandı. Bu sonuçlar yeni aday pakette yeniden kontrol edilmeli.
- Fiziksel Android cihaz testi, gerçek Play Billing teslimi, AdMob ödül teslimi ve Play Console durumu açık. Son çalışma ağacından imzalı bir AAB üretilmedi.

## Yayın öncesi öncelikli cihaz turu

1. **Temiz kurulum ve güncelleme.** Güncel adayı Play test kanalından en az bir Android telefona kur. İlk dil seçimini, öğreticiyi, ilk kazanmayı ve ikinci açılışı dene. Sonra eski sürümün üzerine kurup seviye, altın, tema ve yarım turun korunduğunu kontrol et.
2. **Reklam ve mağaza.** Play lisans test hesabında ürün fiyatı, satın alma, iptal ve geri yüklemeyi kontrol et. Reklam test cihazında ödüllü reklamı tamamla ve yarıda kapat. Ödülün yalnızca kazandıran akışta ve bir kez verildiğini doğrula. İnternetsiz açılışta ana oyunun oynanabildiğini kontrol et.
3. **Dar ekran ve cihaz davranışı.** Çentikli bir ekranda Neon klavye, düello, Günlük Zincir çıkış onayı, başarı toplama ve ana sayfa sandık göstergesine bak. Mümkünse açık bir tema ve İngilizce ile de tekrarla. Hatalı durumda ekran görüntüsü veya kısa kayıt al.
4. **Konsol işleri.** Veri Güvenliği beyanını güncel Firebase SDK’larıyla eşleştir. AdMob doğrulaması, `app-ads.txt`, gizlilik adresi ve üretim erişimini ilgili konsollardan teyit et. Bunlar yayın incelemesinde not edildi.

## Öneri olarak kalan tasarım işi

Neon’da `+1 İpucu` düğmesinin sarı parıltısını **Göster** ve **Ele** ile benzer görsel ağırlığa indirmek konuşuldu. Aktif tahta satırını öne çıkarma ve düello moduna ilk zafer sonrası kısayol ekleme de görsel incelemede önerildi. Bu rapordaki kod değişiklikleri bu üç öneriyi içermiyor.

## Claude’dan beklenen çıktı

Her bulgu için test edilen paket adı ve sürüm kodunu, cihazı ve Android sürümünü, ekranı ve tema/dili, tekrar adımlarını, beklenen ve görülen davranışı yaz. Geçen testleri ve çalıştırılamayan testleri belirt. Önceliği çökme, kayıt veya ödül kaybı, mükerrer ödeme ve ilerlemeyi engelleyen hatalara ver. Görsel bulgulara ekran görüntüsü ekle.
