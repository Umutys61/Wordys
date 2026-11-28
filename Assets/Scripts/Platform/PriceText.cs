using TMPro;

/// <summary>
/// Store price strings shown as-is (never hard-coded), except for symbols the game font cannot draw:
/// LiberationSans has no Turkish lira sign, so "₺49,99" becomes "TL 49,99".
/// </summary>
public static class PriceText
{
    private const char Lira = '₺';

    public static string Display(string storePrice)
    {
        if (string.IsNullOrEmpty(storePrice) || storePrice.IndexOf(Lira) < 0)
            return storePrice;

        var font = TMP_Settings.defaultFontAsset;
        if (font != null && font.HasCharacter(Lira, true))
            return storePrice;

        // "₺49,99" → "TL 49,99", "49,99 ₺" → "49,99 TL"
        return storePrice.Replace(Lira.ToString(), "TL ").Replace("  ", " ").Trim();
    }
}
