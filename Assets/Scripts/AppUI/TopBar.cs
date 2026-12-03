using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Top of the main screens: coin and streak pills on the left, settings (gear) on the right.</summary>
public class TopBar : MonoBehaviour
{
    public const float Height = 140;

    private TMP_Text coinText;
    private GameObject gear;
    private TMP_Text streakText;
    private GameObject streakPill;
    private ThemedGraphic streakIcon;

    /// <summary>Where flying coins land.</summary>
    public RectTransform CoinIcon { get; private set; }

    public static TopBar Create(Transform parent)
    {
        var rt = UIKit.Rect(parent, "TopBar");
        UIKit.Top(rt, Height);
        var bar = rt.gameObject.AddComponent<TopBar>();
        bar.Build(rt);
        bar.Refresh(); // OnEnable ran before Build, when there were no labels to fill yet
        return bar;
    }

    private void Build(RectTransform rt)
    {
        var row = UIKit.HStack(rt, 16, new RectOffset((int)UIKit.Margin, (int)UIKit.Margin, 24, 16), "Row", TextAnchor.MiddleLeft, expandWidth: false);
        UIKit.Stretch(row);
        row.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = false;

        var coins = UIKit.Pill(row, name: "Coins");
        CoinIcon = (RectTransform)UIKit.Coin(coins, 54).transform;
        coinText = UIKit.Label(coins, "0", 42, "textPrimary", TextAlignmentOptions.Left, FontStyles.Bold);
        coinText.textWrappingMode = TextWrappingModes.NoWrap;

        var streak = UIKit.Pill(row, name: "Streak");
        streakPill = streak.gameObject;
        streakIcon = UIKit.IconImage(streak, Icon.Flame, "textSecondary", 44).GetComponent<ThemedGraphic>();
        streakText = UIKit.Label(streak, "", 38, "textPrimary", TextAlignmentOptions.Left, FontStyles.Bold);
        streakText.textWrappingMode = TextWrappingModes.NoWrap;

        var spacer = UIKit.Rect(row, "Spacer");
        UIKit.Size(spacer, flexibleWidth: 1);

        gear = UIKit.IconButton(row, Icon.Gear, () => AppUI.Instance.Show(AppScreen.Settings)).gameObject;
    }

    /// <summary>Hidden during a word chain: leaving for Settings would silently end the round.</summary>
    public void ShowSettings(bool visible) => gear.SetActive(visible);

    private void OnEnable()
    {
        if (SaveStore.Instance != null)
            SaveStore.Instance.OnChanged += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        if (SaveStore.Instance != null)
            SaveStore.Instance.OnChanged -= Refresh;
    }

    public void Refresh()
    {
        if (coinText == null || SaveStore.Instance == null)
            return;

        var data = SaveStore.Instance.Data;
        coinText.text = data.Coins.ToString();

        int streak = data.Journey(GameSettings.Language).Streak;
        streakPill.SetActive(streak > 0);
        streakText.text = streak.ToString();
        // The streak flame lights up as it grows (spec §10).
        streakIcon.Role = streak >= 3 ? "tileWrongPlace" : "textSecondary";
    }
}
