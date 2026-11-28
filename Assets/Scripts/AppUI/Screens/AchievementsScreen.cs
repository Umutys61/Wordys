using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Wordys.Core;

/// <summary>
/// Every achievement with its progress; finished ones are collected here with "CLAIM +coins".
/// Ready-to-claim ones are listed first, then the ones in progress, then the collected ones.
/// </summary>
public class AchievementsScreen : ScreenBase
{
    public override AppScreen Id => AppScreen.Achievements;
    public override bool ShowsNav => false;

    private RectTransform list;
    private TMP_Text summary;

    private static SaveData Data => SaveStore.Instance.Data;

    protected override void Build(RectTransform root)
    {
        var content = ContentArea(root);

        var header = UIKit.HStack(content, 20, new RectOffset((int)UIKit.Margin, (int)UIKit.Margin, 0, 0), "Header",
            TextAnchor.MiddleLeft, expandWidth: false);
        UIKit.Top(header, 110);
        header.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = false;
        UIKit.IconButton(header, Icon.Back, () => AppUI.Instance.Back());
        var title = UIKit.FitLabel(header, L.Get("achievements"), 56, "textPrimary", TextAlignmentOptions.Left);
        UIKit.Size(title, flexibleWidth: 1);
        summary = UIKit.Label(header, "", 36, "coin", TextAlignmentOptions.Right, FontStyles.Bold);
        summary.textWrappingMode = TextWrappingModes.NoWrap;

        var scroll = UIKit.ScrollList(content, out list, 18);
        UIKit.Stretch((RectTransform)scroll.transform, 0, 120, 0, 0);
    }

    public override void OnShow() => Rebuild();

    private void Rebuild()
    {
        UIKit.Clear(list);
        var d = Data;
        summary.text = $"{Achievements.UnlockedCount(d)}/{Achievements.All.Length}";

        foreach (var pass in new[] { 0, 1, 2 })
            foreach (var a in Achievements.All)
            {
                int group = Achievements.CanClaim(d, a) ? 0 : Achievements.IsClaimed(d, a) ? 2 : 1;
                if (group == pass)
                    Row(a);
            }
    }

    private void Row(AchievementDef a)
    {
        var d = Data;
        var lang = GameSettings.Language;
        bool claimable = Achievements.CanClaim(d, a);
        bool claimed = Achievements.IsClaimed(d, a);

        var card = UIKit.Panel(list, "surface", a.Id, Look.Raised, UIKit.CardRadius, UIKit.CardEdge, claimed ? 0.6f : 1f);
        var row = card.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.padding = new RectOffset(24, 24, 20, 20 + UIKit.CardEdge);
        row.spacing = 20;
        row.childAlignment = TextAnchor.MiddleLeft;
        row.childControlWidth = row.childControlHeight = true;
        row.childForceExpandWidth = false;
        row.childForceExpandHeight = false;

        string badgeRole = claimable || claimed ? "coin" : "surfaceAlt";
        UIKit.IconBadge(card, Icon.Trophy, badgeRole, badgeRole == "coin" ? "background" : "textSecondary", 84);

        var texts = UIKit.VStack(card, 6, null, "Texts", TextAnchor.MiddleLeft);
        UIKit.Size(texts, flexibleWidth: 1);
        UIKit.FitLabel(texts, a.Name(lang), 38, "textPrimary", TextAlignmentOptions.Left);
        UIKit.Label(texts, a.Description(lang), 28, "textSecondary", TextAlignmentOptions.Left);
        if (!claimed && !claimable)
        {
            int progress = Achievements.Progress(d, a);
            var bar = UIKit.HStack(texts, 12, null, "Progress", TextAnchor.MiddleLeft);
            UIKit.Size(bar, height: 30);
            var track = UIKit.ProgressBar(bar, out var fill, 22);
            UIKit.Size(track, height: 22, flexibleWidth: 1);
            UIKit.SetProgress(fill, progress / (float)a.Target);
            var count = UIKit.Label(bar, $"{progress}/{a.Target}", 24, "textSecondary", TextAlignmentOptions.Right, FontStyles.Bold);
            count.textWrappingMode = TextWrappingModes.NoWrap;
        }

        if (claimable)
        {
            var claim = UIKit.Button(card, "+" + a.Reward, () => Claim(a), "accent", "accentText", BtnSize.Small, Icon.Coin, "coin");
            UIKit.Size(claim, height: 96, width: 200);
            Tween.Punch(claim.transform, 0.08f, 0.5f, 0.2f);
        }
        else if (claimed)
        {
            UIKit.IconImage(card, Icon.Check, "accent", 56);
        }
        else
        {
            var reward = UIKit.HStack(card, 6, null, "Reward", TextAnchor.MiddleRight, expandWidth: false);
            UIKit.Coin(reward, 36);
            var text = UIKit.Label(reward, a.Reward.ToString(), 32, "textSecondary", style: FontStyles.Bold);
            text.textWrappingMode = TextWrappingModes.NoWrap;
        }
    }

    private void Claim(AchievementDef a)
    {
        int added = Achievements.Claim(Data, a);
        if (added <= 0)
            return;
        SaveStore.Instance.MarkDirty();
        SfxPlayer.Instance?.Play(Sfx.Chest);
        var from = list.Find(a.Id) as RectTransform;
        if (from != null && AppUI.Instance.TopBar != null)
            Effects.CoinFly(from, AppUI.Instance.TopBar.CoinIcon, Mathf.Clamp(added / 25, 3, 10));
        Rebuild();
    }
}
