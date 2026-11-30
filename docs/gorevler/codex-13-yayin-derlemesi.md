# Görev 13 · Yayın derlemesi denetimle başlasın

**Kime:** Codex · **Dal:** `codex/yayin-derlemesi` (kendi worktree'nde) · **Ne zaman:** Görev 12 bitince ·
**Tahmini süre:** birkaç saat · **Gözden geçiren:** Claude

## Bağlam

`tools/build_android.ps1` imzalı AAB üretir (`-VersionName`, `-VersionCode`). `tools/check_release.py` (Görev 09) yayından önce
paket adını, reklam kimliklerini, keystore'u, Firebase dosyasını, gizlilik metnini denetler. Şu an ikisi ayrı; denetimi unutmak
kolay. Play Console bir sürüm kodunu bir kez kabul eder.

## Yapılacaklar

1. `build_android.ps1` Unity'yi başlatmadan önce `python tools/check_release.py --last-code <LastCode>` çalıştırsın;
   HATA varsa (çıkış kodu 1) derleme başlamasın ve çıktı ekrana yazılsın. Yeni parametre `-LastCode` (zorunlu; ilk yükleme için 0).
   `-VersionCode`, `-LastCode`'dan büyük değilse betik daha başında dursun.
2. `-SkipCheck` anahtarı yalnızca acil durum için; kullanılırsa sarı uyarı yazsın.
3. Derleme bitince: AAB boyutu, sürüm adı/kodu ve `Builds/` yolu tek satırlık özet; ayrıca `Builds/release-log.md`'ye
   tarih · sürüm · kod · git commit kısa kimliği eklensin (dosya yoksa oluşsun; `Builds/` git'te yok, sorun değil).
4. `docs/release-checklist.md`'de AAB derleme adımının komutunu yeni parametrelerle güncelle (yalnızca o satır/bölüm).
5. Unity açmadan doğrula: betiği `-WhatIf` benzeri bir kuru çalıştırma anahtarıyla (`-DryRun`: denetimi yap, Unity'yi çağırma)
   bugünkü depoda dene; bilerek yanlış `-VersionCode 1 -LastCode 1` ile durduğunu göster. Sonuçları rapora yaz:
   `docs/gorevler/codex-13-rapor.md`.

## Dokunulabilecek dosyalar

`tools/build_android.ps1` · `docs/release-checklist.md` (yalnızca AAB derleme adımı) · `docs/gorevler/codex-13-rapor.md` (yeni)

**Başka hiçbir dosyaya dokunma**; gerçek derleme yapma (Unity'yi çağırma).

## Kurallar

- Unity'yi açma, batchmode çalıştırma. Kendi worktree'nde çalış. Gizli değer (keystore şifresi) çıktıya yazılmaz.
- `main` dalına commit etme; Türkçe commit mesajları.

Bitince Umut'a dal adını ve kuru çalıştırma çıktısını yaz.
