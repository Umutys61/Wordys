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
        stack.Add(popup);
        OnOpened?.Invoke();

        group.alpha = 0;
        Tween.Fade(group, 1, 0.15f);
        card.localScale = Vector3.one * 0.85f;
        Tween.Scale(card, Vector3.one, 0.22f, Ease.OutBack);
        return popup;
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
