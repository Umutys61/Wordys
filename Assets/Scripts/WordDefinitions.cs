using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Wordys.Core;

/// <summary>Offline definitions from Resources/Words/{language}/definitions.txt.</summary>
public static class WordDefinitions
{
    private static readonly Dictionary<GameLanguage, Dictionary<string, string>> ByLanguage = new();

    public static string Find(string word, GameLanguage language)
    {
        if (string.IsNullOrEmpty(word))
            return null;

        if (!ByLanguage.TryGetValue(language, out var definitions))
            ByLanguage[language] = definitions = Load(language);
        return definitions.TryGetValue(LanguageInfo.ToUpper(word, language), out var meaning) ? meaning : null;
    }

    private static Dictionary<string, string> Load(GameLanguage language)
    {
        var definitions = new Dictionary<string, string>(StringComparer.Ordinal);
        var file = Resources.Load<TextAsset>($"Words/{LanguageInfo.Code(language)}/definitions");
        if (file == null)
            return definitions;

        using var reader = new StringReader(file.text);
        string line;
        while ((line = reader.ReadLine()) != null)
        {
            int tab = line.IndexOf('\t');
            if (tab > 0 && tab < line.Length - 1)
                definitions[LanguageInfo.ToUpper(line.Substring(0, tab).Trim(), language)] = line.Substring(tab + 1).Trim();
        }
        return definitions;
    }
}
