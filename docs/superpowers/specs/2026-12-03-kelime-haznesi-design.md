# Kelime haznesi genişletme (tasarım, onay bekliyor)

## Amaç
Umut oynarken kelime sayısını yetersiz buldu: hem normal oyunda hem Kelime Zinciri'nde.

## Bugünkü durum (Türkçe)
- Cevaplar: 4/5/6/7 harf = 350 / 700 / 550 / 400 (toplam 2.000). Süzgeçten geçen aday havuzu: 1.153 / 2.167 / 1.785 / 1.372.
- Kabul edilen tahminler: sözlük kökleri (Zemberek).
- Zincirde bilgisayar her harf için aynı en kısa 5 adaydan seçiyor; pratikte yaklaşık 140 kelime söylüyor.

## Yaklaşımlar
- A. Yalnızca bilgisayarı çeşitlendirmek: küçük ve risksiz, normal oyuna etkisi yok.
- B. A + cevap havuzunu büyütmek: normal oyuna ve zincire yarar; her yeni kelime gözden geçirilmeli.
- C. B + kabul sözlüğünü her kaynaktan / çekimli biçimlerle büyütmek: en geniş, uygunsuz kelime riski en yüksek.

Seçilen (Umut): B, ayrıca normal oyunun kelime haznesi de genişleyecek.

## Yapılacaklar
1. **Cevaplar (Umut onayı, 3 Ara):** Türkçe 2.000 → yaklaşık 5.000 (hedef 900 / 1.700 / 1.400 / 1.000; süzgeçli havuz 1.153 / 2.167 / 1.785 / 1.372).
   Sayı için kalite düşürülmez; uygun aday azsa liste kısa kalır. Çok bilinmeyen kelimeler (5 harfte ~1.800. sıradan sonrası: AJİTE, GREFT, EBLEH) cevap olmaz; ileride "zor mod" için ayrılabilir.
2. **Sıra:** Mevcut cevapların sırası değişmez, yeniler sona eklenir. Böylece ilk seviyeler aynı kalır. Günün Kelimesi takvimine dokunulmaz.
3. **Süzgeç:** Yasaklı / argo / cinsel / hakaret / karanlık konu / içki-kumar / dini ifade, özel isim, çekimli biçim ve yanlış yazım kuralları aynen geçerli. Yeni adaylar tek tek okunur; şüpheli kelime cevap olmaz.
4. **Kabul edilen tahminler (öneri):** Sözlükte olmayan günlük kök kelimeler (örnek: ABİ, SELFİ) elle gözden geçirilmiş bir ek listeyle eklenir. Çekimli biçimler (evler, geldi, benim) ve özel isimler (Alya, Remzi) eklenmez.
5. **Zincir rakibi:** En kısa 5 yerine bütün cevaplardan, yaygın kelimeler daha olası olacak şekilde seçer. Nadir harfle bitirme oranı (10'da 1) aynı kalır. Zincirin başlangıç kelimeleri değişmez.
6. **Anlamlar:** Yeni cevaplar için mevcut anlam üreticisi çalıştırılır; anlamı bulunamayanların oranı raporlanır.

## Kapsam dışı
İngilizce listeler (kabul sözlüğü zaten 172 bin), yeni oyun kuralı, arayüz değişikliği.

## Kontrol
Birim testleri (yasaklı kelime ve isim sızmadığı, eski sıranın korunduğu, rakibin çeşitliliği), eklenen kelimelerin Umut'a okunabilir listesi, ardından AAB 1.0.1 kod 3'e girer.
