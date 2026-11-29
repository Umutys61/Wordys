using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Wordys.Core;

/// <summary>
/// Daily word window: play today, the streak shields (Seri Kalkanı) and the last seven days.
/// One past day a day is free; more cost coins or a rewarded ad. Days already started stay open.
/// </summary>
public sealed class DailyArchivePopup : Popup
{
    public static readonly Color ShieldColor = new Color32(0x3B, 0x82, 0xE0, 255);
    private static readonly Color DailyColor = new Color32(0x12, 0xA8, 0x6B, 255);

    public override Color? Accent => DailyColor;
    public override Icon? Badge => Icon.Calendar;

    public override void Build(RectTransform card)
    {
        var language = GameSettings.Language;
        var data = SaveStore.Instance.Data;
        var daily = data.DailyFor(language);
        int today = DailyWord.DayNumber(DateTime.Now);
        var menu = AppUI.Instance.Menu;

        UIKit.Label(card, L.Get("daily_word"), UIKit.TitleSize, "textPrimary", style: FontStyles.Bold);
        UIKit.Button(card, L.Get(DailyProgress.HasPlayed(daily, today) ? "daily_result_today" : "daily_play_today"), () =>
        {
            Close();
            menu.OnPlayDaily();
        }, icon: Icon.Play);

        ShieldRow(card, daily, today);

        // No past days yet (first day of the daily word): no archive heading either.
        if (DailyProgress.IsArchiveDay(today - 1, today))
        {
            var archive = UIKit.VStack(card, 8, null, "Archive");
            UIKit.Label(archive, L.Get("daily_archive"), UIKit.BodySize, "textPrimary", style: FontStyles.Bold);
            for (int day = today - 1; DailyProgress.IsArchiveDay(day, today); day--)
                ArchiveRow(archive, daily, day, today, language);
        }

        UIKit.Button(card, L.Get("close"), Close, "surfaceAlt", "textPrimary", size: BtnSize.Small);
    }

    // ---- streak shields --------------------------------------------------------------------

    private void ShieldRow(RectTransform card, DailyState daily, int today)
    {
        var economy = EconomyConfig.Default;
        var box = UIKit.Card(card, "Shields", "surfaceAlt", 10, 22, TextAnchor.MiddleLeft);
        var row = UIKit.HStack(box, 16, null, "Row", TextAnchor.MiddleLeft, expandWidth: false);
        row.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = false;
        for (int i = 0; i < economy.MaxStreakShields; i++)
        {
            var icon = UIKit.IconImage(row, Icon.Shield, "textSecondary", 54);
            icon.GetComponent<ThemedGraphic>().FixedColor = i < daily.Shields ? ShieldColor : new Color(0.5f, 0.5f, 0.55f, 0.35f);
        }
        var texts = UIKit.VStack(row, 2, null, "Texts", TextAnchor.MiddleLeft);
        UIKit.Size(texts, flexibleWidth: 1);
        UIKit.FitLabel(texts, L.Get("shield_title", daily.Shields, economy.MaxStreakShields), 34, "textPrimary", TextAlignmentOptions.Left);
        UIKit.Label(texts, L.Get("shield_desc"), UIKit.CaptionSize, "textSecondary", TextAlignmentOptions.Left);

        if (!DailyProgress.CanAddShield(daily, economy))
            return;
        UIKit.Button(box, L.Get("shield_get"), () =>
        {
            Close();
            AppUI.Instance.Popups.Show<UnlockPopup>(p => p.Setup(L.Get("shield_name"), L.Get("shield_offer"),
                economy.StreakShieldCost,
                () =>
                {
                    bool ok = DailyProgress.BuyShield(SaveStore.Instance.Data, daily, economy);
                    if (ok)
                        Services.Analytics?.Log("streak_shield_get", ("method", "coins"));
                    return ok;
                },
                DailyProgress.CanEarnShieldByAd(daily, economy, today) ? "streak_shield" : null,
                () =>
                {
                    if (DailyProgress.AddShieldFromAd(daily, economy, today))
                        Services.Analytics?.Log("streak_shield_get", ("method", "ad"));
                },
                Icon.Shield, ShieldColor));
        }, "surface", "textPrimary", BtnSize.Small, Icon.Shield);
    }

    // ---- archive ---------------------------------------------------------------------------

    private void ArchiveRow(RectTransform archive, DailyState daily, int day, int today, GameLanguage language)
    {
        var menu = AppUI.Instance.Menu;
        var round = DailyProgress.FindArchiveRound(daily, day);
        var access = DailyProgress.AccessFor(daily, day, today);
        string date = DailyProgress.ArchiveDate(day, language);
        string status = round?.Won switch
        {
            true => L.Get("archive_won"),
            false => L.Get("archive_lost"),
            _ => round?.Guesses.Count > 0 || round?.Hints.Used == true ? L.Get("archive_resume") : null
        };
        if (status == null)
            status = access == DailyProgress.ArchiveAccess.Free ? L.Get("archive_free")
                : access == DailyProgress.ArchiveAccess.Paid ? L.Get("archive_cost", EconomyConfig.Default.ArchiveDayCost)
                : null;

        UIKit.Button(archive, status == null ? date : $"{date} · {status}", () =>
        {
            Close();
            switch (access)
            {
                case DailyProgress.ArchiveAccess.Free:
                    DailyProgress.UseFreeArchive(daily, today);
                    SaveStore.Instance.MarkDirty();
                    menu.OnPlayDailyArchive(day);
                    break;
                case DailyProgress.ArchiveAccess.Paid:
                    OfferPaidDay(day, date);
                    break;
                default:
                    menu.OnPlayDailyArchive(day);
                    break;
            }
        }, "surfaceAlt", "textPrimary", size: BtnSize.Small,
            icon: round?.Won.HasValue == true ? Icon.Stats : access == DailyProgress.ArchiveAccess.Paid ? Icon.Lock : Icon.Play);
    }

    private static void OfferPaidDay(int day, string date)
    {
        var menu = AppUI.Instance.Menu;
        int cost = EconomyConfig.Default.ArchiveDayCost;
        AppUI.Instance.Popups.Show<UnlockPopup>(p => p.Setup(date, L.Get("archive_paid_offer"), cost,
            () =>
            {
                if (!CoinFlow.Spend(SaveStore.Instance.Data, cost, "archive_day"))
                    return false;
                Services.Analytics?.Log("archive_unlock", ("method", "coins"));
                menu.OnPlayDailyArchive(day);
                return true;
            },
            "archive_day",
            () =>
            {
                Services.Analytics?.Log("archive_unlock", ("method", "ad"));
                menu.OnPlayDailyArchive(day);
            },
            Icon.Calendar, DailyColor));
    }
}
