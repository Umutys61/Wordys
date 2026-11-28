using UnityEngine;

public enum AppScreen
{
    Home,
    Shop,
    Themes,
    Stats,
    Settings,
    Game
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

    public virtual void OnShow()
    {
    }

    public virtual void OnHide()
    {
    }
}
