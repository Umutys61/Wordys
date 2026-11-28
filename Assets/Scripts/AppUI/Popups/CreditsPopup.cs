using TMPro;
using UnityEngine;

/// <summary>
/// Attribution required by the word-list sources' licences (docs/wordlists/SOURCES.md).
/// Source names and licences stay in English: they are proper names.
/// </summary>
public class CreditsPopup : Popup
{
    private const string Attribution =
        "Turkish dictionary data: Zemberek-NLP, Apache License 2.0, (c) Ahmet A. Akin, Mehmet D. Akin.\n\n" +
        "Word frequency data: FrequencyWords by Hermit Dave (derived from OpenSubtitles), CC BY-SA 4.0.\n\n" +
        "English dictionary: ENABLE (public domain).\n\n" +
        "Profanity filter list: LDNOOBW contributors, CC BY 4.0.\n\n" +
        "Font: Liberation Sans, SIL Open Font License 1.1.";

    public override void Build(RectTransform card)
    {
        UIKit.Label(card, L.Get("credits"), 56, "textPrimary", style: FontStyles.Bold);
        UIKit.Label(card, Attribution, 30, "textSecondary", TextAlignmentOptions.Left);
        UIKit.Button(card, L.Get("close"), Close, "surfaceAlt", "textPrimary", height: 110, fontSize: 40);
    }
}
