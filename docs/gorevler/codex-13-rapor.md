# Kart 13 · Yayın derlemesi denetimi

`build_android.ps1`, Unity başlamadan önce `check_release.py` denetimini `--last-code` ile çalıştırıyor. `-LastCode` zorunlu ve ilk yüklemede 0. `VersionCode <= LastCode` durumunda betik doğrudan duruyor. Denetim, Unity’ye gönderilecek sürüm adı ve kodunu bellekte kullanıyor. Böylece `ProjectSettings.asset` dosyasında önceki sürüm kayıtlı olsa da yeni sürüm doğru denetleniyor.

`-DryRun` denetimden sonra çıkıyor. `-SkipCheck` sarı uyarı veriyor ve sürüm kodu kontrolü uygulanıyor. Başarılı derlemede AAB yolu ve bayt boyutu ekrana yazılıyor. `Builds/release-log.md` dosyasına tarih, sürüm adı, kodu ve Git commit kısa kimliği ekleniyor. Unity hata çıktısındaki imza parolaları maskeleniyor.

## Kuru çalıştırma · 30 Kasım 2026

Windows PowerShell 5.1 ve Python 3.12 ile, Unity yolu olarak var olmayan bir dosya kullanılarak çalıştırıldı.

| Parametreler | Çıkış kodu | Sonuç |
| --- | ---: | --- |
| `-VersionName 1.0.0 -VersionCode 1 -LastCode 0 -DryRun` | 1 | `Özet · 14 TAMAM / 1 UYARI / 1 HATA`. Ayrı worktree’de Git dışı `Assets/google-services.json` yok. |
| `-VersionName 1.0.0 -VersionCode 1 -LastCode 1 -DryRun` | 1 | `VersionCode (1), LastCode (1) değerinden büyük olmalı.` Python denetimi başlamadı. |
| `-VersionName 1.0.1 -VersionCode 2 -LastCode 1 -DryRun` | 1 | Denetim `bundleVersion=1.0.1, AndroidBundleVersionCode=2` değerlerini kabul etti. Firebase dosyası eksik olduğu için betik durdu. |
| `-VersionName 1.0.1 -VersionCode 2 -LastCode 1 -DryRun -SkipCheck` | 0 | Sarı uyarı ve `Kuru çalıştırma tamamlandı` mesajı görüldü. |
| `-VersionName 1.0.0 -VersionCode 1 -LastCode 1 -DryRun -SkipCheck` | 1 | Eşit kodlar denetim atlandığında da reddedildi. |

Kuru çalıştırmalar `Builds/` oluşturmadı ve `ProjectSettings.asset` dosyasının SHA-256 özeti aynı kaldı. SDK uyarısı, hedefin otomatik seçilmesine karşılık geliyor. Etkin API 36 kabul edildi.

Ayrı bir geçici test kopyasında Firebase dosyasının varlığını temsil eden bir yer tutucuyla denetim `15 TAMAM / 1 UYARI / 0 HATA` verdi ve kuru çalıştırma tamamlandı. Taklit süreç, başarı özetini ve yayın günlüğüne art arda kayıt eklemeyi doğruladı. Taklit hata denemesinde parola alanları maskelendi ve günlük değişmedi. Unity açılmadı ve gerçek AAB üretilmedi.
