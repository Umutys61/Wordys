# Kelime Haznesi Genişletme Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Türkçe cevap listelerini ~2.000'den ~5.000'e çıkarmak, sözlükte eksik günlük kök kelimeleri tahmin olarak kabul etmek ve Kelime Zinciri rakibinin bütün cevaplardan seçmesini sağlamak.

**Architecture:** Listeler `tools/wordlists/build_wordlists.py` ile üretilir. Cevap dosyası = eski cevaplar aynı sırada (sabit önek) + yeni, gözden geçirilmiş kelimeler sonda. Elle yazılmış ek kabul listesi betikte durur. Rakibin seçimi `WordChainRound.PlayComputer` içinde değişir.

**Tech Stack:** Python 3 (`python -I`), C# / NUnit (`dotnet test` in `Tests~/Wordys.Core.Tests`), Unity 6000.3.8f1.

**Spec:** `docs/superpowers/specs/2026-12-03-kelime-haznesi-design.md`

## Global Constraints

- Yalnızca Türkçe listeler değişir. `Assets/Resources/Words/en/*` ve iki dilin `daily_5.txt` dosyası bayt bayt aynı kalır.
- Türkçe cevap hedefi 4/5/6/7 harf: 900 / 1.700 / 1.400 / 1.000. Bunlar üst sınır. Uygun aday azsa liste kısa kalır.
- Mevcut cevapların sırası korunur: yeni `answers_n.txt` dosyasının ilk 350 / 700 / 550 / 400 satırı bugünkü dosyayla aynıdır.
- Yasaklı / argo / cinsel / hakaret / karanlık konu / içki-kumar / dini ifade, özel isim, çekimli biçim ve yanlış yazım kuralları aynen geçerli.
- Çekimli biçimler (EVLER, GELDİ, BENİM, OLDU) ve özel isimler (ALYA, REMZİ) hiçbir listeye eklenmez.
- 5 harfte yaklaşık 1.800. sıradan sonrası gibi çok bilinmeyen kelimeler (AJİTE, GREFT, EBLEH) cevap olmaz.
- Ek kabul listesi elle yazılır, `SOURCES.md` kuralı geçerli: sıklık listesinden kelime kopyalanmaz, yalnızca eksik bulmak için taranır.
- Commit mesajlarında Claude imzası / Co-Authored-By yok (Umut kuralı).

## Review Focus

1. **Eski kayıtlar:** Yarım kalmış turda `CurrentWord` eski listede olan oyuncu, yeni listeyle de aynı kelimeyle devam eder. Önek korunduğu için böyle olur. Testi Task 1'de (önek testi).
2. **İsim gibi kelimeler:** Yeni cevaplarda Zemberek `person-names.dict` içindeki bir ad (KEREM, ASLI vb.) yalnızca elle izin verilmişse bulunur. Betik denetimi Task 2'de.
3. **Yasaklı kökün türevi:** Yeni cevap ya da ek kelime engelli bir kelimeyle başlıyorsa (SEKS…, PORNO…, AMCIK…) cevap olmaz. Betik denetimi Task 2'de.
4. **Rakip hep 4 harfli seçiyor:** Rakip her uzunluktan kelime söyler. Testi Task 4'te.
5. **Ek kelime çekimli çıkarsa:** Ek kabul listesindeki bir kelime mevcut bir kökün çekimiyse betik hata verir. Denetim Task 3'te.

---

### Task 1: Üretici sabit önek + yeni hedefler

**Files:**
- Modify: `tools/wordlists/build_wordlists.py` (`TARGETS`, `answers()`)
- Create: `Tests~/Wordys.Core.Tests/Fixtures/tr_answers_v1/answers_{4,5,6,7}.txt` (bugünkü dosyaların kopyası)
- Modify: `Tests~/Wordys.Core.Tests/Wordys.Core.Tests.csproj` (fixture klasörü çıktıya kopyalanır)
- Test: `Tests~/Wordys.Core.Tests/WordListParserTests.cs`

**Interfaces:**
- Produces: `TARGETS = {"tr": {4: 900, 5: 1700, 6: 1400, 7: 1000}, "en": {4: 350, 5: 700, 6: 550, 7: 400}}`, `V1_TARGETS = {4: 350, 5: 700, 6: 550, 7: 400}`, `answers(lang, ranked, n) -> list[str]`.

- [ ] **Step 1: Fixture'ı oluştur.** Bugünkü 4 dosyayı `Tests~/Wordys.Core.Tests/Fixtures/tr_answers_v1/` klasörüne kopyala. Csproj'a `<None Include="Fixtures/tr_answers_v1/*.txt" CopyToOutputDirectory="PreserveNewest" />` ekle; mevcut Fixtures satırı bunu zaten kapsıyorsa ekleme.
- [ ] **Step 2: Failing test yaz.**

```csharp
[TestCase(4, 350, 900)] [TestCase(5, 700, 1700)] [TestCase(6, 550, 1400)] [TestCase(7, 400, 1000)]
public void TurkishAnswersKeepTheV1OrderAndGrow(int length, int v1Count, int target)
{
    // v1 = Fixtures/tr_answers_v1/answers_{length}.txt, now = ChainAnswers/tr/answers_{length}.txt (parsed, Turkish)
    Assert.That(now.Take(v1Count), Is.EqualTo(v1));
    Assert.That(now.Count, Is.GreaterThan(v1Count).And.LessThanOrEqualTo(target));
    Assert.That(now.Distinct().Count(), Is.EqualTo(now.Count));
}
```

- [ ] **Step 3: Çalıştır, başarısız olmalı.** `cd Tests~/Wordys.Core.Tests && dotnet test --filter TurkishAnswersKeepTheV1OrderAndGrow`. Beklenen: `GreaterThan` koşulunda FAIL.
- [ ] **Step 4: `answers()` değiştir.** `old = ranked[n][:V1_TARGETS[n]]`, late kelimeler `old` içinde sona alınır (bugünkü davranış). `new = ranked[n][V1_TARGETS[n]:TARGETS[lang][n]]`, `new` içindeki late kelimeler de `new` sonuna alınır. Dönüş `old + new`. İngilizce için `TARGETS["en"] == V1_TARGETS`, yani `new` boştur. `write_review` `answers("tr", …)` kullanmaya devam eder.
- [ ] **Step 5: Üret ve doğrula.** `python -I tools/wordlists/build_wordlists.py`, ardından `git diff --stat Assets/Resources/Words/en Assets/Resources/Words/tr/daily_5.txt` boş olmalı. Test tekrar: PASS.
- [ ] **Step 6: Commit.** Bu adımda commit atılmaz. Gözden geçirilmemiş kelimeler Task 2 bitmeden commit'e girmez; Task 1 ile Task 2 tek commit olur.

### Task 2: Yeni cevapları gözden geçirme + isim/kök denetimi

**Files:**
- Modify: `tools/wordlists/build_wordlists.py` (yeni kümeler + denetim)
- Create: `docs/wordlists/tr_yeni_cevaplar.md` (Umut'a okunacak liste, betik üretir)

**Interfaces:**
- Consumes: Task 1 `answers()`.
- Produces: `TR_ANSWER_REVIEW_BLOCK_2: set[str]` (yalnızca cevaptan çıkar), `TR_AUDIT_BLOCK` ekleri (her listeden çıkar), `TR_NAME_OK: set[str]` (isim listesinde olup cevap olabilecek sözlük kelimeleri), `TR_ANSWER_LATE` ekleri.

- [ ] **Step 1: Denetimi ekle.** `build_turkish()` içinde `zemberek/person-names.dict` başlıkları `tr_upper` ile okunur. `emit()` öncesinde iki koşul `SystemExit` ile durdurur. (a) Yeni bir cevap `person-names` içinde ama `TR_NAME_OK` içinde değil. (b) Yeni bir cevap ya da ek kelime `TR_EXTRA_BLOCK ∪ TR_AUDIT_BLOCK ∪ blocklist` içindeki 4+ harfli bir kelimeyle başlıyor ve `TR_PREFIX_OK` içinde değil. İkisinde de kelimeler listelenir.
- [ ] **Step 2: Çalıştır.** Denetim büyük olasılıkla kelime listeleriyle durur. Her kelimeye karar ver: gerçek sözlük kelimesi ise `TR_NAME_OK` / `TR_PREFIX_OK`, değilse `TR_ANSWER_REVIEW_BLOCK_2`.
- [ ] **Step 3: Elle okuma.** Her uzunlukta yeni bölümü (5 harfte ~1.000 kelime) baştan sona oku. Şunlar `TR_ANSWER_REVIEW_BLOCK_2` kümesine girer: uygunsuz, argo, hakaret, karanlık konu, içki-kumar, dini ifade, çekimli, yanlış yazım, kısaltma, çok bilinmeyen (AJİTE / GREFT / EBLEH düzeyi). Oyuna uygun ama ağır kelimeler `TR_ANSWER_LATE` kümesine eklenir. Her kelime listeden çıkınca yerine sıradaki aday geçer; denetim temiz bitene ve yeni bölüm baştan sona okunana kadar Step 2-3 tekrarlanır.
- [ ] **Step 4: Liste belgesi.** `write_review` yanında `docs/wordlists/tr_yeni_cevaplar.md` yazılır: her uzunlukta yalnızca yeni kelimeler, satır başına 15. Uzunluk başına sayı ve "çıkarılanlar" sayısı da yazılır.
- [ ] **Step 5: Doğrula.** `python -I tools/wordlists/build_wordlists.py` hatasız biter. `dotnet test` tamamen geçer (Task 1 testi dahil). `python -I tools/definitions/daily_audit.py` takvim satırlarını değiştirmez.
- [ ] **Step 6: Commit.** Liste dosyaları, betik, fixture, test, belge birlikte: `git commit -m "Türkçe cevaplar ~5.000: eski sıra korunur, yeniler gözden geçirildi"`.

### Task 3: Elle yazılmış ek kabul listesi

**Files:**
- Modify: `tools/wordlists/build_wordlists.py` (`TR_EXTRA_ALLOWED`, `emit` / `emit_chain_words`)
- Test: `Tests~/Wordys.Core.Tests/WordListParserTests.cs`

**Interfaces:**
- Produces: `TR_EXTRA_ALLOWED: list[str]`. 4-7 harfliler `allowed_n.txt` içine, diğer uzunluklar `chain_extra.txt` içine girer, cevaplara girmez.

- [ ] **Step 1: Failing test yaz.**

```csharp
[Test]
public void TurkishListsAcceptEverydayRootsButNotInflectionsOrNames()
{
    // all = union of tr allowed_4..7 + chain_extra (Turkish parse)
    Assert.That(all, Does.Contain("ABİ").And.Contain("SELFİ"));
    Assert.That(all, Has.None.Matches<string>(w => w is "EVLER" or "GELDİ" or "BENİM" or "OLDU" or "ALYA" or "REMZİ"));
}
```

- [ ] **Step 2: Çalıştır, başarısız olmalı.** `dotnet test --filter TurkishListsAcceptEverydayRootsButNotInflectionsOrNames`. Beklenen: ABİ eksik olduğu için FAIL.
- [ ] **Step 3: Eksik tarama (geçici, scratchpad'de).** Sıklık listesinin ilk 30.000 kelimesinden hiçbir listede olmayanlar çıkarılır. Bunlardan `tr_stems` / `tr_verb_form` ile çekim sayılanlar ve `person-names` / `proper*.dict` içinde olanlar atılır. Kalanlar okunur ve gerçek kök kelimeler (ABİ, SELFİ…) `TR_EXTRA_ALLOWED` kümesine elle yazılır. Tarama betiği depoya girmez.
- [ ] **Step 4: Üreticiyi bağla.** `TR_EXTRA_ALLOWED` kelimeleri `tr_upper` ile büyütülür ve blok / isim / önek denetiminden geçirilir (Task 2 denetimi). Ek olarak bir kelime `tr_stems` ya da `tr_verb_form` ile mevcut bir kökün çekimi çıkarsa `SystemExit`.
- [ ] **Step 5: Üret ve test et.** `python -I tools/wordlists/build_wordlists.py && cd Tests~/Wordys.Core.Tests && dotnet test`. Beklenen: hepsi PASS.
- [ ] **Step 6: Commit.** `git commit -m "Türkçe: sözlükte eksik günlük kökler tahmin olarak kabul"`.

### Task 4: Zincir rakibi bütün cevaplardan seçer

**Files:**
- Modify: `Assets/Scripts/Core/WordChainRound.cs:98-105`
- Test: `Tests~/Wordys.Core.Tests/WordChainTests.cs`

**Interfaces:**
- Consumes: `PlayComputer(ILookup<char,string> answers, Random rng)` (imza değişmez). Lookup içinde her uzunluk sıklık sırasında, uzunluklar 4→7 arka arkaya gelir.
- Produces: aynı imza. Seçim kuralı: `preferred` (nadir-son mantığı aynı) uzunluğa göre gruplanır. Var olan uzunluklardan biri eşit olasılıkla seçilir. O uzunlukta `index = (int)(count * u * u)` ile kelime alınır (`u = rng.NextDouble()`); böylece yaygın kelimeler daha olası olur.

- [ ] **Step 1: Failing test yaz.**

```csharp
[Test]
public void ComputerUsesEveryLengthAndFavoursCommonWords()
{
    // pool: for each length 4..7, 50 words "K" + length-specific filler, all starting with 'K', none ending in a rare letter;
    // 2000 rounds, each new Versus round from a fixed starter ending in 'K', rng = new Random(seed) per round
    Assert.That(lengthsPicked.Keys, Is.EquivalentTo(new[] { 4, 5, 6, 7 }));
    Assert.That(lengthsPicked.Values.Min(), Is.GreaterThan(2000 * 0.15));
    Assert.That(firstHalfPicks, Is.GreaterThan(secondHalfPicks));   // within each length's ranked order
    Assert.That(distinctPicked, Is.GreaterThan(100));
}
```

- [ ] **Step 2: Çalıştır, başarısız olmalı.** `dotnet test --filter ComputerUsesEveryLengthAndFavoursCommonWords`. Beklenen: yalnızca 4 harf seçildiği için FAIL.
- [ ] **Step 3: Seçimi değiştir.** Interfaces'teki kural. "Keep the five shortest" yorumu yeni kurala göre güncellenir.
- [ ] **Step 4: Bütün testler.** `dotnet test`. Beklenen: yeni test ve mevcut `ComputerSkipsUsedWords…` / `VersusComputerLoses…` testleri PASS.
- [ ] **Step 5: Commit.** `git commit -m "Kelime Zinciri: bilgisayar her uzunluktan, yaygın kelimeye ağırlık vererek seçer"`.

### Task 5: Anlamlar, denetimler, oyunda doğrulama

**Files:**
- Modify: `Assets/Resources/Words/tr/definitions.txt` (üretici), gerekirse `tools/definitions/overrides_tr.txt`
- Modify: `docs/NEREDE-KALDIK.md`, `docs/wordlists/SOURCES.md` (ek kabul listesi satırı)

- [ ] **Step 1: Anlamları üret.** `python -I tools/definitions/build_definitions.py --tr-only` (önbellek `tools/definitions/cache`). Çıktıdaki TR kapsama oranı not edilir. Yeni cevapların anlamları göz gezdirilerek okunur. Cinsel ya da yanlış anlamlar `overrides_tr.txt` ile düzeltilir (PATATES / BENZİN örneği).
- [ ] **Step 2: Denetimler.** `python -I tools/check_release.py --last-code 2` (HATA 0), `python -I tools/check_localization.py` (0 hata), `cd Tests~/Wordys.Core.Tests && dotnet test` (hepsi PASS).
- [ ] **Step 3: Oyunda doğrula.** `BuildScript.BuildWindowsTour` → `Builds/WinTour/Wordys.exe`. Önce PC kaydı (`%USERPROFILE%/AppData/LocalLow/DefaultCompany/Wordys/save.json*`) scratchpad'e yedeklenir. Sonra `-wordysFeatures <klasör>` (3 çalıştırma) ve `-wordysRelease <klasör>` (2 çalıştırma) çalıştırılır ve kayıt geri yüklenir. Beklenen: 0 FAIL, zincir açılışında hata yok.
- [ ] **Step 4: Belgeler + commit.** `SOURCES.md` içine "Turkish extra accepted words: hand-written in the script" satırı eklenir. `NEREDE-KALDIK.md` sayılarla güncellenir. `git commit -m "Yeni Türkçe cevapların anlamları; belgeler"`.
- [ ] **Step 5: Umut'a sun.** `docs/wordlists/tr_yeni_cevaplar.md`, sayılar ve anlam kapsamı Umut'a verilir. AAB 1.0.1 kod 3 Umut onayından sonra derlenir; bu plana dahil değil.
