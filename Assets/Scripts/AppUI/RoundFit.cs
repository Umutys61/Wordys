using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Keeps a sliced rounded sprite's corners round on small rects. When the sprite's borders do not
/// fit, Unity shrinks them per axis on its own, which turns a pill into a pointed lens (thin
/// progress bars, chips). This scales the borders evenly instead, via pixelsPerUnitMultiplier.
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(Image))]
public class RoundFit : MonoBehaviour
{
    /// <summary>Fully round ends (pills, circles): the corner radius is always half the short side.</summary>
    public bool Pill;

    private Image image;

    private void OnEnable() => Fit();
    private void OnRectTransformDimensionsChange() => Fit();

    public void Fit()
    {
        if (image == null)
            image = GetComponent<Image>();
        if (image == null || image.sprite == null || image.type != Image.Type.Sliced)
            return;

        var rect = ((RectTransform)transform).rect;
        var border = image.sprite.border; // left, bottom, right, top (sprite pixels)
        float needW = rect.width > 0 ? (border.x + border.z) / rect.width : 1;
        float needH = rect.height > 0 ? (border.y + border.w) / rect.height : 1;
        // Canvas and sprites both use 100 pixels per unit, so the multiplier maps sprite pixels to UI units.
        float m = Mathf.Max(1f, needW, needH);
        float shortSide = Mathf.Min(rect.width, rect.height);
        if (Pill && shortSide > 0 && border.x > 0)
            m = Mathf.Max(border.x / (shortSide / 2), needW, needH); // still never overflowing
        if (!Mathf.Approximately(image.pixelsPerUnitMultiplier, m))
            image.pixelsPerUnitMultiplier = m;
    }
}
