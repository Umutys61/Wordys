using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Wordys.Core;

/// <summary>
/// First-launch guide on journey level 1 (1.0 Sprint 2, A). Speech bubbles over the game screen, never
/// blocking the keyboard:
///   1. suggest a first guess that lights up the board, pointing at the send key (which pulses);
///   2. once that row has flipped, explain its colours with the theme's own tiles;
///   3. above the keyboard again: play on; the hint buttons pulse.
/// The round's end (GameManager.FinishGuide) closes the guide for good and gives the welcome gift.
/// </summary>
public class FirstRoundGuide : MonoBehaviour
{
    private enum Step { None, Type, Colors, KeepGoing }

    /// <summary>Suggestions come from the most common answers only (the list is sorted by frequency).</summary>
    private const int CommonWords = 300;
    private const float ArrowSize = 46;
    private const float Gap = 30;

    private GameManager game;
    private RectTransform layer, hintRow;
    private RectTransform bubble, arrow, pulse;
    private Step step;
    private bool pointUp;
    private Func<(bool ok, Vector3 world)> anchor;
    private RectTransform pulseTarget;
    private GridManager subscribedGrid;
    private readonly Vector3[] corners = new Vector3[4];

    public static FirstRoundGuide Create(RectTransform hudRoot, RectTransform hintRow, GameManager game)
    {
        var layer = UIKit.Rect(hudRoot, "FirstRoundGuide");
        UIKit.Stretch(layer);
        var guide = layer.gameObject.AddComponent<FirstRoundGuide>();
        guide.layer = layer;
        guide.hintRow = hintRow;
        guide.game = game;
        game.OnRoundInfoChanged += guide.Refresh;
        return guide;
    }

    private void OnDestroy()
    {
        if (game != null)
            game.OnRoundInfoChanged -= Refresh;
        Unsubscribe();
    }

    /// <summary>Starts, resumes or hides the guide for the round on screen (called when the game screen shows).</summary>
    public void Refresh()
    {
        if (!isActiveAndEnabled)
            return;
        StopAllCoroutines();
        StartCoroutine(Decide());
    }

    private IEnumerator Decide()
    {
        // Wait a frame: a resumed round replays its saved guesses after the screen shows.
        yield return null;
        bool run = game.Mode == PlayMode.Journey && game.CurrentLevel != null && game.DailyArchiveDay == null &&
                   !game.Grid.gameEnded && Onboarding.ShouldGuide(SaveStore.Instance.Data, game.CurrentLevel.Level);
        Unsubscribe();
        if (!run)
        {
            Show(Step.None);
            yield break;
        }

        subscribedGrid = game.Grid;
        subscribedGrid.RowRevealed += OnRowRevealed;
        game.OnRoundEnded += OnRoundEnded;
        Show(game.Grid.Guesses.Count == 0 ? Step.Type : Step.Colors);
    }

    private void Unsubscribe()
    {
        if (subscribedGrid != null)
            subscribedGrid.RowRevealed -= OnRowRevealed;
        subscribedGrid = null;
        if (game != null)
            game.OnRoundEnded -= OnRoundEnded;
    }

    private void OnRowRevealed(int row)
    {
        if (game.Grid.gameEnded)
            return;
        if (step == Step.Type)
            Show(Step.Colors);
        else if (step == Step.KeepGoing)
            Show(Step.None);
    }

    private void OnRoundEnded(RoundResult _)
    {
        Unsubscribe();
        Show(Step.None);
    }

    // ---- bubbles ------------------------------------------------------------------------------

    private void Show(Step next)
    {
        step = next;
        if (bubble != null)
            Destroy(bubble.gameObject);
        if (pulse != null)
            Destroy(pulse.gameObject);
        bubble = pulse = null;
        anchor = null;
        if (next == Step.None)
            return;

        layer.SetAsLastSibling();
        bubble = UIKit.Card(layer, "Bubble", "accent", 18, 34);
        bubble.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        bubble.anchorMin = bubble.anchorMax = new Vector2(0.5f, 0.5f);
        UIKit.Shadow(bubble, offsetY: -12, alpha: 0.5f);

        arrow = UIKit.Panel(bubble, "accent", "Arrow", Look.Flat, 0.12f);
        arrow.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        arrow.sizeDelta = new Vector2(ArrowSize, ArrowSize);
        arrow.localRotation = Quaternion.Euler(0, 0, 45);
        arrow.SetAsFirstSibling();

        switch (next)
        {
            case Step.Type: BuildType(); break;
            case Step.Colors: BuildColors(); break;
            case Step.KeepGoing: BuildKeepGoing(); break;
        }

        Services.Analytics?.Log("tutorial_step", ("step", next.ToString().ToLowerInvariant()));
        var group = bubble.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0;
        Tween.Fade(group, 1, 0.2f, 0.1f);
        LateUpdate();
    }

    private void BuildType()
    {
        var words = game.Words.Answers;
        var common = new List<string>();
        for (int i = 0; i < words.Count && i < CommonWords; i++)
            common.Add(words[i]);
        string suggestion = Onboarding.SuggestFirstGuess(game.Words.TargetWord, common, new System.Random());
        Text(suggestion != null ? L.Get("guide_type", suggestion) : L.Get("guide_type_free"), UIKit.BodySize);

        // Above the keyboard (never over it), pointing down at the send key, which pulses.
        RectTransform sendKey = null;
        var panel = AppUI.Instance.GamePanel;
        if (panel != null)
            foreach (var key in panel.GetComponentsInChildren<KeyboardSpecialKey>(true))
                if (key.Type == KeyboardSpecialKey.KeyType.Enter)
                    sendKey = (RectTransform)key.transform;
        AboveKeyboard(sendKey);
        Pulse(sendKey, 0.24f);
    }

    /// <summary>Bubble just above the keyboard; its arrow points down at the given key (or the middle).</summary>
    private void AboveKeyboard(RectTransform key)
    {
        var panel = AppUI.Instance.GamePanel;
        var keyboard = panel != null ? panel.transform.Find("GameLayout/KeybordArea") as RectTransform : null;
        pointUp = false;
        anchor = () =>
        {
            if (keyboard == null)
                return (false, default);
            keyboard.GetWorldCorners(corners);
            float top = corners[1].y;
            float x = (corners[0].x + corners[3].x) / 2;
            if (key != null)
            {
                key.GetWorldCorners(corners);
                x = (corners[0].x + corners[3].x) / 2;
            }
            return (true, new Vector3(x, top, corners[0].z));
        };
    }

    /// <summary>A soft accent glow that breathes over the target (the send key, the hint buttons).</summary>
    private void Pulse(RectTransform target, float radius)
    {
        pulseTarget = target;
        if (target == null)
            return;
        pulse = UIKit.Panel(layer, "accent", "Pulse", Look.Flat, radius);
        // Coloured by hand every frame, so the theme component goes once it drew the shape.
        Destroy(pulse.GetComponent<ThemedGraphic>());
    }

    private void BuildColors()
    {
        Text(L.Get("guide_colors"), UIKit.BodySize, FontStyles.Bold);
        Swatch("tileCorrect", L.Get("guide_correct"));
        Swatch("tileWrongPlace", L.Get("guide_present"));
        Swatch("tileAbsent", L.Get("guide_absent"));
        UIKit.Button(bubble, L.Get("guide_next"), () => Show(Step.KeepGoing), "surface", "textPrimary", BtnSize.Small);

        // Below the last scored row, pointing up at it.
        int row = Mathf.Max(0, game.Grid.Guesses.Count - 1);
        pointUp = true;
        anchor = () =>
        {
            var first = game.Grid.CellRect(row, 0);
            var last = game.Grid.CellRect(row, game.CurrentWordLength - 1);
            if (first == null || last == null)
                return (false, default);
            first.GetWorldCorners(corners);
            var left = corners[0];
            last.GetWorldCorners(corners);
            return (true, (left + corners[3]) / 2);
        };
    }

    private void BuildKeepGoing()
    {
        Text(L.Get("guide_keep_going"), UIKit.BodySize);
        UIKit.Button(bubble, L.Get("guide_got_it"), () => Show(Step.None), "surface", "textPrimary", BtnSize.Small);

        // Off the board: above the keyboard, with the hint buttons glowing at the top.
        AboveKeyboard(null);
        Pulse(hintRow, 0.3f);
        arrow.gameObject.SetActive(false);
    }

    private void Text(string text, float size, FontStyles style = FontStyles.Normal)
    {
        var label = UIKit.Label(bubble, text, size, "accentText", style: style);
        label.richText = true;
    }

    /// <summary>A small tile in the theme's colour for one letter state, with what it means.</summary>
    private void Swatch(string role, string meaning)
    {
        var row = UIKit.HStack(bubble, 20, null, role, TextAnchor.MiddleLeft, expandWidth: false);
        row.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = false;
        // A light ring keeps the tile apart from a bubble of the same colour (green on green in Klasik).
        var ring = UIKit.Panel(row, "accentText", "Ring", Look.Flat, 0.26f);
        UIKit.Size(ring, height: 72, width: 72);
        var tile = UIKit.Rect(ring, "Tile");
        tile.gameObject.AddComponent<Image>();
        ThemedGraphic.Attach(tile.gameObject, role, Look.Tile, edge: 6);
        UIKit.Stretch(tile, 5, 5, 5, 5);
        var label = UIKit.Label(row, meaning, 32, "accentText", TextAlignmentOptions.Left, FontStyles.Bold);
        label.textWrappingMode = TextWrappingModes.NoWrap;
    }

    // ---- placement ----------------------------------------------------------------------------

    private void LateUpdate()
    {
        if (bubble == null || anchor == null)
            return;
        var (ok, world) = anchor();
        bubble.gameObject.SetActive(ok);
        if (!ok)
            return;

        Vector2 local = layer.InverseTransformPoint(world);
        float width = layer.rect.width - 2 * UIKit.Margin;
        bubble.sizeDelta = new Vector2(width, bubble.sizeDelta.y);
        bubble.pivot = new Vector2(0.5f, pointUp ? 1 : 0);
        bubble.anchoredPosition = new Vector2(0, local.y + (pointUp ? -Gap : Gap));

        // The arrow sits half outside the bubble's edge, under the target.
        float limit = width / 2 - 70;
        arrow.anchorMin = arrow.anchorMax = new Vector2(0.5f, pointUp ? 1 : 0);
        arrow.anchoredPosition = new Vector2(Mathf.Clamp(local.x, -limit, limit), 0);

        if (pulse != null && pulseTarget != null)
        {
            pulseTarget.GetWorldCorners(corners);
            Vector2 min = layer.InverseTransformPoint(corners[0]);
            Vector2 max = layer.InverseTransformPoint(corners[2]);
            pulse.anchorMin = pulse.anchorMax = new Vector2(0.5f, 0.5f);
            pulse.sizeDelta = max - min + new Vector2(14, 14);
            pulse.anchoredPosition = (min + max) / 2;
            var c = ThemeColors.Get("accent");
            c.a = 0.3f + 0.25f * Mathf.Sin(Time.unscaledTime * 5);
            pulse.GetComponent<Image>().color = c;
        }
    }
}
