using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Wordys.Core;

/// <summary>
/// The new UI, built entirely from code when the scene loads (plan 2).
/// Layers, back to front: theme background canvas (-100) → old scene Canvas with the
/// grid and keyboard (0) → this canvas (10): screens, bars, popups, effects, toasts.
/// The old menu/stats/coin/banner objects of the scene are hidden, not deleted.
/// </summary>
public class AppUI : MonoBehaviour
{
    public static AppUI Instance { get; private set; }

    public AppScreen Current { get; private set; } = AppScreen.Home;
    public PopupHost Popups { get; private set; }
    public TopBar TopBar { get; private set; }
    public BottomNav Nav { get; private set; }
    /// <summary>Full-screen layer above popups for particles and flying coins.</summary>
    public RectTransform EffectsLayer { get; private set; }
    public Canvas Canvas { get; private set; }
    public RectTransform SafeRoot { get; private set; }

    public GameManager Game { get; private set; }
    public MainMenuController Menu { get; private set; }
    public GameObject GamePanel { get; private set; }

    /// <summary>Raised after the UI was rebuilt (language change).</summary>
    public event Action OnRebuilt;

    private readonly Dictionary<AppScreen, ScreenBase> screens = new Dictionary<AppScreen, ScreenBase>();
    private RectTransform uiRoot;
    private RectTransform toastLayer;
    private AppScreen previous = AppScreen.Home;
    private Rect lastSafeArea;
    private Vector2Int lastScreenSize;
    private bool homeShownOnce;

    /// <summary>True the first time the home screen appears in this session (auto daily reward).</summary>
    public bool FirstHomeShow { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (Instance != null || FindFirstObjectByType<GameManager>() == null)
            return;
        new GameObject("AppUI").AddComponent<AppUI>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        Game = FindFirstObjectByType<GameManager>();
        Menu = FindFirstObjectByType<MainMenuController>();
        GamePanel = Menu != null ? Menu.GamePanel : null;

        if (SfxPlayer.Instance == null)
            gameObject.AddComponent<SfxPlayer>();
        if (MusicPlayer.Instance == null)
            gameObject.AddComponent<MusicPlayer>();
        ThemeManager.Instance.Refresh();
        SfxPlayer.Instance.SetPreset(ThemeManager.Instance.Current.SoundPreset);
        MusicPlayer.Instance.SetPreset(ThemeManager.Instance.Current.SoundPreset);
        ThemeManager.Instance.OnThemeChanged += HandleThemeChanged;

        EnsureEventSystem();
        BuildBackground();
        BuildCanvas();
        GameFonts.ApplyAll();
        HideLegacy();
        BuildUI();

        GameSettings.OnLanguageChanged += HandleLanguageChanged;
        GameSettings.ApplyFrameRate();
        Services.Init();

        LaunchScreen.Show(transform);

        // The starter pack's hours count from the first launch of this version on.
        var data = SaveStore.Instance.Data;
        if (data.FirstLaunchUnixSeconds <= 0)
        {
            Wordys.Core.StarterOffer.EnsureFirstLaunch(data, Services.Now);
            SaveStore.Instance.MarkDirty();
        }
    }

    private void OnDestroy()
    {
        GameSettings.OnLanguageChanged -= HandleLanguageChanged;
        if (ThemeManager.Exists)
            ThemeManager.Instance.OnThemeChanged -= HandleThemeChanged;
        if (Instance == this)
            Instance = null;
    }

    private void HandleThemeChanged(ThemeDefinition theme) => SfxPlayer.Instance?.SetPreset(theme.SoundPreset);

    #region Building

    private static void EnsureEventSystem()
    {
        if (FindFirstObjectByType<EventSystem>() != null)
            return;
        var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        DontDestroyOnLoad(es);
    }

    private static Canvas NewCanvas(string name, int order, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = 5;
        go.transform.SetParent(parent, false);
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = 0.5f;
        return canvas;
    }

    private void BuildBackground()
    {
        var canvas = NewCanvas("AppBackground", -100, transform);
        var bg = UIKit.Rect(canvas.transform, "Background");
        UIKit.Stretch(bg);
        bg.gameObject.AddComponent<Image>().raycastTarget = false;
        bg.gameObject.AddComponent<ThemeBackground>();
        ThemeBackdrop.Create(canvas.transform);
        DecorLayer.Create(canvas.transform);
    }

    private void BuildCanvas()
    {
        Canvas = NewCanvas("AppCanvas", 10, transform);
        Canvas.gameObject.AddComponent<GraphicRaycaster>();

        SafeRoot = UIKit.Rect(Canvas.transform, "SafeArea");
        ApplySafeArea();
    }

    // Listed by hand (not found by reflection) so Android's code stripping keeps them.
    private static readonly Type[] ScreenTypes =
    {
        typeof(HomeScreen), typeof(ShopScreen), typeof(ThemesScreen), typeof(StatsScreen),
        typeof(SettingsScreen), typeof(AchievementsScreen), typeof(GameHud), typeof(WordChainScreen)
    };

    /// <summary>Screens, bars and layers. Called again after a language change.</summary>
    private void BuildUI()
    {
        uiRoot = UIKit.Rect(SafeRoot, "UI");
        UIKit.Stretch(uiRoot);

        var screenLayer = UIKit.Rect(uiRoot, "Screens");
        UIKit.Stretch(screenLayer);

        screens.Clear();
        foreach (var type in ScreenTypes)
        {
            var root = UIKit.Rect(screenLayer, type.Name);
            UIKit.Stretch(root);
            var screen = (ScreenBase)root.gameObject.AddComponent(type);
            screen.Init(root);
            screens[screen.Id] = screen;
            root.gameObject.SetActive(false);
        }

        TopBar = TopBar.Create(uiRoot);
        Nav = BottomNav.Create(uiRoot);

        var popupLayer = UIKit.Rect(uiRoot, "Popups");
        UIKit.Stretch(popupLayer);
        Popups = popupLayer.gameObject.AddComponent<PopupHost>();

        // Effects and toasts sit above everything, popups included.
        EffectsLayer = UIKit.Rect(uiRoot, "Effects");
        UIKit.Stretch(EffectsLayer);
        toastLayer = UIKit.Rect(uiRoot, "Toasts");
        UIKit.Stretch(toastLayer);
    }

    private void HandleLanguageChanged(GameLanguage _)
    {
        var current = Current;
        Popups.CloseAll();
        Destroy(uiRoot.gameObject);
        BuildUI();
        if (current == AppScreen.Game)
            ShowGame();
        else
            Show(current);
        OnRebuilt?.Invoke();
    }

    /// <summary>Hides the old scene UI that the new screens replace.</summary>
    private void HideLegacy()
    {
        if (GamePanel == null)
            return;

        var canvas = GamePanel.transform.parent;
        foreach (var name in new[] { "MainMenuPanel", "StatsPanel", "CoinText", "AdBanner" })
        {
            var t = canvas.Find(name);
            if (t != null)
                t.gameObject.SetActive(false);
        }

        // The game screen has no banner: let the grid and keyboard use the full height.
        var panel = (RectTransform)GamePanel.transform;
        panel.offsetMin = new Vector2(panel.offsetMin.x, 0);
        panel.offsetMax = new Vector2(panel.offsetMax.x, 0);
    }

    #endregion

    #region Navigation

    /// <summary>Coin counter on screen right now (game HUD in a round, top bar elsewhere).</summary>
    public RectTransform CoinTarget =>
        Current == AppScreen.Game && Get(AppScreen.Game) is GameHud hud ? hud.CoinIcon : TopBar.CoinIcon;

    public ScreenBase Get(AppScreen id) => screens.TryGetValue(id, out var s) ? s : null;

    public void Show(AppScreen id)
    {
        if (id == AppScreen.Game)
        {
            ShowGame();
            return;
        }

        if (GamePanel != null)
            GamePanel.SetActive(false);

        if (id != Current && Current != AppScreen.Settings)
            previous = Current == AppScreen.Game ? AppScreen.Home : Current;

        if (id == AppScreen.Home && !homeShownOnce)
        {
            homeShownOnce = true;
            FirstHomeShow = true;
        }
        SwitchTo(id);
        FirstHomeShow = false;
    }

    /// <summary>Game screen: the scene's grid and keyboard plus the game HUD.</summary>
    public void ShowGame()
    {
        if (GamePanel != null)
            GamePanel.SetActive(true);
        SwitchTo(AppScreen.Game);
    }

    public void ShowHome()
    {
        Popups.CloseAll();
        Show(AppScreen.Home);
    }

    private void SwitchTo(AppScreen id)
    {
        bool changed = Current != id;
        if (changed)
            DismissToastAction();
        var old = Get(Current);
        if (old != null && old.gameObject.activeSelf)
        {
            old.OnHide();
            old.gameObject.SetActive(false);
        }

        if (Current == AppScreen.Game && id != AppScreen.Game && Game.Mode == PlayMode.ThemeTrial)
            ThemeManager.Instance.EndPreview();

        Current = id;
        var screen = Get(id);
        bool inGame = id == AppScreen.Game;
        TopBar.gameObject.SetActive(!inGame);
        TopBar.ShowSettings(id != AppScreen.WordChain);
        Nav.gameObject.SetActive(!inGame && (screen == null || screen.ShowsNav));
        Nav.Select(id);

        if (screen != null)
        {
            screen.gameObject.SetActive(true);
            screen.OnShow();
            // The game screen's grid lives on the scene's own canvas and would not move with the HUD.
            if (changed && !inGame)
                PlayEnter(screen);
        }
    }

    private const float EnterTime = 0.2f, EnterRise = 36f;
    private int enterToken;

    /// <summary>Screen change: the new screen fades in while rising a little. A newer change stops it.</summary>
    private void PlayEnter(ScreenBase screen)
    {
        var rt = (RectTransform)screen.transform;
        var group = screen.GetComponent<CanvasGroup>() ?? screen.gameObject.AddComponent<CanvasGroup>();
        int token = ++enterToken;
        Tween.Run(EnterTime, Ease.OutQuad, () => k =>
        {
            group.alpha = k;
            rt.anchoredPosition = new Vector2(0, -EnterRise * (1f - k));
        }, () => screen != null && token == enterToken);
    }

    /// <summary>Android back (Escape): popup → sub screen → game → home; nothing on home.</summary>
    public void Back()
    {
        if (LaunchScreen.IsShowing)
            return;

        if (Popups.IsOpen)
        {
            Popups.CloseTop();
            return;
        }

        switch (Current)
        {
            case AppScreen.Home:
                return;
            case AppScreen.Game:
                Game.ReturnToMenu();
                return;
            case AppScreen.WordChain:
                ((WordChainScreen)Get(Current)).Back();
                return;
            case AppScreen.Settings:
                Show(previous);
                return;
            default:
                Show(AppScreen.Home);
                return;
        }
    }

    private void Update()
    {
        var kb = Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame)
            Back();

        if (Screen.safeArea != lastSafeArea)
            ApplySafeArea();
        if (Screen.width != lastScreenSize.x || Screen.height != lastScreenSize.y)
            ApplyScaleMode();
    }

    #endregion

    #region Safe area

    /// <summary>
    /// The layout is designed for 1080 units of width. On screens taller than 16:9 (most phones)
    /// match the width so nothing overflows sideways; on wider ones (tablets) match the height.
    /// Applied to every canvas, the scene's old one (grid + keyboard) included.
    /// </summary>
    private void ApplyScaleMode()
    {
        lastScreenSize = new Vector2Int(Screen.width, Screen.height);
        if (Screen.width <= 0)
            return;
        float match = Screen.height / (float)Screen.width >= 1920f / 1080f ? 0f : 1f;
        foreach (var scaler in FindObjectsByType<CanvasScaler>(FindObjectsSortMode.None))
            if (scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize)
                scaler.matchWidthOrHeight = match;
    }

    private void ApplySafeArea()
    {
        lastSafeArea = Screen.safeArea;
        if (SafeRoot == null || Screen.width <= 0 || Screen.height <= 0)
            return;
        var size = new Vector2(Screen.width, Screen.height);
        SafeRoot.anchorMin = lastSafeArea.position / size;
        SafeRoot.anchorMax = (lastSafeArea.position + lastSafeArea.size) / size;
        SafeRoot.offsetMin = SafeRoot.offsetMax = Vector2.zero;
    }

    /// <summary>Height hidden by a notch at the top, in canvas units.</summary>
    public float TopInset
    {
        get
        {
            float scale = Canvas != null && Canvas.scaleFactor > 0 ? Canvas.scaleFactor : 1f;
            return (Screen.height - Screen.safeArea.yMax) / scale;
        }
    }

    #endregion

    #region Toast

    private GameObject actionableToast;

    public void DismissToastAction()
    {
        if (actionableToast != null)
        {
            actionableToast.SetActive(false);
            Destroy(actionableToast);
        }
        actionableToast = null;
    }

    /// <summary>Short message near the top, with extra time when it offers an action.</summary>
    public void Toast(string text, string actionLabel = null, Action action = null)
    {
        if (toastLayer == null || string.IsNullOrEmpty(text))
            return;

        DismissToastAction();
        UIKit.Clear(toastLayer); // one at a time
        bool hasAction = action != null;
        var pill = UIKit.HStack(toastLayer, hasAction ? 18 : 0, new RectOffset(44, 44, 22, 22), "Toast");
        pill.gameObject.AddComponent<Image>().raycastTarget = false;
        ThemedGraphic.Attach(pill.gameObject, "surfaceAlt", Look.Flat, 0.5f, 0);
        pill.anchorMin = pill.anchorMax = new Vector2(0.5f, 1);
        pill.pivot = new Vector2(0.5f, 1);
        pill.anchoredPosition = new Vector2(0, -320);
        var fitter = pill.gameObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var label = UIKit.Label(pill, text, hasAction ? 32 : 40, "textPrimary", style: FontStyles.Bold);
        label.textWrappingMode = TextWrappingModes.NoWrap;

        var group = pill.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = hasAction;
        if (hasAction)
        {
            actionableToast = pill.gameObject;
            var button = UIKit.Button(pill, actionLabel, () =>
            {
                DismissToastAction();
                action();
            }, size: BtnSize.Small);
            // A button has no width of its own (it fills a column elsewhere): in this hugging row
            // it would shrink to a circle, so give it its label's width plus the face padding.
            var buttonLabel = button.GetComponentInChildren<TMP_Text>();
            float height = button.GetComponent<LayoutElement>().preferredHeight;
            UIKit.Size(button, height, Mathf.Ceil(buttonLabel.GetPreferredValues(actionLabel).x) + 2 * 36);
        }
        group.alpha = 0;
        Tween.Fade(group, 1, 0.15f);
        Tween.Fade(group, 0, 0.3f, delay: hasAction ? 6f : 1.5f, done: () =>
        {
            if (pill != null)
                Destroy(pill.gameObject);
        });
    }

    #endregion
}
