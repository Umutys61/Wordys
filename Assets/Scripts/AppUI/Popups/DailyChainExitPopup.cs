using UnityEngine;

public sealed class DailyChainExitPopup : Popup
{
    public override void Build(RectTransform card)
    {
        UIKit.FitLabel(card, L.Get("word_chain_daily_exit_title"), UIKit.TitleSize);
        UIKit.Label(card, L.Get("word_chain_daily_exit_body"), UIKit.BodySize, "textSecondary");
        UIKit.Button(card, L.Get("word_chain_daily_exit_continue"), Close, icon: Icon.Play);
        UIKit.Button(card, L.Get("word_chain_daily_exit_confirm"), () => AppUI.Instance.ShowHome(),
            "surfaceAlt", "textPrimary");
    }
}
