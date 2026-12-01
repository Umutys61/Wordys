using TMPro;
using UnityEngine;
using Wordys.Core;

/// <summary>
/// "New: 5-letter words!" shown once when the journey reaches a level where a longer word length opens
/// (LengthUnlocks). A row of empty tiles of the new length pops in, then a small coin gift is collected.
/// </summary>
public class LengthUnlockPopup : Popup
{
    private int length;
    private bool collected;
    private RectTransform giftRow;

    public static readonly Color PopupColor = new Color32(0x2F, 0x6F, 0xD8, 255);

    public void Setup(int newLength) => length = newLength;

    public override Color? Accent => PopupColor;
    public override Icon? Badge => Icon.Star;

    public override void Build(RectTransform card)
    {
        UIKit.Label(card, L.Get("length_new_title", length), UIKit.TitleSize, "textPrimary", style: FontStyles.Bold);

        // Empty tiles of the new length, popping in one after another.
        var row = UIKit.HStack(card, 10, null, "Tiles", TextAnchor.MiddleCenter, expandWidth: false);
        float size = Mathf.Min(100f, 700f / length);
        UIKit.Size(row, height: size + 10);
        for (int i = 0; i < length; i++)
        {
            var tile = UIKit.Panel(row, i == 0 ? "tileCorrect" : "surfaceAlt", "Tile", Look.Tile, edge: 8);
            UIKit.Size(tile, height: size, width: size);
            var number = UIKit.Label(tile, (i + 1).ToString(), size * 0.42f, i == 0 ? "tileText" : "textSecondary", style: FontStyles.Bold);
            UIKit.Stretch((RectTransform)number.transform);
            tile.localScale = Vector3.zero;
            Tween.Scale(tile, Vector3.one, 0.25f, Ease.OutBack, 0.15f + i * 0.08f);
        }

        UIKit.Label(card, L.Get(length == 5 ? "length_new_body_5" : "length_new_body_mixed", length), UIKit.BodySize, "textSecondary");

        giftRow = UIKit.HStack(card, 12, null, "Gift", TextAnchor.MiddleCenter, expandWidth: false);
        UIKit.Size(giftRow, height: 64);
        UIKit.Coin(giftRow, 56);
        var gift = UIKit.Label(giftRow, L.Get("plus_coins", LengthUnlocks.Reward(length)), 44, "coin", style: FontStyles.Bold);
        gift.textWrappingMode = TextWrappingModes.NoWrap;

        UIKit.Button(card, L.Get("length_new_ok"), Collect, size: BtnSize.Large, icon: Icon.Coin, iconRole: "coin");
    }

    // The gift is never lost: closing with the back key collects it too.
    public override void OnBack() => Collect();

    private void Collect()
    {
        if (collected)
            return;
        collected = true;
        var data = SaveStore.Instance.Data;
        int coins = LengthUnlocks.Celebrate(data, data.Journey(GameSettings.Language), length);
        SaveStore.Instance.MarkDirty(saveDelay: 1f);
        if (coins > 0)
        {
            SfxPlayer.Instance?.Play(Sfx.Chest);
            if (giftRow != null && AppUI.Instance.CoinTarget != null)
                Effects.CoinFly(giftRow, AppUI.Instance.CoinTarget, 6);
        }
        Close();
    }
}
