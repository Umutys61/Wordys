using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Wordys.Core;

/// <summary>
/// Simple per-length free-play summary list.
/// </summary>
public class StatisticsController : MonoBehaviour
{
    [SerializeField] private GameObject statsPanel;
    [SerializeField] private GameManager gameManager;
    [SerializeField] private Transform statsContent;

    public void ShowStats()
    {
        statsPanel.SetActive(true);
        UpdateStatsUI();
    }

    public void HideStats()
    {
        statsPanel.SetActive(false);
    }

    private void UpdateStatsUI()
    {
        foreach (Transform child in statsContent)
            Destroy(child.gameObject);

        foreach (int len in GameSettings.WordLengths)
        {
            var stats = SaveStore.Instance.Data.FreePlayStats(GameSettings.Language, len);
            CreateStatRow(len, stats.Played, stats.Wins);
        }
    }

    private void CreateStatRow(int length, int played, int wins)
    {
        var row = new GameObject($"Row_{length}");
        row.transform.SetParent(statsContent, false);

        var hlg = row.AddComponent<HorizontalLayoutGroup>();
        hlg.childAlignment = TextAnchor.MiddleLeft;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.padding = new RectOffset(20, 20, 0, 0);

        var le = row.AddComponent<LayoutElement>();
        le.minHeight = 60;
        le.preferredHeight = 60;

        var tmp = new GameObject("Text").AddComponent<TextMeshProUGUI>();
        tmp.transform.SetParent(row.transform, false);
        tmp.text = L.Get("stat_row", length, played, wins);
        tmp.fontSize = 28;
        tmp.color = Color.white;
        tmp.alignment = TextAlignmentOptions.Left;
    }
}
