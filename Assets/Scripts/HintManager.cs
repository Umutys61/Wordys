using UnityEngine;
using UnityEngine.UI;
using Wordys.Core;

public enum HintResult
{
    Used,
    NotEnoughCoins,
    /// <summary>Round over, row full, or tiles still flipping.</summary>
    NotNow,
    /// <summary>Eliminate only: every wrong letter is already grey.</summary>
    NothingLeft
}

/// <summary>
/// The two hints (spec §7.3): reveal a letter and eliminate three wrong letters; prices rise within a round
/// (HintPricing). A hint token pays for either one; otherwise coins. Nothing is charged if the hint cannot act.
/// </summary>
public class HintManager : MonoBehaviour
{
    [SerializeField] private GridManager gridManager;
    [SerializeField] private GameManager gameManager;
    [SerializeField] private Button hintButton;

    private KeyboardManager keyboardManager;
    private readonly System.Random rng = new System.Random();

    private void Awake()
    {
        if (hintButton != null)
        {
            hintButton.onClick.RemoveAllListeners();
            hintButton.onClick.AddListener(() => UseHint());
        }
        if (gameManager == null)
            gameManager = FindFirstObjectByType<GameManager>();
        if (gridManager == null)
            gridManager = FindFirstObjectByType<GridManager>();
        keyboardManager = FindFirstObjectByType<KeyboardManager>();
    }

    private static SaveData Data => SaveStore.Instance.Data;

    private bool CanPay(int cost) => Data.HintTokens > 0 || CoinManager.Instance.GetCoins() >= cost;

    private void Pay(int cost, string sink)
    {
        if (Data.HintTokens > 0)
        {
            Data.HintTokens--;
            SaveStore.Instance.MarkDirty();
        }
        else
        {
            CoinManager.Instance.SpendCoins(cost, sink);
        }
    }

    /// <summary>Reveal one correct letter in the current row.</summary>
    public HintResult UseHint()
    {
        if (gameManager.Mode == PlayMode.ThemeTrial || gridManager.gameEnded || gridManager.IsBusy)
            return HintResult.NotNow;

        int cost = gameManager.RevealCost;
        if (!CanPay(cost))
            return HintResult.NotEnoughCoins;

        if (!gridManager.HasNewLetterToReveal())
            return HintResult.NothingLeft;
        if (!gridManager.TryRevealRandomCorrectLetter(out int column))
            return HintResult.NotNow;

        gameManager.RecordRevealedColumn(column);
        Pay(cost, "hint_reveal");
        return HintResult.Used;
    }

    /// <summary>Grey out up to three letters that are not in the word.</summary>
    public HintResult UseEliminate()
    {
        if (gameManager.Mode == PlayMode.ThemeTrial || gridManager.gameEnded || gridManager.IsBusy || keyboardManager == null)
            return HintResult.NotNow;

        var picks = EliminateHint.Pick(gameManager.Words.TargetWord, gameManager.RoundLanguage, keyboardManager.KnownAbsent, rng);
        if (picks.Count == 0)
            return HintResult.NothingLeft;

        int cost = gameManager.EliminateCost;
        if (!CanPay(cost))
            return HintResult.NotEnoughCoins;

        keyboardManager.MarkAbsent(picks);
        gameManager.RecordEliminatedLetters(picks);
        Pay(cost, "hint_eliminate");
        return HintResult.Used;
    }

    /// <summary>True when eliminate would still find letters (so the button can be disabled early).</summary>
    public bool CanEliminate()
    {
        if (keyboardManager == null || string.IsNullOrEmpty(gameManager.Words.TargetWord))
            return false;
        return EliminateHint.Pick(gameManager.Words.TargetWord, gameManager.RoundLanguage, keyboardManager.KnownAbsent, new System.Random(0)).Count > 0;
    }
}
