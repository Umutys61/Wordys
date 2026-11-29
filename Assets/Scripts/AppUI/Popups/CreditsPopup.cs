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
        "Turkish word meanings: (c) Wiktionary (tr.wiktionary.org) contributors, CC BY-SA 4.0; " +
        "shortened and edited for the game.\n\n" +
        "English word meanings: WordNet 3.0, (c) 2006 Princeton University (WordNet licence); shortened.\n\n" +
        "Firebase Unity SDK, Apache License 2.0, (c) Google LLC.\n\n" +
        "Fonts: Baloo 2, (c) The Baloo 2 Project Authors, and Liberation Sans; SIL Open Font License 1.1.\n\n" +
        "Google Mobile Ads Unity Plugin and External Dependency Manager, Apache License 2.0, (c) Google LLC.\n\n" +
        "Newtonsoft Json.NET, MIT License, (c) James Newton-King.\n\n" +
        "Unity In-App Purchasing and Unity engine, Unity Companion / Unity Terms of Service, (c) Unity Technologies.";

    public override Color? Accent => (Color)new Color32(0xE0, 0xA0, 0x1A, 255);
    public override Icon? Badge => Icon.Star;

    public override void Build(RectTransform card)
    {
        UIKit.Label(card, L.Get("credits"), 56, "textPrimary", style: FontStyles.Bold);
        UIKit.Label(card, Attribution, 26, "textSecondary", TextAlignmentOptions.Left);
        UIKit.Button(card, L.Get("close"), Close, "surfaceAlt", "textPrimary");
    }
}
