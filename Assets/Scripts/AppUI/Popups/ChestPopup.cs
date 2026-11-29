using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Wordys.Core;

/// <summary>
/// Chapter chest moment (spec §9): the chest wobbles, the lid flies open over a spinning sunburst,
/// then the rewards pop out one by one and the coins fly to the counter.
/// The rewards are already in the save (JourneyProgress.ApplyChest); this window only shows them.
/// </summary>
public class ChestPopup : Popup
{
    private const float StageHeight = 440;

    private ChestContent chest;
    private string header, title, afterOpen;
    private Color color;

    private RectTransform chestRoot, lid, lockBadge, rays, glow, rewards, coinChip, hintChip;
    private TMP_Text hint;
    private Button button, doubleButton;
    private bool opening, opened, doubled;
    public event Action RewardsRevealed;

    /// <summary>Chapter chest: "Chapter 4 complete", the chapter's name and colour, the next chapter after opening.</summary>
    public void Setup(ChestContent content, int completedChapter)
    {
        var lang = GameSettings.Language;
        Setup(content, L.Get("chapter_done", completedChapter), Chapters.Get(completedChapter).Name(lang),
            ThemeColors.Chapter(completedChapter), L.Get("next_chapter", Chapters.Get(completedChapter + 1).Name(lang)));
    }

    /// <summary>Any chest (day 7 of the login calendar too): small header, big title, chest colour, line shown once open.</summary>
    public void Setup(ChestContent content, string headerText, string titleText, Color chestColor, string afterOpenText)
    {
        chest = content;
        header = headerText;
        title = titleText;
        color = chestColor;
        afterOpen = afterOpenText;
    }

    public override void OnBack()
    {
        // Back skips straight to the rewards first, so nobody misses them.
        if (!opened)
            Open();
        else if (button.interactable)
            Close();
    }

    public override Color? Accent => color;
    public override Icon? Badge => null;

    public override void Build(RectTransform card)
    {
        var lang = GameSettings.Language;
        var done = UIKit.Label(card, header, UIKit.CaptionSize + 4, "accent", style: FontStyles.Bold);
        done.GetComponent<ThemedGraphic>().FixedColor = color;
        UIKit.FitLabel(card, title, UIKit.TitleSize, "textPrimary");

        var stage = UIKit.Rect(card, "Stage");
        UIKit.Size(stage, height: StageHeight);
        BuildStage(stage);

        rewards = UIKit.HStack(card, 18, null, "Rewards", TextAnchor.MiddleCenter, expandWidth: false);
        UIKit.Size(rewards, height: 96);
        coinChip = RewardChip(rewards, Icon.Coin, "coin", L.Get("plus_n", chest.Coins));
        if (chest.HintTokens > 0)
            hintChip = RewardChip(rewards, Icon.Bulb, "tileWrongPlace", L.Get("plus_n", chest.HintTokens));
        if (chest.ThemeId != null)
        {
            var theme = ThemeManager.Instance.Catalog.Get(chest.ThemeId);
            RewardChip(rewards, Icon.Palette, "accent", theme != null ? theme.Name(lang) : chest.ThemeId);
        }
        for (int i = 0; i < rewards.childCount; i++)
            rewards.GetChild(i).localScale = Vector3.zero;

        // One line that first says how to open, then names the next chapter (no layout jump).
        hint = UIKit.Label(card, L.Get("tap_to_open"), UIKit.CaptionSize, "textSecondary");

        button = UIKit.Button(card, L.Get("open_chest"), OnButton, "coin", "background", BtnSize.Large, Icon.Gift);

        // After opening: watch an ad to get the coins and hints once more (never the theme).
        doubleButton = UIKit.Button(card, L.Get("chest_double"), WatchForDouble, "surfaceAlt", "textPrimary",
            BtnSize.Small, Icon.Video);
        doubleButton.gameObject.SetActive(false);
    }

    private void WatchForDouble()
    {
        if (doubled || !opened)
            return;
        doubleButton.interactable = false;
        button.interactable = false;
        RewardedAds.Watch("chest_double", earned =>
        {
            if (this == null)
            {
                if (earned)
                    JourneyProgress.ApplyChest(SaveStore.Instance.Data, Chests.Bonus(chest), "chest_double");
                return;
            }
            button.interactable = true;
            if (!earned)
            {
                doubleButton.interactable = RewardedAds.Ready;
                return;
            }
            doubled = true;
            var bonus = Chests.Bonus(chest);
            JourneyProgress.ApplyChest(SaveStore.Instance.Data, bonus, "chest_double");
            SaveStore.Instance.MarkDirty();
            doubleButton.gameObject.SetActive(false);
            SetChip(coinChip, chest.Coins + bonus.Coins);
            if (hintChip != null)
                SetChip(hintChip, chest.HintTokens + bonus.HintTokens);
            Effects.CoinFly(coinChip, AppUI.Instance.CoinTarget, Mathf.Clamp(bonus.Coins / 20, 4, 10));
            SfxPlayer.Instance?.Play(Sfx.Chest);
            Haptics.Success();
        });
    }

    private static void SetChip(RectTransform chip, int amount)
    {
        chip.GetComponentInChildren<TMP_Text>().text = L.Get("plus_n", amount);
        chip.localScale = Vector3.one * 1.25f;
        Tween.Scale(chip, Vector3.one, 0.3f, Ease.OutBack);
    }

    private void BuildStage(RectTransform stage)
    {
        // Sunburst and glow behind the chest, hidden until it opens.
        glow = FreeImage(stage, "Glow", SpriteFactory.Glow(), new Color(1f, 0.92f, 0.55f, 0.9f), 520, 520, new Vector2(0, 10));
        rays = FreeImage(stage, "Rays", SpriteFactory.Rays(), new Color(1f, 0.86f, 0.35f, 0.75f), 560, 560, new Vector2(0, 10));
        glow.localScale = rays.localScale = Vector3.zero;

        FreeImage(stage, "Shadow", SpriteFactory.SoftDot(), new Color(0, 0, 0, 0.35f), 360, 70, new Vector2(0, -175));

        // Button-sized hit area so a tap on the chest opens it.
        chestRoot = UIKit.Rect(stage, "Chest");
        chestRoot.sizeDelta = new Vector2(360, 320);
        chestRoot.anchoredPosition = new Vector2(0, -20);
        var hit = chestRoot.gameObject.AddComponent<Image>();
        hit.color = new Color(0, 0, 0, 0);
        chestRoot.gameObject.AddComponent<Button>().onClick.AddListener(OnButton);

        var body = ChestPart(chestRoot, "Body", Shade(color, -0.12f), 320, 190, new Vector2(0, -55), 16);
        Band(body, -100);
        Band(body, 100);

        // Lid pivots on its bottom edge, so it can tip back when it opens.
        lid = UIKit.Rect(chestRoot, "Lid");
        lid.pivot = new Vector2(0.5f, 0f);
        lid.sizeDelta = new Vector2(344, 110);
        lid.anchoredPosition = new Vector2(0, 30);
        var lidFace = ChestPart(lid, "Face", Shade(color, 0.08f), 344, 110, Vector2.zero, 14, radius: 0.32f);
        Band(lidFace, -100);
        Band(lidFace, 100);

        lockBadge = UIKit.Panel(chestRoot, "coin", "Lock", Look.Raised, 0.3f, 8);
        lockBadge.sizeDelta = new Vector2(84, 96);
        lockBadge.anchoredPosition = new Vector2(0, 28);
        var icon = UIKit.IconImage(lockBadge, Icon.Lock, "background", 44);
        icon.rectTransform.anchoredPosition = new Vector2(0, 4);
    }

    private static RectTransform FreeImage(Transform parent, string name, Sprite sprite, Color c, float w, float h, Vector2 pos)
    {
        var rt = UIKit.Rect(parent, name);
        rt.sizeDelta = new Vector2(w, h);
        rt.anchoredPosition = pos;
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = c;
        img.raycastTarget = false;
        return rt;
    }

    private static RectTransform ChestPart(Transform parent, string name, Color c, float w, float h, Vector2 pos, int edge,
        float radius = 0.18f)
    {
        var rt = UIKit.Panel(parent, "surface", name, Look.Raised, radius, edge);
        rt.sizeDelta = new Vector2(w, h);
        rt.anchoredPosition = pos;
        rt.GetComponent<ThemedGraphic>().FixedColor = c;
        return rt;
    }

    /// <summary>Gold strap across a chest part.</summary>
    private static void Band(RectTransform part, float x)
    {
        var band = UIKit.Panel(part, "coin", "Band", Look.Flat, 0.15f);
        band.anchorMin = new Vector2(0.5f, 0);
        band.anchorMax = new Vector2(0.5f, 1);
        band.sizeDelta = new Vector2(34, -22);
        band.anchoredPosition = new Vector2(x, 6);
    }

    private static RectTransform RewardChip(Transform parent, Icon icon, string role, string text)
    {
        var pill = UIKit.Pill(parent, "surfaceAlt", "Reward");
        if (icon == Icon.Coin)
            UIKit.Coin(pill, 64);
        else
            UIKit.IconBadge(pill, icon, role, "tileText", 64);
        var label = UIKit.Label(pill, text, 40, "textPrimary", style: FontStyles.Bold);
        label.textWrappingMode = TextWrappingModes.NoWrap;
        return pill;
    }

    private static Color Shade(Color c, float amount) =>
        amount >= 0 ? Color.Lerp(c, Color.white, amount) : Color.Lerp(c, Color.black, -amount);

    private void Update()
    {
        if (chestRoot == null)
            return;
        float t = Time.unscaledTime;
        if (!opening)
            chestRoot.anchoredPosition = new Vector2(0, -20 + Mathf.Sin(t * 3f) * 6f);
        if (opened)
            rays.localEulerAngles = new Vector3(0, 0, -t * 25f);
    }

    private void OnButton()
    {
        if (!opened)
            Open();
        else if (button.interactable)
            Close();
    }

    private void Open()
    {
        if (opening)
            return;
        opening = true;
        hint.text = "";
        button.interactable = false;
        chestRoot.anchoredPosition = new Vector2(0, -20);

        // 1) Wobble harder and harder, with little ticks.
        const float wobble = 0.7f;
        for (int i = 0; i < 3; i++)
            Tween.Run(0.01f, Ease.Linear, () => _ => { }, () => this != null,
                () => SfxPlayer.Instance?.Play(Sfx.Key), i * wobble / 3f);
        Tween.Run(wobble, Ease.Linear, () => k =>
            {
                float angle = Mathf.Sin(k * Mathf.PI * 6f) * Mathf.Lerp(3f, 10f, k) * (1f - Mathf.Pow(k, 8));
                chestRoot.localEulerAngles = new Vector3(0, 0, angle);
                chestRoot.localScale = Vector3.one * (1f + 0.05f * k);
            }, () => this != null, Burst);
    }

    /// <summary>2) Lid flies back, light bursts out; 3) rewards pop one by one.</summary>
    private void Burst()
    {
        chestRoot.localEulerAngles = Vector3.zero;
        Tween.Scale(chestRoot, Vector3.one, 0.25f, Ease.OutBack);

        Tween.Run(0.4f, Ease.OutBack, () =>
        {
            Vector2 from = lid.anchoredPosition;
            return k =>
            {
                lid.anchoredPosition = from + new Vector2(-40f * k, 60f * k);
                lid.localEulerAngles = new Vector3(0, 0, 24f * k);
            };
        }, () => lid != null);

        Tween.Scale(lockBadge, Vector3.zero, 0.2f);
        Tween.Scale(glow, Vector3.one, 0.35f, Ease.OutBack);
        Tween.Scale(rays, Vector3.one * 1.1f, 0.5f, Ease.OutBack);
        opened = true;

        SfxPlayer.Instance?.Play(Sfx.Chest);
        Haptics.Success();
        Effects.WinBurst(chestRoot, ThemeColors.Theme);

        float delay = 0.3f;
        for (int i = 0; i < rewards.childCount; i++)
        {
            var chip = rewards.GetChild(i);
            Tween.Scale(chip, Vector3.one, 0.3f, Ease.OutBack, delay);
            Tween.Run(0.01f, Ease.Linear, () => _ => { }, () => this != null,
                () => SfxPlayer.Instance?.Play(Sfx.Flip), delay);
            delay += 0.22f;
        }

        var target = coinChip;
        Tween.Run(0.01f, Ease.Linear, () => _ => { }, () => target != null, () =>
        {
            Effects.CoinFly(target, AppUI.Instance.CoinTarget, Mathf.Clamp(chest.Coins / 20, 4, 10));
            hint.text = afterOpen ?? "";
            UIKit.ButtonLabel(button).text = L.Get("collect");
            button.interactable = true;
            if (Chests.Bonus(chest).Coins > 0 && RewardedAds.Ready)
            {
                doubleButton.gameObject.SetActive(true);
                doubleButton.transform.localScale = Vector3.zero;
                Tween.Scale(doubleButton.transform, Vector3.one, 0.3f, Ease.OutBack);
            }
            RewardsRevealed?.Invoke();
        }, delay + 0.1f);
    }
}
