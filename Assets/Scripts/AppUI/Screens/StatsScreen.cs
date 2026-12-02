using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Wordys.Core;

/// <summary>
/// Statistics and Word Chain records for the current language, plus the player's searchable dictionary.
/// </summary>
public class StatsScreen : ScreenBase
{
    public override AppScreen Id => AppScreen.Stats;

    private enum Tab { Journey, Daily, Free, Chain, Dictionary }

    /// <summary>Entries drawn at once; past this the player narrows it down with the search box.</summary>
    private const int MaxEntries = 120;

    private RectTransform list;
    private Button[] tabs;
    private Tab tab = Tab.Journey;

    private GameLanguage dictLanguage;
    private string dictQuery = "";
    private RectTransform dictEntries;
    private TMP_Text dictCount;

    private static SaveData Data => SaveStore.Instance.Data;

    protected override void Build(RectTransform root)
    {
        var content = ContentArea(root);

        var top = UIKit.VStack(content, 24, new RectOffset((int)UIKit.Margin, (int)UIKit.Margin, 0, 0), "Top");
        UIKit.Top(top, 210);
        var title = UIKit.Label(top, L.Get("statistics"), UIKit.TitleSize, "textPrimary", style: FontStyles.Bold);
        UIKit.Size(title, height: 90);
        tabs = UIKit.Segmented(top, new[] { L.Get("tab_journey"), L.Get("tab_daily"), L.Get("tab_free"),
            L.Get("tab_chain"), L.Get("tab_dictionary") }, i =>
        {
            if ((Tab)i == Tab.Dictionary && tab != Tab.Dictionary)
                OpenDictionary();
            tab = (Tab)i;
            Rebuild();
        }, 88);

        var scroll = UIKit.ScrollList(content, out list, 24);
        UIKit.Stretch((RectTransform)scroll.transform, 0, 226, 0, 0);
    }

    public override void OnShow()
    {
        if (tab == Tab.Dictionary)
            OpenDictionary();
        Rebuild();
    }

    private void Rebuild()
    {
        UIKit.SetSegment(tabs, (int)tab);
        UIKit.Clear(list);
        var lang = GameSettings.Language;
        var journey = Data.Journey(lang);

        switch (tab)
        {
            case Tab.Journey:
                Tiles((journey.Level.ToString(), "level_label", null, "textPrimary"),
                    (HubSummary.Chapter(journey).Chapter.ToString(), "chapter_label", null, "textPrimary"),
                    (journey.Played.ToString(), "played", null, "textPrimary"));
                Tiles(("%" + HubSummary.WinPercent(journey), "win_pct", null, "accent"),
                    (journey.Streak.ToString(), "streak", Icon.Flame, "textPrimary"),
                    (journey.BestStreak.ToString(), "best_streak", Icon.Trophy, "textPrimary"));
                Distribution(journey.GuessDistribution);
                LeaderboardButton();
                break;

            case Tab.Daily:
                var daily = Data.DailyFor(lang);
                int streak = HubSummary.Daily(daily, DateTime.Now).Streak;
                Tiles((daily.Played.ToString(), "played", null, "textPrimary"),
                    ("%" + HubSummary.WinPercent(daily), "win_pct", null, "accent"));
                Tiles((streak.ToString(), "streak", Icon.Flame, "textPrimary"),
                    (daily.BestStreak.ToString(), "best_streak", Icon.Trophy, "textPrimary"));
                Distribution(daily.GuessDistribution);
                break;

            case Tab.Free:
                FreePlay(journey);
                break;

            case Tab.Chain:
                ChainRecords(lang);
                break;

            case Tab.Dictionary:
                Dictionary();
                break;
        }
    }

    private void ChainRecords(GameLanguage language)
    {
        var state = Data.WordChain;
        var modes = new[] { WordChainMode.Timed, WordChainMode.Classic, WordChainMode.Endless, WordChainMode.Daily };
        foreach (var mode in modes)
        {
            var record = state.Best(language, mode);
            UIKit.SectionLabel(list, L.Get("word_chain_" + mode.ToString().ToLowerInvariant()));
            if (record.Length < 2)
            {
                UIKit.Label(list, L.Get("word_chain_no_record"), 30, "textSecondary");
                continue;
            }
            // Saved lengths include the starter; show only words the player added.
            Tiles((record.Score.ToString(), "word_chain_best_score", Icon.Trophy, "accent"),
                ((record.Length - 1).ToString(), "word_chain_best_words", null, "textPrimary"));
        }
    }

    // ---- tiles ------------------------------------------------------------------

    private void Tiles(params (string value, string key, Icon? icon, string role)[] cells)
    {
        var row = UIKit.HStack(list, 20, null, "Tiles");
        UIKit.Size(row, height: 170);
        foreach (var (value, key, icon, role) in cells)
        {
            var tile = UIKit.FlatCard(row, "surface", key);
            UIKit.EqualWidth(tile);
            var v = tile.gameObject.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(12, 12, 14, 14);
            v.childAlignment = TextAnchor.MiddleCenter;
            v.childControlWidth = v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;

            var line = UIKit.HStack(tile, 8, null, "Value", TextAnchor.MiddleCenter, expandWidth: false);
            line.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = false;
            if (icon.HasValue)
                UIKit.IconImage(line, icon.Value, icon == Icon.Trophy ? "coin" : "accent", 44);
            var number = UIKit.Label(line, value, 60, role, style: FontStyles.Bold);
            number.textWrappingMode = TextWrappingModes.NoWrap;

            var caption = UIKit.FitLabel(tile, L.Get(key), 26, "textSecondary", style: FontStyles.Normal);
            caption.fontSizeMin = 18;
        }
    }

    /// <summary>Wins by guess count; the most common row is lit in the accent colour.</summary>
    /// <summary>Opens the Play Games boards (highest level, this week's levels). Hidden without Play Games.</summary>
    private void LeaderboardButton()
    {
        if (Services.Boards == null || !Services.Boards.Available)
            return;
        UIKit.Button(list, L.Get("leaderboards"), () =>
        {
            Services.Analytics?.Log("leaderboard_open", ("signed_in", Services.Boards.SignedIn));
            Services.Boards.ShowAll(ok =>
            {
                if (!ok)
                    Effects.Toast(L.Get("leaderboard_failed"));
            });
        }, "surfaceAlt", "textPrimary", icon: Icon.Trophy);
    }

    private void Distribution(int[] counts)
    {
        var card = UIKit.Card(list, "Distribution", "surface", 16, 30);
        UIKit.Label(card, L.Get("guess_dist"), 36, "textPrimary", TextAlignmentOptions.Left, FontStyles.Bold);

        int max = 0;
        foreach (int c in counts)
            max = Math.Max(max, c);

        for (int i = 0; i < counts.Length; i++)
        {
            var row = UIKit.Rect(card, $"Bar{i + 1}");
            UIKit.Size(row, height: 54);

            var number = UIKit.Label(row, (i + 1).ToString(), 32, "textPrimary", style: FontStyles.Bold);
            var nrt = (RectTransform)number.transform;
            nrt.anchorMin = new Vector2(0, 0);
            nrt.anchorMax = new Vector2(0, 1);
            nrt.pivot = new Vector2(0, 0.5f);
            nrt.offsetMin = Vector2.zero;
            nrt.offsetMax = new Vector2(44, 0);

            var track = UIKit.Rect(row, "Track");
            UIKit.Stretch(track, 58, 5, 0, 5);
            bool top = max > 0 && counts[i] == max;
            var fill = UIKit.Panel(track, top ? "accent" : "surfaceAlt", "Fill", Look.Flat, 0.35f);
            fill.anchorMin = Vector2.zero;
            // Every row keeps room for its number, even at zero.
            fill.anchorMax = new Vector2(Mathf.Max(0.1f, max > 0 ? counts[i] / (float)max : 0), 1);
            fill.offsetMin = fill.offsetMax = Vector2.zero;
            if (top)
            {
                var gloss = UIKit.Panel(fill, "accent", "Gloss", Look.Flat, 0.5f);
                gloss.GetComponent<ThemedGraphic>().FixedColor = new Color(1, 1, 1, 0.25f);
                gloss.anchorMin = new Vector2(0, 0.6f);
                gloss.anchorMax = new Vector2(1, 0.85f);
                gloss.offsetMin = new Vector2(14, 0);
                gloss.offsetMax = new Vector2(-14, 0);
            }

            var count = UIKit.Label(fill, counts[i].ToString(), 28, top ? "accentText" : "textSecondary",
                TextAlignmentOptions.Right, FontStyles.Bold);
            UIKit.Stretch((RectTransform)count.transform, 0, 0, 14, 0);
        }
    }

    // ---- free play ---------------------------------------------------------------

    private void FreePlay(JourneyState journey)
    {
        var lang = GameSettings.Language;
        var unlocked = new List<int>(LevelRules.UnlockedLengths(journey.HighestLevel));
        bool any = false;
        foreach (int length in GameSettings.WordLengths)
        {
            var stats = Data.FreePlayStats(lang, length);
            if (stats.Played == 0 && !unlocked.Contains(length))
                continue;
            any = true;

            var card = UIKit.Card(list, $"Free{length}", "surface", 0, 22);
            var row = UIKit.HStack(card, 22, null, "Row", TextAnchor.MiddleLeft, expandWidth: false);
            row.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = false;
            var badge = UIKit.Panel(row, "accent", "Length", Look.Raised, 0.3f, 8);
            UIKit.Size(badge, height: 96, width: 96);
            var n = UIKit.Label(badge, length.ToString(), 52, "accentText", style: FontStyles.Bold);
            UIKit.Stretch((RectTransform)n.transform, 0, 0, 0, 10);

            var name = UIKit.FitLabel(row, L.Get("free_row", length), 38, "textPrimary", TextAlignmentOptions.Left);
            UIKit.Size(name, flexibleWidth: 1);
            Mini(row, stats.Played.ToString(), L.Get("played"), "textPrimary");
            Mini(row, "%" + HubSummary.WinPercent(stats), L.Get("win_pct"), "accent");
            Mini(row, stats.BestStreak.ToString(), L.Get("best_streak"), "textPrimary");
        }
        if (!any)
            UIKit.Label(list, L.Get("no_games_yet"), 34, "textSecondary");
    }

    // ---- Sözlüğüm -------------------------------------------------------------------

    private void OpenDictionary()
    {
        dictLanguage = GameSettings.Language;
        dictQuery = "";
        Services.Analytics?.Log("dictionary_open", ("lang", LanguageInfo.Code(dictLanguage)),
            ("words", Vocabulary.Count(Data, dictLanguage)));
    }

    private void Dictionary()
    {
        // Language filter: the game's language first; the other one only when it has words.
        var other = dictLanguage == GameLanguage.Turkish ? GameLanguage.English : GameLanguage.Turkish;
        if (Vocabulary.Count(Data, other) > 0 || dictLanguage != GameSettings.Language)
        {
            var langs = new[] { GameLanguage.Turkish, GameLanguage.English };
            var chips = UIKit.Segmented(list, new[] { "Türkçe", "English" }, i =>
            {
                if (langs[i] == dictLanguage)
                    return;
                dictLanguage = langs[i];
                dictQuery = "";
                Rebuild();
            }, 76);
            UIKit.SetSegment(chips, dictLanguage == GameLanguage.Turkish ? 0 : 1);
        }

        var search = UIKit.SearchField(list, L.Get("dict_search"), q =>
        {
            dictQuery = q;
            FillDictionary();
        });
        search.SetTextWithoutNotify(dictQuery);

        dictCount = UIKit.Label(list, "", 28, "textSecondary", TextAlignmentOptions.Left, FontStyles.Bold);
        dictEntries = UIKit.VStack(list, 16, null, "Entries");
        FillDictionary();
    }

    private void FillDictionary()
    {
        UIKit.Clear(dictEntries);
        int total = Vocabulary.Count(Data, dictLanguage);
        var words = Vocabulary.Search(Data, dictLanguage, dictQuery);
        dictCount.text = L.Get("dict_count", words.Count);
        dictCount.gameObject.SetActive(total > 0);

        if (words.Count == 0)
        {
            var empty = UIKit.Card(dictEntries, "Empty", "surface", 18, 40);
            UIKit.IconImage(empty, Icon.Document, "accent", 72);
            UIKit.Label(empty, L.Get(total == 0 ? "dict_empty" : "dict_no_match"), 32, "textSecondary");
            return;
        }

        for (int i = 0; i < words.Count && i < MaxEntries; i++)
        {
            var entry = UIKit.Card(dictEntries, words[i], "surface", 6, 26, TextAnchor.UpperLeft);
            var word = UIKit.Label(entry, words[i], 40, "accent", TextAlignmentOptions.Left, FontStyles.Bold);
            word.textWrappingMode = TextWrappingModes.NoWrap;
            var meaning = WordDefinitions.Find(words[i], dictLanguage);
            UIKit.Label(entry, meaning ?? L.Get("dict_no_meaning"), UIKit.CaptionSize,
                meaning != null ? "textPrimary" : "textSecondary", TextAlignmentOptions.Left,
                meaning != null ? FontStyles.Normal : FontStyles.Italic);
        }
        if (words.Count > MaxEntries)
            UIKit.Label(dictEntries, L.Get("dict_more", words.Count - MaxEntries), 28, "textSecondary");
    }

    private static void Mini(Transform parent, string value, string caption, string role)
    {
        var col = UIKit.VStack(parent, 0, null, caption, TextAnchor.MiddleCenter);
        UIKit.Size(col, width: 130);
        UIKit.FitLabel(col, value, 44, role);
        var c = UIKit.FitLabel(col, caption, 22, "textSecondary", style: FontStyles.Normal);
        c.fontSizeMin = 16;
    }
}
