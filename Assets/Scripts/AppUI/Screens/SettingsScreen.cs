using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Wordys.Core;

/// <summary>Settings (spec §9): language, sound, vibration, privacy link (Plan 3), version.</summary>
public class SettingsScreen : ScreenBase
{
    public override AppScreen Id => AppScreen.Settings;
    public override bool ShowsNav => false;

    /// <summary>GitHub Pages copy of docs/privacy/index.html.</summary>
    public const string PrivacyUrl = "https://umutys61.github.io/Wordys/privacy/";
    public const string TermsUrl = "https://umutys61.github.io/Wordys/terms/";
    public const string ContactEmail = "umutys.games@gmail.com";

    private Button turkish, english, sound, haptics;

    protected override void Build(RectTransform root)
    {
        var content = ContentArea(root);
        var stack = UIKit.VStack(content, 28, new RectOffset(40, 40, 0, 40), "Stack");
        UIKit.Stretch(stack);

        var header = UIKit.HStack(stack, 20, null, "Header", TextAnchor.MiddleLeft, expandWidth: false);
        UIKit.Size(header, height: 110);
        var back = UIKit.Button(header, "< " + L.Get("back"), () => AppUI.Instance.Back(), "surface", "textPrimary", height: 100, fontSize: 38);
        UIKit.Size(back, height: 100, width: 250);
        var title = UIKit.Label(header, L.Get("settings"), 60, "textPrimary", TextAlignmentOptions.Left, FontStyles.Bold);
        UIKit.Size(title, flexibleWidth: 1);

        var langCard = UIKit.Card(stack, "Language", spacing: 18, padding: 30);
        UIKit.Label(langCard, L.Get("language_label"), 40, "textSecondary", TextAlignmentOptions.Left, FontStyles.Bold);
        var langRow = UIKit.HStack(langCard, 20, null, "Languages");
        UIKit.Size(langRow, height: 110);
        turkish = UIKit.Button(langRow, "TÜRKÇE", () => GameSettings.Language = GameLanguage.Turkish, height: 110, fontSize: 40);
        english = UIKit.Button(langRow, "ENGLISH", () => GameSettings.Language = GameLanguage.English, height: 110, fontSize: 40);

        sound = ToggleRow(stack, L.Get("sound"), () =>
        {
            GameSettings.Sound = !GameSettings.Sound;
            Refresh();
        });
        haptics = ToggleRow(stack, L.Get("haptics"), () =>
        {
            GameSettings.Haptics = !GameSettings.Haptics;
            if (GameSettings.Haptics)
                Haptics.Success();
            Refresh();
        });

        UIKit.Button(stack, L.Get("privacy"), () => Application.OpenURL(PrivacyUrl), "surfaceAlt", "textPrimary", height: 100, fontSize: 34);
        UIKit.Button(stack, L.Get("terms"), () => Application.OpenURL(TermsUrl), "surfaceAlt", "textPrimary", height: 100, fontSize: 34);
        UIKit.Button(stack, L.Get("contact"), () => Application.OpenURL($"mailto:{ContactEmail}?subject=Wordys%20{Application.version}"),
            "surfaceAlt", "textPrimary", height: 100, fontSize: 34);
        UIKit.Button(stack, L.Get("credits"), () => AppUI.Instance.Popups.Show<CreditsPopup>(), "surfaceAlt", "textPrimary", height: 100, fontSize: 34);

        if (Services.Ads != null && Services.Ads.PrivacyOptionsRequired)
            UIKit.Button(stack, L.Get("privacy_options"), () => Services.Ads.ShowPrivacyOptions(),
                "surfaceAlt", "textPrimary", height: 100, fontSize: 34);

        UIKit.Label(stack, L.Get("version", Application.version), 30, "textSecondary");

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        UIKit.Button(stack, L.Get("test_coins"), () => CoinManager.Instance.AddTestCoins(), "surfaceAlt", "coin", height: 100, fontSize: 36);
#endif
    }

    private static Button ToggleRow(Transform parent, string label, System.Action toggle)
    {
        var card = UIKit.Card(parent, label, padding: 26);
        Object.DestroyImmediate(card.GetComponent<VerticalLayoutGroup>());
        var row = card.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.padding = new RectOffset(34, 26, 18, 18);
        row.childAlignment = TextAnchor.MiddleLeft;
        row.childControlWidth = row.childControlHeight = true;
        row.childForceExpandWidth = false;
        row.childForceExpandHeight = false;
        UIKit.Size(card, height: 130);

        var text = UIKit.Label(card, label, 42, "textPrimary", TextAlignmentOptions.Left, FontStyles.Bold);
        UIKit.Size(text, flexibleWidth: 1);
        var button = UIKit.Button(card, "", toggle, height: 94, fontSize: 36);
        UIKit.Size(button, height: 94, width: 240);
        return button;
    }

    public override void OnShow() => Refresh();

    private void Refresh()
    {
        bool tr = GameSettings.Language == GameLanguage.Turkish;
        UIKit.SetToggle(turkish, tr, "TÜRKÇE", "TÜRKÇE");
        UIKit.SetToggle(english, !tr, "ENGLISH", "ENGLISH");
        UIKit.SetToggle(sound, GameSettings.Sound, L.Get("on"), L.Get("off"));
        UIKit.SetToggle(haptics, GameSettings.Haptics, L.Get("on"), L.Get("off"));
    }
}
