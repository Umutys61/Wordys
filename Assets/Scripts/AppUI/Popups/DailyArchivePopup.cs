using System;
using TMPro;
using UnityEngine;
using Wordys.Core;

public sealed class DailyArchivePopup : Popup
{
    public override Color? Accent => (Color)new Color32(0x12, 0xA8, 0x6B, 255);
    public override Icon? Badge => Icon.Calendar;

    public override void Build(RectTransform card)
    {
        var language = GameSettings.Language;
        var daily = SaveStore.Instance.Data.DailyFor(language);
        int today = DailyWord.DayNumber(DateTime.Now);
        var menu = AppUI.Instance.Menu;

        UIKit.Label(card, L.Get("daily_word"), UIKit.TitleSize, "textPrimary", style: FontStyles.Bold);
        UIKit.Button(card, L.Get(DailyProgress.HasPlayed(daily, today) ? "daily_result_today" : "daily_play_today"), () =>
        {
            Close();
            menu.OnPlayDaily();
        }, icon: Icon.Play);

        var archive = UIKit.VStack(card, 8, null, "Archive");
        UIKit.Label(archive, L.Get("daily_archive"), UIKit.BodySize, "textPrimary", style: FontStyles.Bold);
        for (int day = today - 1; DailyProgress.IsArchiveDay(day, today); day--)
        {
            int selected = day;
            var round = DailyProgress.FindArchiveRound(daily, selected);
            string date = DailyProgress.ArchiveDate(selected, language);
            string status = round?.Won switch
            {
                true => L.Get("archive_won"),
                false => L.Get("archive_lost"),
                _ => round?.Guesses.Count > 0 || round?.Hints.Used == true ? L.Get("archive_resume") : null
            };
            UIKit.Button(archive, status == null ? date : $"{date} · {status}", () =>
            {
                Close();
                menu.OnPlayDailyArchive(selected);
            }, "surfaceAlt", "textPrimary", size: BtnSize.Small,
                icon: round?.Won.HasValue == true ? Icon.Stats : Icon.Play);
        }

        UIKit.Button(card, L.Get("close"), Close, "surfaceAlt", "textPrimary", size: BtnSize.Small);
    }
}
