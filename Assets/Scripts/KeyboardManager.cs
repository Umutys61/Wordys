using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Wordys.Core;

/// <summary>
/// Forwards on-screen and physical keyboard input to the grid,
/// and enables only the keys that belong to the current language.
/// </summary>
public class KeyboardManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GridManager gridManager;
    [SerializeField] private KeyboardKey[] letterKeys;

    // Language of the round being played; falls back to the menu setting.
    private GameLanguage? roundLanguage;
    private GameLanguage Language => roundLanguage ?? GameSettings.Language;

    public void SetLanguage(GameLanguage language) => roundLanguage = language;

    private void OnEnable()
    {
        if (Keyboard.current != null)
            Keyboard.current.onTextInput += HandleTextInput;
        GameSettings.OnLanguageChanged += HandleLanguageChanged;
    }

    private void OnDisable()
    {
        if (Keyboard.current != null)
            Keyboard.current.onTextInput -= HandleTextInput;
        GameSettings.OnLanguageChanged -= HandleLanguageChanged;
    }

    private void Start()
    {
        ResetKeyboard();
    }

    private void HandleLanguageChanged(GameLanguage _)
    {
        roundLanguage = null;
        ResetKeyboard();
    }

    #region Physical keyboard

    private void Update()
    {
        var kb = Keyboard.current;
        if (kb == null || PopupOpen)
            return;

        if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
            PressEnter();
        else if (kb.backspaceKey.wasPressedThisFrame)
            PressBackspace();
    }

    private void HandleTextInput(char c)
    {
        if (!isActiveAndEnabled || char.IsControl(c) || PopupOpen)
            return;

        var lang = Language;
        char upper = LanguageInfo.ToUpper(c, lang);

        if (LanguageInfo.IsInAlphabet(upper, lang))
            PressLetter(upper);
    }

    /// <summary>A window (how to play, result...) is over the game: typed keys must not reach the grid.</summary>
    private static bool PopupOpen => AppUI.Instance != null && AppUI.Instance.Popups != null && AppUI.Instance.Popups.IsOpen;

    #endregion

    #region Input Forwarding

    public void PressLetter(char letter)
    {
        if (gridManager != null)
            gridManager.AddLetter(letter);
    }

    public void PressEnter()
    {
        if (gridManager != null)
            gridManager.SubmitRow();
    }

    public void PressBackspace()
    {
        if (gridManager != null)
            gridManager.RemoveLetter();
    }

    #endregion

    #region Keyboard State

    public void UpdateKeyStates(string guess, LetterState[] states)
    {
        if (letterKeys == null)
            return;

        for (int i = 0; i < guess.Length; i++)
        {
            foreach (var key in letterKeys)
            {
                if (key != null && key.KeyChar == guess[i])
                {
                    key.SetState(states[i]);
                    break;
                }
            }
        }
    }

    /// <summary>Letters the player already knows are not in the word (grey keys).</summary>
    public ICollection<char> KnownAbsent
    {
        get
        {
            var set = new HashSet<char>();
            if (letterKeys != null)
                foreach (var key in letterKeys)
                    if (key != null && !key.IsDisabled && key.State == LetterState.NotInWord)
                        set.Add(key.KeyChar);
            return set;
        }
    }

    /// <summary>"Harf Ele" hint: greys out these keys.</summary>
    public void MarkAbsent(IEnumerable<char> letters)
    {
        if (letterKeys == null)
            return;
        foreach (char c in letters)
            foreach (var key in letterKeys)
                if (key != null && key.KeyChar == c)
                {
                    key.SetState(LetterState.NotInWord);
                    break;
                }
    }

    public void ResetKeyboard()
    {
        if (letterKeys == null)
            return;

        var lang = Language;

        foreach (var key in letterKeys)
        {
            if (key == null)
                continue;

            // Turkish keeps the full Turkish Q layout players know from their phones: Q W X stay in place
            // but greyed out and unpressable. English hides Ğ Ü Ş İ Ö Ç, which leaves plain QWERTY.
            bool used = LanguageInfo.IsInAlphabet(key.KeyChar, lang);
            bool shown = used || lang == GameLanguage.Turkish;
            key.gameObject.SetActive(shown);
            if (!shown)
                continue;
            key.ResetState();
            if (!used)
                key.DisableKey();
        }
    }

    #endregion
}
