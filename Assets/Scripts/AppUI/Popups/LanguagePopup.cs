using TMPro;
using UnityEngine;
using Wordys.Core;

/// <summary>
/// First launch (1.0 Sprint 2, A): pick the game language. The phone's language comes first and is lit;
/// the text is in both languages because nothing is chosen yet. Back picks the suggested one.
/// </summary>
public class LanguagePopup : Popup
{
    public override Color? Accent => (Color)new Color32(0x2F, 0x6F, 0xD8, 255);
    public override Icon? Badge => Icon.Globe;

    private GameLanguage suggested;

    public override void Build(RectTransform card)
    {
        suggested = GameSettings.Language; // the device language until the player picks
        UIKit.Label(card, "Hoş geldin!  ·  Welcome!", 54, "textPrimary", style: FontStyles.Bold);
        UIKit.Label(card, "Hangi dilde oynamak istersin?\nWhich language do you want to play in?", UIKit.BodySize, "textSecondary");

        Option(card, suggested, true);
        Option(card, suggested == GameLanguage.Turkish ? GameLanguage.English : GameLanguage.Turkish, false);

        UIKit.Label(card, "Sonra Ayarlar'dan değiştirebilirsin.\nYou can change it later in Settings.", 26, "textSecondary");
        Services.Analytics?.Log("tutorial_step", ("step", "language_shown"), ("suggested", LanguageInfo.Code(suggested)));
    }

    private void Option(RectTransform card, GameLanguage lang, bool lit)
    {
        string name = lang == GameLanguage.Turkish ? "Türkçe" : "English";
        UIKit.Button(card, name, () => Pick(lang), lit ? "accent" : "surfaceAlt", lit ? "accentText" : "textPrimary",
            lit ? BtnSize.Large : BtnSize.Medium, lit ? Icon.Check : (Icon?)null);
    }

    public override void OnBack() => Pick(suggested);

    private void Pick(GameLanguage lang)
    {
        var data = SaveStore.Instance.Data;
        data.Onboarding.LanguageChosen = true;
        SaveStore.Instance.MarkDirty();
        Services.Analytics?.Log("tutorial_step", ("step", "language"), ("lang", LanguageInfo.Code(lang)),
            ("suggested", lang == suggested));
        Close();
        // Rebuilds the whole UI in the new language (AppUI.HandleLanguageChanged).
        GameSettings.Language = lang;
    }
}
