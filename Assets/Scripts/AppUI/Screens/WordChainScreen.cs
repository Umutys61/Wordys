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

    private RectTransform menu, game, results, chain, keys;
    private ScrollRect scroll;
    private CanvasGroup keyboardInput;
    private Button play, again, shareResult, shareMenu, hint;
    private float thinkTime;
    private int startDay, menuDay;
    private readonly System.Random computerRandom = new System.Random();
    private ILookup<char, string> answersByLetter;
    private List<string> answers;
    private static int Today => DailyWord.DayNumber(System.DateTime.Now);
    private TMP_Text score, status, feedback, modeHint, best, resultText;
    private readonly TMP_Text[] entry = new TMP_Text[WordChainRound.MaxLength];
    private readonly HashSet<string> dictionary = new HashSet<string>();
    private List<string> starters;
    private WordChainScoring scoring;
    private GameLanguage language;
    private WordChainRound round;
    private WordChainMode mode;
    private string draft;
    private int starterIndex = -1, shownSeconds;
    private ThemeDefinition keyboardTheme;
    private bool paused, skipResumeFrame;
    private static WordChainState State => SaveStore.Instance.Data.WordChain;
    private string ModeCode => mode.ToString().ToLowerInvariant();

    protected override void Build(RectTransform root)
    {
        var content = ContentArea(root);
        var header = UIKit.HStack(content, 14);
        UIKit.Top(header, 90);
        UIKit.IconButton(header, Icon.Back, () => AppUI.Instance.Back());
        UIKit.EqualWidth(UIKit.FitLabel(header, L.Get("word_chain"), 52));
        menu = Page(content, "Modes");
        game = Page(content, "Round");
        results = Page(content, "Results");

        foreach (WordChainMode choice in System.Enum.GetValues(typeof(WordChainMode)))
            UIKit.Button(menu, L.Get("word_chain_" + choice.ToString().ToLowerInvariant()), () => SelectMode(choice),
                "surfaceAlt", "textPrimary");
        modeHint = UIKit.Label(menu, "", 34);
        best = UIKit.Label(menu, "", 30, "textSecondary");
        play = UIKit.Button(menu, L.Get("word_chain_play"), StartRound);
        shareMenu = UIKit.Button(menu, L.Get("share"), ShareDaily, "surfaceAlt", "textPrimary");

        var bar = UIKit.HStack(game, 12);
        score = UIKit.FitLabel(bar, "", 38);
        status = UIKit.FitLabel(bar, "", 38);
        UIKit.EqualWidth(score);
        UIKit.EqualWidth(status);
        UIKit.Size(bar, height: 68);
        scroll = UIKit.ScrollList(game, out chain, 6, new RectOffset(0, 0, 4, 4));
        UIKit.Size(scroll, height: 0, flexibleHeight: 1);
        feedback = UIKit.FitLabel(game, "", 30);
        UIKit.Size(feedback, height: 52);
        var row = UIKit.HStack(game, 8, expandWidth: false);
        UIKit.Size(row, height: 84);
        for (int i = 0; i < entry.Length; i++)
            entry[i] = Tile(row, "", i == 0, 80);

        hint = UIKit.Button(game, L.Get("word_chain_hint"), ShowHint, "surfaceAlt", "textPrimary", BtnSize.Small);
        keys = UIKit.VStack(game, 6, null, "Keyboard");
        keyboardInput = keys.gameObject.AddComponent<CanvasGroup>();
        resultText = UIKit.Label(results, "", 42);
        again = UIKit.Button(results, L.Get("word_chain_again"), StartRound);
        shareResult = UIKit.Button(results, L.Get("share"), ShareDaily, "surfaceAlt", "textPrimary");
        UIKit.Button(results, L.Get("word_chain_modes"), ShowMenu, "surfaceAlt", "textPrimary");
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
            dictionary.Clear();
            LoadDictionary();
            keyboardTheme = null;
            starterIndex = -1;
        }
        if (keyboardTheme != ThemeColors.Theme)
        {
            BuildKeyboard();
            keyboardTheme = ThemeColors.Theme;
        }
        mode = State.LastMode;
        ShowMenu();
    }

    private void ShowMenu()
    {
        menu.gameObject.SetActive(true);
        game.gameObject.SetActive(false);
        results.gameObject.SetActive(false);
        SelectMode(mode);
    }

    private void SelectMode(WordChainMode choice)
    {
        mode = choice;
        if (State.LastMode != choice)
        {
            State.LastMode = choice;
            SaveStore.Instance.MarkDirty();
        }
        modeHint.text = L.Get("word_chain_" + ModeCode) + "\n" + L.Get("word_chain_rules_" + ModeCode);
        var record = State.Best(language, mode);
        best.text = L.Get("word_chain_best", record.Score, record.Length);
        if (mode == WordChainMode.Versus)
            best.text += "\n" + L.Get("word_chain_versus_record", State.VersusWins, State.VersusLosses);
        RefreshDailyMenu();
    }

    private void RefreshDailyMenu()
    {
        menuDay = Today;
        bool available = mode != WordChainMode.Daily || State.CanStartDaily(menuDay);
        var label = UIKit.ButtonLabel(play);
        string playText = L.Get(available ? "word_chain_play" : "word_chain_daily_used");
        if (label.text != playText)
            label.text = playText;
        play.interactable = available;
        bool canShare = mode == WordChainMode.Daily && State.DailyDay == menuDay;
        if (shareMenu.gameObject.activeSelf != canShare)
            shareMenu.gameObject.SetActive(canShare);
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
        answers = new List<string>();
        var candidates = new List<string>();
        for (int length = WordChainRound.MinLength; length <= WordChainRound.MaxLength; length++)
        {
            var answerFile = Resources.Load<TextAsset>($"{folder}/answers_{length}");
            var guessFile = Resources.Load<TextAsset>($"{folder}/allowed_{length}");
            var words = WordListParser.Parse(answerFile?.text, language, length).Words;
            answers.AddRange(words);
            dictionary.UnionWith(words);
            dictionary.UnionWith(WordListParser.Parse(guessFile?.text, language, length).Words);
            if (length == WordChainRound.MinLength)
                candidates.AddRange(words.GetRange(0, Mathf.Min(32, words.Count)));
        }
        scoring = new WordChainScoring(answers);
        answersByLetter = answers.ToLookup(word => word[0]);
        starters = WordChainRound.PlayableStarters(candidates, answers);
    }

    private void StartRound()
    {
        if (starters.Count == 0)
        {
            modeHint.text = L.Get("word_chain_unavailable");
            return;
        }
        startDay = Today;
        string starter;
        if (mode == WordChainMode.Daily)
        {
            var state = State;
            var before = (state.DailyDay, state.DailyFinished, state.DailyScore, state.DailyLength);
            if (!state.StartDaily(startDay))
            {
                RefreshDailyMenu();
                return;
            }
            if (!SaveStore.Instance.Save(flushToDisk: true))
            {
                (state.DailyDay, state.DailyFinished, state.DailyScore, state.DailyLength) = before;
                modeHint.text = L.Get("word_chain_start_error");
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
        hint.gameObject.SetActive(mode != WordChainMode.Daily);
        hint.interactable = SaveStore.Instance.Data.HintTokens > 0;
        menu.gameObject.SetActive(false);
        results.gameObject.SetActive(false);
        game.gameObject.SetActive(true);
        SetKeyboardEnabled(true);
        UIKit.Clear(chain);
        AddRow(round.Words[0], false);
        draft = round.NextLetter.ToString();
        feedback.text = L.Get("word_chain_type");
        shownSeconds = -1;
        UpdateEntry();
        UpdateBar();
        Services.Analytics?.Log("word_chain_start", ("lang", LanguageInfo.Code(language)), ("mode", ModeCode));
    }

    private void BuildKeyboard()
    {
        UIKit.Clear(keys);
        string[] rows = language == GameLanguage.Turkish
            ? new[] { "QWERTYUIOPĞÜ", "ASDFGHJKLŞİ", "ZXCVBNMÖÇ" }
            : new[] { "QWERTYUIOP", "ASDFGHJKL", "ZXCVBNM" };
        foreach (string letters in rows)
        {
            var row = UIKit.HStack(keys, 4);
            foreach (char letter in letters)
            {
                var key = UIKit.Rect(row, letter.ToString());
                var image = key.gameObject.AddComponent<Image>();
                var label = UIKit.FitLabel(key, letter.ToString(), 44, "keyText");
                UIKit.Stretch(label.rectTransform);
                var button = key.gameObject.AddComponent<Button>();
                button.targetGraphic = image;
                button.interactable = LanguageInfo.IsInAlphabet(letter, language);
                ButtonSkin.Get(image, SkinKind.Key, 0.24f, 8, label).Apply(ThemeColors.Get("keyDefault"), false, true);
                button.onClick.AddListener(() => TypeLetter(letter));
                UIKit.Size(key, height: 90, width: 0, flexibleWidth: 1);
            }
        }
        var actions = UIKit.HStack(keys, 8);
        UIKit.EqualWidth(UIKit.Button(actions, L.Get("word_chain_delete"), Delete, "surfaceAlt", "textPrimary"));
        UIKit.EqualWidth(UIKit.Button(actions, L.Get("word_chain_add"), Submit, icon: Icon.Check));
    }

    private bool PlayerTurn => round != null && !round.Complete && !round.ComputerTurn && !paused;

    private void ShowHint()
    {
        if (!PlayerTurn || mode == WordChainMode.Daily || SaveStore.Instance.Data.HintTokens < 1)
            return;
        string word = round.HintWord(answersByLetter[round.NextLetter]) ?? round.HintWord(dictionary);
        if (word == null)
        {
            feedback.text = L.Get("word_chain_no_hint");
            return;
        }
        SaveStore.Instance.Data.HintTokens--;
        SaveStore.Instance.MarkDirty();
        hint.interactable = SaveStore.Instance.Data.HintTokens > 0;
        feedback.text = L.Get("word_chain_hint_prefix", word.Substring(0, 2));
    }

    private void TypeLetter(char letter)
    {
        if (!PlayerTurn || draft.Length >= WordChainRound.MaxLength)
            return;
        draft += letter;
        feedback.text = "";
        UpdateEntry();
    }

    private void Delete()
    {
        if (!PlayerTurn || draft.Length <= 1)
            return;
        draft = draft.Substring(0, draft.Length - 1);
        feedback.text = "";
        UpdateEntry();
    }

    private void UpdateEntry()
    {
        for (int i = 0; i < entry.Length; i++)
            entry[i].text = i < draft.Length ? draft[i].ToString() : "";
    }

    private void Submit()
    {
        if (!PlayerTurn || draft.Length == 1)
            return;
        var move = round.TryAdd(draft);
        if (move == WordChainMove.Added)
        {
            AddRow(draft, true);
            draft = round.NextLetter.ToString();
            UpdateEntry();
            feedback.text = "";
            if (round.ComputerTurn)
            {
                thinkTime = Random.Range(0.8f, 1.5f);
                SetKeyboardEnabled(false);
                hint.interactable = false;
            }
            if (round.Complete && mode == WordChainMode.Classic)
            {
                SfxPlayer.Instance?.Play(Sfx.Win);
                Effects.WinBurst(chain, ThemeManager.Instance.Current);
            }
        }
        else
            feedback.text = L.Get(move == WordChainMove.Repeated ? "already_guessed" :
                move == WordChainMove.DeadEnd ? "word_chain_dead_end" : "word_chain_unknown");
        UpdateBar();
        if (round.Complete)
            Finish(true);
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
        var row = UIKit.HStack(chain, 6, expandWidth: false);
        if (mode == WordChainMode.Versus && linked)
        {
            var author = UIKit.FitLabel(row, L.Get(computer ? "word_chain_computer" : "word_chain_you"), 28, "textSecondary");
            UIKit.Size(author, width: 180, height: 58);
        }
        for (int i = 0; i < word.Length; i++)
            Tile(row, word[i].ToString(), (linked && i == 0) || i == word.Length - 1, 58);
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
        score.text = L.Get("word_chain_score", round.Score);
        shownSeconds = Mathf.CeilToInt(round.Seconds);
        if (mode == WordChainMode.Versus)
            status.text = round.ComputerTurn ? L.Get("word_chain_thinking") : L.Get("word_chain_versus_status", shownSeconds, round.Lives);
        else if (mode == WordChainMode.Timed || mode == WordChainMode.Daily)
            status.text = L.Get("word_chain_seconds", shownSeconds);
        else
            status.text = mode == WordChainMode.Endless ? L.Get("word_chain_lives", round.Lives)
                : L.Get("word_chain_progress", round.Words.Count, WordChainRound.Target);
        status.GetComponent<ThemedGraphic>().Role = (mode == WordChainMode.Timed || mode == WordChainMode.Daily) && shownSeconds <= 10
            || mode == WordChainMode.Versus && !round.ComputerTurn && shownSeconds <= 5 ? "danger" : "textPrimary";
    }

    private void Update()
    {
        if (paused)
            return;
        if (round == null)
        {
            if (menu.gameObject.activeSelf && mode == WordChainMode.Daily && Today != menuDay)
                RefreshDailyMenu();
            return;
        }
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
            draft = round.NextLetter.ToString();
            UpdateEntry();
            SetKeyboardEnabled(true);
            hint.interactable = SaveStore.Instance.Data.HintTokens > 0;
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

        var high = State.Best(language, mode);
        resultText.text = L.Get("word_chain_" + ModeCode) + "\n" + L.Get("word_chain_result", finished.Score, length)
            + "\n" + L.Get("word_chain_best", high.Score, high.Length);
        if (mode == WordChainMode.Versus)
            resultText.text += "\n" + L.Get(finished.WonVersus ? "word_chain_versus_won" : "word_chain_versus_lost");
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
}
