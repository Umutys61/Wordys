using TMPro;
using UnityEngine;
using Wordys.Core;

/// <summary>
/// "Game Modes": Free Play (pick a word length; six and seven letters unlock in the journey) and Word Chain.
/// </summary>
public class GameModesPopup : Popup
{
    private static readonly (int length, int unlockLevel)[] Lengths =
    {
        (4, 1),
        (5, 1),
        (6, LevelRules.SixLetterUnlock),
        (7, LevelRules.SevenLetterUnlock),
    };

    public override Color? Accent => (Color)new Color32(0x2F, 0x6F, 0xD8, 255);
    public override Icon? Badge => Icon.Grid;

    public override void Build(RectTransform card)
    {
        UIKit.Label(card, L.Get("game_modes"), 58, "textPrimary", style: FontStyles.Bold);
        Section(card, L.Get("free_play"));

        var data = SaveStore.Instance.Data;
        var language = GameSettings.Language;
        int highest = data.Journey(language).HighestLevel;
        foreach (var (length, unlockLevel) in Lengths)
        {
            bool open = highest >= unlockLevel;
            int n = length;
            bool canResume = open && data.FreePlayStats(language, n).CurrentWord?.Length == n;
            var button = UIKit.Button(card,
                open ? L.Get(canResume ? "resume_free_play" : "n_letters_btn", n) :
                    $"{L.Get("n_letters_btn", n)} · {L.Get("unlocks_at", unlockLevel)}",
                () =>
                {
                    Close();
                    Services.Analytics?.Log("free_play_pick", ("mode", "length"), ("length", n));
                    AppUI.Instance.Menu.OnFreePlay(n);
                },
                open ? "accent" : "surfaceAlt", open ? "accentText" : "textSecondary", icon: open ? Icon.Play : Icon.Lock);
            button.interactable = open;
        }

        Section(card, L.Get("word_chain_section"));
        bool dailyOpen = data.WordChain.CanStartDaily(DailyWord.DayNumber(System.DateTime.Now));
        ChainButton(card, WordChainMode.Daily,
            dailyOpen ? L.Get("word_chain_daily") : $"{L.Get("word_chain_daily")} · {L.Get("word_chain_daily_used")}",
            dailyOpen ? "accent" : "surfaceAlt", dailyOpen ? "accentText" : "textSecondary", Icon.Calendar);
        var row1 = UIKit.HStack(card, 12);
        ChainButton(row1, WordChainMode.Classic, L.Get("word_chain_classic"), "surfaceAlt", "textPrimary", null, half: true);
        ChainButton(row1, WordChainMode.Timed, L.Get("word_chain_timed"), "surfaceAlt", "textPrimary", null, half: true);
        var row2 = UIKit.HStack(card, 12);
        ChainButton(row2, WordChainMode.Endless, L.Get("word_chain_endless"), "surfaceAlt", "textPrimary", null, half: true);
        ChainButton(row2, WordChainMode.Versus, L.Get("word_chain_versus"), "surfaceAlt", "textPrimary", null, half: true);

        UIKit.Button(card, L.Get("close"), Close, "surfaceAlt", "textPrimary");
    }

    private void ChainButton(RectTransform parent, WordChainMode mode, string label, string bg, string fg, Icon? icon, bool half = false)
    {
        var button = UIKit.Button(parent, label, () =>
        {
            Close();
            Services.Analytics?.Log("free_play_pick", ("mode", "word_chain"), ("length", 0));
            WordChainScreen.Open(mode);
        }, bg, fg, icon: icon);
        if (half)
            UIKit.EqualWidth(button);
    }

    private static void Section(RectTransform card, string title) =>
        UIKit.Label(card, title, 30, "textSecondary", style: FontStyles.Bold);
}
