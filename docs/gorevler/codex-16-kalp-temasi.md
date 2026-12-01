# Görev 16 · Yeni ücretli tema: Pembe Kalp

**Kime:** Codex · **Dal:** `codex/kalp-temasi` (kendi worktree'nde) · **Ne zaman:** hemen ·
**Tahmini süre:** yarım gün · **Gözden geçiren:** Claude

## Bağlam

Ücretli (gerçek parayla satılan) temalar şu an `neon` ve `cini`. Umut, pembe ve kalpli üçüncü bir ücretli tema istiyor.
Temalar `Assets/Resources/Themes/*.json` dosyalarından okunur (`ThemeManager` hepsini `Resources.LoadAll` ile yükler).
Örnek al: `neon.json` (ücretli, özel düğme/tuş stili) ve `cini.json` (ücretli, özel süs katmanı `decor: "cini"`).

## Yapılacaklar

1. **Tema dosyası** `Assets/Resources/Themes/kalp.json` (+ `.meta`, diğer `.meta` dosyalarının kalıbında, yeni GUID):
   - `id: "kalp"`, adlar TR "Pembe Kalp", EN "Sweetheart"
   - `"unlock": { "type": "premium", "coins": 12000, "productId": "theme_kalp" }`
   - Renkler: açık pembe zemin (pudra/gül), koyu gül/bordo yazı, ana renk sıcak pembe (#FF4F8B civarı).
     **Okunabilirlik şart:** yazı ve zemin arasında yeterli kontrast olsun; `tileCorrect` (yeşil yerine pembe/gül olabilir)
     ile `tileWrongPlace` (sarı/şeftali) ve `tileAbsent` (soluk gri-pembe) birbirinden **açıkça** ayırt edilebilsin
     (renk körü oyuncu için de; doğru ile yanlış yer aynı ton ailesinde olmasın).
   - `tile.reveal`, `sounds`, `buttons`, `keys`, `tiles` için mevcut değerlerden uygun olanları seç (yeni ses dosyası ekleme).

2. **Kalpler:**
   - `decor: "hearts"`: `Assets/Scripts/Visual/DecorLayer.cs`'te arka planda yavaşça süzülen yarı saydam küçük kalpler
     (`"leaves"` / `"bubbles"` dallarının kalıbında). Oyunu dikkat dağıtacak kadar yoğun olmasın.
   - `winEffect: "hearts"`: `Assets/Scripts/Visual/Effects.cs`'te kazanınca kalp yağmuru (`"petals"` kalıbında).
   - Kalp şekli kodla çizilsin (`Assets/Scripts/Visual/Icons.cs`'teki SDF yardımcılarıyla, yeni bir `Icon.Heart` olarak
     enum'un **sonuna** ekle). Hazır görsel/PNG ekleme.
   - İstersen `ThemeBackdrop.cs`'e hafif bir `"hearts"` ya da pembe ışık arka planı ekleyebilirsin; zorunlu değil.

3. **Satın alma kaydı:** `Assets/Scripts/Platform/UnityStoreService.cs` içindeki `ProductIds` dizisine `"theme_kalp"` ekle
   (yoksa mağaza fiyatı hiç gelmez).

4. **Metinler:** `Assets/Scripts/Localization.cs`'te `theme_desc_neon` / `theme_desc_cini` satırlarının hemen altına
   `theme_desc_kalp` ekle (TR + EN, kısa, ör. "Pembe tonlar, süzülen kalpler ve kalp yağmuru.").

5. **Mağaza metni:** `docs/store/iap-products.md` tablosuna `theme_kalp` (49,99 TL) satırı ve diğerlerinin kalıbında
   TR/EN başlık + açıklama ekle (Play Console'a Umut elle girecek).

6. **Testler ve tur:**
   - `Tests~/Wordys.Core.Tests/ThemePackTests.cs`'teki tema listesine `kalp`'i ekle; `kalp`'in premium olduğunu, `theme_kalp`
     ürününe bağlandığını (`ThemeForProduct`) ve renklerinin geçerli olduğunu test et. Testlerin tema JSON'larını nereden
     kopyaladığını kontrol et (`bin/.../Themes`), yeni dosya da kopyalanmalı.
   - `Assets/Scripts/DevTools/ScreenshotTour.cs`'te iki tema listesine (satır ~249 ve ~255) `"kalp"` ekle.
   - `dotnet test Tests~/Wordys.Core.Tests` geçmeli.

## Dokunulabilecek dosyalar

`Assets/Resources/Themes/kalp.json(.meta)` · `DecorLayer.cs` · `Effects.cs` · `Icons.cs` (yalnız enum sonuna ekleme + şekli) ·
isteğe bağlı `ThemeBackdrop.cs` · `UnityStoreService.cs` (yalnız `ProductIds`) · `Localization.cs` (yalnız `theme_desc_kalp`) ·
`ScreenshotTour.cs` (yalnız tema listeleri) · `Tests~/**` · `docs/store/iap-products.md` · rapor `docs/gorevler/codex-16-rapor.md`

**Dokunma:** diğer tema JSON'ları, `AppUI/**`, `GameManager.cs`, `Core/**` (testler hariç).

## Kurallar

- Unity'yi açma, batchmode çalıştırma (derleme kontrolünü ve ekran görüntülerini Claude yapacak).
- Ana proje klasöründe dal değiştirme; kendi worktree'nde çalış. `main`'e commit etme; Türkçe commit mesajları.

Bitince rapora yaz: dal adı, seçtiğin renkler (hex) ve neden okunabilir olduklarını, kalp şeklinin nasıl çizildiği, dokunduğun dosyalar.
