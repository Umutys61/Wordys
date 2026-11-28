using UnityEngine;

/// <summary>
/// End-of-round windows. Same entry points as before; they now open AppUI popups
/// (ResultPopup, ExtraGuessPopup) instead of the old scene popups.
/// </summary>
public class PopupController : MonoBehaviour
{
    private GameManager gameManager;

    public bool IsOpen => AppUI.Instance != null && AppUI.Instance.Popups.IsOpen;

    public void Init(GameManager manager)
    {
        gameManager = manager;
    }

    public void ShowWin(RoundResult r) => ShowResult(r);

    public void ShowLose(RoundResult r) => ShowResult(r);

    private void ShowResult(RoundResult r)
    {
        AppUI.Instance.Popups.Show<ResultPopup>(p => p.Setup(r, OnContinue, OnMainMenu));
    }

    /// <summary>Last row failed: offer one more guess for coins (ad option comes in Plan 3).</summary>
    public void ShowExtraGuessOffer(int cost, bool canAfford)
    {
        AppUI.Instance.Popups.Show<ExtraGuessPopup>(p =>
            p.Setup(cost, canAfford, gameManager.TryBuyExtraGuess, gameManager.DeclineExtraGuess));
    }

    // Also bound to the old (hidden) scene popup buttons.
    public void OnContinue()
    {
        AppUI.Instance.Popups.CloseAll();
        gameManager.ContinueAfterPopup();
    }

    public void OnMainMenu()
    {
        AppUI.Instance.Popups.CloseAll();
        gameManager.ReturnToMenu();
    }
}
