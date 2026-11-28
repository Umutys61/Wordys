using System;
using TMPro;
using UnityEngine;
using Wordys.Core;

/// <summary>7-day login calendar (spec §7.2): days 1–6 give coins, day 7 a chest.</summary>
public class DailyRewardPopup : Popup
{
    private static readonly EconomyConfig Economy = EconomyConfig.Default;

    public override void Build(RectTransform card)
    {
        var data = SaveStore.Instance.Data;
        var status = LoginCalendar.GetStatus(data.Login, DateTime.Now);
        // Days already collected in the current run of the calendar.
        int claimedUpTo = status.CanClaim ? status.Day - 1 : status.Day;

        UIKit.Label(card, L.Get("daily_reward"), 58, "textPrimary", style: FontStyles.Bold);

        var strip = UIKit.HStack(card, 10, null, "Days");
        UIKit.Size(strip, height: 190);
        for (int day = 1; day <= 7; day++)
        {
            bool claimed = day <= claimedUpTo;
            bool today = status.CanClaim && day == status.Day;
            string role = claimed ? "accent" : today ? "coin" : "surfaceAlt";
            string textRole = claimed ? "accentText" : today ? "background" : "textSecondary";

            var slot = UIKit.VStack(strip, 6, new RectOffset(4, 4, 16, 16), $"Day{day}", TextAnchor.MiddleCenter);
            slot.gameObject.AddComponent<UnityEngine.UI.Image>();
            ThemedGraphic.Attach(slot.gameObject, role, Look.Raised, 0.22f, 8);
            UIKit.EqualWidth(slot);

            var dayLabel = UIKit.Label(slot, L.Get("login_day", day), 24, textRole, style: FontStyles.Bold);
            dayLabel.textWrappingMode = TextWrappingModes.NoWrap;
            dayLabel.enableAutoSizing = true;
            dayLabel.fontSizeMin = 16;
            dayLabel.fontSizeMax = 24;
            string reward = day == 7 ? L.Get("chest") : Economy.LoginRewards[day - 1].ToString();
            var rewardLabel = UIKit.Label(slot, reward, day == 7 ? 26 : 38, textRole, style: FontStyles.Bold);
            rewardLabel.textWrappingMode = TextWrappingModes.NoWrap;
            rewardLabel.enableAutoSizing = true;
            rewardLabel.fontSizeMin = 18;
            rewardLabel.fontSizeMax = day == 7 ? 26 : 38;
        }

        string info = status.CanClaim ? RewardText(status.Day) : L.Get("login_claimed");
        UIKit.Label(card, info, 40, status.CanClaim ? "coin" : "textSecondary", style: FontStyles.Bold);

        var claim = UIKit.Button(card, L.Get(status.CanClaim ? "claim" : "claimed"), Claim, size: BtnSize.Large, icon: Icon.Gift);
        claim.interactable = status.CanClaim;
        UIKit.Button(card, L.Get("close"), Close, "surfaceAlt", "textPrimary");
    }

    private static string RewardText(int day)
    {
        if (day < 7)
            return L.Get("plus_coins", Economy.LoginRewards[day - 1]);
        var chest = Chests.ForLoginDay7();
        return L.Get("chest_opened", chest.Coins, chest.HintTokens);
    }

    private void Claim()
    {
        var data = SaveStore.Instance.Data;
        var result = LoginCalendar.Claim(data.Login, DateTime.Now);
        if (!result.CanClaim)
        {
            Close();
            return;
        }

        if (result.Day < 7)
        {
            data.Coins += Economy.LoginRewards[result.Day - 1];
            SfxPlayer.Instance?.Play(Sfx.Coin);
        }
        else
        {
            JourneyProgress.ApplyChest(data, Chests.ForLoginDay7());
            SfxPlayer.Instance?.Play(Sfx.Chest);
        }
        SaveStore.Instance.MarkDirty();

        var from = (RectTransform)transform.Find("Card");
        Close();
        if (from != null && AppUI.Instance.TopBar != null)
            Effects.CoinFly(from, AppUI.Instance.TopBar.CoinIcon, 8);
    }
}
