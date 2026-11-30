# Görev 09 · Yayın öncesi denetim raporu

30 Kasım 2026'da `python tools/check_release.py` çıkış kodu **0** verdi. Bulunan Unity Hub SDK'sının en yüksek platformu API 36. Google Play, 31 Ağustos 2026'dan beri telefon uygulamalarının yeni yayın ve güncellemelerinde API 36 veya üstünü istiyor. [Google Play hedef API koşulları](https://support.google.com/googleplay/android-developer/answer/11926878)

```text
TAMAM  Android paket adı com.umutys.wordys
TAMAM  bundleVersion=1.0.0, AndroidBundleVersionCode=1
UYARI  AndroidMinSdkVersion=25, AndroidTargetSdkVersion=0, Unity Hub SDK en yüksek API: 36
TAMAM  AndroidMinSdkVersion=25, AndroidTargetSdkVersion=0, etkin hedef API 36 (Play alt sınırı 36)
TAMAM  AndroidKeystoreName depo dışında ve dosya mevcut
TAMAM  AdMob appId (…8820)
TAMAM  AdMob rewarded (…8280)
TAMAM  AdMob interstitial (…0528)
TAMAM  AdMob banner (…9645)
TAMAM  Git tarafından izlenen keystore dosyası yok
TAMAM  Git tarafından izlenen Firebase yapılandırma/SDK dosyası yok
TAMAM  Gizlilik metni TR: AdMob, Firebase, bildirimler
TAMAM  Gizlilik metni EN: AdMob, Firebase, bildirimler
TAMAM  check_localization.py: hata bildirmedi
TAMAM  check_analytics.py: hata bildirmedi
TAMAM  Assets/google-services.json diskte mevcut
Özet · 15 TAMAM / 1 UYARI / 0 HATA
```

`--online` ile yayımlanan gizlilik sayfası HTTP 200 döndü. Özet **16 TAMAM / 1 UYARI / 0 HATA**, çıkış kodu **0**.

## Uyarıya karşı yapılacak işlem

- Hedef SDK otomatik seçiliyor. Yayın ortamında en yüksek kurulu platformun API 36 veya üstü olduğunu doğrulayın. Hedefin makineler arasında aynı kalması gerekiyorsa Android hedef API'sini açıkça ayarlayın.
- Son yüklenen sürüm kodunu Play Console'dan alıp `--last-code N` ile denetleyin. Betik `ProjectSettings.asset` içindeki kodu okur. `build_android.ps1` derlemede ayrıca `-VersionCode` aldığı için derleme komutundaki kodu da aynı sınırla karşılaştırın.

## Bilerek bozulmuş geçici kopya

Kopyada paket adına `.dev` eklendi ve AdMob uygulama kimliği Google test kimliğiyle değiştirildi. Diğer reklam kimlikleri sentetikti. Çıkış kodu **1** oldu.

```text
HATA  Android paket adı .dev ile bitiyor (test derlemesi ayarı)
HATA  AdMob appId Google test kimliği (…1713)
Özet · 13 TAMAM / 1 UYARI / 2 HATA
```

- Paket hatasında yayın ayarındaki Android paket adını `com.umutys.wordys` olarak doğrulayın.
- Reklam hatasında ilgili alanı AdMob'daki Android yayın kimliğiyle doldurun. Uygulama kimliği `~`, reklam birimi kimlikleri `/` içerir.
- Aynı kopyada `--last-code 1` üçüncü hatayı verdi ve çıkış kodu yine **1** oldu. Bu durumda yeni derlemeye daha büyük bir sürüm kodu verin.
