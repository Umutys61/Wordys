using TMPro;
using UnityEngine;
using Wordys.Core;

/// <summary>Pick a word length for free play; lengths not reached in the journey yet are locked.</summary>
public class FreePlayPopup : Popup
{
    private static readonly (int length, int unlockLevel)[] Lengths =
    {
        (4, 1),
        (5, LevelRules.FiveLetterUnlock),
        (6, LevelRules.SixLetterUnlock),
        (7, LevelRules.SevenLetterUnlock),
    };

    public override Color? Accent => (Color)new Color32(0x2F, 0x6F, 0xD8, 255);
    public override Icon? Badge => Icon.Grid;

    public override void Build(RectTransform card)
    {
        UIKit.Label(card, L.Get("free_play"), 58, "textPrimary", style: FontStyles.Bold);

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
                    AppUI.Instance.Menu.OnFreePlay(n);
                },
                open ? "accent" : "surfaceAlt", open ? "accentText" : "textSecondary", icon: open ? Icon.Play : Icon.Lock);
            button.interactable = open;
        }

        UIKit.Button(card, L.Get("close"), Close, "surfaceAlt", "textPrimary");
    }
}
