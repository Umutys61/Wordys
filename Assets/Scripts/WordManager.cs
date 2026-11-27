using System.Collections.Generic;
using UnityEngine;
using Wordys.Core;

/// <summary>
/// Loads word lists from Resources/Words/{lang}/ and scores guesses.
///   answers_{len}.txt : words that can be chosen as the target (common words)
///   allowed_{len}.txt : optional extra words accepted as guesses
/// One word per line. Case does not matter.
/// </summary>
public class WordManager : MonoBehaviour
{
    private const int RecentWordMemory = 20;

    private readonly List<string> answers = new List<string>();
    private readonly HashSet<string> validGuesses = new HashSet<string>();
    private readonly Queue<string> recentWords = new Queue<string>();

    private GameLanguage language;
    private int length;
    private string targetWord;

    public string TargetWord => targetWord;
    public bool HasWords => answers.Count > 0;

    public void LoadWords(GameLanguage lang, int wordLength)
    {
        language = lang;
        length = wordLength;
        answers.Clear();
        validGuesses.Clear();
        recentWords.Clear();
        targetWord = null;

        string folder = $"Words/{LanguageInfo.Code(lang)}";

        answers.AddRange(ReadList($"{folder}/answers_{wordLength}"));
        validGuesses.UnionWith(answers);
        validGuesses.UnionWith(ReadList($"{folder}/allowed_{wordLength}"));

        if (answers.Count == 0)
            Debug.LogError($"No answer words found at Resources/{folder}/answers_{wordLength}.txt");
        else
            Debug.Log($"[{lang}] {wordLength} letters: {answers.Count} answers, {validGuesses.Count} valid guesses");
    }

    /// <summary>Words in file order (= most common first). Missing file gives an empty list.</summary>
    private List<string> ReadList(string resourcePath)
    {
        var file = Resources.Load<TextAsset>(resourcePath);
        if (file == null)
            return new List<string>();

        var result = WordListParser.Parse(file.text, language, length);
        if (result.Skipped > 0)
            Debug.LogWarning($"{resourcePath}: skipped {result.Skipped} words with wrong length or letters");
        return result.Words;
    }

    public void SelectRandomWord()
    {
        if (answers.Count == 0)
            return;

        // Avoid repeating a recently played word when the list is big enough.
        string pick;
        int tries = 0;
        do
        {
            pick = answers[Random.Range(0, answers.Count)];
            tries++;
        }
        while (recentWords.Contains(pick) && tries < 10 && answers.Count > RecentWordMemory);

        targetWord = pick;
        recentWords.Enqueue(pick);
        while (recentWords.Count > RecentWordMemory)
            recentWords.Dequeue();

#if UNITY_EDITOR
        Debug.Log("TARGET WORD: " + targetWord);
#endif
    }

    public bool IsValidWord(string guess)
    {
        return validGuesses.Contains(LanguageInfo.ToUpper(guess, language));
    }

    public LetterState[] CheckGuess(string guess)
    {
        return GuessScorer.Score(LanguageInfo.ToUpper(guess, language), targetWord);
    }
}
