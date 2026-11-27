using UnityEngine;
using UnityEngine.UI;

/// <summary>Reveal-a-letter hint: uses a hint token if the player has one, otherwise coins.</summary>
public class HintManager : MonoBehaviour
{
    [SerializeField] private GridManager gridManager;
    [SerializeField] private GameManager gameManager;
    [SerializeField] private Button hintButton;

    private void Awake()
    {
        if (hintButton != null)
        {
            hintButton.onClick.RemoveAllListeners();
            hintButton.onClick.AddListener(UseHint);
        }
        if (gameManager == null)
            gameManager = FindFirstObjectByType<GameManager>();
    }

    public void UseHint()
    {
        var data = SaveStore.Instance.Data;
        int cost = gameManager.Economy.HintRevealCost;
        bool hasToken = data.HintTokens > 0;

        if (!hasToken && CoinManager.Instance.GetCoins() < cost)
        {
            Debug.Log("Not enough coins!");
            return;
        }

        if (!gridManager.RevealRandomCorrectLetter())
        {
            Debug.Log("Cannot use hint right now (row full or round ended).");
            return;
        }

        if (hasToken)
        {
            data.HintTokens--;
            SaveStore.Instance.MarkDirty();
        }
        else
        {
            CoinManager.Instance.SpendCoins(cost);
        }
    }
}
