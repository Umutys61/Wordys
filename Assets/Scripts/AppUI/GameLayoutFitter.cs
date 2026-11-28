using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Sizes the scene's grid and keyboard for the actual screen: keys share the full width
/// (only the current language's letters are shown), the keyboard sits at the bottom, and the grid
/// gets all the height left between the HUD and the keyboard. Re-fits when the screen, the safe area
/// or the set of visible keys changes.
/// </summary>
public class GameLayoutFitter : MonoBehaviour
{
    private const float SideMargin = 14;
    private const float KeyGap = 10;
    private const float RowGap = 14;
    private const float BottomMargin = 28;
    private const float GridKeyboardGap = 36;
    private const float GridSideMargin = 40;

    private RectTransform layout, gridArea, keyboardArea, keyboardLayout;
    private VerticalLayoutGroup layoutGroup;
    private readonly RectTransform[] rows = new RectTransform[3];
    private GridManager grid;
    private int signature;

    public static void Attach(GameObject gamePanel)
    {
        if (gamePanel.GetComponent<GameLayoutFitter>() == null)
            gamePanel.AddComponent<GameLayoutFitter>();
    }

    private void Awake()
    {
        layout = transform.Find("GameLayout") as RectTransform;
        if (layout == null)
            return;
        layoutGroup = layout.GetComponent<VerticalLayoutGroup>();
        gridArea = layout.Find("GridArea") as RectTransform;
        keyboardArea = layout.Find("KeybordArea") as RectTransform;
        keyboardLayout = keyboardArea != null ? keyboardArea.Find("KeyboardLayout") as RectTransform : null;
        for (int i = 0; i < rows.Length && keyboardLayout != null; i++)
            rows[i] = keyboardLayout.Find("Row" + (i + 1)) as RectTransform;
        grid = FindFirstObjectByType<GridManager>();
    }

    private void LateUpdate()
    {
        if (layout == null || keyboardLayout == null || gridArea == null)
            return;

        int sig = Signature();
        if (sig == signature)
            return;
        signature = sig;
        Fit();
    }

    private int Signature()
    {
        unchecked
        {
            int h = Screen.width * 397 ^ Screen.height;
            h = h * 31 + Screen.safeArea.GetHashCode();
            h = h * 31 + Mathf.RoundToInt(layout.rect.height);
            h = h * 31 + layoutGroup.padding.top;
            foreach (var row in rows)
                if (row != null)
                    h = h * 31 + ActiveCount(row);
            return h;
        }
    }

    private static int ActiveCount(Transform row)
    {
        int n = 0;
        for (int i = 0; i < row.childCount; i++)
            if (row.GetChild(i).gameObject.activeSelf)
                n++;
        return n;
    }

    private void Fit()
    {
        float width = layout.rect.width;
        float height = layout.rect.height;
        if (width <= 1 || height <= 1)
            return;

        // ---- keyboard: equal letter keys; Enter / Backspace fill what is left of the last row.
        float rowWidth = width - 2 * SideMargin;
        int maxLetters = 1;
        foreach (var row in rows)
            if (row != null)
                maxLetters = Mathf.Max(maxLetters, LetterCount(row));
        float keyWidth = (rowWidth - (maxLetters - 1) * KeyGap) / maxLetters;
        float keyHeight = Mathf.Clamp(keyWidth * 1.42f, 110f, 150f);

        foreach (var row in rows)
        {
            if (row == null)
                continue;
            var h = row.GetComponent<HorizontalLayoutGroup>();
            if (h != null)
            {
                h.spacing = KeyGap;
                h.childForceExpandWidth = false;
                h.childAlignment = TextAnchor.MiddleCenter;
            }
            row.sizeDelta = new Vector2(row.sizeDelta.x, keyHeight);

            int letters = LetterCount(row);
            int specials = ActiveCount(row) - letters;
            float specialWidth = specials > 0
                ? Mathf.Max(keyWidth, (rowWidth - letters * keyWidth - (letters + specials - 1) * KeyGap) / specials)
                : keyWidth;

            for (int i = 0; i < row.childCount; i++)
            {
                var key = row.GetChild(i) as RectTransform;
                if (key == null || !key.gameObject.activeSelf)
                    continue;
                bool special = key.GetComponent<KeyboardKey>() == null;
                key.sizeDelta = new Vector2(special ? specialWidth : keyWidth, keyHeight);
                var label = key.GetComponentInChildren<TMP_Text>(true);
                if (label != null)
                {
                    label.enableAutoSizing = false;
                    label.fontSize = special ? Mathf.Min(keyHeight * 0.3f, specialWidth * 0.26f) : keyHeight * 0.4f;
                }
            }
        }

        var kv = keyboardLayout.GetComponent<VerticalLayoutGroup>();
        if (kv != null)
            kv.spacing = RowGap;
        float keyboardHeight = 3 * keyHeight + 2 * RowGap;
        SetHeight(keyboardLayout, keyboardHeight);
        SetHeight(keyboardArea, keyboardHeight);

        // ---- grid: everything between the HUD and the keyboard.
        float scale = AppUI.Instance != null && AppUI.Instance.Canvas != null && AppUI.Instance.Canvas.scaleFactor > 0
            ? AppUI.Instance.Canvas.scaleFactor : 1f;
        float bottomInset = Screen.safeArea.yMin / scale;
        float gridHeight = height - layoutGroup.padding.top - keyboardHeight - BottomMargin - bottomInset
                           - GridKeyboardGap - layoutGroup.padding.bottom;
        layoutGroup.spacing = GridKeyboardGap;
        SetHeight(gridArea, Mathf.Max(200f, gridHeight), width - 2 * GridSideMargin);

        LayoutRebuilder.ForceRebuildLayoutImmediate(layout);
        if (grid != null)
            grid.RefreshLayout();
    }

    private static int LetterCount(Transform row)
    {
        int n = 0;
        for (int i = 0; i < row.childCount; i++)
        {
            var c = row.GetChild(i);
            if (c.gameObject.activeSelf && c.GetComponent<KeyboardKey>() != null)
                n++;
        }
        return n;
    }

    private static void SetHeight(RectTransform rt, float height, float width = -1)
    {
        rt.sizeDelta = new Vector2(width > 0 ? width : rt.sizeDelta.x, height);
        var le = rt.GetComponent<LayoutElement>();
        if (le != null)
        {
            le.preferredHeight = height;
            if (width > 0)
                le.preferredWidth = width;
        }
    }
}
