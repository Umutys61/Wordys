# Wordys — Sürüm 1.0 Tasarımı

Tarih: 2026-11-27
Durum: Taslak (onay bekliyor)

## 1. Amaç ve neden

Wordys, Wordle tarzı bir kelime bulma oyunu (Unity, Android). Geliştiricinin **ilk yayınlanan oyunu**: asıl hedef oyunu baştan sona bitirip Google Play'e çıkarmak ve süreci öğrenmek. Büyük gelir beklenmiyor; gelir **reklam + oyun içi satın alma** ile gelecek.

Wordle tarzı oyun çok olduğu için fark yaratacak şeyler:
- **Gittikçe zorlaşan uzun bir yolculuk** (sınırsız oyun, binlerce seviye) — Wordle'ın "günde bir" yapısından farklı.
- **"Bir kelime daha" hissi**: ödüller, seriler, sandıklar, efektler.
- **Temalar**: oyunun tüm görünüşünü değiştiren koleksiyon.
- **Günün Kelimesi + emoji paylaşımı**: Wordle'ın yayılma mekanizması.

İki dil: **Türkçe ve İngilizce** (İngilizce sürüm, reklam gelirinin büyük kısmını getirecek pazar).

## 2. Hedefler, hedef dışı, anti-hedefler

**Hedefler (1.0)**
- Uzun bir seviye yolculuğu (her dilde ~2000 seviye, sonrasında sonsuz devam).
- Serbest Oyun, Günün Kelimesi, günlük ödül, bölüm sandıkları.
- 3 tema, tema sistemi yeni temaların kodsuz eklenebileceği şekilde.
- Ödüllü reklam odaklı reklam modeli + "Reklamları Kaldır" satın alması.
- Akıcı, efektli, "cilalı" bir his.
- Google Play kapalı testinden geçip yayınlanmak.

**Hedef dışı (1.0'da yok)**
- Sunucu, hesap/giriş, bulut kayıt, liderlik tablosu, çok oyunculu.
- iOS (sonra düşünülebilir; kod buna engel olmamalı).
- Abonelik, sezon kartı.
- Seviye haritası ekranı (ileride "Bölümler" ekranı olarak eklenebilir).

**Anti-hedefler (teknik olarak çalışsa bile başarısızlık sayılır)**
- Reklamların oyuncuyu kaçırması: oyun ortasında reklam, çok sık geçiş reklamı, Günün Kelimesi'nde reklam.
- Ödemeden ilerlenemeyen bir oyun (pay-to-win). Her şey coin ile de ulaşılabilir olmalı; premium temalar hariç (onlar da pahalı coin fiyatıyla açılabilir).
- Oyunun hiç bitmemesi: kapsam 1.0'da tutulmalı, fazlası 1.1+'ya gider.

## 3. Kısıtlar

- **Motor:** Unity 6000.3.8f1 (proje 6000.2.12f1'den yükseltildi), URP 2D, uGUI + TextMeshPro, yeni Input System.
- **Platform:** Android (dikey ekran).
- **Sunucu yok:** her şey cihazda. Günün Kelimesi tarihten deterministik hesaplanır.
- **Google Play:** yeni kişisel geliştirici hesapları üretime çıkmadan önce **en az 12 test kullanıcısıyla 14 gün kapalı test** yapmalı (yayın planına dahil; güncel kuralı Play Console'da doğrulayın).
- **Reklam:** Google AdMob. AdMob, AB/İngiltere için **UMP rıza formu** ister; reklam için **gizlilik politikası** sayfası gerekir.
- **Satın alma:** Unity IAP (Google Play Billing).
- **Mevcut kod:** temizlendi (bkz. §11). Oyun mantığı korunur, arayüz yeniden kurulur.

## 4. Yaklaşımlar ve verilen kararlar

**Yayın stratejisi** (seçilen: **2**)
1. Her şeyi bitir, sonra yayınla — güçlü ilk izlenim ama aylar sürer, geri bildirim yok.
2. **Aşamalı yayın** — 1.0 çekirdek + kapalı test, 14 günlük test süresinde 1.1 geliştirilir. İlk oyun için "bitir ve öğren" hedefine en uygun.
3. Minik sürümle hemen kapalı test — en hızlı ama test kullanıcıları yarım oyun görür.

**İlerleme yapısı** (seçilen: **A + Serbest Oyun**)
- A) Tek yol: seviye ilerledikçe kelime uzunluğu artar. Güçlü ilerleme hissi.
- B) Her uzunluğa ayrı seviye (eski yapı) — "gittikçe zorlaşıyor" hissi zayıf.
- Ek olarak açılmış uzunluklar için **Serbest Oyun** modu.

**Ana ekran** (seçilen: **B · Ana merkez**)
- A) Seviye haritası — çok görsel iş (80 bölüm haritası).
- B) Ana merkez: büyük OYNA düğmesi, bölüm ilerleme çubuğu, Günün Kelimesi / Günlük Ödül / Serbest Oyun / Başarımlar kartları, alt menü.

**Arayüz** (geliştirici kararı): oyun mantığı korunur, **arayüz tema sistemi üzerine baştan kurulur**; mevcut sahne arayüzü temalanabilir değil.

## 5. Seviye yolculuğu

### 5.1 Uzunluk ve zorluk
| Seviye | Kelime uzunluğu |
|---|---|
| 1–30 | 4 harf (ısınma, çok yaygın kelimeler) |
| 31–100 | 5 harf |
| 101–250 | 4 / 5 / 6 karışık (ağırlık 6'da) |
| 251+ | 4–7 karışık (ağırlık 5–7'de) |

- Bir uzunluk yolculukta ilk kez göründüğü an **Serbest Oyun'da da açılır** (5 harf: seviye 31, 6 harf: 101, 7 harf: 251).
- **Zorluk = kelimenin yaygınlığı.** Her uzunluğun cevap listesi yaygınlığa göre sıralıdır; seviye ilerledikçe listenin daha az yaygın kısmından seçilir.
- Yolculukta bir kelime **tekrar sorulmaz**. 2000. seviyeden sonra oyun bitmez: zor bantlardan, son X seviyede sorulmamış kelimelerle devam eder.
- Seviye → kelime eşlemesi deterministik olmalı (aynı seviyeye geri dönüldüğünde aynı kelime; kaybedilirse §5.3).

### 5.2 Bölümler ve zor seviyeler
- Her **25 seviye = 1 bölüm**. Her bölümün adı ve vurgu rengi var (ör. "Bölüm 2 · Orman Yolu"). Bölüm adları TR/EN yerelleştirilir.
- Bölüm bitince **bölüm sandığı** açılır (§7.2).
- **Her 10. seviye "zor seviye"**: 6 yerine **5 deneme hakkı**, ödül **×2**. Seviye başında "Zor Seviye!" uyarısı. *(Geliştirici kararı: süre sınırı yerine deneme azaltma — daha basit ve oyunun sakin temposunu bozmaz.)*

### 5.3 Kazanma / kaybetme
- **Kazanma:** seviye +1, coin ödülü, seri +1. Kazanma ekranında "Reklam izle, coin'i 2× al" seçeneği.
- **Kaybetmeden önce:** son satır da yanlışsa "Reklam izle veya 80 coin ver: +1 deneme hakkı" teklifi (seviye başına bir kez).
- **Kaybetme:** doğru kelime gösterilir, seri sıfırlanır, **seviye ilerlemez**; seviye tekrar oynandığında o seviyeye **farklı bir kelime** verilir (çünkü cevap görüldü).

## 6. Diğer oyun modları

### 6.1 Serbest Oyun
- Oyuncu açılmış uzunluklardan birini seçer; o uzunluğun tüm cevap havuzundan rastgele kelime.
- Seviye ilerletmez; daha az coin verir (kazanma başına 5). Kendi istatistikleri var (uzunluk başına).

### 6.2 Günün Kelimesi
- Her gün herkese aynı kelime (cihazın yerel tarihi; dil başına ayrı kelime). Günde **tek deneme**.
- **5 harf** sabit *(geliştirici kararı: Wordle ile aynı, paylaşımda tanıdık)*.
- Kendi listesini kullanır (her dil için ≥ 730 kelime = 2 yıl); liste sırası karıştırılmış ve sabit. Gün numarası = sabit bir başlangıç tarihinden bu yana geçen gün. **Liste, seviye yolculuğundaki 5 harfli cevaplarla ortak kelimeler içerebilir** *(geliştirici kararı: iki mod bağımsız; ayrı 730 yaygın 5 harfli Türkçe kelime bulmak zor)*.
- Bitince paylaşım metni (sistem paylaşım menüsü):
  ```
  Wordys Günün Kelimesi #128 4/6
  ⬛🟨⬛⬛⬛
  🟩⬛⬛🟨⬛
  🟩🟩⬛🟩🟩
  🟩🟩🟩🟩🟩
  ```
- Ayrı "Günün Kelimesi serisi". Ödül: 30 coin. **Bu modda hiç reklam yok.**
- Ertesi güne kalan süre sayacı.

## 7. Ödüller ve ekonomi

Tek para birimi: **coin**. Rakamlar başlangıç değerleridir, testte ayarlanacak (hepsi tek bir ayar dosyasında/ScriptableObject'te olmalı).

### 7.1 Kazanma
| Kaynak | Coin |
|---|---|
| Seviye kazanma | 10 + 5 × kullanılmayan satır |
| Zor seviye | yukarıdakinin ×2 |
| Seri çarpanı | 3'lü seri ×1.2, 5'li ×1.5, 10'lu ×2 (üst sınır ×2) |
| Serbest Oyun kazanma | 5 |
| Günün Kelimesi | 30 |
| Ödüllü reklam: coin 2× | kazanılanın bir katı daha |

### 7.2 Günlük ödül ve sandıklar
- **7 günlük giriş takvimi:** 20, 30, 40, 50, 60, 80 coin, 7. gün **sandık**. Bir gün kaçırılırsa takvim 1. güne döner.
- **Bölüm sandığı** (her 25 seviye): 100–200 coin + 1–2 ipucu jetonu; belirli bölümlerde tema (1.0'da: **Bölüm 4 → Orman teması**).

### 7.3 Harcama
| Harcama | Fiyat |
|---|---|
| İpucu: bir harfi doğru yerine koy (mevcut) | 50 coin |
| İpucu: klavyeden yanlış harfleri ele (yeni) | 30 coin |
| +1 deneme hakkı (kaybetmeden önce) | 80 coin |
| Coin ile açılan tema | 1500–3000 coin |
| Premium tema (coin ile) | 6000 coin |

İpucu jetonları (sandıktan) coin yerine harcanır.

### 7.4 Reklamlar
- **Ödüllü (oyuncu seçer):** coin 2×, +1 deneme, bedava ipucu (günde en fazla 5 bedava ipucu reklamı).
- **Geçiş reklamı:** seviye 15'ten sonra, **4 seviyede bir**, sadece seviye bitiş ekranından sonra; son 2 dakikada ödüllü reklam izlendiyse gösterilmez; Günün Kelimesi'nde asla.
- **Banner:** sadece ana ekranda, altta (oyun ekranında yok).
- **Reklamları Kaldır** satın alındıysa: geçiş + banner kapanır; ödüllü reklamlar isteğe bağlı olarak kalır.
- Reklam yüklenemezse ödüllü düğme pasif görünür, oyun asla beklemez.

### 7.5 Satın almalar (1.0)
- **Reklamları Kaldır** (tek seferlik, kalıcı).
- **Neon teması** (premium).
- **Bölgesel fiyatlandırma:** fiyatlar Play Console'da ülke bazında belirlenir. Temel fiyat (öneri: Reklamları Kaldır ≈ 2.99 $, Neon ≈ 1.99 $) ABD/AB için; Türkiye ve diğer düşük alım gücü olan pazarlar için alım gücüne göre elle düşürülmüş yerel fiyatlar (Play'in otomatik kur çevirisine bırakılmaz).
- Oyun içinde fiyat **asla sabit yazılmaz**; mağazadan gelen yerelleştirilmiş fiyat metni gösterilir (Unity IAP `localizedPriceString`).
- Satın alma geri yükleme (cihaz değişince) Google Play üzerinden.

## 8. Temalar

### 8.1 Tema ne değiştirir
Bir tema oyunun **tüm görünüşüdür**:
- Renk paleti: arka plan, panel, metin, harf kutusu (boş / dolu / doğru / yanlış yer / yok), klavye tuşu durumları, vurgu rengi.
- Arka plan görseli (isteğe bağlı) ve dekor parçacıkları (ör. Orman'da uçuşan yapraklar).
- Harf kutusu şekli/görseli (kare, yuvarlak taş, parlayan kenar...).
- Yazı tipi.
- Kazanma efekti (parçacık prefab'ı) ve ses seti (tuş, çevirme, kazanma, kaybetme).

### 8.2 Sistem
- Her tema bir **veri dosyası** (ScriptableObject) + görseller + sesler. **Yeni tema eklemek kod değişikliği gerektirmemeli.**
- Arayüz bileşenleri renklerini/görsellerini doğrudan değil, **rol** üzerinden alır (ör. "panel arka planı", "doğru harf"); tema değişince anında güncellenir.
- Tema mağazasında önizleme (temayı satın almadan önce görebilme).

### 8.3 1.0 temaları
| Tema | Nasıl açılır |
|---|---|
| Klasik Gece | Ücretsiz, varsayılan |
| Orman | Bölüm 4 sandığı |
| Neon | Premium satın alma veya 6000 coin |

1.1: Defter, Okyanus, Uzay (coin), Çini/Lale (premium). 1.2+: etkinlik temaları (Kış, Ramazan, Yaz...). Tasarım referansı: `.superpowers/brainstorm/` altındaki tema taslakları.

## 9. Ekranlar

Alt menü (her ana ekranda): **Ana Sayfa · Mağaza · Temalar · İstatistik**. Sağ üstte ayarlar.

- **Ana Sayfa (B):** üstte coin ve seri göstergesi; logo; bölüm kartı (ad, ilerleme çubuğu `12/25`, "sandığa 13 seviye"); büyük **OYNA · Seviye 37** düğmesi; kartlar: Günün Kelimesi (durum), Günlük Ödül (gün), Serbest Oyun (açık uzunluklar), Başarımlar (1.0'da kart gizli veya "Yakında"); altta banner.
- **Oyun ekranı:** geri düğmesi, seviye/bölüm bilgisi, coin, ızgara, ipucu düğmeleri (harf göster / harf ele), klavye. Zor seviyede belirgin işaret.
- **Kazanma / kaybetme penceresi:** kelime, kazanılan coin, seri, reklam teklifleri, "Sonraki Seviye" / "Ana Sayfa". Bölüm bittiyse sandık açılma animasyonu.
- **Mağaza:** Reklamları Kaldır, premium tema, (1.1: coin paketleri), "Satın almaları geri yükle".
- **Temalar:** tüm temalar, kilitli/açık durumu, nasıl açılacağı, önizleme, seçme.
- **İstatistik:** yolculuk (seviye, bölüm), Günün Kelimesi serisi, Serbest Oyun uzunluk başına istatistik, tahmin dağılımı.
- **Ayarlar:** dil (TR/EN), ses, müzik, titreşim, gizlilik/rıza ayarları, gizlilik politikası bağlantısı.
- **Günlük ödül penceresi:** gün ilk açılışta gösterilir.

İlk açılış: dil cihaz diline göre seçilir (Türkçe değilse İngilizce), ayarlardan değiştirilebilir. Dil değişince ilerleme dil başına ayrı tutulur (her dilin kendi yolculuğu).

## 10. His: efektler, ses, titreşim

- Harf yazınca kutu "pop"; geçersiz kelimede satır sallanır + uyarı ("Sözlükte yok").
- Tahmin gönderilince harfler **tek tek çevrilerek** renk değiştirir; klavye renkleri çevirme bitince güncellenir.
- Kazanınca kutular sırayla zıplar + tema efekti (konfeti vb.); seviye atlama kısa kutlama.
- Seri göstergesi (🔥) seri büyüdükçe belirginleşir.
- Coin kazanımında coin'lerin sayaca uçması.
- Sesler tema setinden; titreşim (ayardan kapatılabilir).

## 11. Kelime listeleri

Projenin en büyük içerik işi. Her dil için:
- **Cevap listeleri** (`answers_N.txt`), **yaygınlığa göre sıralı**, yaklaşık: 4 harf 350, 5 harf 700, 6 harf 550, 7 harf 400 (toplam ≥ 2000).
- **Günün Kelimesi listesi** (5 harf, ≥ 730; seviye cevaplarıyla örtüşebilir, bkz. §6.2).
- **Kabul listeleri** (`allowed_N.txt`): tahmin olarak kabul edilen geniş sözlük (binlerce).
- **Türkçede sadece yalın (sözlük) biçimler kabul edilir** — KİTABI, EVLER gibi çekimli biçimler ne cevap ne kabul listesinde *(geliştirici kararı: Türkçe Wordle oyunlarındaki yaygın kural; çekimler sözlüğü ~10 kat büyütür)*. İngilizcede çoğul/çekimli biçimler (ör. -S, -ED) kabul listesinde olabilir ama cevap olmaz.
- Temizlik: argo/küfür/hakaret, özel isimler, kısaltmalar, çok nadir biçimler cevaplardan çıkarılır (kabul listesinde kalabilir). Türkçe: Türkçe karakterlerle büyük harf; İngilizce: A–Z.
- **Hazırlayan:** listeleri Claude hazırlar (kaynak toplama, filtreleme, yaygınlığa göre sıralama — bir hazırlama scripti ile, tekrar çalıştırılabilir); **geliştirici Türkçe cevap listesini gözden geçirip onaylar**. Liste hazır olana kadar oyun mevcut küçük test listeleriyle geliştirilir; liste işi geliştirmenin başında paralel başlar.
- Kaynak: serbest lisanslı kelime/frekans listeleri; **lisans kontrolü yapılmalı**.
- Mevcut altyapı: `Resources/Words/{tr|en}/answers_N.txt` + `allowed_N.txt`, uzunluk/alfabe dışı kelimeler yüklemede atlanır. Sıralama ve Günün Kelimesi listesi için format genişletilecek.

## 12. Mevcut koddan kalanlar

Temizlik yapıldı (Editor scriptleri silindi, akış hataları düzeltildi, dil altyapısı eklendi). Korunacaklar:
- `WordManager` — puanlama (tekrar eden harfler doğru), dil başına yükleme.
- `GridManager` — giriş, satır gönderme, ipucu harfi.
- `KeyboardManager` / `KeyboardKey` — dil başına alfabe, fiziksel klavye.
- `LetterCell` — tema sistemine bağlanacak, çevirme animasyonu eklenecek.
- `CoinManager`, `StatsManager` (dil × mod ayrımına genişletilecek), `GameSettings`/`LanguageInfo`, `Localization` (L) + `LocalizedText`.
- Mevcut sahne arayüzü (menü, popup'lar, istatistik paneli) yeni ekranlarla **değiştirilecek**.

## 13. Kayıt ve veri

- Tüm ilerleme cihazda, **tek sürümlü bir kayıt dosyası** (JSON, `persistentDataPath`) *(geliştirici kararı: PlayerPrefs'teki dağınık anahtarlar yerine; geçişte mevcut PlayerPrefs verisi taşınır)*.
- Kayıtta: dil başına yolculuk (seviye, sorulan kelimeler, seri), Serbest Oyun istatistikleri, Günün Kelimesi geçmişi/serisi, coin, ipucu jetonları, açılan/seçili temalar, günlük ödül durumu, reklam sayaçları, satın almalar (Google Play ile doğrulanır), ayarlar.
- Saat oynatma ile hile: 1.0'da önlem yok (kabul edilmiş risk).
- **Basit analitik** (ör. Firebase Analytics): seviye ulaşımı, kayıp oranı, reklam izleme, satın alma, Günün Kelimesi katılımı. Amaç: 1.1 kararları için veri. Kişisel veri toplanmaz; Play "Veri güvenliği" formu buna göre doldurulur.

## 14. Yayın hazırlığı (1.0)

- Google Play geliştirici hesabı, uygulama kaydı, mağaza sayfası (TR + EN açıklama, ekran görüntüleri, ikon, tanıtım görseli).
- Gizlilik politikası sayfası (reklam ve analitik için zorunlu).
- AdMob uygulama/reklam birimleri, UMP rıza formu.
- İçerik derecelendirmesi, Veri güvenliği formu, hedef kitle (13+ önerilir; çocuklara yönelik değil — aksi halde reklam kuralları ağırlaşır).
- Android: hedef API seviyesi Play'in güncel şartına uygun, AAB çıktısı, imzalama anahtarı.
- **Kapalı test:** ≥ 12 test kullanıcısı, ≥ 14 gün. Bu sürede 1.1 geliştirilir ve test geri bildirimi toplanır.

### 14.1 Hesap durumu ve takvim
- Google Play geliştirici hesabı **var**, AdMob hesabı **var**, geliştirici **12 test kullanıcısı bulabilir**.
- Hedef: **mümkün olan en kısa sürede** yayın. Bu yüzden:
  1. Geliştirmenin başında bir **"boru hattı" sürümü** (imzalı AAB, test reklamları, UMP rıza formu, IAP test ürünleri) **dahili test** kanalına yüklenir — yayın tarafındaki sorunlar en baştan çözülür.
  2. Çekirdek döngü + yeni arayüz oynanabilir olur olmaz (tam 1.0'ı beklemeden) **kapalı test başlatılır**; 14 günlük sayaç erken başlar. 1.0'ın kalan parçaları test süresince güncelleme olarak test kullanıcılarına gider.
  3. 14 gün dolup 1.0 tamamlanınca üretime çıkılır.
- Hesap türü (kişisel/kurumsal) belirtilmedi; 12 kişi/14 gün kuralı varsayılarak planlanır.

## 15. Yol haritası

- **1.0:** §5–§14'teki her şey (3 tema, Reklamları Kaldır + Neon satın alması). Başarımlar yok.
- **1.1:** Defter, Okyanus, Uzay, Çini temaları; **başarımlar** (ör. "100 kelime bul", "3 denemede çöz", "10'luk seri" — her biri coin verir); coin paketleri.
- **1.2+:** etkinlik temaları ve süreli etkinlik görevleri; olası "Bölümler" harita ekranı; iOS.

## 16. Geliştiriciye bırakılanlar

- Kod mimarisi, sahne/prefab yapısı, ScriptableObject tasarımı, animasyon aracı (ör. DOTween veya kendi tween'leri).
- Seviye → kelime seçim algoritmasının ayrıntısı (§5.1 kurallarına uyduğu sürece).
- Bölüm adları, sandık içerik dağılımı, ses/görsel varlıkların kaynağı (lisansı uygun olmak şartıyla).
- Ekonomi rakamlarının ince ayarı (tek bir yerden ayarlanabilir olmak şartıyla).
