# Görev 03 · Yerelleştirme denetimi

Denetlenen kod `3076618`. Komut `python tools/check_localization.py` (Python 3.11 veya üstü).

| Ölçüm | Sonuç |
| --- | ---: |
| Sözlük anahtarı | 236 |
| Eksik anahtar, boş çeviri, yinelenen tanım veya yetersiz argüman | 0 |
| TR/EN yer tutucu kümesi farkı | 0 |
| Dinamik çağrı | 23 |
| Kullanılmayan anahtar adayı | 27 |
| Çıkış kodu | 0 |

`shield_used` her iki dilde yalnızca `{1}` kullanıyor. `HomeScreen.cs:203` iki argüman gönderdiği için çağrı geçerli.

`CoinPacks.cs` içindeki `Ribbon` değerleri `pack_popular` ve `pack_best`. Mağazada premium tema kimliklerinden üretilen `theme_desc_cini` ve `theme_desc_neon` da kullanılıyor. `LocalizedText.cs:42` anahtarı çalışma anında bileşen alanından alıyor. Kullanılmayan anahtar listesi C# kaynaklarında tam dize eşleşmelerine dayanır. Unity sahneleri ve prefab alanları taramaya dahil edilmediğinden liste silme önerisi olarak kullanılmamalı.

## Hata denemesi

Geçici bir kaynak kopyasındaki aşağıdaki çok satırlı çağrı çıkış kodunu **1** yaptı.

```csharp
L.Get(
    "yok_boyle_anahtar"
);
```

```text
Assets/Scripts/Fixture.cs:4 · eksik anahtar 'yok_boyle_anahtar'
```

Aynı denemede `L.Get("shield_used", 1)` yetersiz argüman olarak bildirildi. C# dize yerleştirmesi içindeki gerçek bir çağrı bulundu. Satır yorumu, blok yorumu ve dize içindeki çağrı görünümleri yok sayıldı.
