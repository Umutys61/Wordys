using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Wordys.Core;

/// <summary>
/// Main menu. TEMPORARY layout until Plan 2's hub screen: the four old
/// "4/5/6/7 Harf" buttons are repurposed in code as
/// Btn_4 = journey, Btn_5 = daily word, Btn_6 = free play 5, Btn_7 = free play 4.
/// </summary>
public class MainMenuController : MonoBehaviour
{
    [SerializeField] private GameManager gameManager;
    [SerializeField] private GameObject menuPanel;
    [SerializeField] private GameObject gamePanel;

    private TMP_Text journeyLabel, dailyLabel, free5Label, free4Label;
    private Button free5Button;
    private bool buttonsBound;

    private void Awake()
    {
        BindTemporaryButtons();
        GameSettings.OnLanguageChanged += HandleLanguageChanged;
    }

    private void OnDestroy()
    {
        GameSettings.OnLanguageChanged -= HandleLanguageChanged;
    }

    private void HandleLanguageChanged(GameLanguage _) => RefreshLabels();

    private void BindTemporaryButtons()
    {
        if (buttonsBound || menuPanel == null)
            return;
        buttonsBound = true;

        journeyLabel = Rebind("Buttons/Btn_4", OnPlayJourney, out _);
        dailyLabel = Rebind("Buttons/Btn_5", OnPlayDaily, out _);
        free5Label = Rebind("Buttons/Btn_6", () => OnFreePlay(5), out free5Button);
        free4Label = Rebind("Buttons/Btn_7", () => OnFreePlay(4), out _);
    }

    private TMP_Text Rebind(string path, UnityEngine.Events.UnityAction action, out Button button)
    {
        button = null;
        var t = menuPanel.transform.Find(path);
        if (t == null)
        {
            Debug.LogWarning($"Menu button not found: {path}");
            return null;
        }

        button = t.GetComponent<Button>();
        // Replace the event so the inspector's OnWordLengthSelected(n) call is dropped too.
        button.onClick = new Button.ButtonClickedEvent();
        button.onClick.AddListener(action);

        var label = t.GetComponentInChildren<TMP_Text>(true);
        var localized = label != null ? label.GetComponent<LocalizedText>() : null;
        if (localized != null)
            localized.enabled = false; // the label is set from code now
        return label;
    }

    public void OnPlayJourney()
    {
        ShowGame();
        gameManager.StartJourney();
    }

    public void OnPlayDaily()
    {
        ShowGame();
        gameManager.StartDaily();
    }

    public void OnFreePlay(int length)
    {
        ShowGame();
        gameManager.StartFreePlay(length);
    }

    /// <summary>Kept for old inspector bindings; maps to the temporary layout.</summary>
    public void OnWordLengthSelected(int length)
    {
        switch (length)
        {
            case 4: OnPlayJourney(); break;
            case 5: OnPlayDaily(); break;
            case 6: OnFreePlay(5); break;
            default: OnFreePlay(4); break;
        }
    }

    public void ShowMenu()
    {
        menuPanel.SetActive(true);
        gamePanel.SetActive(false);
        RefreshLabels();
    }

    public void ShowGame()
    {
        menuPanel.SetActive(false);
        gamePanel.SetActive(true);
    }

    private void RefreshLabels()
    {
        if (SaveStore.Instance == null)
            return;

        var journey = SaveStore.Instance.Data.Journey(GameSettings.Language);
        if (journeyLabel != null) journeyLabel.text = L.Get("play_level", journey.Level);
        if (dailyLabel != null) dailyLabel.text = L.Get("daily_word");
        if (free5Label != null) free5Label.text = L.Get("free_play_n", 5);
        if (free4Label != null) free4Label.text = L.Get("free_play_n", 4);

        bool fiveUnlocked = journey.HighestLevel >= LevelRules.FiveLetterUnlock;
        if (free5Button != null) free5Button.interactable = fiveUnlocked;
    }

    // Language button
    public void ToggleLanguage()
    {
        GameSettings.Language = GameSettings.Language == GameLanguage.Turkish
            ? GameLanguage.English
            : GameLanguage.Turkish;
    }

    public void SetTurkish() => GameSettings.Language = GameLanguage.Turkish;
    public void SetEnglish() => GameSettings.Language = GameLanguage.English;
}
