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

    private Button turkish, english, sound, music, haptics, fps30, fps60, fpsMax;

    protected override void Build(RectTransform root)
    {
        var content = ContentArea(root);
        var stack = UIKit.VStack(content, 28, new RectOffset(40, 40, 0, 40), "Stack");
        UIKit.Stretch(stack);

        var header = UIKit.HStack(stack, 20, null, "Header", TextAnchor.MiddleLeft, expandWidth: false);
        UIKit.Size(header, height: 100);
        UIKit.IconButton(header, Icon.Back, () => AppUI.Instance.Back());
        var title = UIKit.Label(header, L.Get("settings"), 60, "textPrimary", TextAlignmentOptions.Left, FontStyles.Bold);
        UIKit.Size(title, flexibleWidth: 1);

        var langCard = UIKit.Card(stack, "Language", spacing: 18, padding: 30);
        UIKit.Label(langCard, L.Get("language_label"), 40, "textSecondary", TextAlignmentOptions.Left, FontStyles.Bold);
        var langRow = UIKit.HStack(langCard, 20, null, "Languages");
        UIKit.Size(langRow, height: 110);
        turkish = UIKit.Button(langRow, "TÜRKÇE", () => GameSettings.Language = GameLanguage.Turkish);
        english = UIKit.Button(langRow, "ENGLISH", () => GameSettings.Language = GameLanguage.English);

        // Sound, music and vibration side by side in one card (keeps the screen short).
        var audioCard = UIKit.Card(stack, "Audio", spacing: 0, padding: 26);
        var audioRow = UIKit.HStack(audioCard, 20, null, "Toggles");
        sound = ToggleColumn(audioRow, L.Get("sound"), () =>
        {
            GameSettings.Sound = !GameSettings.Sound;
            Refresh();
        });
        music = ToggleColumn(audioRow, L.Get("music"), () =>
        {
            GameSettings.Music = !GameSettings.Music;
            Refresh();
        });
        haptics = ToggleColumn(audioRow, L.Get("haptics"), () =>
        {
            GameSettings.Haptics = !GameSettings.Haptics;
            if (GameSettings.Haptics)
                Haptics.Success();
            Refresh();
        });

        // Frame rate: the top option only when the screen is faster than 60 Hz.
        var fpsCard = UIKit.Card(stack, "FrameRate", spacing: 18, padding: 30);
        UIKit.Label(fpsCard, L.Get("frame_rate"), 40, "textSecondary", TextAlignmentOptions.Left, FontStyles.Bold);
        var fpsRow = UIKit.HStack(fpsCard, 16, null, "Rates");
        UIKit.Size(fpsRow, height: 100);
        fps30 = UIKit.Button(fpsRow, "", () => SetFrameRate(30), size: BtnSize.Small);
        fps60 = UIKit.Button(fpsRow, "", () => SetFrameRate(60), size: BtnSize.Small);
        if (GameSettings.MaxRefreshRate > 60)
            fpsMax = UIKit.Button(fpsRow, "", () => SetFrameRate(0), size: BtnSize.Small);
        UIKit.Label(fpsCard, L.Get("frame_rate_note"), 30, "textSecondary", TextAlignmentOptions.Left);

        UIKit.Button(stack, L.Get("how_to_play_card"), () => AppUI.Instance.Popups.Show<HowToPlayPopup>(), "surfaceAlt", "textPrimary",
            BtnSize.Small, Icon.Help);
        UIKit.Button(stack, L.Get("privacy"), () => Application.OpenURL(PrivacyUrl), "surfaceAlt", "textPrimary", BtnSize.Small);
        UIKit.Button(stack, L.Get("terms"), () => Application.OpenURL(TermsUrl), "surfaceAlt", "textPrimary", BtnSize.Small);
        UIKit.Button(stack, L.Get("contact"), () => Application.OpenURL($"mailto:{ContactEmail}?subject=Wordys%20{Application.version}"),
            "surfaceAlt", "textPrimary", BtnSize.Small);
        UIKit.Button(stack, L.Get("credits"), () => AppUI.Instance.Popups.Show<CreditsPopup>(), "surfaceAlt", "textPrimary", BtnSize.Small);

        if (Services.Ads != null && Services.Ads.PrivacyOptionsRequired)
            UIKit.Button(stack, L.Get("privacy_options"), () => Services.Ads.ShowPrivacyOptions(),
                "surfaceAlt", "textPrimary", BtnSize.Small);

        UIKit.Label(stack, L.Get("version", Application.version), 30, "textSecondary");

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        UIKit.Button(stack, L.Get("test_coins"), () => CoinManager.Instance.AddTestCoins(), "surfaceAlt", "coin", BtnSize.Small, Icon.Coin);
#endif
    }

    /// <summary>Label over an on/off button; columns share the card width equally.</summary>
    private static Button ToggleColumn(Transform parent, string label, System.Action toggle)
    {
        var column = UIKit.VStack(parent, 14, null, label, TextAnchor.MiddleCenter);
        UIKit.EqualWidth(column);
        UIKit.FitLabel(column, label, 38, "textPrimary");
        return UIKit.Button(column, "", toggle, size: BtnSize.Small);
    }

    private void SetFrameRate(int rate)
    {
        GameSettings.FrameRate = rate;
        Refresh();
    }

    public override void OnShow() => Refresh();

    private void Refresh()
    {
        bool tr = GameSettings.Language == GameLanguage.Turkish;
        UIKit.SetToggle(turkish, tr, "TÜRKÇE", "TÜRKÇE");
        UIKit.SetToggle(english, !tr, "ENGLISH", "ENGLISH");
        UIKit.SetToggle(sound, GameSettings.Sound, L.Get("on"), L.Get("off"));
        UIKit.SetToggle(music, GameSettings.Music, L.Get("on"), L.Get("off"));
        UIKit.SetToggle(haptics, GameSettings.Haptics, L.Get("on"), L.Get("off"));

        int rate = GameSettings.FrameRate;
        // Without a "max" button (60 Hz screen) the saved max behaves as 60.
        bool max = rate == 0 && fpsMax != null;
        UIKit.SetToggle(fps30, rate == 30, L.Get("fps_saver"), L.Get("fps_saver"));
        UIKit.SetToggle(fps60, rate == 60 || (rate == 0 && !max), L.Get("fps_smooth"), L.Get("fps_smooth"));
        if (fpsMax != null)
        {
            string label = L.Get("fps_max", GameSettings.MaxRefreshRate);
            UIKit.SetToggle(fpsMax, max, label, label);
        }
    }
}
