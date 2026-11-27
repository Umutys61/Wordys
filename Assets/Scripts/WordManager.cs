using System.Collections.Generic;
using UnityEngine;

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

        var answerSet = new HashSet<string>();
        ReadList($"{folder}/answers_{wordLength}", answerSet);
        answers.AddRange(answerSet);
        validGuesses.UnionWith(answerSet);
        ReadList($"{folder}/allowed_{wordLength}", validGuesses);

        if (answers.Count == 0)
            Debug.LogError($"No answer words found at Resources/{folder}/answers_{wordLength}.txt");
        else
            Debug.Log($"[{lang}] {wordLength} letters: {answers.Count} answers, {validGuesses.Count} valid guesses");
    }

    private void ReadList(string resourcePath, HashSet<string> target)
    {
        var file = Resources.Load<TextAsset>(resourcePath);
        if (file == null)
            return;

        var alphabet = LanguageInfo.Alphabet(language);
        int skipped = 0;

        foreach (var raw in file.text.Split('\n'))
        {
            string word = LanguageInfo.ToUpper(raw.Trim(), language);
            if (word.Length == 0)
                continue;

            if (word.Length != length || !IsInAlphabet(word, alphabet))
            {
                skipped++;
                continue;
            }

            target.Add(word);
        }

        if (skipped > 0)
            Debug.LogWarning($"{resourcePath}: skipped {skipped} words with wrong length or letters");
    }

    private static bool IsInAlphabet(string word, HashSet<char> alphabet)
    {
        foreach (char c in word)
            if (!alphabet.Contains(c))
                return false;
        return true;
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

    /// <summary>
    /// Wordle scoring: exact matches first, then misplaced letters,
    /// each target letter can only be used once.
    /// </summary>
    public LetterState[] CheckGuess(string guess)
    {
        guess = LanguageInfo.ToUpper(guess, language);

        int len = targetWord.Length;
        var result = new LetterState[len];
        var used = new bool[len];

        for (int i = 0; i < len; i++)
        {
            if (guess[i] == targetWord[i])
            {
                result[i] = LetterState.Correct;
                used[i] = true;
            }
        }

        for (int i = 0; i < len; i++)
        {
            if (result[i] == LetterState.Correct)
                continue;

            result[i] = LetterState.NotInWord;

            for (int j = 0; j < len; j++)
            {
                if (!used[j] && guess[i] == targetWord[j])
                {
                    result[i] = LetterState.WrongPlace;
                    used[j] = true;
                    break;
                }
            }
        }

        return result;
    }
}
