using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Top of the main screens: coins and streak on the left, settings on the right.</summary>
public class TopBar : MonoBehaviour
{
    public const float Height = 140;

    private TMP_Text coinText;
    private TMP_Text streakText;
    private ThemedGraphic streakColor;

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
        var row = UIKit.HStack(rt, 24, new RectOffset(40, 40, 24, 16), "Row", TextAnchor.MiddleLeft, expandWidth: false);
        UIKit.Stretch(row);

        var coinPill = UIKit.HStack(row, 14, new RectOffset(22, 30, 10, 10), "Coins", TextAnchor.MiddleLeft, expandWidth: false);
        coinPill.gameObject.AddComponent<Image>();
        ThemedGraphic.Attach(coinPill.gameObject, "surface", panelSprite: true);
        CoinIcon = (RectTransform)UIKit.Dot(coinPill, "coin", 52).transform;
        coinText = UIKit.Label(coinPill, "0", 44, "textPrimary", TextAlignmentOptions.Left, FontStyles.Bold);
        coinText.textWrappingMode = TextWrappingModes.NoWrap;

        streakText = UIKit.Label(row, "", 38, "textSecondary", TextAlignmentOptions.Left, FontStyles.Bold);
        streakText.textWrappingMode = TextWrappingModes.NoWrap;
        streakColor = streakText.GetComponent<ThemedGraphic>();

        var spacer = UIKit.Rect(row, "Spacer");
        UIKit.Size(spacer, flexibleWidth: 1);

        var settings = UIKit.Button(row, L.Get("settings"), () => AppUI.Instance.Show(AppScreen.Settings),
            "surface", "textPrimary", height: 90, fontSize: 34);
        UIKit.Size(settings, height: 90, width: 250);
    }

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
        streakText.text = streak > 0 ? L.Get("streak_n", streak) : "";
        // The streak gets louder as it grows (spec §10).
        streakColor.Role = streak >= 3 ? "coin" : "textSecondary";
        streakText.fontSize = streak >= 7 ? 46 : 38;
    }
}
