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

    public override void OnShow() => Rebuild();

    public override void OnHide()
    {
        StopPreview();
        ThemeManager.Instance.EndPreview();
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
        tap.onClick.AddListener(() => StartPreview(t.Id));

        var name = UIKit.Label(card, t.Name(GameSettings.Language), 48, style: FontStyles.Bold);
        UIKit.Fixed(name, C("textPrimary"));

        MiniBoard(card, t);

        var hint = UIKit.Label(card, L.Get("tap_to_preview"), 28);
        UIKit.Fixed(hint, C("textSecondary"));

        ActionButton(card, t);
    }

    /// <summary>Five tiles (KALEM / WORDS) in the theme's tile shape and colours.</summary>
    private static void MiniBoard(Transform parent, ThemeDefinition t)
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
            UIKit.Fixed(letter, t.Color("tileText").ToColor());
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

        if (selected)
        {
            text = L.Get("selected");
            enabled = false;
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
        }
        else if (sellsForCoins)
        {
            text = t.CoinPrice.ToString();
            action = () => Buy(t.Id);
        }
        else
        {
            text = L.Get("premium");
            enabled = false;
        }

        // Premium themes can also be bought with real money at the store's localised price.
        bool storeOption = !owned && t.UnlockType == "premium" && !string.IsNullOrEmpty(t.ProductId);
        if (storeOption && !sellsForCoins)
        {
            StoreButton(parent, t);
            return;
        }

        ThemedButton(parent, t, text, action, enabled, sellsForCoins && !owned && !selected);
        if (storeOption)
            StoreButton(parent, t);
    }

    private static void ThemedButton(Transform parent, ThemeDefinition t, string text, System.Action action, bool enabled,
        bool coinPrice = false)
    {
        var button = UIKit.Button(parent, text, action, icon: coinPrice ? Icon.Coin : (Icon?)null, iconRole: "coin");
        button.interactable = enabled;
        UIKit.Fixed(button.GetComponent<Image>(), t.Color(enabled ? "accent" : "surfaceAlt").ToColor());
        UIKit.Fixed(UIKit.ButtonLabel(button), t.Color(enabled ? "accentText" : "textSecondary").ToColor());
    }

    private void StoreButton(Transform parent, ThemeDefinition t)
    {
        string price = PriceText.Display(Services.Store.PriceOf(t.ProductId));
        ThemedButton(parent, t, price ?? L.Get("store_unavailable"), () => BuyFromStore(t), price != null);
    }

    private void BuyFromStore(ThemeDefinition t)
    {
        Services.Store.Buy(t.ProductId, ok =>
        {
            Effects.Toast(L.Get(ok ? "purchase_done" : "purchase_failed"));
            if (this == null)
                return;
            if (ok && Catalog.IsOwned(Data, t.Id))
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
            Effects.Toast(L.Get("not_enough_coins"));
            return;
        }
        SaveStore.Instance.MarkDirty();
        SfxPlayer.Instance?.Play(Sfx.Coin);
        Effects.Toast(L.Get("theme_bought"));
        Select(id);
    }

    private void StartPreview(string id)
    {
        StopPreview();
        if (Catalog.Selected(Data).Id == id)
        {
            ThemeManager.Instance.EndPreview();
            return;
        }
        ThemeManager.Instance.Preview(id);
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
        if (previewRoutine != null)
        {
            StopCoroutine(previewRoutine);
            previewRoutine = null;
        }
    }
}
