# 🧩 Wordys

[English](README.md) · **Türkçe**

**Unity** ve **C#** ile geliştirilen, Wordle tarzı bir Android kelime bulmacası. Renkli ipuçlarıyla gizli kelimeyi altı tahminde bul; ardından binlerce seviyelik yolculuk, günün kelimesi, temalar, görevler ve Kelime Zinciri ile devam et. Türkçe ve İngilizce, internetsiz de oynanır.

---

## 📸 Ekran görüntüleri

<table>
<tr><td align="center" width="25%"><img src="docs/store/final/tr_01.png" width="200"><br><sub>Gizli kelimeyi bul</sub></td><td align="center" width="25%"><img src="docs/store/final/tr_02.png" width="200"><br><sub>Günün Kelimesi</sub></td><td align="center" width="25%"><img src="docs/store/final/tr_03.png" width="200"><br><sub>Yolculuk ve bölüm sandıkları</sub></td><td align="center" width="25%"><img src="docs/store/final/tr_04.png" width="200"><br><sub>Kelime anlamları</sub></td></tr>
<tr><td align="center" width="25%"><img src="docs/store/final/tr_05.png" width="200"><br><sub>Haftalık görevler</sub></td><td align="center" width="25%"><img src="docs/store/final/tr_06.png" width="200"><br><sub>11 tema</sub></td><td align="center" width="25%"><img src="docs/store/final/tr_07.png" width="200"><br><sub>Oyun Modları</sub></td><td align="center" width="25%"><img src="docs/store/final/tr_08.png" width="200"><br><sub>İpuçları</sub></td></tr>
</table>

---

## 🎮 Özellikler

- **Yolculuk:** 4 harften 7 harfe binlerce seviye, her 25 seviyede bölüm sandığı, her 10 seviyede zor seviye.
- **Günün Kelimesi:** herkes için aynı kelime, paylaşılabilir sonuç ve seriler.
- **Oyun Modları:**
  - *Serbest Oyun:* açtığın her kelime uzunluğunda sınırsız oyun.
  - *Kelime Zinciri:* her kelime bir öncekinin son harfiyle başlar. Günlük Zincir (günde bir deneme), Klasik, Süreli, Sonsuz ve Bilgisayara Karşı modları; oyunun kendi klavyesi, puan ve rekorlarla.
- **İpuçları:** harf göster veya yanlış harfleri ele.
- Kendi taş efektleri olan **11 tema**; satın almadan önce deneme, altın veya mağaza ile satın alma.
- **Haftalık görevler, başarımlar, günlük ödül ve altın ekonomisi.**
- **Sözlüğüm:** bulduğun kelimeler anlamlarıyla birlikte.
- **Türkçe ve İngilizce:** her dilin kendi yolculuğu ve kelime listeleri var.
- Ayrıntılı istatistikler, ayarlanabilir kare hızı (30 / 60 / 120).

---

## 🛠 Teknoloji

| Alan | Seçim |
|---|---|
| Oyun motoru | Unity 6000.3.8f1 |
| Dil | C# |
| Arayüz | Kodla kurulan arayüz (`AppUI`, `UIKit`), sahnede elle çizilmiş ekran yok |
| Oyun kuralları | `Wordys.Core` içinde saf C#, Unity'ye bağımlı değil, `dotnet test` ile test edilir |
| Servisler | Firebase Analytics, AdMob, Unity IAP |
| Kayıt | Tek JSON kayıt dosyası; eski kayıtlar yüklenirken düzeltilir, uyumluluk korunur |

---

## 📂 Proje yapısı

```
Assets/Scripts/Core/     Oyun kuralları ve kayıt verisi (saf C#, testlerle ortak)
Assets/Scripts/AppUI/    Ekranlar, pencereler ve arayüz kiti
Assets/Scripts/DevTools/ Yalnız geliştirme araçları (ekran görüntüsü ve özellik turları)
Assets/Resources/Words/  Dil başına kelime listeleri
Tests~/                  Çekirdek birim testleri (NUnit)
tools/                   Kelime listesi üretici, derleme ve analitik denetimleri
docs/                    Planlar, görev kartları, analitik olaylar, mağaza metinleri
```

---

## 🚀 Projeyi çalıştırma

1. Depoyu klonla.
2. Klasörü **Unity Hub**'a ekle ve **Unity 6000.3.8f1** ile aç.
3. `Assets/Scenes/GameScene` sahnesini açıp Play'e bas.

`google-services.json` ve yayın anahtar deposu (keystore) depoda yoktur; analitik ve imzalı sürüm için kendinizinkini eklemeniz gerekir.

### Testler ve denetimler

```
dotnet test Tests~/Wordys.Core.Tests    # çekirdek kurallar ve kayıt uyumluluğu
python tools/check_analytics.py         # gönderilen her olay belgelenmiş mi
python tools/unity_compile_check.py     # Unity'yi açmadan oyun kodunu derler
```

---

## 📌 Durum

Android yayını hazırlanıyor. Sürüm 1.0; yolculuk, günün kelimesi, temalar ve Kelime Zinciri üzerine kurulu. Sıradaki: 1.0.1 cilası ve cihaz geri bildirimleri.

---

## 👨‍💻 Geliştirici

**Umut Yeşilyurt** · Oyun Geliştirici
GitHub: https://github.com/Umutys61
