# Görev 09 · Yayın öncesi denetim betiği

**Kime:** Codex · **Dal:** `codex/yayin-denetimi` · **Ne zaman:** Görev 08 bitince · **Tahmini süre:** yarım gün ·
**Gözden geçiren:** Claude

## Bağlam

Sprint 3'ün sonunda Play Console'a yayın AAB'si yüklenecek (`tools/build_android.ps1`, `docs/release-checklist.md`).
Yükleme geri alınamaz ve sürüm kodu bir kez kullanılınca tekrar kullanılamaz. Elle kontrol edilen maddeleri tek bir
betik denetlesin; Claude her AAB'den önce çalıştıracak.

## Yapılacaklar

`tools/check_release.py` (Python 3.11+, yalnızca standart kütüphane, Unity açmadan, ağsız çalışır). Her madde
`TAMAM / UYARI / HATA` satırı yazar; bir HATA varsa çıkış kodu 1.

1. **Paket ve sürüm** (`ProjectSettings/ProjectSettings.asset`): `applicationIdentifier.Android` = `com.umutys.wordys`
   (`.dev` ile bitiyorsa HATA: test derlemesinden kalmış); `bundleVersion` ve `AndroidBundleVersionCode` yazdırılır;
   `--last-code N` verilirse sürüm kodu N'den büyük değilse HATA.
2. **Android hedefi:** `AndroidMinSdkVersion` ve `AndroidTargetSdkVersion` yazdırılır. Hedef `0` ise ("kurulu en yüksek")
   UYARI ve kurulu Android SDK'daki en yüksek `platforms/android-NN` sürümü (Unity Hub'ın SDK yolu
   `C:\Program Files\Unity\Hub\Editor\6000.3.8f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK`); Google Play'in
   güncel alt sınırı betiğin başında sabit olsun, kaynak bağlantısıyla.
3. **Reklam kimlikleri** (`Assets/Resources/ads_config.json`, açıklaması `Assets/Scripts/Platform/AdsConfig.cs`):
   kimlikler Google'ın test kimlikleri değil, `ca-app-pub-` biçiminde, uygulama kimliği `~`, birimler `/` içeriyor.
4. **İmzalama:** `ProjectSettings.asset` içindeki `AndroidKeystoreName` depo dışında bir yolu gösteriyor ve o dosya var
   (bugün `%USERPROFILE%\.wordys\upload.keystore`; özel keystore'u `Assets/Editor/BuildScript.cs` derlemede açıyor);
   git'te keystore izlenmiyor (`git ls-files` ile `*.keystore`, `*.jks`).
5. **Gizli dosyalar git'te yok:** `google-services.json`, `google-services-desktop.json`, `Packages/firebase/*.tgz`.
   `Assets/google-services.json` diskte **var** olmalı (yoksa HATA: Firebase yayında çalışmaz; `tools/get_firebase.ps1`).
6. **Gizlilik metni:** `docs/privacy/index.html` (iki dilli tek sayfa) hem Türkçe hem İngilizce bölümde AdMob, Firebase
   ve bildirim kısımlarını içeriyor;
   `--online` verilirse `https://umutys61.github.io/Wordys/privacy/` 200 dönüyor.
7. **Diğer denetimler:** `tools/check_localization.py` ve `tools/check_analytics.py` çağrılır, hataları özetlenir.
8. **Belge:** `docs/release-checklist.md`'ye dokunma; bunun yerine `docs/gorevler/codex-09-rapor.md`'de betiğin
   bugünkü çıktısını ve her HATA/UYARI için ne yapılacağını yaz.

Betiği bir kez bilerek bozulmuş geçici kopyada dene (`.dev` paket, test reklam kimliği) ve HATA verdiğini raporda göster;
gerçek dosyaları değiştirme.

## Dokunulabilecek dosyalar

`tools/check_release.py` (yeni) · `docs/gorevler/codex-09-rapor.md` (yeni)

**Başka hiçbir dosyaya dokunma**, özellikle `ProjectSettings/*`, `ads_config.json`, keystore ve Firebase dosyalarına.
Gizli değerleri (keystore şifresi, tam reklam kimlikleri) çıktıya ve rapora **yazma**; son 4 karakteri yeter.

## Kurallar

- Unity'yi açma, batchmode çalıştırma, derleme yapma.
- `main` dalına commit etme; kendi dalında Türkçe commit mesajlarıyla çalış.

## Kabul ölçütleri

- `python tools/check_release.py` bugünkü depoda çalışıyor, her maddeyi yazıyor.
- Bozuk kopyada HATA ve çıkış kodu 1.

Bitince Umut'a dal adını ve betiğin bugünkü özetini yaz.
