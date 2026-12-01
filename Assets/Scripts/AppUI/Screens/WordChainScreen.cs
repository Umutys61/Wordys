using System.Collections.Generic;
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
        UIKit.Button(menu, L.Get("word_chain_play"), StartRound);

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

        keys = UIKit.VStack(game, 6, null, "Keyboard");
        resultText = UIKit.Label(results, "", 42);
        UIKit.Button(results, L.Get("word_chain_again"), StartRound);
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
    }

    private void LoadDictionary()
    {
        language = GameSettings.Language;
        string folder = $"Words/{LanguageInfo.Code(language)}";
        var answers = new List<string>();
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
        starters = WordChainRound.PlayableStarters(candidates, answers);
    }

    private void StartRound()
    {
        if (starters.Count == 0)
        {
            modeHint.text = L.Get("word_chain_unavailable");
            return;
        }
        starterIndex = starters.Count == 1 || starterIndex < 0 ? Random.Range(0, starters.Count)
            : (starterIndex + Random.Range(1, starters.Count)) % starters.Count;
        round = new WordChainRound(language, starters[starterIndex], dictionary, mode, scoring);
        menu.gameObject.SetActive(false);
        results.gameObject.SetActive(false);
        game.gameObject.SetActive(true);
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

    private void TypeLetter(char letter)
    {
        if (round == null || draft.Length >= WordChainRound.MaxLength)
            return;
        draft += letter;
        feedback.text = "";
        UpdateEntry();
    }

    private void Delete()
    {
        if (round == null || draft.Length <= 1)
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
        if (round == null || draft.Length == 1)
            return;
        var move = round.TryAdd(draft);
        if (move == WordChainMove.Added)
        {
            AddRow(draft, true);
            draft = round.NextLetter.ToString();
            UpdateEntry();
            feedback.text = "";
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

    private void AddRow(string word, bool linked)
    {
        var row = UIKit.HStack(chain, 6, expandWidth: false);
        for (int i = 0; i < word.Length; i++)
            Tile(row, word[i].ToString(), (linked && i == 0) || i == word.Length - 1, 58);
        Canvas.ForceUpdateCanvases();
        scroll.StopMovement();
        scroll.verticalNormalizedPosition = 0;
    }

    private void UpdateBar()
    {
        score.text = L.Get("word_chain_score", round.Score);
        if (mode == WordChainMode.Timed)
        {
            shownSeconds = Mathf.CeilToInt(round.Seconds);
            status.text = L.Get("word_chain_seconds", shownSeconds);
        }
        else
            status.text = mode == WordChainMode.Endless ? L.Get("word_chain_lives", round.Lives)
                : L.Get("word_chain_progress", round.Words.Count, WordChainRound.Target);
        status.GetComponent<ThemedGraphic>().Role = mode == WordChainMode.Timed && shownSeconds <= 10 ? "danger" : "textPrimary";
    }

    private void Update()
    {
        if (paused || round == null || mode != WordChainMode.Timed)
            return;
        if (skipResumeFrame)
        {
            skipResumeFrame = false;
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
        int length = round.Words.Count;
        bool record = State.Record(language, mode, round.Score, length);
        if (record)
            SaveStore.Instance.MarkDirty();
        Services.Analytics?.Log("word_chain_end", ("lang", LanguageInfo.Code(language)), ("mode", ModeCode),
            ("words", length - 1), ("complete", round.Complete), ("score", round.Score), ("record", record));
        if (showResult)
        {
            var high = State.Best(language, mode);
            resultText.text = L.Get("word_chain_" + ModeCode) + "\n" + L.Get("word_chain_result", round.Score, length)
                + "\n" + L.Get("word_chain_best", high.Score, high.Length) + (record ? "\n" + L.Get("word_chain_record") : "");
            game.gameObject.SetActive(false);
            results.gameObject.SetActive(true);
        }
        round = null;
    }
}
