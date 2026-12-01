using UnityEngine;

public enum AppScreen
{
    Home,
    Shop,
    Themes,
    Stats,
    Settings,
    Achievements,
    Game,
    WordChain
}

/// <summary>One full screen of the new UI. Built once from code (and again after a language change).</summary>
public abstract class ScreenBase : MonoBehaviour
{
    public abstract AppScreen Id { get; }

    /// <summary>Whether the bottom navigation bar is visible on this screen.</summary>
    public virtual bool ShowsNav => true;

    public RectTransform Root { get; private set; }

    public void Init(RectTransform root)
    {
        Root = root;
        Build(root);
    }

    protected abstract void Build(RectTransform root);

    /// <summary>The part of the screen between the top bar and the bottom navigation.</summary>
    protected RectTransform ContentArea(RectTransform root)
    {
        var content = UIKit.Rect(root, "Content");
        UIKit.Stretch(content, 0, TopBar.Height, 0, ShowsNav ? BottomNav.Height : 0);
        return content;
    }

    /// <summary>Big screen title.</summary>
    protected static void Title(Transform parent, string text) =>
        UIKit.Label(parent, text, 64, "textPrimary", style: TMPro.FontStyles.Bold);

    public virtual void OnShow()
    {
    }

    public virtual void OnHide()
    {
    }
}
