using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Wordys.Core;

public class GridManager : MonoBehaviour
{
    [Header("Grid Settings")]
    [SerializeField] private int rows = 6;
    [SerializeField] private int columns = 5;

    [Header("References")]
    [SerializeField] private LetterCell cellPrefab;
    [SerializeField] private Transform gridContainer;
    [SerializeField] private WordManager wordManager;
    [SerializeField] private KeyboardManager keyboardManager;
    [SerializeField] private GameManager gameManager;

    private List<LetterCell> cells = new List<LetterCell>();
    private int currentRow;
    private int currentColumn;
    public bool gameEnded;

    private readonly List<string> guesses = new List<string>();
    private readonly List<LetterState[]> rowStates = new List<LetterState[]>();

    /// <summary>Tiles are still animating; input and hints wait.</summary>
    private bool inputLocked;
    public bool IsBusy => inputLocked;
    public RectTransform GridRect => (RectTransform)gridContainer;

    public int CurrentRow => currentRow;
    public int MaxRows => rows;
    /// <summary>Submitted guesses of this round, in order.</summary>
    public IReadOnlyList<string> Guesses => guesses;
    /// <summary>Scored rows of this round, in order (for the share text).</summary>
    public IReadOnlyList<LetterState[]> RowStates => rowStates;

    /// <summary>A submitted row finished flipping (row index). Raised before win / next-row handling.</summary>
    public event System.Action<int> RowRevealed;

    /// <summary>The tile at (row, column), for pointing at it (first-round guide).</summary>
    public RectTransform CellRect(int row, int column) =>
        row >= 0 && row < rows && column >= 0 && column < columns ? (RectTransform)cells[GetIndex(row, column)].transform : null;

    public void SetupGrid(int cols, int rowCount, GameLanguage language)
    {
        columns = cols;
        rows = rowCount;
        
        foreach(Transform child in gridContainer)
        {
            Destroy(child.gameObject);
        }
        cells.Clear();

        ApplyLayout();

        for (int i = 0; i < rows * columns; i++)
        {
            var cell = Instantiate(cellPrefab, gridContainer);
            cell.SetTextSize(cellTextSize);
            cells.Add(cell);
        }
        
        ClearGrid();

        if (keyboardManager != null)
        {
            keyboardManager.SetLanguage(language);
            keyboardManager.ResetKeyboard();
        }
    }

    #region Input

    public void AddLetter(char letter)
    {
        if (gameEnded || inputLocked)
            return;

        while (currentColumn < columns)
        {
            int index = GetIndex(currentRow, currentColumn);
            if (!cells[index].IsLocked)
                break;
            
            currentColumn++;
        }

        if (currentColumn >= columns || currentRow >= rows)
            return;

        int targetIndex = GetIndex(currentRow, currentColumn);
        AppUI.Instance?.DismissToastAction();
        cells[targetIndex].SetLetter(letter);
        cells[targetIndex].Pop();
        Effects.LetterTrail((RectTransform)cells[targetIndex].transform, ThemeColors.Theme);
        SfxPlayer.Instance?.Play(Sfx.Key);
        Haptics.Tick();

        currentColumn++;

        while (currentColumn < columns)
        {
            int index = GetIndex(currentRow, currentColumn);
            if (!cells[index].IsLocked)
                break;
            
            currentColumn++;
        }
    }

    public void RemoveLetter()
    {
        if (gameEnded || inputLocked)
            return;

        int col = currentColumn - 1;
        while (col >= 0)
        {
            int index = GetIndex(currentRow, col);
            if (!cells[index].IsLocked)
                break;
            
            col--;
        }

        if (col < 0)
            return;

        int targetIndex = GetIndex(currentRow, col);
        AppUI.Instance?.DismissToastAction();
        cells[targetIndex].Clear();
        currentColumn = col;
        SfxPlayer.Instance?.Play(Sfx.Delete);
        Haptics.Tick();
    }


    private const float FlipStagger = 0.25f;

    public void SubmitRow()
    {
        if (gameEnded || inputLocked)
            return;

        if (currentColumn < columns)
            return;

        string guess = GetCurrentRowWord();

        // A repeated guess tells the player nothing new and would waste a row.
        string rejected = guesses.Contains(guess) ? "already_guessed"
            : !wordManager.IsValidWord(guess) ? "not_in_list" : null;
        if (rejected != null)
        {
            ShakeCurrentRow();
            SfxPlayer.Instance?.Play(Sfx.Invalid);
            Haptics.Light();
            var ui = AppUI.Instance;
            if (rejected == "not_in_list" && ui != null)
            {
                var language = gameManager.RoundLanguage;
                int rejectedRow = currentRow;
                ui.Toast(L.Get(rejected), L.Get("report_word"), () =>
                {
                    if (ui.Current == AppScreen.Game && !ui.Popups.IsOpen && !gameEnded &&
                        !inputLocked && currentRow == rejectedRow && GetCurrentRowWord() == guess &&
                        gameManager.RoundLanguage == language)
                        ui.Popups.Show<WordReportPopup>(popup => popup.Setup(guess, language));
                });
            }
            else
                Effects.Toast(L.Get(rejected));
            return;
        }

        LetterState[] states = wordManager.CheckGuess(guess);

        bool isCorrect = true;
        foreach (var state in states)
            if (state != LetterState.Correct)
                isCorrect = false;

        // Record now, so the save is right even if the player leaves mid-animation; then show it tile by tile.
        guesses.Add(guess);
        rowStates.Add(states);
        gameManager.OnGuessSubmitted(guess);
        if (isCorrect)
            gameEnded = true;

        StartCoroutine(RevealRow(currentRow, guess, states, isCorrect));
    }

    /// <summary>
    /// Flips the row's tiles one by one, then updates the keyboard and decides win / next row / last row.
    /// Input is ignored until it finishes (no second guess mid-flip).
    /// </summary>
    private IEnumerator RevealRow(int row, string guess, LetterState[] states, bool isCorrect)
    {
        inputLocked = true;

        float end = 0;
        for (int i = 0; i < columns; i++)
            end = cells[GetIndex(row, i)].Flip(states[i], i * FlipStagger, i);
        yield return new WaitForSeconds(end);

        keyboardManager.UpdateKeyStates(guess, states);
        RowRevealed?.Invoke(row);

        if (isCorrect)
        {
            for (int i = 0; i < columns; i++)
                cells[GetIndex(row, i)].Bounce(i * 0.08f);
            SfxPlayer.Instance?.Play(Sfx.Win);
            Haptics.Success();
            Effects.WinBurst(GridRect, ThemeColors.Theme);
            yield return new WaitForSeconds(0.7f);

            inputLocked = false;
            gameManager.OnWin();
            yield break;
        }

        currentRow++;
        currentColumn = 0;
        inputLocked = false;

        if (currentRow >= rows)
        {
            // GameManager decides: offer an extra row (AddRow) or end the round.
            gameEnded = true;
            gameManager.OnLastRowFailed();
        }
    }

    #endregion

    #region Helpers

    /// <summary>Square cells sized to fit both the width (columns) and, if known, the height (rows).</summary>
    /// <summary>Re-sizes the cells after the grid area changed size (GameLayoutFitter).</summary>
    public void RefreshLayout()
    {
        if (gridContainer != null)
            ApplyLayout();
    }

    private void ApplyLayout()
    {
        var gridLayout = gridContainer.GetComponent<UnityEngine.UI.GridLayoutGroup>();
        if (gridLayout == null)
            return;

        gridLayout.constraintCount = columns;
        gridLayout.spacing = columns > 5 ? new Vector2(8, 8) : new Vector2(15, 15);
        gridLayout.childAlignment = TextAnchor.MiddleCenter;

        RectTransform rt = gridContainer.GetComponent<RectTransform>();
        float width = rt.rect.width;
        float height = rt.rect.height;

        var layoutElement = gridContainer.GetComponent<UnityEngine.UI.LayoutElement>();
        if (layoutElement != null && layoutElement.preferredWidth > 0)
            width = layoutElement.preferredWidth;

        if (width <= 1)
        {
            Canvas.ForceUpdateCanvases();
            width = rt.rect.width;
            height = rt.rect.height;
            if (width <= 1) width = 840f;
        }

        float availableWidth = width - (columns - 1) * gridLayout.spacing.x - gridLayout.padding.left - gridLayout.padding.right;
        float cellSize = Mathf.Min(availableWidth / columns, columns <= 5 ? 180f : 150f);

        if (height > 1)
        {
            float availableHeight = height - (rows - 1) * gridLayout.spacing.y - gridLayout.padding.top - gridLayout.padding.bottom;
            cellSize = Mathf.Min(cellSize, availableHeight / rows);
        }

        gridLayout.cellSize = new Vector2(cellSize, cellSize);
        cellTextSize = cellSize * 0.5f;
        foreach (var cell in cells)
            if (cell != null)
                cell.SetTextSize(cellTextSize);
    }

    private float cellTextSize = 72f;

    private void ShakeCurrentRow()
    {
        for (int i = 0; i < columns; i++)
        {
            int index = GetIndex(currentRow, i);
            cells[index].Shake();
        }
    }

    private int GetIndex(int row, int column)
    {
        return row * columns + column;
    }

    private string GetCurrentRowWord()
    {
        char[] letters = new char[columns];

        for (int i = 0; i < columns; i++)
        {
            int index = GetIndex(currentRow, i);
            letters[i] = cells[index].Letter;
        }

        return new string(letters);
    }

    /// <summary>True if the last ReplayGuesses ended on the correct word (CurrentRow is that row).</summary>
    public bool LastReplaySolved { get; private set; }

    /// <summary>
    /// Re-enters guesses saved from an unfinished round, without animation or win/lose calls.
    /// Returns true if every row is now used. A correct guess stops the replay (LastReplaySolved).
    /// </summary>
    public bool ReplayGuesses(IReadOnlyList<string> saved)
    {
        LastReplaySolved = false;
        foreach (var guess in saved)
        {
            if (currentRow >= rows || guess.Length != columns)
                break;

            LetterState[] states = wordManager.CheckGuess(guess);
            bool solved = true;
            for (int i = 0; i < columns; i++)
            {
                var cell = cells[GetIndex(currentRow, i)];
                cell.SetLetter(guess[i]);
                cell.SetState(states[i]);
                if (states[i] != LetterState.Correct)
                    solved = false;
            }
            keyboardManager.UpdateKeyStates(guess, states);
            guesses.Add(guess);
            rowStates.Add(states);

            if (solved)
            {
                LastReplaySolved = true;
                break;
            }
            currentRow++;
        }
        currentColumn = 0;
        return currentRow >= rows;
    }

    /// <summary>Adds one more guess row (bought extra guess) and lets the player continue.</summary>
    public void AddRow()
    {
        for (int i = 0; i < columns; i++)
            cells.Add(Instantiate(cellPrefab, gridContainer));
        rows++;
        ApplyLayout(); // shrink cells so the extra row still fits above the keyboard
        currentColumn = 0;
        gameEnded = false;
    }

    private void ClearGrid()
    {
        StopAllCoroutines();
        inputLocked = false;
        LastReplaySolved = false;
        currentRow = 0;
        currentColumn = 0;
        gameEnded = false;
        guesses.Clear();
        rowStates.Clear();

        foreach (var cell in cells)
        {
            cell.Clear();
        }
    }


    public void ResetGrid()
{
    ClearGrid();
    keyboardManager.ResetKeyboard();
}
    /// <summary>False when every free column of this row is already known (green in an earlier guess).</summary>
    public bool HasNewLetterToReveal() =>
        !gameEnded && !string.IsNullOrEmpty(wordManager.TargetWord) && RevealCandidates().Count > 0;

    /// <summary>Free, unlocked columns of the current row whose letter no earlier guess found in place.</summary>
    private List<int> RevealCandidates()
    {
        var free = new List<int>();
        for (int i = 0; i < columns; i++)
        {
            int index = GetIndex(currentRow, i);
            if (cells[index].IsEmpty() && !cells[index].IsLocked)
                free.Add(i);
        }
        return Wordys.Core.RevealHint.Candidates(wordManager.TargetWord, guesses, free);
    }

    public bool TryRevealRandomCorrectLetter(out int revealedColumn)
    {
        revealedColumn = -1;
        if (gameEnded || inputLocked)
            return false;

        string correctWord = wordManager.TargetWord;

        if (string.IsNullOrEmpty(correctWord))
        {
            Debug.LogError("Target word is null or empty!");
            return false;
        }

        if (correctWord.Length != columns)
        {
            Debug.LogError($"WORD LENGTH MISMATCH! Target: {correctWord.Length}, Grid: {columns}");
            return false;
        }

        var availableIndexes = RevealCandidates();
        if (availableIndexes.Count == 0)
            return false;

        revealedColumn = availableIndexes[Random.Range(0, availableIndexes.Count)];
        RevealCorrectLetter(revealedColumn);
        return true;
    }

    public void RestoreHints(RoundHints hints)
    {
        keyboardManager.MarkAbsent(hints.EliminatedLetters);
        foreach (int column in hints.RevealedColumns)
            if (column >= 0 && column < columns)
                RevealCorrectLetter(column);
    }

    private void RevealCorrectLetter(int column)
    {
        int revealIndex = GetIndex(currentRow, column);
        char correctLetter = wordManager.TargetWord[column];

        cells[revealIndex].SetLetter(correctLetter);
        cells[revealIndex].SetState(LetterState.Correct);
        cells[revealIndex].LockCell();

        if (column == currentColumn)
        {
            while (currentColumn < columns)
            {
                int index = GetIndex(currentRow, currentColumn);
                if (!cells[index].IsLocked)
                    break;
                
                currentColumn++;
            }
        }

    }

#endregion
}
