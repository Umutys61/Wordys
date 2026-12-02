using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Wordys.Core;

public sealed class WordChainScreen : ScreenBase
{
    public override AppScreen Id => AppScreen.WordChain;
    public override bool ShowsNav => false;

    private RectTransform game, results, chain, keys;
    private RectTransform standardBar, duelBar, entryRow, letterPrompt, duelResult;
    private ScrollRect scroll;
    private CanvasGroup keyboardInput;
    private Button again, shareResult, hint, submit;
    private float thinkTime;
    private int startDay;
    private static WordChainMode? requested;
    private readonly System.Random computerRandom = new System.Random();
    private ILookup<char, string> answersByLetter, dictionary;
    private static int Today => DailyWord.DayNumber(System.DateTime.Now);
    private TMP_Text screenTitle, screenSubtitle, score, status, feedback, resultText, entry, nextLetter, hintLabel;
    private TMP_Text duelScore, duelTurn, duelClock, duelLetter, duelLetterCaption, opponentLabel;
    private TMP_Text duelOutcome, duelReason, duelFinalScore, duelFinalWords, duelBest, duelReward;
    private List<string> starters;
    private WordChainScoring scoring;
    private GameLanguage language;
    private WordChainRound round;
    private WordChainMode mode;
    private string draft, turnHint;
    private int starterIndex = -1, shownSeconds;
    private ThemeDefinition keyboardTheme;
    private bool duelKeyboard;
    private readonly Dictionary<char, ButtonSkin> letterKeys = new Dictionary<char, ButtonSkin>();
    private char? highlightedKey;
    private bool paused, skipResumeFrame;
    private static WordChainState State => SaveStore.Instance.Data.WordChain;
    private string ModeCode => mode.ToString().ToLowerInvariant();
    private bool IsDuel => mode == WordChainMode.Versus;
    private static string OpponentRole => ThemeColors.Theme.Id == "neon" ? "tileFilledBorder" : "textPrimary";

    protected override void Build(RectTransform root)
    {
        var content = ContentArea(root);
        var header = UIKit.HStack(content, 20, new RectOffset((int)UIKit.Margin, (int)UIKit.Margin, 0, 0), "Header",
            TextAnchor.MiddleLeft, expandWidth: false);
        UIKit.Top(header, 90);
        header.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = false;
        UIKit.IconButton(header, Icon.Back, () => AppUI.Instance.Back());
        var titles = UIKit.VStack(header, 0, null, "Titles", TextAnchor.MiddleLeft);
        UIKit.EqualWidth(titles);
        screenSubtitle = UIKit.FitLabel(titles, L.Get("word_chain"), 26, "textSecondary", TextAlignmentOptions.Left);
        UIKit.Size(screenSubtitle, height: 28);
        screenTitle = UIKit.FitLabel(titles, L.Get("word_chain"), 52, "textPrimary", TextAlignmentOptions.Left);
        UIKit.Size(screenTitle, height: 60);
        game = Page(content, "Round");
        results = Page(content, "Results");

        standardBar = UIKit.HStack(game, 12);
        score = UIKit.FitLabel(standardBar, "", 38);
        status = UIKit.FitLabel(standardBar, "", 38);
        UIKit.EqualWidth(score);
        UIKit.EqualWidth(status);
        UIKit.Size(standardBar, height: 68);
        BuildDuelBar();
        scroll = UIKit.ScrollList(game, out chain, 6, new RectOffset(0, 0, 4, 4));
        UIKit.Size(scroll, height: 0, flexibleHeight: 1);
        feedback = UIKit.FitLabel(game, "", 30);
        UIKit.Size(feedback, height: 64);
        entryRow = UIKit.HStack(game, 8);
        UIKit.Size(entryRow, height: 84);
        letterPrompt = UIKit.Panel(entryRow, "accent", "NextLetter");
        UIKit.Size(letterPrompt, width: 250);
        nextLetter = UIKit.FitLabel(letterPrompt, "", 34, "accentText");
        UIKit.Stretch(nextLetter.rectTransform, 8, 8, 8, 8);
        duelLetter = UIKit.FitLabel(letterPrompt, "", 60, "accentText");
        // Fixed column on the left: the prompt grows wider than its preferred size.
        var letterRect = duelLetter.rectTransform;
        UIKit.Stretch(letterRect, 12, 4, 0, 4);
        letterRect.anchorMax = new Vector2(0, 1);
        letterRect.offsetMax = new Vector2(90, -4);
        duelLetterCaption = UIKit.FitLabel(letterPrompt, "", 28, "accentText", TextAlignmentOptions.Left);
        UIKit.Stretch(duelLetterCaption.rectTransform, 96, 4, 12, 4);
        var field = UIKit.Panel(entryRow, "surfaceAlt", "Entry");
        UIKit.EqualWidth(field);
        entry = UIKit.FitLabel(field, "", 58);
        entry.fontSizeMin = 20;
        entry.overflowMode = TextOverflowModes.Ellipsis;
        UIKit.Stretch(entry.rectTransform, 8, 8, 14, 14);

        hint = UIKit.Button(game, L.Get("word_chain_hint"), ShowHint, "surfaceAlt", "textPrimary", BtnSize.Small);
        hintLabel = hint.GetComponentInChildren<TMP_Text>();
        keys = UIKit.VStack(game, 6, null, "Keyboard");
        keyboardInput = keys.gameObject.AddComponent<CanvasGroup>();
        BuildDuelResult();
        resultText = UIKit.Label(results, "", 42);
        again = UIKit.Button(results, L.Get("word_chain_again"), StartRound);
        shareResult = UIKit.Button(results, L.Get("share"), ShareDaily, "surfaceAlt", "textPrimary");
        UIKit.Button(results, L.Get("word_chain_modes"), ShowModes, "surfaceAlt", "textPrimary");
    }

    private void BuildDuelBar()
    {
        var card = UIKit.FlatCard(game, "surface", "DuelBar");
        duelBar = card;
        UIKit.Size(card, height: 142);
        var row = UIKit.HStack(card, 10, new RectOffset(12, 12, 10, 10));
        UIKit.Stretch(row);
        var player = UIKit.VStack(row, 0, null, "Player", TextAnchor.MiddleCenter);
        UIKit.EqualWidth(player);
        UIKit.Size(UIKit.FitLabel(player, L.Get("word_chain_you"), 28, "textSecondary"), height: 37);
        duelScore = UIKit.FitLabel(player, "", 34);
        UIKit.Size(duelScore, height: 41);

        var turn = UIKit.Card(row, "Turn", "surfaceAlt", 0, 8);
        UIKit.Size(turn, width: 0, flexibleWidth: 1.65f);
        duelTurn = UIKit.FitLabel(turn, "", 36);
        duelClock = UIKit.FitLabel(turn, "", 30, "textSecondary");
        UIKit.Size(duelTurn, height: 48);
        UIKit.Size(duelClock, height: 39);

        opponentLabel = UIKit.FitLabel(row, L.Get("word_chain_computer"), 32);
        UIKit.EqualWidth(opponentLabel);
    }

    private void BuildDuelResult()
    {
        duelResult = UIKit.Card(game, "DuelResult", "surface", 10, 22);
        duelOutcome = UIKit.FitLabel(duelResult, "", 58);
        UIKit.Size(duelOutcome, height: 70);
        duelReason = UIKit.Label(duelResult, "", 31, "textSecondary");
        var stats = UIKit.HStack(duelResult, 10);
        duelFinalScore = UIKit.FitLabel(stats, "", 39);
        duelFinalWords = UIKit.FitLabel(stats, "", 39);
        UIKit.EqualWidth(duelFinalScore);
        UIKit.EqualWidth(duelFinalWords);
        UIKit.Size(stats, height: 53);
        duelBest = UIKit.FitLabel(duelResult, "", 28, "textSecondary");
        duelReward = UIKit.FitLabel(duelResult, "", 29);
        UIKit.Button(duelResult, L.Get("word_chain_again"), StartRound);
        UIKit.Button(duelResult, L.Get("word_chain_modes"), ShowModes, "surfaceAlt", "textPrimary", BtnSize.Small);
    }

    private static RectTransform Page(Transform content, string name)
    {
        var page = UIKit.VStack(content, 12, new RectOffset(12, 12, 8, 16), name, TextAnchor.MiddleCenter);
        UIKit.Stretch(page, 0, 96);
        return page;
    }

    public override void OnShow()
    {
        var data = SaveStore.Instance.Data;
        if (!data.Onboarding.WordChainSeen)
        {
            data.Onboarding.WordChainSeen = true;
            SaveStore.Instance.MarkDirty();
        }
        if (starters == null || language != GameSettings.Language)
        {
            LoadDictionary();
            keyboardTheme = null;
            starterIndex = -1;
        }
        mode = requested ?? State.LastMode;
        requested = null;
        if (keyboardTheme != ThemeColors.Theme || duelKeyboard != IsDuel)
        {
            BuildKeyboard();
            keyboardTheme = ThemeColors.Theme;
            duelKeyboard = IsDuel;
        }
        screenTitle.text = L.Get(IsDuel ? "word_chain_versus" : "word_chain");
        screenSubtitle.gameObject.SetActive(IsDuel);
        if (State.LastMode != mode)
        {
            State.LastMode = mode;
            SaveStore.Instance.MarkDirty();
        }
        if (mode == WordChainMode.Daily && !State.CanStartDaily(Today))
            ShowDailyDone();
        else
            StartRound();
    }

    /// <summary>Opens Word Chain straight into a mode; modes are picked in the Game Modes popup.</summary>
    public static void Open(WordChainMode mode)
    {
        requested = mode;
        AppUI.Instance.Show(AppScreen.WordChain);
    }

    private static void ShowModes()
    {
        AppUI.Instance.ShowHome();
        AppUI.Instance.Popups.Show<GameModesPopup>();
    }

    public void Back()
    {
        var app = AppUI.Instance;
        if (mode == WordChainMode.Daily && round != null && round.PlayerLinks > 0)
            app.Popups.Show<DailyChainExitPopup>();
        else
            app.ShowHome();
    }

    private void ShowMessage(string text, bool canShare = false)
    {
        resultText.text = text;
        again.gameObject.SetActive(false);
        shareResult.gameObject.SetActive(canShare);
        game.gameObject.SetActive(false);
        results.gameObject.SetActive(true);
    }

    private void ShowDailyDone()
    {
        var state = State;
        ShowMessage(L.Get("word_chain_daily") + "\n" + L.Get("word_chain_result", state.DailyScore, state.DailyLength)
            + "\n" + L.Get("word_chain_daily_used"), canShare: true);
    }

    private void ShareDaily()
    {
        var state = State;
        if (!state.DailyDay.HasValue)
            return;
        string key = "word_chain_daily_share";
        var text = L.Get(key, state.DailyDay.Value, state.DailyLength, state.DailyScore, ShareText.StoreUrl);
        ShareService.ShareText(text);
        Services.Analytics?.Log("word_chain_share", ("mode", "daily"));
    }

    private void LoadDictionary()
    {
        language = GameSettings.Language;
        string folder = $"Words/{LanguageInfo.Code(language)}";
        var answers = new List<string>();
        var accepted = new HashSet<string>();
        var candidates = new List<string>();
        for (int length = 4; length <= 7; length++)
        {
            var answerFile = Resources.Load<TextAsset>($"{folder}/answers_{length}");
            var guessFile = Resources.Load<TextAsset>($"{folder}/allowed_{length}");
            var words = WordListParser.Parse(answerFile?.text, language, length).Words;
            answers.AddRange(words);
            accepted.UnionWith(words);
            accepted.UnionWith(WordListParser.Parse(guessFile?.text, language, length).Words);
            if (length == 4)
                candidates.AddRange(words.GetRange(0, Mathf.Min(32, words.Count)));
        }
        var extraFile = Resources.Load<TextAsset>($"{folder}/chain_extra");
        accepted.UnionWith(WordListParser.Parse(extraFile?.text, language).Words);
        dictionary = accepted.ToLookup(word => word[0]);
        scoring = new WordChainScoring(answers);
        answersByLetter = answers.ToLookup(word => word[0]);
        starters = WordChainRound.PlayableStarters(candidates, answers);
    }

    private void StartRound()
    {
        if (starters.Count == 0)
        {
            ShowMessage(L.Get("word_chain_unavailable"));
            return;
        }
        startDay = Today;
        string starter;
        if (mode == WordChainMode.Daily)
        {
            if (!State.CanStartDaily(startDay))
            {
                ShowDailyDone();
                return;
            }
            starter = WordChainState.DailyStarter(startDay, starters);
        }
        else
        {
            starterIndex = starters.Count == 1 || starterIndex < 0 ? Random.Range(0, starters.Count)
                : (starterIndex + Random.Range(1, starters.Count)) % starters.Count;
            starter = starters[starterIndex];
        }
        round = new WordChainRound(language, starter, dictionary, mode, scoring);
        standardBar.gameObject.SetActive(!IsDuel);
        duelBar.gameObject.SetActive(IsDuel);
        opponentLabel.GetComponent<ThemedGraphic>().Role = OpponentRole;
        duelResult.gameObject.SetActive(false);
        feedback.gameObject.SetActive(true);
        entryRow.gameObject.SetActive(true);
        keys.gameObject.SetActive(true);
        nextLetter.gameObject.SetActive(!IsDuel);
        duelLetter.gameObject.SetActive(IsDuel);
        duelLetterCaption.gameObject.SetActive(IsDuel);
        hint.transform.SetSiblingIndex(feedback.transform.GetSiblingIndex() + (IsDuel ? 1 : 2));
        hint.gameObject.SetActive(mode != WordChainMode.Daily);
        results.gameObject.SetActive(false);
        game.gameObject.SetActive(true);
        SetKeyboardEnabled(true);
        UIKit.Clear(chain);
        AddRow(round.Words[0], false);
        ResetEntry();
        feedback.text = L.Get("word_chain_rules_" + ModeCode);
        shownSeconds = -1;
        UpdateBar();
        Services.Analytics?.Log("word_chain_start", ("lang", LanguageInfo.Code(language)), ("mode", ModeCode));
    }

    private void BuildKeyboard()
    {
        UIKit.Clear(keys);
        letterKeys.Clear();
        highlightedKey = null;
        string[] rows = language == GameLanguage.Turkish
            ? new[] { "QWERTYUIOPĞÜ", "ASDFGHJKLŞİ", "ZXCVBNMÖÇ" }
            : new[] { "QWERTYUIOP", "ASDFGHJKL", "ZXCVBNM" };
        for (int index = 0; index < rows.Length; index++)
        {
            var row = UIKit.HStack(keys, 4);
            bool hasActions = IsDuel && index == rows.Length - 1;
            if (hasActions)
            {
                submit = UIKit.Button(row, L.Get("word_chain_add"), Submit, size: BtnSize.Small);
                UIKit.Size(submit, height: 90, width: 133);
            }
            foreach (char letter in rows[index])
            {
                var key = UIKit.Rect(row, letter.ToString());
                var image = key.gameObject.AddComponent<Image>();
                var label = UIKit.FitLabel(key, letter.ToString(), 44, "keyText");
                UIKit.Stretch(label.rectTransform);
                var button = key.gameObject.AddComponent<Button>();
                button.targetGraphic = image;
                button.interactable = LanguageInfo.IsInAlphabet(letter, language);
                var skin = ButtonSkin.Get(image, SkinKind.Key, 0.24f, 8, label);
                skin.Apply(ThemeColors.Get("keyDefault"), false, true);
                if (IsDuel)
                    letterKeys.Add(letter, skin);
                button.onClick.AddListener(() => TypeLetter(letter));
                UIKit.Size(key, height: 90, width: 0, flexibleWidth: 1);
            }
            if (hasActions)
            {
                var delete = UIKit.IconButton(row, Icon.Backspace, Delete);
                delete.name = "Delete";
                UIKit.Size(delete, height: 90, width: 104);
            }
        }
        if (IsDuel)
            return;
        var actions = UIKit.HStack(keys, 8);
        UIKit.EqualWidth(UIKit.Button(actions, L.Get("word_chain_delete"), Delete, "surfaceAlt", "textPrimary", icon: Icon.Backspace));
        submit = UIKit.Button(actions, L.Get("word_chain_add"), Submit, icon: Icon.Check);
        UIKit.EqualWidth(submit);
    }

    private bool PlayerTurn => round != null && !round.Complete && !round.ComputerTurn && !paused;

    private void ShowHint()
    {
        if (!PlayerTurn || mode == WordChainMode.Daily)
            return;
        if (turnHint != null)
        {
            feedback.text = turnHint;
            return;
        }
        if (SaveStore.Instance.Data.HintTokens < 1)
            return;

        string word = round.HintWord(answersByLetter);
        if (word == null)
        {
            feedback.text = L.Get("word_chain_no_hint");
            return;
        }
        SaveStore.Instance.Data.HintTokens--;
        SaveStore.Instance.MarkDirty();
        turnHint = word.Length == 1
            ? L.Get("word_chain_hint_single", word)
            : L.Get("word_chain_hint_prefix", word.Substring(0, 2));
        hintLabel.text = L.Get("word_chain_hint_again");
        feedback.text = turnHint;
    }

    private void TypeLetter(char letter)
    {
        if (!PlayerTurn)
            return;
        draft += letter;
        UpdateEntry();
        Effects.LetterTrail(entry.rectTransform, ThemeColors.Theme);
    }

    private void Delete()
    {
        if (!PlayerTurn || draft.Length == 0)
            return;
        draft = draft.Substring(0, draft.Length - 1);
        UpdateEntry();
    }

    private void UpdateEntry()
    {
        bool waiting = IsDuel && round.ComputerTurn;
        entry.text = waiting ? L.Get("word_chain_waiting_move") : draft.Length == 0 ? L.Get("word_chain_type") : draft;
        entry.GetComponent<ThemedGraphic>().Role = draft.Length == 0 ? "textSecondary" : "textPrimary";
        submit.interactable = !waiting && draft.Length > 0;
        if (IsDuel)
            HighlightKey(!waiting && !round.Complete && draft.Length == 0 ? round.NextLetter : (char?)null);
    }

    private void HighlightKey(char? letter)
    {
        if (highlightedKey == letter)
            return;
        if (highlightedKey.HasValue && letterKeys.TryGetValue(highlightedKey.Value, out var previous))
            previous.Apply(ThemeColors.Get("keyDefault"), false, true);
        highlightedKey = letter;
        if (letter.HasValue && letterKeys.TryGetValue(letter.Value, out var next))
        {
            var theme = ThemeColors.Theme;
            next.Apply(ThemeColors.Get("accent"), false, false);
            UIKit.Fixed(next.Label, ThemeColors.ReadableInk(next.GetComponent<Image>().color, ThemeColors.Get("accentText"), theme));
        }
    }

    private void ResetEntry()
    {
        draft = "";
        turnHint = null;
        hintLabel.text = L.Get("word_chain_hint");
        hint.interactable = SaveStore.Instance.Data.HintTokens > 0;
        nextLetter.text = L.Get("word_chain_next", round.NextLetter);
        letterPrompt.GetComponent<ThemedGraphic>().Role = IsDuel && round.ComputerTurn ? "surfaceAlt" : "accent";
        if (IsDuel)
        {
            duelLetter.text = round.NextLetter.ToString();
            duelLetterCaption.text = L.Get(round.ComputerTurn ? "word_chain_waiting_letter" : "word_chain_start_with");
            string ink = round.ComputerTurn ? "textPrimary" : "accentText";
            duelLetter.GetComponent<ThemedGraphic>().Role = ink;
            duelLetterCaption.GetComponent<ThemedGraphic>().Role = ink;
        }
        UpdateEntry();
    }

    private void Submit()
    {
        if (!PlayerTurn || draft.Length == 0)
            return;
        var move = round.TryAdd(draft);
        if (move == WordChainMove.Added)
        {
            if (mode == WordChainMode.Daily && !SaveDailyProgress())
                return;
            AddRow(round.Words[round.Words.Count - 1], true);
            ResetEntry();
            feedback.text = "";
            if (round.ComputerTurn)
            {
                thinkTime = Random.Range(0.8f, 1.5f);
                SetKeyboardEnabled(false);
                hint.interactable = false;
            }
            if (round.Complete && !round.Blocked && mode == WordChainMode.Classic)
            {
                SfxPlayer.Instance?.Play(Sfx.Win);
                Effects.WinBurst(chain, ThemeManager.Instance.Current);
            }
        }
        else if (move == WordChainMove.UnknownWord)
        {
            string rejectedWord = draft;
            var rejectedLanguage = language;
            var ui = AppUI.Instance;
            feedback.text = L.Get("word_chain_unknown");
            ui.Toast(rejectedWord + " · " + L.Get("not_in_list"), L.Get("report_word"), () =>
            {
                if (ui.Current == Id && !ui.Popups.IsOpen)
                    ui.Popups.Show<WordReportPopup>(popup => popup.Setup(rejectedWord, rejectedLanguage));
            });
        }
        else
            feedback.text = move == WordChainMove.WrongLetter ? L.Get("word_chain_wrong_letter", round.NextLetter)
                : L.Get("already_guessed");
        UpdateBar();
        if (round.Complete)
            Finish(true);
    }

    private bool SaveDailyProgress()
    {
        var store = SaveStore.Instance;
        var state = State;
        if (round.PlayerLinks > 1)
        {
            state.DailyScore = round.Score;
            state.DailyLength = round.PlayerLinks;
            store.MarkDirty(saveDelay: 1f);
            return true;
        }

        var before = (state.DailyDay, state.DailyFinished, state.DailyScore, state.DailyLength);
        if (!state.StartDaily(startDay, round))
        {
            round = null;
            ShowDailyDone();
            return false;
        }
        if (store.Save(flushToDisk: true))
            return true;

        (state.DailyDay, state.DailyFinished, state.DailyScore, state.DailyLength) = before;
        round = null;
        ShowMessage(L.Get("word_chain_start_error"));
        again.gameObject.SetActive(true);
        return false;
    }

    private static TMP_Text Tile(Transform row, string value, bool link, int size)
    {
        var tile = UIKit.Panel(row, link ? "accent" : "surfaceAlt", "Tile");
        UIKit.Size(tile, height: size, width: size);
        var label = UIKit.FitLabel(tile, value, size * 0.6f, link ? "accentText" : "textPrimary");
        UIKit.Stretch(label.rectTransform);
        return label;
    }

    private void AddRow(string word, bool linked, bool computer = false)
    {
        if (IsDuel)
        {
            AddDuelRow(word, linked, computer);
            ScrollToLatest();
            return;
        }
        var row = UIKit.HStack(chain, 6, expandWidth: false);
        if (word.Length <= 7)
        {
            for (int i = 0; i < word.Length; i++)
                Tile(row, word[i].ToString(), (linked && i == 0) || i == word.Length - 1, 58);
        }
        else
        {
            var wordLabel = UIKit.FitLabel(row, $"<b>{word[0]}</b>{word.Substring(1, word.Length - 2)}<b>{word[word.Length - 1]}</b>",
                42, style: FontStyles.Normal);
            wordLabel.fontSizeMin = 18;
            UIKit.EqualWidth(wordLabel);
            UIKit.Size(row, height: 58);
        }
        ScrollToLatest();
    }

    private void AddDuelRow(string word, bool linked, bool computer)
    {
        var anchor = !linked ? TextAnchor.MiddleCenter : computer ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
        var align = !linked ? TextAlignmentOptions.Center : computer ? TextAlignmentOptions.Right : TextAlignmentOptions.Left;
        var row = UIKit.HStack(chain, 0, new RectOffset(14, 14, 4, 4), "Move", anchor, expandWidth: false);
        var move = UIKit.VStack(row, 3, null, "Word");
        UIKit.Size(move, width: Mathf.Clamp(80 + word.Length * 42, 214, 740));
        string author = !linked ? "word_chain_starter" : computer ? "word_chain_computer" : "word_chain_you";
        UIKit.Size(UIKit.FitLabel(move, L.Get(author), 25, computer ? OpponentRole : "textSecondary", align), height: 33);

        var chip = UIKit.FlatCard(move, computer ? "surfaceAlt" : "surface", "WordChip");
        UIKit.Size(chip, height: 66);
        var theme = ThemeColors.Theme;
        Color face = ThemeColors.Get(computer ? "surfaceAlt" : "surface");
        string ink = ColorUtility.ToHtmlStringRGB(ThemeColors.ReadableInk(face,
            ThemeColors.Get(computer ? OpponentRole : "accent"), theme));
        string last = $"<color=#{ink}>{word[word.Length - 1]}</color>";
        string display = word.Length == 1 ? last : linked
            ? $"<color=#{ink}>{word[0]}</color>{word.Substring(1, word.Length - 2)}{last}"
            : word.Substring(0, word.Length - 1) + last;
        var label = UIKit.FitLabel(chip, display, 39, "textPrimary", align);
        label.characterSpacing = 5;
        UIKit.Stretch(label.rectTransform, 16, 2, 16, 2);
    }

    private void ScrollToLatest()
    {
        Canvas.ForceUpdateCanvases();
        scroll.StopMovement();
        scroll.verticalNormalizedPosition = 0;
    }

    private void SetKeyboardEnabled(bool value)
    {
        keyboardInput.interactable = value;
        keyboardInput.blocksRaycasts = value;
        keyboardInput.alpha = value ? 1 : 0.55f;
    }

    private void UpdateBar()
    {
        shownSeconds = Mathf.CeilToInt(round.Seconds);
        if (IsDuel)
        {
            duelScore.text = L.Get("word_chain_score", round.Score);
            duelTurn.text = L.Get(round.ComputerTurn ? "word_chain_thinking" : "word_chain_your_turn");
            var turnStyle = duelTurn.GetComponent<ThemedGraphic>();
            string turnRole = round.ComputerTurn ? OpponentRole : "textPrimary";
            if (turnStyle.Role != turnRole)
                turnStyle.Role = turnRole;
            duelClock.text = round.ComputerTurn ? L.Get("word_chain_clock_paused")
                : L.Get("word_chain_versus_status", shownSeconds, round.Lives);
            var clockStyle = duelClock.GetComponent<ThemedGraphic>();
            string clockRole = !round.ComputerTurn && shownSeconds <= 5 ? "danger" : "textSecondary";
            if (clockStyle.Role != clockRole)
                clockStyle.Role = clockRole;
            return;
        }

        score.text = L.Get("word_chain_score", round.Score);
        if (mode == WordChainMode.Timed || mode == WordChainMode.Daily)
            status.text = L.Get("word_chain_seconds", shownSeconds);
        else
            status.text = mode == WordChainMode.Endless ? L.Get("word_chain_lives", round.Lives)
                : L.Get("word_chain_progress", round.Words.Count, WordChainRound.Target);
        status.GetComponent<ThemedGraphic>().Role = (mode == WordChainMode.Timed || mode == WordChainMode.Daily) && shownSeconds <= 10
            ? "danger" : "textPrimary";
    }

    private void Update()
    {
        if (paused)
            return;
        if (round == null || AppUI.Instance.Popups.IsOpen)
            return;
        if (mode == WordChainMode.Classic || mode == WordChainMode.Endless)
            return;
        if (skipResumeFrame)
        {
            skipResumeFrame = false;
            return;
        }
        if (round.ComputerTurn)
        {
            thinkTime -= Time.unscaledDeltaTime;
            if (thinkTime > 0)
                return;

            string word = round.PlayComputer(answersByLetter, computerRandom);
            if (round.WonVersus)
            {
                SfxPlayer.Instance?.Play(Sfx.Win);
                Effects.WinBurst(chain, ThemeManager.Instance.Current);
                Finish(true);
                return;
            }
            AddRow(word, true, computer: true);
            if (round.Complete)
            {
                Finish(true);
                return;
            }
            ResetEntry();
            SetKeyboardEnabled(true);
            UpdateBar();
            return;
        }
        round.Advance(Time.unscaledDeltaTime);
        if (round.Complete)
            Finish(true);
        else if (shownSeconds != Mathf.CeilToInt(round.Seconds))
            UpdateBar();
    }

    private void OnApplicationPause(bool value)
    {
        paused = value;
        skipResumeFrame = !value;
    }

    public override void OnHide() => Finish(false);

    private void Finish(bool showResult)
    {
        if (round == null)
            return;
        var finished = round;
        round = null;
        if (finished.Mode == WordChainMode.Daily && finished.PlayerLinks == 0)
        {
            if (showResult)
            {
                ShowMessage(L.Get("word_chain_daily_no_move"));
                again.gameObject.SetActive(true);
            }
            return;
        }
        var store = SaveStore.Instance;
        var payout = WordChainState.Settle(store.Data, finished, language, startDay, System.DateTime.Now);
        store.MarkDirty();
        store.Save(flushToDisk: true);

        int length = finished.Words.Count;
        var lang = LanguageInfo.Code(language);
        if (mode == WordChainMode.Versus)
            Services.Analytics?.Log("word_chain_end", ("lang", lang), ("mode", ModeCode),
                ("words", length - 1), ("complete", finished.Complete), ("score", finished.Score),
                ("record", payout.Record), ("won", finished.WonVersus));
        else
            Services.Analytics?.Log("word_chain_end", ("lang", lang), ("mode", ModeCode),
                ("words", length - 1), ("complete", finished.Complete), ("score", finished.Score), ("record", payout.Record));

        if (!showResult)
            return;

        if (IsDuel)
        {
            ShowDuelResult(finished, payout);
            return;
        }

        // Counts only the words the player added, like the Statistics tab (saved lengths include the starter).
        var high = State.Best(language, mode);
        resultText.text = L.Get("word_chain_" + ModeCode) + "\n" + L.Get("word_chain_result", finished.Score, finished.PlayerLinks)
            + "\n" + L.Get("word_chain_best", high.Score, Mathf.Max(0, high.Length - 1));
        if (finished.Blocked)
            resultText.text += "\n" + L.Get("word_chain_dead_end", finished.NextLetter);
        if (payout.Record)
            resultText.text += "\n" + L.Get("word_chain_record");
        if (payout.Coins > 0)
            resultText.text += "\n" + L.Get("word_chain_coins", payout.Coins);
        if (payout.LimitReached)
            resultText.text += "\n" + L.Get("word_chain_coin_limit");
        again.gameObject.SetActive(mode != WordChainMode.Daily);
        shareResult.gameObject.SetActive(mode == WordChainMode.Daily);
        game.gameObject.SetActive(false);
        results.gameObject.SetActive(true);
    }

    private void ShowDuelResult(WordChainRound finished, (int Coins, bool LimitReached, bool Record) payout)
    {
        HighlightKey(null);
        feedback.gameObject.SetActive(false);
        entryRow.gameObject.SetActive(false);
        hint.gameObject.SetActive(false);
        keys.gameObject.SetActive(false);
        duelTurn.text = L.Get("word_chain_match_ended");
        duelTurn.GetComponent<ThemedGraphic>().Role = "textPrimary";
        duelClock.text = "";
        duelOutcome.text = L.Get(finished.WonVersus ? "word_chain_versus_won" : "word_chain_versus_lost");
        duelOutcome.GetComponent<ThemedGraphic>().Role = finished.WonVersus ? "accent" : "textPrimary";
        duelReason.text = finished.WonVersus ? L.Get("word_chain_computer_no_reply", finished.NextLetter)
            : finished.Blocked ? L.Get("word_chain_dead_end", finished.NextLetter)
            : L.Get(finished.Seconds <= 0 ? "word_chain_out_of_time" : "word_chain_out_of_lives");
        duelFinalScore.text = L.Get("word_chain_score", finished.Score);
        duelFinalWords.text = L.Get(finished.PlayerLinks == 1 ? "word_chain_one_word" : "word_chain_word_count", finished.PlayerLinks);
        int best = State.Best(language, mode).Score;
        duelBest.text = payout.Record ? L.Get("word_chain_record") : L.Get("word_chain_duel_best", best);
        duelBest.gameObject.SetActive(best > 0);
        duelReward.text = payout.Coins > 0 ? L.Get("word_chain_coins", payout.Coins) : "";
        if (payout.LimitReached)
            duelReward.text += (payout.Coins > 0 ? " · " : "") + L.Get("word_chain_coin_limit");
        duelReward.gameObject.SetActive(duelReward.text.Length > 0);
        duelResult.gameObject.SetActive(true);
        ScrollToLatest();
    }
}
