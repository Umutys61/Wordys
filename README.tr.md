<div align="center">

<img src="docs/store/icon-512.png" alt="Wordys" width="120">

# Wordys

**Gizli kelimeyi bul. Kendi yolculuğunu kur.**

[English](README.md) · **Türkçe**

<img src="https://img.shields.io/badge/Unity-6000.3.8f1-000000?logo=unity&logoColor=white" alt="Unity 6000.3.8f1">
<img src="https://img.shields.io/badge/C%23-.NET-512BD4?logo=dotnet&logoColor=white" alt="C#">
<img src="https://img.shields.io/badge/Platform-Android-3DDC84?logo=android&logoColor=white" alt="Android">
<img src="https://img.shields.io/badge/Tests-360%20passing-2EA44F" alt="360 tests passing">
<img src="https://img.shields.io/badge/Languages-TR%20%7C%20EN-blue" alt="Turkish and English">

<img src="docs/store/final/feature_tr.png" alt="Wordys" width="720">

[Hakkında](#hakkında) · [Ekran görüntüleri](#ekran-görüntüleri) · [Oyun modları](#oyun-modları) · [Mimari](#mimari) · [Başlarken](#başlarken)

</div>

---

## Hakkında

Wordys, **Unity** ve **C#** ile geliştirilen, Wordle tarzı bir Android kelime bulmacasıdır. Renkli kutular her tahminden sonra ipucu verir; binlerce seviyelik yolculuk, günün kelimesi, temalar, görevler ve Kelime Zinciri oyunu sürdürür. İnternetsiz, hesapsız, Türkçe ve İngilizce oynanır.

| | |
|---|---|
| 🧭 **Yolculuk** | 4 harften 7 harfe binlerce seviye, her 25 seviyede bölüm sandığı, her 10 seviyede zor seviye. |
| 📅 **Günün Kelimesi** | Herkes için tek kelime, seriler ve paylaşılabilir sonuç. |
| 🔗 **Kelime Zinciri** | Beş mod, oyunun kendi klavyesi, puan ve rekorlar. |
| 🎨 **11 tema** | Kendi taş efektleri, satın almadan deneme, altın veya mağaza ile satın alma. |
| 🏆 **İlerleme** | Haftalık görevler, başarımlar, günlük ödül ve altın ekonomisi. |
| 📖 **Sözlüğüm** | Bulduğun her kelime anlamıyla birlikte. |
| 🌍 **İki dil** | Türkçe ve İngilizce; her dilin kendi yolculuğu ve kelime listeleri. |

---

## Ekran görüntüleri

<table>
<tr><td align="center" width="25%"><img src="docs/store/final/tr_01.png" width="210"><br><sub><b>Gizli kelimeyi bul</b></sub></td><td align="center" width="25%"><img src="docs/store/final/tr_02.png" width="210"><br><sub><b>Günün Kelimesi</b></sub></td><td align="center" width="25%"><img src="docs/store/final/tr_03.png" width="210"><br><sub><b>Yolculuk ve bölüm sandıkları</b></sub></td><td align="center" width="25%"><img src="docs/store/final/tr_04.png" width="210"><br><sub><b>Kelime anlamları</b></sub></td></tr>
<tr><td align="center" width="25%"><img src="docs/store/final/tr_05.png" width="210"><br><sub><b>Haftalık görevler</b></sub></td><td align="center" width="25%"><img src="docs/store/final/tr_06.png" width="210"><br><sub><b>11 tema</b></sub></td><td align="center" width="25%"><img src="docs/store/final/tr_07.png" width="210"><br><sub><b>Oyun Modları</b></sub></td><td align="center" width="25%"><img src="docs/store/final/tr_08.png" width="210"><br><sub><b>İpuçları</b></sub></td></tr>
</table>

---

## Oyun modları

Ana Sayfa → **Oyun Modları** iki bölüm açar.

**Serbest Oyun** · açtığın her kelime uzunluğunda (4, 5, 6 ve 7 harf) sınırsız oyun.

**Kelime Zinciri** · her kelime bir öncekinin son harfiyle başlar.

| Mod | Kurallar | Ödül |
|---|---|---|
| **Günlük Zincir** | Günde bir deneme, herkese aynı başlangıç. 90 sn, her kelime +3 sn. Paylaşılabilir sonuç. | 30 altın |
| **Klasik** | 4 yeni kelime ekle, süre yok. | 15 altın |
| **Süreli** | 90 sn, her geçerli kelime +3 sn. | puan ÷ 10, en çok 40 |
| **Sonsuz** | 3 can; listede olmayan veya tekrar eden kelime 1 can götürür. | puan ÷ 10, en çok 40 |
| **Bilgisayara Karşı** | Sırayla oyna, hamle başına 15 sn, 3 hata hakkı. | galibiyette 25 altın |

Zincir ödülleri günde en fazla 120 altınla sınırlıdır. İpucu 1 ipucu jetonuna mal olur ve Günlük Zincir'de kapalıdır.

---

## Mimari

```mermaid
flowchart LR
    UI["AppUI<br/>screens, popups, UIKit"] --> Core
    Game["Game managers<br/>grid, keyboard, hints"] --> Core
    UI --> Services["Services<br/>Analytics, Ads, IAP, Share"]
    Core["Wordys.Core<br/>pure C#, no Unity"] --> Save[("save.json")]
    Tests["Tests~<br/>NUnit"] -. "dotnet test" .-> Core
```

- **`Wordys.Core`** kuralları, puanlamayı, ekonomiyi ve kayıt verisini Unity'ye bağımlı olmayan saf C# olarak tutar; bu yüzden `dotnet test` ile birim testlenir.
- **`AppUI`** her ekranı ve pencereyi küçük bir arayüz kitiyle kodda kurar; tema, dil ve ekran boyutu tutarlı kalır.
- **Servisler** (Firebase Analytics, AdMob, Unity IAP, paylaşım) oyun kurallarından ayrıdır.
- **Kayıt** tek bir JSON dosyasıdır; yüklenirken düzeltilir, eski kayıtlar çalışmaya devam eder. Uyumluluğun kendi test örnekleri vardır.

```
Assets/Scripts/Core/     Kurallar, ekonomi ve kayıt verisi (saf C#, testlerle ortak)
Assets/Scripts/AppUI/    Ekranlar, pencereler ve arayüz kiti
Assets/Scripts/DevTools/ Yalnız geliştirmede kullanılan ekran görüntüsü ve özellik turları
Assets/Resources/Words/  Dil başına kelime listeleri
Tests~/                  Çekirdek için NUnit testleri
tools/                   Kelime listesi üretici, derleme ve analitik denetimleri
docs/                    Planlar, görev kartları, analitik olaylar, mağaza metinleri
```

**Kalite denetimleri**

| Denetim | Komut |
|---|---|
| Çekirdek kurallar ve kayıt uyumluluğu | `dotnet test Tests~/Wordys.Core.Tests` |
| Gönderilen her analitik olay belgelenmiş mi | `python tools/check_analytics.py` |
| Unity'yi açmadan oyun kodunu derle | `python tools/unity_compile_check.py` |

---

## Başlarken

1. Depoyu klonla.
2. Klasörü **Unity Hub**'a ekle ve **Unity 6000.3.8f1** ile aç.
3. `Assets/Scenes/GameScene` sahnesini açıp Play'e bas.

> `google-services.json` ve yayın anahtar deposu (keystore) depoda yoktur. Analitik ve imzalı yayın sürümü için kendinizinkini eklemeniz gerekir.

---

## Belgeler

| Belge | İçeriği |
|---|---|
| [`docs/PROJE-PLANI.md`](docs/PROJE-PLANI.md) | Sprintler, görev kartları ve iş bölümü |
| [`docs/NEREDE-KALDIK.md`](docs/NEREDE-KALDIK.md) | Süren ilerleme günlüğü ve kararlar |
| [`docs/analitik-olaylar.md`](docs/analitik-olaylar.md) | Tüm analitik olaylar ve altın kaynakları |
| [`docs/ekonomi-simulasyonu.md`](docs/ekonomi-simulasyonu.md) | Altın ekonomisi simülasyonu |
| [`docs/release-checklist.md`](docs/release-checklist.md) | Yayın adımları |
| [`docs/store/listing.md`](docs/store/listing.md) | Mağaza metinleri (TR / EN) |

---

## Durum

Android yayını hazırlanıyor. Sürüm 1.0; yolculuk, günün kelimesi, temalar ve Kelime Zinciri üzerine kurulu. Sıradaki: 1.0.1 cilası ve cihaz geri bildirimleri, ardından yeni Kelime Zinciri içeriği.

---

<div align="center">

**Umut Yeşilyurt** · Oyun Geliştirici
[GitHub](https://github.com/Umutys61)

</div>
