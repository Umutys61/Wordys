using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The big call-to-action button (PLAY) breathes slowly and a soft light sweeps across it every few
/// seconds. The sweep is clipped to the button's own rounded shape with a stencil Mask.
/// </summary>
public class HeroShine : MonoBehaviour
{
    private const float Period = 3.4f;
    private const float SweepTime = 0.75f;

    private RectTransform self, shine;
    private float phase;

    public static void Add(RectTransform button)
    {
        if (button.GetComponent<HeroShine>() != null)
            return;

        // The button's Image becomes the mask; it still draws (showMaskGraphic).
        var mask = button.gameObject.AddComponent<Mask>();
        mask.showMaskGraphic = true;

        var shine = UIKit.Rect(button, "Shine");
        shine.SetSiblingIndex(0); // behind the label and icon
        shine.anchorMin = new Vector2(0, 0.5f);
        shine.anchorMax = new Vector2(0, 0.5f);
        shine.sizeDelta = new Vector2(110, 420);
        shine.localEulerAngles = new Vector3(0, 0, -22f);
        var img = shine.gameObject.AddComponent<Image>();
        img.sprite = SpriteFactory.SoftDot();
        img.color = new Color(1, 1, 1, 0.45f);
        img.raycastTarget = false;

        var hero = button.gameObject.AddComponent<HeroShine>();
        hero.self = button;
        hero.shine = shine;
        hero.phase = Random.value * Period;
    }

    private void Update()
    {
        if (shine == null)
            return;

        float t = (Time.unscaledTime + phase) % Period;
        float width = self.rect.width;
        float k = Mathf.Clamp01(t / SweepTime);
        shine.anchoredPosition = new Vector2(Mathf.Lerp(-140f, width + 140f, k), 0);
        shine.gameObject.SetActive(t < SweepTime);

        // Gentle breathing so the main button always feels alive.
        float s = 1f + 0.018f * Mathf.Sin(Time.unscaledTime * 2.6f);
        self.localScale = new Vector3(s, s, 1);
    }

    private void OnDisable()
    {
        if (self != null)
            self.localScale = Vector3.one;
    }
}
