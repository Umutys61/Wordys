using System;
using TMPro;
using UnityEngine;
using Wordys.Core;

/// <summary>7-day login calendar (spec §7.2): days 1–6 give coins, day 7 a chest.</summary>
public class DailyRewardPopup : Popup
{
    private static readonly EconomyConfig Economy = EconomyConfig.Default;

    public override Color? Accent => (Color)new Color32(0xE0, 0xA0, 0x1A, 255);
    public override Icon? Badge => Icon.Gift;

    public override void Build(RectTransform card)
    {
        var data = SaveStore.Instance.Data;
        var status = LoginCalendar.GetStatus(data.Login, DateTime.Now);
        // Days already collected in the current run of the calendar.
        int claimedUpTo = status.CanClaim ? status.Day - 1 : status.Day;

        UIKit.Label(card, L.Get("daily_reward"), 58, "textPrimary", style: FontStyles.Bold);

        var strip = UIKit.HStack(card, 10, null, "Days");
        UIKit.Size(strip, height: 210);
        for (int day = 1; day <= 7; day++)
        {
            bool claimed = day <= claimedUpTo;
            bool today = status.CanClaim && day == status.Day;
            // Today stands out (green, a little bigger); collected days are ticked; day 7 is a gift.
            string role = today ? "accent" : "surfaceAlt";
            string textRole = today ? "accentText" : claimed ? "textSecondary" : "textPrimary";

            var slot = UIKit.VStack(strip, 4, new RectOffset(4, 4, 14, 20), $"Day{day}", TextAnchor.MiddleCenter);
            slot.gameObject.AddComponent<UnityEngine.UI.Image>();
            ThemedGraphic.Attach(slot.gameObject, role, Look.Raised, 0.22f, 8, claimed ? 0.6f : 1f);
            UIKit.EqualWidth(slot);
            if (today)
                slot.localScale = Vector3.one * 1.08f;

            var dayLabel = UIKit.FitLabel(slot, L.Get("login_day", day), 22, textRole);
            dayLabel.fontSizeMin = 14;

            Icon icon = claimed ? Icon.Check : day == 7 ? Icon.Gift : Icon.Coin;
            string iconRole = claimed ? "accent" : day == 7 && today ? "accentText" : "coin";
            var iconRow = UIKit.HStack(slot, 0, null, "Icon", TextAnchor.MiddleCenter, expandWidth: false);
            UIKit.Size(iconRow, height: 56);
            UIKit.IconImage(iconRow, icon, iconRole, claimed ? 44 : 52);

            string reward = day == 7 ? L.Get("chest") : Economy.LoginRewards[day - 1].ToString();
            var rewardLabel = UIKit.FitLabel(slot, reward, day == 7 ? 24 : 32, textRole);
            rewardLabel.fontSizeMin = 14;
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
            CoinFlow.Earn(data, Economy.LoginRewards[result.Day - 1], "login");
            SfxPlayer.Instance?.Play(Sfx.Coin);
        }
        else
        {
            // Day 7: the chest opens in the same window as a chapter chest.
            var chest = Chests.ForLoginDay7();
            JourneyProgress.ApplyChest(data, chest);
            SaveStore.Instance.MarkDirty();
            var host = Host;
            Close();
            host.Show<ChestPopup>(p => p.Setup(chest, L.Get("day7_chest"), L.Get("weekly_reward"),
                ThemeColors.Get("coin"), L.Get("see_you_tomorrow")));
            return;
        }
        SaveStore.Instance.MarkDirty();

        var from = (RectTransform)transform.Find("Card");
        Close();
        if (from != null && AppUI.Instance.TopBar != null)
            Effects.CoinFly(from, AppUI.Instance.TopBar.CoinIcon, 8);
    }
}
