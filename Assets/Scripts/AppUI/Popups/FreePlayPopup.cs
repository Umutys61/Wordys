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

    public override void Build(RectTransform card)
    {
        UIKit.Label(card, L.Get("free_play"), 58, "textPrimary", style: FontStyles.Bold);

        int highest = SaveStore.Instance.Data.Journey(GameSettings.Language).HighestLevel;
        foreach (var (length, unlockLevel) in Lengths)
        {
            bool open = highest >= unlockLevel;
            int n = length;
            var button = UIKit.Button(card,
                open ? L.Get("n_letters_btn", n) : $"{L.Get("n_letters_btn", n)} · {L.Get("unlocks_at", unlockLevel)}",
                () =>
                {
                    Close();
                    AppUI.Instance.Menu.OnFreePlay(n);
                },
                open ? "accent" : "surfaceAlt", open ? "accentText" : "textSecondary", height: 120, fontSize: 44);
            button.interactable = open;
        }

        UIKit.Button(card, L.Get("close"), Close, "surfaceAlt", "textPrimary", height: 110, fontSize: 40);
    }
}
