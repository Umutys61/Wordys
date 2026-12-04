using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Wordys.Core;

/// <summary>
/// Every theme, drawn in its own colours with a mini board, and how to get it (spec §8.3).
/// Tapping a card previews the theme for 3 seconds without saving.
/// </summary>
public class ThemesScreen : ScreenBase
{
    public override AppScreen Id => AppScreen.Themes;

    private const float PreviewSeconds = 3f;

    private static readonly LetterState[] PreviewStates =
    {
        LetterState.Correct, LetterState.NotInWord, LetterState.WrongPlace, LetterState.Correct, LetterState.NotInWord
    };

    private RectTransform list;
    private Coroutine previewRoutine;
    private RectTransform previewBurst;

    private static SaveData Data => SaveStore.Instance.Data;
    private static ThemeCatalog Catalog => ThemeManager.Instance.Catalog;

    protected override void Build(RectTransform root)
    {
        var content = ContentArea(root);
        var header = UIKit.Rect(content, "Header");
        UIKit.Top(header, 110);
        UIKit.Stretch((RectTransform)UIKit.Label(header, L.Get("themes"), 64, "textPrimary", style: FontStyles.Bold).transform);

        var scroll = UIKit.ScrollList(content, out list, 30);
        UIKit.Stretch((RectTransform)scroll.transform, 0, 110, 0, 0);
    }

    public override void OnShow()
    {
        Services.Store.OnStateChanged += Rebuild;
        Rebuild();
    }

    public override void OnHide()
    {
        Services.Store.OnStateChanged -= Rebuild;
        StopPreview();
        ThemeManager.Instance.EndPreview();
    }

    private void OnDestroy()
    {
        if (Services.Store != null)
            Services.Store.OnStateChanged -= Rebuild;
    }

    private void Rebuild()
    {
        UIKit.Clear(list);
        foreach (var theme in Catalog.All)
            ThemeCard(theme);
    }

    private void ThemeCard(ThemeDefinition t)
    {
        Color C(string role) => t.Color(role).ToColor();

        var card = UIKit.Card(list, t.Id, spacing: 22, padding: 34);
        var cardImage = card.GetComponent<Image>();
        UIKit.Fixed(cardImage, C("surface"));
        cardImage.raycastTarget = true;
        var tap = card.gameObject.AddComponent<Button>();
        tap.transition = Selectable.Transition.None;
        tap.onClick.AddListener(() => StartPreview(t, card));

        var name = UIKit.Label(card, t.Name(GameSettings.Language), 48, style: FontStyles.Bold);
        UIKit.Fixed(name, C("textPrimary"));

        MiniBoard(card, t);

        var hint = UIKit.Label(card, L.Get("tap_to_preview"), 28);
        UIKit.Fixed(hint, C("textSecondary"));

        ActionButton(card, t);
        TrialButton(card, t);
    }

    public static void TrialButton(Transform card, ThemeDefinition t)
    {
        if (Catalog.CanTry(Data, t.Id) && !SaveStore.Instance.WritesBlocked)
        {
            bool inProgress = Data.Themes.Trials.TryGetValue(t.Id, out var trial) && !string.IsNullOrEmpty(trial?.Word);
            ThemedButton(card, t, L.Get(inProgress ? "theme_trial_resume" : "theme_trial_start"),
                () => AppUI.Instance.Game.StartThemeTrial(t.Id), enabled: false, icon: Icon.Play, tappable: true);
        }
    }

    /// <summary>Five tiles (KALEM / WORDS) in the theme's tile shape and colours.</summary>
    public static void MiniBoard(Transform parent, ThemeDefinition t)
    {
        string word = GameSettings.Language == GameLanguage.Turkish ? "KALEM" : "WORDS";
        var row = UIKit.HStack(parent, 14, null, "Board", TextAnchor.MiddleCenter, expandWidth: false);
        UIKit.Size(row, height: 120);

        for (int i = 0; i < word.Length; i++)
        {
            var tile = UIKit.Rect(row, word[i].ToString());
            var img = tile.gameObject.AddComponent<Image>();
            img.raycastTarget = false;
            ThemeColors.ApplyTileShape(img, t);
            var color = t.Color(StateRole(PreviewStates[i])).ToColor();
            img.color = color;
            UIKit.Size(img, height: 110, width: 110);

            if (t.Tile.Glow)
            {
                var outline = tile.gameObject.AddComponent<Outline>();
                outline.effectColor = color;
                outline.effectDistance = new Vector2(3, 3);
            }

            var letter = UIKit.Label(tile, word[i].ToString(), 60, style: FontStyles.Bold);
            Color ink = ThemeColors.ScoredInk(color, t);
            UIKit.Fixed(letter, ink);
            Image marker = null;
            LetterCell.ShowStateMarker(tile, ref marker, PreviewStates[i], ink);
            UIKit.Stretch((RectTransform)letter.transform);
        }
    }

    private static string StateRole(LetterState s) =>
        s == LetterState.Correct ? "tileCorrect" : s == LetterState.WrongPlace ? "tileWrongPlace" : "tileAbsent";

    private void ActionButton(Transform parent, ThemeDefinition t)
    {
        bool owned = Catalog.IsOwned(Data, t.Id);
        bool selected = Catalog.Selected(Data).Id == t.Id;
        bool sellsForCoins = t.UnlockType == "coins" || (t.UnlockType == "premium" && t.CoinPrice > 0);

        string text;
        System.Action action = null;
        bool enabled = true;
        Icon? icon = null;

        if (selected)
        {
            text = L.Get("selected");
            enabled = false;
            icon = Icon.Check;
        }
        else if (owned)
        {
            text = L.Get("select");
            action = () => Select(t.Id);
        }
        else if (t.UnlockType == "chapter")
        {
            text = L.Get("unlock_chapter", t.UnlockChapter);
            enabled = false;
            icon = Icon.Lock;
        }
        else if (sellsForCoins)
        {
            text = t.CoinPrice.ToString();
            action = () => Buy(t.Id);
            icon = Icon.Coin;
        }
        else
        {
            text = L.Get("premium");
            enabled = false;
            icon = Icon.Lock;
        }

        // Premium themes can also be bought with real money at the store's localised price.
        bool storeOption = !owned && t.UnlockType == "premium" && !string.IsNullOrEmpty(t.ProductId);
        if (storeOption && !sellsForCoins)
        {
            StoreButton(parent, t);
            return;
        }

        ThemedButton(parent, t, text, action, enabled, icon);
        if (storeOption)
            StoreButton(parent, t);
    }

    /// <summary>enabled picks the colours; tappable (default: same as enabled) lets a grey button still answer.</summary>
    private static void ThemedButton(Transform parent, ThemeDefinition t, string text, System.Action action, bool enabled,
        Icon? icon = null, bool? tappable = null)
    {
        string faceRole = enabled ? "accent" : "surfaceAlt";
        var button = UIKit.Button(parent, text, action, faceRole, enabled ? "accentText" : "textPrimary",
            icon: icon, iconRole: icon == Icon.Coin ? "coin" : null);
        button.interactable = tappable ?? enabled;
        // Locked / selected buttons stay readable in the theme's own colours (no grey-on-grey).
        var colors = button.colors;
        colors.disabledColor = Color.white;
        button.colors = colors;
        button.GetComponent<ButtonSkin>().PreviewTheme = t;
        button.GetComponent<ThemedGraphic>().FixedColor = t.Color(faceRole).ToColor();
    }

    private void StoreButton(Transform parent, ThemeDefinition t)
    {
        string price = PriceText.Display(Services.Store.PriceOf(t.ProductId));
        bool awaiting = Services.Store.IsAwaitingApproval(t.ProductId);
        ThemedButton(parent, t, awaiting ? L.Get("purchase_pending_short") : price ?? L.NoPriceLabel,
            () => BuyFromStore(t), price != null && !awaiting, tappable: !awaiting);
    }

    private void BuyFromStore(ThemeDefinition t)
    {
        if (Services.Store.PriceOf(t.ProductId) == null)
        {
            Effects.Toast(L.StoreUnavailableMessage);
            return;
        }
        Services.Store.Buy(t.ProductId, result =>
        {
            Effects.Toast(L.PurchaseMessage(result));
            if (this == null || !isActiveAndEnabled)
                return;
            if (result == PurchaseResult.Completed && Catalog.IsOwned(Data, t.Id))
                Select(t.Id);
            else
                Rebuild();
        });
    }

    private void Select(string id)
    {
        StopPreview();
        ThemeManager.Instance.Apply(id);
        Rebuild();
    }

    private void Buy(string id)
    {
        if (!Catalog.BuyWithCoins(Data, id))
        {
            NoCoinsPopup.ForPurchase(Catalog.Get(id).CoinPrice);
            return;
        }
        SaveStore.Instance.MarkDirty();
        SfxPlayer.Instance?.Play(Sfx.Coin);
        Effects.Toast(L.Get("theme_bought"));
        Select(id);
    }

    private void StartPreview(ThemeDefinition theme, RectTransform card)
    {
        StopPreview();
        previewBurst = Effects.WinBurst(card, theme);
        if (Catalog.Selected(Data).Id == theme.Id)
        {
            ThemeManager.Instance.EndPreview();
            return;
        }
        ThemeManager.Instance.Preview(theme.Id);
        Effects.Toast(L.Get("preview"));
        previewRoutine = StartCoroutine(EndPreviewLater());
    }

    private IEnumerator EndPreviewLater()
    {
        yield return new WaitForSecondsRealtime(PreviewSeconds);
        previewRoutine = null;
        ThemeManager.Instance.EndPreview();
    }

    private void StopPreview()
    {
        if (previewBurst != null)
            Destroy(previewBurst.gameObject);
        if (previewRoutine != null)
        {
            StopCoroutine(previewRoutine);
            previewRoutine = null;
        }
    }
}
