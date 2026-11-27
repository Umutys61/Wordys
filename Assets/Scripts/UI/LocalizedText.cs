using TMPro;
using UnityEngine;
using Wordys.Core;

/// <summary>
/// Put on any TMP text and set a key from Localization.cs (e.g. "main_menu").
/// The text updates automatically when the language changes.
/// If the string has a {0} placeholder (e.g. "letters"), set Number.
/// </summary>
[RequireComponent(typeof(TMP_Text))]
public class LocalizedText : MonoBehaviour
{
    [SerializeField] private string key;
    [SerializeField] private bool useNumber;
    [SerializeField] private int number;

    private TMP_Text text;

    private void Awake()
    {
        text = GetComponent<TMP_Text>();
    }

    private void OnEnable()
    {
        GameSettings.OnLanguageChanged += HandleLanguageChanged;
        Refresh();
    }

    private void OnDisable()
    {
        GameSettings.OnLanguageChanged -= HandleLanguageChanged;
    }

    private void HandleLanguageChanged(GameLanguage _) => Refresh();

    public void Refresh()
    {
        if (text == null || string.IsNullOrEmpty(key))
            return;

        text.text = useNumber ? L.Get(key, number) : L.Get(key);
    }
}
