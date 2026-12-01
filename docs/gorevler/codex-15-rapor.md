# Görev 15 · Beş ve altı harfli cevap listelerinin kalite taraması

Dal `codex/bes-harf-listesi` · İncelenen liste sürümü `fce433c`

Dört cevap listesindeki 2.500 kelimenin tamamını inceledim. İlk 150’şer sırada 18 bulgu var. Toplam 115 kelimenin 32’si için **çıkar**, 83’ü için **sona taşı** önerdim. Sıralar dosyadaki ilk kelimeyi 1 kabul eder. Tablolarda ilk 150 içindeki sıralar kalın yazıldı.

| Dil | Harf | Taranan | İlk 150’de işaretli | Çıkar | Sona taşı | Toplam işaretli |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| TR | 5 | 700 | 5 | 8 | 24 | 32 |
| TR | 6 | 550 | 6 | 9 | 28 | 37 |
| EN | 5 | 700 | 4 | 7 | 17 | 24 |
| EN | 6 | 550 | 3 | 8 | 14 | 22 |
| **Toplam** | | **2.500** | **18** | **32** | **83** | **115** |

## Ölçütler ve öne çıkan bulgular

- **Çıkar** önerisi yalnızca cevap havuzuna yöneliktir. Doğrudan hakaretler, bazı ağır temalar, bağımsız kullanımın baskın olmadığı çekimler, kullanılabilir tek biçime indirilen yazım ikilileri ve Türkçede yaygınlaşmamış yabancı biçimler bu gruptadır. **Sona taşı** önerisi, oyun çerçevesinde kabul edilebilir ancak erken turlarda karşılaşılması istenmeyen sözcükler içindir. Seyreklik ve yaşa uygunluk değerlendirmeleri editoryaldir. Frekans sırası altyazı kullanımından geldiği için çocukların sözcüğü tanıma olasılığına doğrudan karşılık gelmez. [Liste kaynakları](../wordlists/SOURCES.md)
- **TR çekimleri ve yazım.** Beş ve altı harf listelerinin ikisinde de `-LAR/-LER` ile biten cevap sayısı sıfır. `ALACAK` (#40), `İÇECEK` (#102) ve `AÇACAK` (#252) oyunun sözlüğünde bağımsız isim anlamıyla yer alıyor. `SENEYE` de kayıtlı `gelecek yıl` anlamıyla kullanılan kalıplaşmış bir zarf. `MAKİNA` (#492) yerine aynı listede bulunan standart `MAKİNE` (#122) kalsın. Oyunun düzeltme işareti normalizasyonundan gelen biçimler ve `PİZZA` gibi yerleşik alıntılar korunabilir. [TR oyun sözlüğü](../../Assets/Resources/Words/tr/definitions.txt) · [TDK makine maddesi](https://sozluk.gov.tr/kelime/makine)
- **EN çekimleri ve özel ad.** Beş harfte `-S/-ED/-ING` ile biten sırasıyla 17/3/4, altı harfte 13/3/2 kelime var. Bunlar son harf eşleşmeleridir. Örneğin `CLASS`, `SPEED`, `THING` ve `SERIES` bu kalıplara düşen sözlük biçimleridir. Süzgeçten kaçan örnekler arasında `LEAST`, `WORST` ve `LATEST` üstünlük biçimleri ile `FROZEN` ve `PROVEN` ortaçları var. `PEOPLE` (#2) bağımsız “halk” anlamına da sahip, ancak oyundaki anlamı `PERSON` sözcüğünün çoğulu. `AUGUST` (#341) için oyunda verilen anlam ay adı. `POLISH` ise bağımsız “parlatmak” anlamıyla kalabilir. [EN oyun sözlüğü](../../Assets/Resources/Words/en/definitions.txt) · [Cambridge people](https://dictionary.cambridge.org/dictionary/english/people) · [Cambridge August](https://dictionary.cambridge.org/us/dictionary/english/august)
- **EN yazım ikilileri.** Yaygın Britanya/ABD eşlerini sıralı listeler arasında çapraz kontrol ettim. `COLOR/COLOUR`, `CENTER/CENTRE`, `HARBOR/HARBOUR` ve `METER/METRE` örneklerinde yalnızca ABD biçimi cevapta. Mevcut iki biçimli bulgu `BLOND` (5 harf, #634) / `BLONDE` (6 harf, #376). İkisi de aynı saç rengini anlatabiliyor. Bu varyant katı bir Britanya/ABD ayrımı göstermese de tek cevap biçimi olarak `BLOND` kalsın. [Cambridge yazım karşılaştırması](https://dictionary.cambridge.org/us/grammar/british-grammar/plurals) · [Cambridge blonde](https://dictionary.cambridge.org/us/dictionary/english/blonde)
- **Yaş ve sıralama.** `KATİL`, `İNFAZ`, `OTOPSİ`, `ABUSE` ve `KIDNAP` için çıkarma önerdim. `KAN` anlamındaki `BLOOD` veya metal anlamı da olan `KURŞUN` gibi bağlama göre değişen genel sözcükler için sona taşıma önerdim. `BINGO` bahissiz de oynanabildiği için bu ikinci grupta. `RADAR` ve `LASER` gibi sözlükleşmiş kısaltmalar günlük kullanımda bağımsız sözcük olarak kalabilir. Önceki elemenin yaklaşımı karşılaştırma için kullanıldı. [Mevcut üretici kuralları](../../tools/wordlists/build_wordlists.py)

## İşaretli kelimeler

### TR · 5 harf

| Kelime | Dil | Harf | Sıra | Neden | Öneri |
| --- | --- | ---: | ---: | --- | --- |
| `LANET` | TR | 5 | **10** | Hassas | çıkar |
| `SAVAŞ` | TR | 5 | **40** | Hassas | sona taşı |
| `KATİL` | TR | 5 | **79** | Hassas | çıkar |
| `PEDER` | TR | 5 | **111** | Seyrek | sona taşı |
| `BOMBA` | TR | 5 | **130** | Hassas | sona taşı |
| `REZİL` | TR | 5 | 247 | Argo | sona taşı |
| `MERMİ` | TR | 5 | 254 | Hassas | sona taşı |
| `ZEHİR` | TR | 5 | 282 | Hassas | sona taşı |
| `ALÇAK` | TR | 5 | 288 | Argo | sona taşı |
| `EVVEL` | TR | 5 | 298 | Seyrek | sona taşı |
| `MÖSYÖ` | TR | 5 | 301 | Seyrek | sona taşı |
| `İBLİS` | TR | 5 | 329 | Hassas | sona taşı |
| `DAYAK` | TR | 5 | 333 | Hassas | çıkar |
| `MEZAR` | TR | 5 | 350 | Hassas | sona taşı |
| `KAÇIK` | TR | 5 | 354 | Hakaret | çıkar |
| `AMBER` | TR | 5 | 390 | Seyrek | sona taşı |
| `TÜFEK` | TR | 5 | 395 | Hassas | sona taşı |
| `TANIŞ` | TR | 5 | 428 | Seyrek | sona taşı |
| `YAVER` | TR | 5 | 443 | Seyrek | sona taşı |
| `PAPEL` | TR | 5 | 447 | Argo | sona taşı |
| `MÜHİM` | TR | 5 | 454 | Seyrek | sona taşı |
| `SAKAT` | TR | 5 | 465 | Hassas | çıkar |
| `İNFAZ` | TR | 5 | 466 | Hassas | çıkar |
| `VELET` | TR | 5 | 478 | Hakaret | çıkar |
| `AYIRT` | TR | 5 | 483 | Seyrek | sona taşı |
| `SISKA` | TR | 5 | 543 | Hassas | çıkar |
| `FİDYE` | TR | 5 | 545 | Hassas | sona taşı |
| `MALİK` | TR | 5 | 623 | Seyrek | sona taşı |
| `BELEŞ` | TR | 5 | 641 | Argo | sona taşı |
| `TABUT` | TR | 5 | 649 | Hassas | sona taşı |
| `MAYIN` | TR | 5 | 658 | Hassas | sona taşı |
| `GICIK` | TR | 5 | 676 | Argo | sona taşı |

### TR · 6 harf

| Kelime | Dil | Harf | Sıra | Neden | Öneri |
| --- | --- | ---: | ---: | --- | --- |
| `TEĞMEN` | TR | 6 | **53** | Seyrek | sona taşı |
| `KURŞUN` | TR | 6 | **73** | Hassas | sona taşı |
| `ŞİDDET` | TR | 6 | **110** | Hassas | sona taşı |
| `CENAZE` | TR | 6 | **115** | Hassas | sona taşı |
| `ŞİŞMAN` | TR | 6 | **126** | Hassas | çıkar |
| `SOYGUN` | TR | 6 | **148** | Hassas | sona taşı |
| `TRAVMA` | TR | 6 | 177 | Hassas | sona taşı |
| `ŞANTAJ` | TR | 6 | 188 | Hassas | sona taşı |
| `VAFTİZ` | TR | 6 | 200 | Seyrek | sona taşı |
| `BUDALA` | TR | 6 | 219 | Hakaret | çıkar |
| `TAKDİM` | TR | 6 | 228 | Seyrek | sona taşı |
| `OTOPSİ` | TR | 6 | 232 | Hassas | çıkar |
| `REHİNE` | TR | 6 | 245 | Hassas | sona taşı |
| `ZİYADE` | TR | 6 | 256 | Seyrek | sona taşı |
| `ŞAPŞAL` | TR | 6 | 270 | Hakaret | çıkar |
| `EZİYET` | TR | 6 | 286 | Hassas | sona taşı |
| `PSİŞİK` | TR | 6 | 334 | Seyrek | sona taşı |
| `TEŞKİL` | TR | 6 | 338 | Seyrek | sona taşı |
| `YEGANE` | TR | 6 | 368 | Seyrek | sona taşı |
| `SÜVARİ` | TR | 6 | 373 | Seyrek | sona taşı |
| `PİYADE` | TR | 6 | 434 | Seyrek | sona taşı |
| `TEMYİZ` | TR | 6 | 437 | Seyrek | sona taşı |
| `FAŞİST` | TR | 6 | 449 | Hassas | çıkar |
| `MEÇHUL` | TR | 6 | 455 | Seyrek | sona taşı |
| `HANÇER` | TR | 6 | 459 | Hassas | sona taşı |
| `TAHLİL` | TR | 6 | 473 | Seyrek | sona taşı |
| `PEKİYİ` | TR | 6 | 482 | Seyrek | sona taşı |
| `MAKİNA` | TR | 6 | 492 | Yazım | çıkar |
| `ŞAHİKA` | TR | 6 | 493 | Seyrek | sona taşı |
| `PLANET` | TR | 6 | 497 | Yabancı | çıkar |
| `SİNYOR` | TR | 6 | 510 | Seyrek | sona taşı |
| `MASTER` | TR | 6 | 511 | Yabancı | çıkar |
| `TASVİR` | TR | 6 | 514 | Seyrek | sona taşı |
| `MÜDDET` | TR | 6 | 517 | Seyrek | sona taşı |
| `VAZİFE` | TR | 6 | 518 | Seyrek | sona taşı |
| `ALAMET` | TR | 6 | 544 | Seyrek | sona taşı |
| `DRAGON` | TR | 6 | 550 | Yabancı | çıkar |

### EN · 5 harf

| Kelime | Dil | Harf | Sıra | Neden | Öneri |
| --- | --- | ---: | ---: | --- | --- |
| `DEATH` | EN | 5 | **36** | Hassas | sona taşı |
| `CRAZY` | EN | 5 | **37** | Argo | sona taşı |
| `LEAST` | EN | 5 | **46** | Çekim | çıkar |
| `BLOOD` | EN | 5 | **52** | Hassas | sona taşı |
| `WORST` | EN | 5 | 165 | Çekim | çıkar |
| `GRAVE` | EN | 5 | 279 | Hassas | sona taşı |
| `WOUND` | EN | 5 | 287 | Hassas | sona taşı |
| `CURSE` | EN | 5 | 335 | Hassas | sona taşı |
| `LOSER` | EN | 5 | 336 | Hakaret | çıkar |
| `CHICK` | EN | 5 | 350 | Argo | sona taşı |
| `SLAVE` | EN | 5 | 355 | Hassas | çıkar |
| `ABUSE` | EN | 5 | 444 | Hassas | çıkar |
| `RIFLE` | EN | 5 | 459 | Hassas | sona taşı |
| `DROWN` | EN | 5 | 504 | Hassas | sona taşı |
| `BINGO` | EN | 5 | 509 | Hassas | sona taşı |
| `DUMMY` | EN | 5 | 546 | Hakaret | çıkar |
| `CREEP` | EN | 5 | 557 | Argo | sona taşı |
| `FATAL` | EN | 5 | 567 | Hassas | sona taşı |
| `CORPS` | EN | 5 | 595 | Seyrek | sona taşı |
| `HOWDY` | EN | 5 | 620 | Argo | sona taşı |
| `BELLE` | EN | 5 | 628 | Seyrek | sona taşı |
| `REHAB` | EN | 5 | 630 | Kısaltma | çıkar |
| `MAFIA` | EN | 5 | 636 | Hassas | sona taşı |
| `CHOKE` | EN | 5 | 672 | Hassas | sona taşı |

### EN · 6 harf

| Kelime | Dil | Harf | Sıra | Neden | Öneri |
| --- | --- | ---: | ---: | --- | --- |
| `PEOPLE` | EN | 6 | **2** | Çekim | çıkar |
| `WEAPON` | EN | 6 | **94** | Hassas | sona taşı |
| `BULLET` | EN | 6 | **139** | Hassas | sona taşı |
| `INSANE` | EN | 6 | 152 | Hassas | çıkar |
| `POISON` | EN | 6 | 195 | Hassas | sona taşı |
| `LATEST` | EN | 6 | 264 | Çekim | çıkar |
| `FROZEN` | EN | 6 | 314 | Çekim | çıkar |
| `BEHALF` | EN | 6 | 316 | Seyrek | sona taşı |
| `AUGUST` | EN | 6 | 341 | Özelad | çıkar |
| `TRAUMA` | EN | 6 | 356 | Hassas | sona taşı |
| `BLONDE` | EN | 6 | 376 | Varyant | çıkar |
| `BUREAU` | EN | 6 | 430 | Seyrek | sona taşı |
| `COFFIN` | EN | 6 | 441 | Hassas | sona taşı |
| `WARDEN` | EN | 6 | 474 | Seyrek | sona taşı |
| `PAROLE` | EN | 6 | 484 | Seyrek | sona taşı |
| `PISTOL` | EN | 6 | 488 | Hassas | sona taşı |
| `PLAGUE` | EN | 6 | 498 | Hassas | sona taşı |
| `RASCAL` | EN | 6 | 500 | Seyrek | sona taşı |
| `RANSOM` | EN | 6 | 523 | Hassas | sona taşı |
| `PROVEN` | EN | 6 | 528 | Çekim | çıkar |
| `SAVAGE` | EN | 6 | 541 | Hassas | sona taşı |
| `KIDNAP` | EN | 6 | 542 | Hassas | çıkar |

## Engel listesine eklenecek kelimeler

Aşağıdaki bloklar yalnızca **çıkar** satırlarını içerir ve üreticideki mevcut cevap engel kümelerine yapıştırılabilir. **Sona taşı** satırları sıralama değişikliği gerektirir.

### TR · `TR_ANSWER_REVIEW_BLOCK`

```text
LANET KATİL DAYAK KAÇIK SAKAT İNFAZ VELET SISKA
ŞİŞMAN BUDALA OTOPSİ ŞAPŞAL FAŞİST MAKİNA PLANET MASTER
DRAGON
```

### EN · `EN_ANSWER_REVIEW_BLOCK`

```text
LEAST WORST LOSER SLAVE ABUSE DUMMY REHAB PEOPLE
INSANE LATEST FROZEN AUGUST BLONDE PROVEN KIDNAP
```
