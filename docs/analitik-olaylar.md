# Firebase Analytics olay sözlüğü

İlk yazım `3076618` (Codex görev 04); Sprint 2 ve 3 olaylarıyla güncellendi (30 Kas); tema denemesi, Serbest Oyun seçimi ve Kelime Zinciri olayları eklendi (1 Ara). `python tools/check_analytics.py` sonucu **27 olay adı, 35 çağrı, 20 altın etiketi ve 0 hata**. Dört dinamik altın ifadesi aşağıdaki sabit kaynak ve harcama etiketlerini ileten sarmalayıcılardır. Dinamik olay adı veya parametre adı bulunmadı.

Denetim, Firebase Android ad ve parametre sınırlarını, Google Analytics mobil ayrılmış adlarını ve görev kartındaki `app_open`, `ad_impression`, `screen_view` adlarını uygular. Son üçü Firebase'in tanımladığı kullanım biçimlerinde ayrıca desteklenir. [Firebase Android sınırları](https://firebase.google.com/docs/reference/android/com/google/firebase/analytics/FirebaseAnalytics#logEvent(java.lang.String,android.os.Bundle)) · [Firebase Android olay adları](https://firebase.google.com/docs/reference/android/com/google/firebase/analytics/FirebaseAnalytics.Event) · [Google Analytics adlandırma](https://support.google.com/analytics/answer/13316687?hl=en)

Geçici bir kaynak kopyasına 41 karakterli olay adı eklendiğinde betik ilgili dosya ve satırı yazdı, çıkış kodu **1** oldu. Geçici örnekte 26 parametre, 101 karakterlik sabit değer, yasak ön ek ve boş altın etiketi de yakalandı.

## Olaylar

Tablodaki kaynak yolları `Assets/Scripts/` ile başlar. Firebase katmanı Boole değerlerini 1 veya 0 olarak gönderir.

| Olay | Ne zaman gönderilir | Parametre ve örnek | Kaynak |
| --- | --- | --- | --- |
| `ad_interstitial` | Seviye sonunda geçiş reklamı gösterildiğinde. | `level=20` | `PopupController.cs:73` |
| `ad_rewarded` | Ödüllü reklam ödülü kazandırdığında. | `kind`: `free_hint`, `extra_guess`, `double_coins`, `chest_double`, `streak_shield`, `archive_day` | `AppUI/GameHud.cs:249`, `GameManager.cs:419`, `Platform/RewardedAds.cs:27` |
| `archive_unlock` | Geçmiş Günün Kelimesi altın veya reklamla açıldığında. | `method=coins` veya `ad` | `AppUI/Popups/DailyArchivePopup.cs:139,146` |
| `daily_archive_end` | Arşiv turu kazanıldığında veya kaybedildiğinde. | `won=true`, `guesses=4` | `GameManager.cs:498` |
| `daily_end` | Bugünün kelimesinin turu bitince. | `won=false`, `guesses=6` | `GameManager.cs:500` |
| `dictionary_open` | İstatistik'te Sözlüğüm sekmesi açıldığında. | `lang=tr`, `words=42` | `AppUI/Screens/StatsScreen.cs:213` |
| `earn_virtual_currency` | Pozitif bir altın hareketi kaydedildiğinde. | `virtual_currency_name=coins`, `value=30`, `source=level_win` | `Platform/Services.cs:45` |
| `free_play_pick` | Oyun Modları penceresinde bir seçeneğe dokunulduğunda. | `mode=length` + `length=5`, veya `mode=word_chain` + `length=0` | `AppUI/Popups/GameModesPopup.cs` |
| `hint_no_coins` | İpucuna altın yetmeyince pencere açıldığında. | `kind=hint_reveal`, `cost=120` | `AppUI/GameHud.cs` |
| `no_coins` | Tema satın almaya (Temalar ya da deneme sonu) altın yetmeyince. | `cost=800` | `AppUI/Popups/NoCoinsPopup.cs` |
| `no_coins_shop` | Altın yetmiyor pencerelerinden mağazaya gidildiğinde. | Parametresiz | `AppUI/Popups/NoCoinsPopup.cs` |
| `leaderboard_open` | İstatistik > Yolculuk'ta Sıralama düğmesine basıldığında. | `signed_in=true` | `AppUI/Screens/StatsScreen.cs` |
| `level_end` | Yolculuk seviyesi veya Serbest Oyun turu sonunda. | `mode=Journey` veya `FreePlay`, `level=20`, `length=4`, `won=true`, `guesses=3` | `GameManager.cs:502` |
| `meaning_shown` | Sonuç penceresinde kelimenin anlamı gösterildiğinde (kayıtlı günlük sonuç yeniden açılınca değil). | `lang=tr`, `won=true` | `AppUI/Popups/ResultPopup.cs:50` |
| `purchase` | İşlem kimliği bulunan mağaza siparişi yeni hak teslim ettiğinde, ürün başına bir kez. | `product=coins_1000` | `Platform/Services.cs:86` |
| `quest_complete` | Haftalık görevin ödülü pencereden alındığında. | `quest=daily_solve`, `reward=200` | `AppUI/Popups/WeeklyQuestsPopup.cs:146` |
| `quest_week_done` | Üç görev alınıp hafta sandığı açıldığında. | Parametresiz | `AppUI/Popups/WeeklyQuestsPopup.cs:159` |
| `spend_virtual_currency` | Başarılı bir altın harcaması kaydedildiğinde. | `virtual_currency_name=coins`, `value=80`, `item_name=hint_reveal` | `Platform/Services.cs:47` |
| `starter_pack_shown` | Başlangıç paketi teklifi ilk kez açıldığında. | Parametresiz | `AppUI/Screens/HomeScreen.cs:214` |
| `starter_pack_tap` | Başlangıç paketi penceresindeki satın alma düğmesine dokunulduğunda. | `place=popup` | `AppUI/Popups/StarterPackPopup.cs:81` |
| `streak_freeze_used` | Seri Kalkanı kaçırılan günde seriyi kurtardığında (Ana Sayfa'da bildirimle birlikte). | `shields=1`, `streak=12` | `AppUI/Screens/HomeScreen.cs:212` |
| `streak_shield_get` | Seri Kalkanı altın veya reklam karşılığında kazanıldığında. | `method=coins` veya `ad` | `AppUI/Popups/DailyArchivePopup.cs:77,84` |
| `theme_trial_bought` | Tema deneme sonucundan satın alınıp açıldığında. | `theme=neon`, `method=coins` veya `store` | `AppUI/Popups/ResultPopup.cs` |
| `theme_trial_buy_tap` | Deneme sonucundaki satın alma düğmesine dokunulduğunda (sonuç ne olursa olsun). | `theme=neon`, `method=coins` veya `store` | `AppUI/Popups/ResultPopup.cs` |
| `theme_trial_end` | Tema denemesi kazanılarak veya son hakla bittiğinde (hak tüketilir). | `theme=cini`, `won=true`, `guesses=4` | `GameManager.cs` |
| `theme_trial_start` | Tema denemesi açıldığında veya sürdürüldüğünde. | `theme=kalp`, `origin=shop` veya `themes`, `resumed=false` | `GameManager.cs` |
| `tutorial_done` | İlk Yolculuk turu (rehberli) bittiğinde, bir kez. | `won=true`, `guesses=4` | `GameManager.cs:479` |
| `tutorial_step` | İlk açılışın her adımında. | `step`: `type`, `colors`, `keepgoing` | `AppUI/FirstRoundGuide.cs:141` |
| `word_chain_end` | Tur tamamlandığında veya ekrandan çıkıldığında, tur başına bir kez. | `lang=tr`, `mode=classic/timed/endless/versus/daily`, `words=3` (eklenen kelime), `complete=false`, `score=17`, `record=true`, `won=true` (yalnız versus) | `AppUI/Screens/WordChainScreen.cs` |
| `word_chain_start` | Yeni bir zincir başladığında. | `lang=en`, `mode=classic/timed/endless/versus/daily` | `AppUI/Screens/WordChainScreen.cs` |
| `word_chain_share` | Günlük Zincir sonucunda Paylaş düğmesine dokunulduğunda. | `mode=daily` | `AppUI/Screens/WordChainScreen.cs` |

## Altın kaynakları ve harcamaları

| Yön | Etiket | Ne zaman | Kaynak |
| --- | --- | --- | --- |
| Giriş | `achievement` | Başarım ödülü alındığında | `Core/Achievements.cs:144` |
| Giriş | `ad_double` | Turun altını reklamla katlandığında | `Core/RewardedRules.cs:21` |
| Giriş | `chest` | Bölüm veya yedinci giriş günü sandığı verildiğinde | `Core/JourneyProgress.cs:38,62`, `AppUI/Popups/DailyRewardPopup.cs:89` |
| Giriş | `chest_double` | Sandığın reklam bonusu verildiğinde | `AppUI/Popups/ChestPopup.cs:102,113` |
| Giriş | `coin_pack` | Altın paketi teslim edildiğinde | `Core/Entitlements.cs:69` |
| Giriş | `daily_win` | Bugünün kelimesi çözüldüğünde | `GameManager.cs:331` |
| Giriş | `free_play_win` | Serbest Oyun turu kazanıldığında | `GameManager.cs:323` |
| Giriş | `word_chain` | Zincir turu ödülü verildiğinde. Yerel gün başına en fazla 120 altın. | `Core/WordChainState.cs` |
| Giriş | `level_win` | Yolculuk seviyesi kazanıldığında | `Core/JourneyProgress.cs:32` |
| Giriş | `login` | Giriş takviminin 1–6. gün ödülü alındığında | `AppUI/Popups/DailyRewardPopup.cs:82` |
| Giriş | `other` | Geliştirme ekran görüntüsü turu altın eklediğinde | `DevTools/ScreenshotTour.cs:100`, varsayılanı `CoinManager.cs:41` |
| Giriş | `quest` | Haftalık görev ödülü alındığında | `Core/QuestRewards.cs:6
25` |
| Giriş | `quest_chest` | Hafta sandığı açıldığında (300 altın + 1 ipucu) | `Core/QuestRewards.cs:6
| Giriş | `length_unlock` | Yeni kelime uzunluğu kutlaması toplandığında (5 harf 100, 6 harf 150, 7 harf 200) | `Core/LengthUnlocks.cs` |
34` |
| Giriş | `starter_pack` | Başlangıç paketi altını teslim edildiğinde | `Core/Entitlements.cs:111` |
| Giriş | `welcome` | Rehberli ilk tur bitince hoş geldin hediyesi (bir kez) | `Core/Onboarding.cs:39` |
| Çıkış | `archive_day` | Arşiv günü altınla açıldığında | `AppUI/Popups/DailyArchivePopup.cs:137` |
| Çıkış | `extra_guess` | Ek tahmin altınla alındığında | `GameManager.cs:358` |
| Çıkış | `hint_eliminate` | Harf eleme ipucu altınla alındığında | `HintManager.cs:55,93` |
| Çıkış | `hint_reveal` | Harf açma ipucu altınla alındığında | `HintManager.cs:55,73` |
| Çıkış | `streak_shield` | Seri Kalkanı altınla alındığında | `Core/DailyProgress.cs:112` |
| Çıkış | `theme` | Altınla satılan tema alındığında | `Core/Themes/ThemeCatalog.cs:75` |

## Kişisel veri kontrolü

İncelenen çağrılarda oyuncunun yazdığı kelimeyi, turun cevabını veya serbest metni gönderen parametre bulunmadı. `guesses` alanı sayısal tahmin adedini taşır. `purchase` olayına ürün kodu gider, siparişin işlem kimliği gönderim koşulunda kullanılır. Reklam ve altın etiketleri kod kaynaklı değerlerdir. Bu inceleme uygulamanın kendi olay çağrılarını kapsar.

## Proje planı §1 karşılaştırması

| Alan | Planda olup bu adla gönderilmeyen olaylar | Kodda görülen karşılık |
| --- | --- | --- |
| Sandık ve başlangıç teklifi | `chest_double`, `starter_offer_view`, `starter_offer_buy` | Sandık için `ad_rewarded.kind` ve `earn_virtual_currency.source` değerleri `chest_double`. Teklif için `starter_pack_shown`, `starter_pack_tap` ve `purchase.product=starter_pack` var. |

İlk açılış, seri koruma ve Sözlüğüm olayları Sprint 2'de, haftalık görev olayları Sprint 3'te plandaki adlarla eklendi.

## İpucu fiyatını veriyle ayarlamak (4 Aralık 2026)

Testçiler birkaç gün oynadıktan sonra bakılacaklar: `level_end` sayısına karşı `spend_virtual_currency` (`item_name=hint_reveal` / `hint_eliminate`),
`hint_no_coins` sıklığı, ardından `ad_rewarded` (`kind=free_hint`) ve `no_coins_shop`. Hedef: reklamsız oyuncuda yaklaşık 5-6 bölümde bir ipucu.
Fiyat ve bölüm ödülü güncelleme yayınlamadan Remote Config `economy` parametresiyle değişir, ör. `{"HintRevealCost":100,"HintEliminateCost":70,"WinBase":6}`.
Başarım, görev ve tema fiyatları bu yolla değişmez.
