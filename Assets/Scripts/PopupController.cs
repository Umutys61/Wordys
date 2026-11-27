using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Wordys.Core;

/// <summary>
/// End-of-round popups (temporary UI until Plan 2's new screens).
/// The extra-guess offer is built at runtime from a copy of the lose popup.
/// </summary>
public class PopupController : MonoBehaviour
{
    [SerializeField] private GameObject darkOverlay;
    [SerializeField] private GameObject winPopup;
    [SerializeField] private GameObject losePopup;
    [SerializeField] private TMP_Text winInfoText;
    [SerializeField] private TMP_Text loseInfoText;

    private GameManager gameManager;

    private GameObject offerPopup;
    private TMP_Text offerTitle;
    private TMP_Text offerInfo;
    private Button offerBuyButton;
    private TMP_Text offerBuyLabel;
    private TMP_Text offerDeclineLabel;

    public bool IsOpen => darkOverlay != null && darkOverlay.activeSelf;

    public void Init(GameManager manager)
    {
        gameManager = manager;
        HideAll();
    }

    private void HideAll()
    {
        darkOverlay.SetActive(false);
        winPopup.SetActive(false);
        losePopup.SetActive(false);
        if (offerPopup != null)
            offerPopup.SetActive(false);
    }

    public void ShowWin(RoundResult r)
    {
        var sb = new StringBuilder();

        if (r.AlreadyPlayed)
        {
            sb.Append(L.Get("already_played_today")).Append('\n').Append(L.Get("word_is", r.Word));
        }
        else
        {
            sb.Append(L.Get("win_info", r.Word, r.CoinsEarned));
            if (r.Streak >= 2)
                sb.Append('\n').Append(L.Get("streak_n", r.Streak));
            if (r.ChapterCompleted && r.Chest != null)
            {
                sb.Append('\n').Append(L.Get("chest_opened", r.Chest.Coins, r.Chest.HintTokens));
                if (r.Chest.ThemeId != null)
                    sb.Append('\n').Append(L.Get("theme_unlocked", r.Chest.ThemeId));
            }
        }

        if (r.ShareText != null)
            sb.Append('\n').Append(L.Get("copied"));

        if (winInfoText != null)
            winInfoText.text = sb.ToString();

        darkOverlay.SetActive(true);
        winPopup.SetActive(true);
    }

    public void ShowLose(RoundResult r)
    {
        var sb = new StringBuilder();
        if (r.AlreadyPlayed)
            sb.Append(L.Get("already_played_today")).Append('\n');
        sb.Append(L.Get("lose_info", r.Word));
        if (r.ShareText != null)
            sb.Append('\n').Append(L.Get("copied"));

        if (loseInfoText != null)
            loseInfoText.text = sb.ToString();

        darkOverlay.SetActive(true);
        losePopup.SetActive(true);
    }

    /// <summary>Last row failed: offer one more guess for coins (ad option comes in Plan 3).</summary>
    public void ShowExtraGuessOffer(int cost, bool canAfford)
    {
        EnsureOfferPopup();

        offerTitle.text = L.Get("extra_guess_title");
        offerInfo.text = canAfford ? L.Get("extra_guess_offer", cost) : L.Get("extra_guess_no_coins", cost);
        offerBuyLabel.text = L.Get("extra_guess_buy", cost);
        offerDeclineLabel.text = L.Get("give_up");
        offerBuyButton.interactable = canAfford;

        darkOverlay.SetActive(true);
        offerPopup.SetActive(true);
    }

    private void EnsureOfferPopup()
    {
        if (offerPopup != null)
            return;

        offerPopup = Instantiate(losePopup, losePopup.transform.parent);
        offerPopup.name = "ExtraGuessPopup";
        offerPopup.SetActive(false);

        // Texts are set from code; stop the copied LocalizedText components from overwriting them.
        foreach (var localized in offerPopup.GetComponentsInChildren<LocalizedText>(true))
        {
            localized.enabled = false;
            Destroy(localized);
        }

        offerTitle = offerPopup.transform.Find("Header/TitleText").GetComponent<TMP_Text>();
        offerInfo = offerPopup.transform.Find("Content").GetComponent<TMP_Text>();

        offerBuyButton = offerPopup.transform.Find("Buttons/Btn_OnContinue").GetComponent<Button>();
        offerBuyLabel = offerBuyButton.GetComponentInChildren<TMP_Text>(true);
        var declineButton = offerPopup.transform.Find("Buttons/Btn_OnMainMenu").GetComponent<Button>();
        offerDeclineLabel = declineButton.GetComponentInChildren<TMP_Text>(true);

        // Replace the events wholesale: RemoveAllListeners() would keep the copied inspector (persistent) calls.
        offerBuyButton.onClick = new Button.ButtonClickedEvent();
        offerBuyButton.onClick.AddListener(OnBuyExtraGuess);
        declineButton.onClick = new Button.ButtonClickedEvent();
        declineButton.onClick.AddListener(OnDeclineExtraGuess);
    }

    private void OnBuyExtraGuess()
    {
        if (gameManager.TryBuyExtraGuess())
            HideAll();
    }

    private void OnDeclineExtraGuess()
    {
        HideAll();
        gameManager.DeclineExtraGuess();
    }

    // Wired to the popup buttons in the scene.
    public void OnContinue()
    {
        HideAll();
        gameManager.ContinueAfterPopup();
    }

    public void OnMainMenu()
    {
        HideAll();
        gameManager.ReturnToMenu();
    }
}
