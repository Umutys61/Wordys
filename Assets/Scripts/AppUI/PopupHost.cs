using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>A window shown over the screens: dark backdrop plus a centred card.</summary>
public abstract class Popup : MonoBehaviour
{
    public PopupHost Host { get; set; }

    /// <summary>Fill the card (a vertical layout that grows with its content).</summary>
    public abstract void Build(RectTransform card);

    /// <summary>
    /// Optional look: a colour that washes the card and a round icon badge sitting on its top edge
    /// (win = trophy on green, daily reward = gift on gold...). Read after Setup, so it may depend on it.
    /// </summary>
    public virtual Color? Accent => null;
    public virtual Icon? Badge => null;

    /// <summary>Android back / Escape. Default: close.</summary>
    public virtual void OnBack() => Close();

    public void Close()
    {
        if (Host != null)
            Host.Close(this);
    }
}

/// <summary>Stack of open popups; the top one gets the back key.</summary>
public class PopupHost : MonoBehaviour
{
    private readonly List<Popup> stack = new List<Popup>();

    public bool IsOpen => stack.Count > 0;

    public event Action OnClosed;
    public event Action OnOpened;

    public T Show<T>(Action<T> setup = null) where T : Popup
    {
        var overlay = UIKit.Rect(transform, typeof(T).Name);
        UIKit.Stretch(overlay);
        var dim = overlay.gameObject.AddComponent<Image>();
        dim.color = new Color(0, 0, 0, 0.72f); // also blocks clicks to what is behind
        var group = overlay.gameObject.AddComponent<CanvasGroup>();

        var card = UIKit.Card(overlay, "Card", "surface", spacing: 24, padding: 48);
        card.anchorMin = card.anchorMax = new Vector2(0.5f, 0.5f);
        card.pivot = new Vector2(0.5f, 0.5f);
        card.sizeDelta = new Vector2(940, 0);
        card.anchoredPosition = Vector2.zero;
        card.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        UIKit.Shadow(card, offsetY: -18, alpha: 0.55f);

        var popup = overlay.gameObject.AddComponent<T>();
        popup.Host = this;
        setup?.Invoke(popup);
        popup.Build(card);
        Decorate(card, popup.Accent, popup.Badge);
        stack.Add(popup);
        OnOpened?.Invoke();

        group.alpha = 0;
        Tween.Fade(group, 1, 0.15f);
        card.localScale = Vector3.one * 0.85f;
        Tween.Scale(card, Vector3.one, 0.22f, Ease.OutBack);
        return popup;
    }

    private const float BadgeSize = 150;

    private static void Decorate(RectTransform card, Color? accent, Icon? icon)
    {
        // Card "A · Düz": the window stays plain; its colour is the badge on the top edge.
        if (!accent.HasValue || !icon.HasValue)
            return;

        // Room for the lower half of the badge above the title.
        var v = card.GetComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(v.padding.left, v.padding.right, v.padding.top + (int)(BadgeSize / 2), v.padding.bottom);

        // A ring in the card colour cuts the badge out of the card edge.
        var ring = UIKit.Panel(card, "surface", "BadgeRing", Look.Flat, 0.5f);
        Float(ring, BadgeSize + 28);
        var badge = UIKit.Panel(card, "accent", "Badge", Look.Flat, 0.5f);
        Float(badge, BadgeSize);
        badge.GetComponent<ThemedGraphic>().FixedColor = accent.Value;
        // Light rim on the top half gives the disc some depth.
        var shine = UIKit.Panel(badge, "accent", "Shine", Look.Flat, 0.5f);
        shine.GetComponent<ThemedGraphic>().FixedColor = new Color(1, 1, 1, 0.18f);
        shine.anchorMin = new Vector2(0.14f, 0.52f);
        shine.anchorMax = new Vector2(0.86f, 0.92f);
        shine.offsetMin = shine.offsetMax = Vector2.zero;
        var img = UIKit.IconImage(badge, icon.Value, "accentText", BadgeSize * 0.5f);
        img.GetComponent<ThemedGraphic>().FixedColor = Color.white;
        var irt = img.rectTransform;
        irt.anchorMin = irt.anchorMax = new Vector2(0.5f, 0.5f);
        irt.sizeDelta = new Vector2(BadgeSize * 0.5f, BadgeSize * 0.5f);
        irt.anchoredPosition = Vector2.zero;
    }

    /// <summary>Takes a child out of the card's layout and centres it on the card's top edge.</summary>
    private static void Float(RectTransform rt, float size)
    {
        var le = rt.GetComponent<LayoutElement>() ?? rt.gameObject.AddComponent<LayoutElement>();
        le.ignoreLayout = true;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(size, size);
        rt.anchoredPosition = new Vector2(0, 8);
    }

    public void Close(Popup popup)
    {
        if (popup == null || !stack.Remove(popup))
            return;
        Destroy(popup.gameObject);
        OnClosed?.Invoke();
    }

    public void CloseTop()
    {
        if (stack.Count > 0)
            stack[stack.Count - 1].OnBack();
    }

    public void CloseAll()
    {
        foreach (var p in stack.ToArray())
            if (p != null)
                Destroy(p.gameObject);
        stack.Clear();
    }

    public bool Has<T>() where T : Popup
    {
        foreach (var p in stack)
            if (p is T)
                return true;
        return false;
    }
}
