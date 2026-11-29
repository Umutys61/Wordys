using UnityEngine;

/// <summary>
/// Sizes a progress bar's fill inside its sunken track (bar style "A · Kanal"): the fill keeps a
/// small gap to the track's rim and is never narrower than it is tall, so even 1/25 reads as a
/// neat round pill instead of a squashed blob. Lives on the track; set Value (0..1).
/// </summary>
[ExecuteAlways]
public class BarFill : MonoBehaviour
{
    public RectTransform Fill;
    public float Padding = 4;

    private float value;

    public float Value
    {
        get => value;
        set
        {
            this.value = Mathf.Clamp01(value);
            Layout();
        }
    }

    private void OnRectTransformDimensionsChange() => Layout();
    private void OnEnable() => Layout();

    private void Layout()
    {
        if (Fill == null)
            return;
        var track = ((RectTransform)transform).rect;
        float innerW = Mathf.Max(0, track.width - Padding * 2);
        float innerH = Mathf.Max(0, track.height - Padding * 2);

        bool show = value > 0.0001f && innerW > 0;
        if (Fill.gameObject.activeSelf != show)
            Fill.gameObject.SetActive(show);
        if (!show)
            return;

        float width = Mathf.Min(innerW, Mathf.Max(innerH, value * innerW));
        Fill.anchorMin = new Vector2(0, 0);
        Fill.anchorMax = new Vector2(0, 1);
        Fill.pivot = new Vector2(0, 0.5f);
        Fill.offsetMin = new Vector2(Padding, Padding);
        Fill.offsetMax = new Vector2(Padding + width, -Padding);
    }
}
