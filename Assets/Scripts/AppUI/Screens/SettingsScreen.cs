using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Wordys.Core;

/// <summary>
/// Settings (spec §9), design "C · Profil başlıklı": a player summary card on top, then one list of
/// preferences (language, sound, music, vibration, smoothness) and one list of links (help, contact,
/// privacy, terms, credits). Rows use coloured icon badges, switches and segmented controls.
/// </summary>
public class SettingsScreen : ScreenBase
{
    public override AppScreen Id => AppScreen.Settings;
    public override bool ShowsNav => false;

    /// <summary>GitHub Pages copy of docs/privacy/index.html.</summary>
    public const string PrivacyUrl = "https://umutys61.github.io/Wordys/privacy/";
    public const string TermsUrl = "https://umutys61.github.io/Wordys/terms/";
    public const string ContactEmail = "umutys.games@gmail.com";

    private const float RowHeight = 118;
    private const float BadgeSize = 72;

    // Row badge colours: fixed (not themed) so each setting keeps a recognisable colour.
    private static readonly Color Blue = new Color32(0x2F, 0x6F, 0xD8, 255);
    private static readonly Color Green = new Color32(0x12, 0xA8, 0x6B, 255);
    private static readonly Color Orange = new Color32(0xE8, 0x83, 0x1E, 255);
    private static readonly Color Pink = new Color32(0xD8, 0x3A, 0x6E, 255);
    private static readonly Color Teal = new Color32(0x14, 0x9C, 0xB8, 255);
    private static readonly Color Purple = new Color32(0x7A, 0x4F, 0xD6, 255);
    private static readonly Color Slate = new Color32(0x55, 0x66, 0x70, 255);
    private static readonly Color Gold = new Color32(0xE0, 0xA8, 0x1C, 255);

    private Button tileMarkers, sound, music, haptics, notifications;
    private GameObject blockedNotificationRow, permissionNotificationRow;
    private float nextNotificationRefresh;
    private Button[] language, frameRate, keyboard;
    private int[] frameRateValues;
    private TMP_Text profileTitle, profileSub, levelValue, streakValue, coinValue;

    private static SaveData Data => SaveStore.Instance.Data;

    protected override void Build(RectTransform root)
    {
        var content = ContentArea(root);

        var header = UIKit.HStack(content, 20, new RectOffset((int)UIKit.Margin, (int)UIKit.Margin, 0, 0), "Header",
            TextAnchor.MiddleLeft, expandWidth: false);
        UIKit.Top(header, 100);
        UIKit.IconButton(header, Icon.Back, () => AppUI.Instance.Back());
        var title = UIKit.Label(header, L.Get("settings"), UIKit.TitleSize, "textPrimary", TextAlignmentOptions.Left, FontStyles.Bold);
        UIKit.Size(title, flexibleWidth: 1);

        var scroll = UIKit.ScrollList(content, out var list, 28);
        UIKit.Stretch((RectTransform)scroll.transform, 0, 120, 0, 0);

        BuildProfile(list);

        var prefs = Group(list, "Preferences");
        language = UIKit.Segmented(Row(prefs, Icon.Globe, Blue, L.Get("language_label"), 300),
            new[] { "TR", "EN" }, i => GameSettings.Language = i == 0 ? GameLanguage.Turkish : GameLanguage.English);
        Divider(prefs);
        sound = UIKit.Switch(Row(prefs, Icon.Speaker, Green, L.Get("sound_effects")), () =>
        {
            GameSettings.Sound = !GameSettings.Sound;
            Refresh();
        });
        Divider(prefs);
        music = UIKit.Switch(Row(prefs, Icon.Music, Orange, L.Get("music")), () =>
        {
            GameSettings.Music = !GameSettings.Music;
            Refresh();
        });
        Divider(prefs);
        tileMarkers = UIKit.Switch(Row(prefs, Icon.Check, Teal, L.Get("tile_markers")), () =>
        {
            GameSettings.ShowTileMarkers = !GameSettings.ShowTileMarkers;
            Refresh();
        });
        Divider(prefs);
        haptics = UIKit.Switch(Row(prefs, Icon.Vibrate, Pink, L.Get("haptics")), () =>
        {
            GameSettings.Haptics = !GameSettings.Haptics;
            if (GameSettings.Haptics)
                Haptics.Success();
            Refresh();
        });
        Divider(prefs);
        notifications = UIKit.Switch(Row(prefs, Icon.Bell, Purple, L.Get("notifications")), () =>
        {
            GameSettings.Notifications = !GameSettings.Notifications;
            Refresh();
        });
        blockedNotificationRow = Link(prefs, Icon.Gear, Slate, L.Get("notif_system_blocked"),
            NotificationScheduler.OpenSystemSettings);
        permissionNotificationRow = Link(prefs, Icon.Bell, Slate, L.Get("notif_allow"), NotificationScheduler.Ask);
        blockedNotificationRow.SetActive(false);
        permissionNotificationRow.SetActive(false);
        Divider(prefs);
        keyboard = UIKit.Segmented(Row(prefs, Icon.Grid, Blue, L.Get("keyboard_size"), 360),
            new[] { L.Get("keyboard_normal"), L.Get("keyboard_large") }, i =>
            {
                GameSettings.LargeKeys = i == 1;
                Refresh();
            });
        Divider(prefs);
        BuildFrameRate(prefs);

        var links = Group(list, "Links");
        Link(links, Icon.Help, Purple, L.Get("how_to_play_row"), () => AppUI.Instance.Popups.Show<HowToPlayPopup>());
        Divider(links);
        Link(links, Icon.Star, Gold, L.Get("rate_us"), ReviewPrompt.OpenStorePage);
        Link(links, Icon.Mail, Teal, L.Get("contact"),
            () => Application.OpenURL($"mailto:{ContactEmail}?subject=Wordys%20{Application.version}"));
        Divider(links);
        Link(links, Icon.Lock, Slate, L.Get("privacy"), () => Application.OpenURL(PrivacyUrl));
        Divider(links);
        Link(links, Icon.Document, Slate, L.Get("terms"), () => Application.OpenURL(TermsUrl));
        if (Services.Ads != null && Services.Ads.PrivacyOptionsRequired)
        {
            Divider(links);
            Link(links, Icon.Gear, Slate, L.Get("privacy_options"), () => Services.Ads.ShowPrivacyOptions());
        }
        Divider(links);
        Link(links, Icon.Palette, Purple, L.Get("credits"), () => AppUI.Instance.Popups.Show<CreditsPopup>());

        var version = UIKit.Label(list, L.Get("version", Application.version), UIKit.CaptionSize, "textSecondary");
        UIKit.Size(version, height: 50);

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        UIKit.Button(list, L.Get("test_coins"), () =>
        {
            CoinManager.Instance.AddTestCoins();
            Refresh();
        }, "surfaceAlt", "coin", BtnSize.Small, Icon.Coin);
#endif
    }

    // ---- profile card ------------------------------------------------------------

    /// <summary>Avatar tile, current chapter and three numbers: level, win streak, coins.</summary>
    private void BuildProfile(Transform parent)
    {
        var card = UIKit.Card(parent, "Profile", "surface", 0, 30);
        var row = UIKit.HStack(card, 30, null, "Row", TextAnchor.MiddleLeft, expandWidth: false);
        row.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = false;

        var avatar = UIKit.Panel(row, "accent", "Avatar", Look.Raised, 0.3f, 10);
        UIKit.Size(avatar, height: 150, width: 150);
        var letter = UIKit.Label(avatar, "W", 96, "accentText", style: FontStyles.Bold);
        UIKit.Stretch((RectTransform)letter.transform, 0, 0, 0, 14);

        var info = UIKit.VStack(row, 6, null, "Info", TextAnchor.MiddleLeft);
        UIKit.Size(info, flexibleWidth: 1);
        profileTitle = UIKit.FitLabel(info, "", 44, "textPrimary", TextAlignmentOptions.Left);
        profileSub = UIKit.FitLabel(info, "", 32, "textSecondary", TextAlignmentOptions.Left, FontStyles.Normal);

        var stats = UIKit.HStack(info, 16, new RectOffset(0, 0, 10, 0), "Stats", TextAnchor.MiddleLeft);
        levelValue = Stat(stats, null, L.Get("profile_level"));
        streakValue = Stat(stats, Icon.Flame, L.Get("profile_streak"));
        coinValue = Stat(stats, Icon.Coin, L.Get("profile_coins"));
    }

    private static TMP_Text Stat(Transform parent, Icon? icon, string caption)
    {
        var column = UIKit.VStack(parent, 0, null, caption, TextAnchor.MiddleLeft);
        UIKit.EqualWidth(column);
        var line = UIKit.HStack(column, 6, null, "Value", TextAnchor.MiddleLeft, expandWidth: false);
        line.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = false;
        if (icon == Icon.Coin)
            UIKit.Coin(line, 34);
        else if (icon.HasValue)
            UIKit.IconImage(line, icon.Value, "accent", 34);
        var value = UIKit.FitLabel(line, "", 40, "textPrimary", TextAlignmentOptions.Left);
        UIKit.FitLabel(column, caption, 26, "textSecondary", TextAlignmentOptions.Left, FontStyles.Normal);
        return value;
    }

    // ---- rows ----------------------------------------------------------------------

    private static RectTransform Group(Transform parent, string name) =>
        UIKit.Card(parent, name, "surface", 0, 10);

    private static void Divider(Transform group)
    {
        var line = UIKit.Panel(group, "surfaceAlt", "Divider", Look.Flat, 0, 0, 0.8f);
        UIKit.Size(line, height: 3);
    }

    /// <summary>Icon badge + label row; returns a slot on the right for its control.</summary>
    private static RectTransform Row(Transform group, Icon icon, Color badge, string text, float controlWidth = -1)
    {
        var row = UIKit.HStack(group, 24, new RectOffset(22, 22, 0, 0), "Row", TextAnchor.MiddleLeft, expandWidth: false);
        row.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = false;
        UIKit.Size(row, height: RowHeight);

        UIKit.TintBadge(UIKit.IconBadge(row, icon, "accent", "accentText", BadgeSize), badge);

        var label = UIKit.FitLabel(row, text, 38, "textPrimary", TextAlignmentOptions.Left);
        UIKit.Size(label, flexibleWidth: 1);

        var slot = UIKit.Rect(row, "Control");
        var h = slot.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.childAlignment = TextAnchor.MiddleRight;
        h.childControlWidth = h.childControlHeight = true;
        h.childForceExpandWidth = controlWidth > 0;
        h.childForceExpandHeight = false;
        if (controlWidth > 0)
            UIKit.Size(slot, width: controlWidth);
        return slot;
    }

    /// <summary>Whole row is tappable; a chevron on the right says it opens something.</summary>
    private static GameObject Link(Transform group, Icon icon, Color badge, string text, Action onTap)
    {
        var slot = Row(group, icon, badge, text);
        UIKit.IconImage(slot, Icon.Chevron, "textSecondary", 36);

        var row = slot.parent.gameObject;
        var hit = row.AddComponent<Image>();
        hit.color = Color.clear;
        var button = row.AddComponent<Button>();
        button.targetGraphic = hit;
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(() =>
        {
            SfxPlayer.Instance?.Play(Sfx.Button);
            onTap();
        });
        return row;
    }

    /// <summary>
    /// Smoothness row: 30 / 60, plus the screen's top rate (capped at 120, as on phones) when it is above 60.
    /// Plain numbers, no "Hz"; a short note below.
    /// </summary>
    private void BuildFrameRate(Transform group)
    {
        int max = GameSettings.TopFrameRate;
        frameRateValues = max > 60 ? new[] { 30, 60, 0 } : new[] { 30, 60 };
        var labels = max > 60 ? new[] { "30", "60", max.ToString() } : new[] { "30", "60" };
        frameRate = UIKit.Segmented(Row(group, Icon.Bolt, Teal, L.Get("frame_rate"), max > 60 ? 360 : 260), labels, i =>
        {
            GameSettings.FrameRate = frameRateValues[i];
            Refresh();
        });

        var note = UIKit.Label(group, L.Get("frame_rate_note"), UIKit.CaptionSize - 2, "textSecondary", TextAlignmentOptions.Left);
        note.margin = new Vector4(24 + BadgeSize + 22, 0, 22, 18);
    }

    // ---- state --------------------------------------------------------------------

    public override void OnShow() => Refresh();

    private void Update()
    {
        if (Time.unscaledTime < nextNotificationRefresh)
            return;
        nextNotificationRefresh = Time.unscaledTime + 1f;
        RefreshNotificationAccess();
    }

    private void RefreshNotificationAccess()
    {
        if (blockedNotificationRow == null || permissionNotificationRow == null)
            return;
        var access = GameSettings.Notifications ? NotificationScheduler.Access : NotificationAccess.Allowed;
        blockedNotificationRow.SetActive(access == NotificationAccess.Blocked);
        permissionNotificationRow.SetActive(access == NotificationAccess.NeedsPermission);
    }

    private void Refresh()
    {
        var lang = GameSettings.Language;
        UIKit.SetSegment(language, lang == GameLanguage.Turkish ? 0 : 1);
        UIKit.SetSwitch(tileMarkers, GameSettings.ShowTileMarkers);
        UIKit.SetSegment(keyboard, GameSettings.LargeKeys ? 1 : 0);
        UIKit.SetSwitch(sound, GameSettings.Sound);
        UIKit.SetSwitch(music, GameSettings.Music);
        UIKit.SetSwitch(haptics, GameSettings.Haptics);
        UIKit.SetSwitch(notifications, GameSettings.Notifications);
        RefreshNotificationAccess();

        // A saved "max" on a 60 Hz screen behaves as 60.
        int rate = GameSettings.FrameRate;
        int index = Array.IndexOf(frameRateValues, rate);
        UIKit.SetSegment(frameRate, index >= 0 ? index : 1);

        if (SaveStore.Instance == null)
            return;
        var journey = Data.Journey(lang);
        var chapter = HubSummary.Chapter(journey);
        profileTitle.text = L.Get("chapter_card", chapter.Chapter);
        profileSub.text = Chapters.Get(chapter.Chapter).Name(lang);
        levelValue.text = journey.Level.ToString();
        streakValue.text = journey.Streak.ToString();
        coinValue.text = Data.Coins.ToString("N0");
    }
}
