using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Wordys.Core;

/// <summary>Son Harften Başla, played with the device keyboard and the shipped word lists.</summary>
public sealed class WordChainScreen : ScreenBase
{
    public override AppScreen Id => AppScreen.WordChain;
    public override bool ShowsNav => false;

    private TMP_InputField input;
    private TMP_Text progress, nextLetter, feedback;
    private Button submit, restart;
    private RectTransform chain;
    private readonly HashSet<string> dictionary = new HashSet<string>();
    private List<string> starters;
    private GameLanguage language;
    private WordChainRound round;
    private int starterIndex = -1;
    private bool roundLogged;

    protected override void Build(RectTransform root)
    {
        var content = ContentArea(root);
        var scroll = UIKit.ScrollList(content, out var list, 18);
        UIKit.Stretch((RectTransform)scroll.transform);

        var header = UIKit.HStack(list, 18, null, "Header", TextAnchor.MiddleLeft, expandWidth: false);
        UIKit.Size(header, height: 94);
        UIKit.IconButton(header, Icon.Back, () => AppUI.Instance.Back());
        var title = UIKit.FitLabel(header, L.Get("word_chain"), 58, "textPrimary", TextAlignmentOptions.Left);
        UIKit.Size(title, flexibleWidth: 1);

        UIKit.Label(list, L.Get("word_chain_last_letter"), 36, "textPrimary", style: FontStyles.Bold);
        UIKit.Label(list, L.Get("word_chain_rules"), 30, "textSecondary");

        var entry = UIKit.Card(list, "ChainEntry", spacing: 12, padding: 22);
        nextLetter = UIKit.Label(entry, "", 42, "textPrimary", style: FontStyles.Bold);
        var controls = UIKit.HStack(entry, 12, null, "Entry", expandWidth: false);
        input = UIKit.SearchField(controls, L.Get("word_chain_type"), OnInputChanged);
        input.characterLimit = WordChainRound.MaxLength;
        UIKit.Size(input, flexibleWidth: 1);
        input.onSubmit.AddListener(_ => Submit());
        submit = UIKit.Button(controls, L.Get("word_chain_add"), Submit, size: BtnSize.Small, icon: Icon.Check);
        UIKit.Size(submit, width: 230);

        feedback = UIKit.Label(entry, "", 27, "textSecondary");
        UIKit.Size(feedback, height: 52);
        progress = UIKit.Label(list, "", 34, "textPrimary", style: FontStyles.Bold);
        chain = UIKit.VStack(list, 8, null, "Chain", TextAnchor.MiddleCenter);
        restart = UIKit.Button(list, L.Get("word_chain_restart"), StartRound, "surfaceAlt", "textPrimary", icon: Icon.Swap);
    }

    public override void OnShow()
    {
        var data = SaveStore.Instance.Data;
        if (!data.Onboarding.WordChainSeen)
        {
            data.Onboarding.WordChainSeen = true;
            SaveStore.Instance.MarkDirty();
        }
        if (starters == null)
        {
            LoadDictionary();
            StartRound();
        }
    }

    public override void OnHide()
    {
        input.DeactivateInputField();
        LogRoundEnd();
    }

    /// <summary>One word_chain_end per round that got at least one new word: finished, restarted or left.</summary>
    private void LogRoundEnd()
    {
        if (round == null || roundLogged || round.Words.Count < 2)
            return;
        roundLogged = true;
        Services.Analytics?.Log("word_chain_end", ("lang", LanguageInfo.Code(language)),
            ("words", round.Words.Count - 1), ("complete", round.Complete));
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
        starters = WordChainRound.PlayableStarters(candidates, answers);
    }

    private void StartRound()
    {
        if (starters.Count == 0)
        {
            input.interactable = submit.interactable = restart.interactable = false;
            feedback.text = L.Get("word_chain_unavailable");
            return;
        }

        starterIndex = starters.Count == 1 || starterIndex < 0 ? Random.Range(0, starters.Count)
            : (starterIndex + Random.Range(1, starters.Count)) % starters.Count;
        LogRoundEnd();
        round = new WordChainRound(language, starters[starterIndex], dictionary);
        roundLogged = false;
        Services.Analytics?.Log("word_chain_start", ("lang", LanguageInfo.Code(language)));
        input.SetTextWithoutNotify("");
        feedback.text = "";
        Refresh();
    }

    private void OnInputChanged(string value)
    {
        feedback.text = "";
        submit.interactable = round != null && !round.Complete && !string.IsNullOrWhiteSpace(value);
    }

    private void Submit()
    {
        if (round == null || round.Complete || string.IsNullOrWhiteSpace(input.text))
            return;

        var move = round.TryAdd(input.text);
        if (move == WordChainMove.Added)
        {
            input.SetTextWithoutNotify("");
            feedback.text = "";
            Refresh();
            if (round.Complete)
            {
                input.DeactivateInputField();
                SfxPlayer.Instance?.Play(Sfx.Win);
                LogRoundEnd();
                Effects.WinBurst(chain, ThemeManager.Instance.Current);
            }
            return;
        }

        feedback.text = move == WordChainMove.WrongLetter ? L.Get("word_chain_wrong_letter", round.NextLetter)
            : L.Get(move == WordChainMove.Repeated ? "already_guessed" : "word_chain_unknown");
    }

    private void Refresh()
    {
        input.interactable = !round.Complete;
        submit.interactable = false;
        nextLetter.text = round.Complete ? L.Get("word_chain_complete") : L.Get("word_chain_next", round.NextLetter);
        progress.text = L.Get("word_chain_progress", round.Words.Count, WordChainRound.Target);
        UIKit.Clear(chain);
        foreach (string word in round.Words)
            UIKit.Label(chain, word, 36, "textPrimary", style: FontStyles.Bold);
    }
}
