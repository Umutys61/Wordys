using System;
using UnityEngine;
using UnityEngine.UI;
using Wordys.Core;

/// <summary>What the end-of-chain window shows.</summary>
public sealed class ChainResult
{
    public WordChainMode Mode;
    public bool WonVersus, Blocked, TimedOut, Complete;
    public char NextLetter;
    public int Score, Words, Coins;
    /// <summary>Best score before this round (0: there was none).</summary>
    public int PreviousBest;
    public bool Record, CoinLimit;
}

/// <summary>End of a chain round, in the middle of the screen like the end of a word round.</summary>
public sealed class ChainResultPopup : Popup
{
    private ChainResult result;
    private Action onAgain, onModes, onShare;
    private RectTransform coinRow;

    public void Setup(ChainResult r, Action again, Action modes, Action share)
    {
        result = r;
        onAgain = again;
        onModes = modes;
        onShare = share;
    }

    private bool Lost => result.Mode == WordChainMode.Versus ? !result.WonVersus
        : result.Mode == WordChainMode.Classic && !result.Complete;

    private bool Won => result.Mode == WordChainMode.Versus ? result.WonVersus : !Lost;

    public override Color? Accent => Lost ? (Color)new Color32(0xD8, 0x3A, 0x4E, 255) : (Color)new Color32(0x12, 0xA8, 0x6B, 255);
    public override Icon? Badge => Lost ? Icon.Cross : Icon.Trophy;

    public override void OnBack() => GoHome();

    private string Title
    {
        get
        {
            var r = result;
            if (r.Mode == WordChainMode.Versus)
                return L.Get(r.WonVersus ? "word_chain_versus_won" : "word_chain_versus_lost");
            if (r.Blocked)
                return L.Get("word_chain_blocked");
            if (r.Mode == WordChainMode.Classic)
                return L.Get("word_chain_complete");
            return L.Get(r.Mode == WordChainMode.Endless ? "word_chain_out_of_lives_title" : "word_chain_time_up");
        }
    }

    private string Reason
    {
        get
        {
            var r = result;
            if (r.WonVersus)
                return L.Get("word_chain_computer_no_reply", r.NextLetter);
            if (r.Blocked)
                return L.Get("word_chain_dead_end", r.NextLetter);
            if (r.Mode == WordChainMode.Versus)
                return L.Get(r.TimedOut ? "word_chain_out_of_time" : "word_chain_out_of_lives");
            return null;
        }
    }

    public override void Build(RectTransform card)
    {
        var r = result;
        UIKit.FitLabel(card, Title, 60, Lost ? "danger" : "accent", style: TMPro.FontStyles.Bold);
        UIKit.Label(card, L.Get("word_chain_" + r.Mode.ToString().ToLowerInvariant()), 32, "textSecondary");
        if (Reason != null)
            UIKit.Label(card, Reason, 34, "textPrimary");

        UIKit.Label(card, L.Get("word_chain_score", r.Score), 78, "textPrimary", style: TMPro.FontStyles.Bold);
        UIKit.Label(card, L.Get(r.Words == 1 ? "word_chain_one_word" : "word_chain_word_count", r.Words), 34, "textSecondary");

        // The goal of every solo mode: beat your own best.
        if (r.Record && r.Score > r.PreviousBest)
            UIKit.Label(card, r.PreviousBest > 0 ? L.Get("word_chain_record_beaten", r.PreviousBest) : L.Get("word_chain_record"),
                40, "coin", style: TMPro.FontStyles.Bold);
        else
        {
            if (r.Record)
                UIKit.Label(card, L.Get("word_chain_record_length"), 40, "coin", style: TMPro.FontStyles.Bold);
            if (r.PreviousBest > 0)
                UIKit.Label(card, r.Score < r.PreviousBest
                    ? L.Get("word_chain_record_gap", r.PreviousBest, r.PreviousBest - r.Score + 1)
                    : L.Get("word_chain_duel_best", r.PreviousBest), 32, "textSecondary");
        }

        if (r.Coins > 0)
        {
            coinRow = UIKit.HStack(card, 12, null, "Coins", TextAnchor.MiddleCenter, expandWidth: false);
            UIKit.Coin(coinRow, 50);
            var coins = UIKit.Label(coinRow, L.Get("word_chain_coins", r.Coins), 48, "coin", style: TMPro.FontStyles.Bold);
            coins.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
        }
        if (r.CoinLimit)
            UIKit.Label(card, L.Get("word_chain_coin_limit"), 30, "textSecondary");

        if (r.Mode == WordChainMode.Daily)
        {
            UIKit.Button(card, L.Get("share"), () => onShare?.Invoke(), "tileWrongPlace", "tileText", BtnSize.Large);
            UIKit.Button(card, L.Get("word_chain_modes"), Modes, "surfaceAlt", "textPrimary", icon: Icon.Grid);
            UIKit.Button(card, L.Get("main_menu"), GoHome, "surfaceAlt", "textPrimary", icon: Icon.Home);
            return;
        }

        UIKit.Button(card, L.Get("word_chain_again"), Again, size: BtnSize.Large, icon: Icon.Play);
        var bottom = UIKit.HStack(card, 18, null, "Bottom");
        bottom.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = true;
        UIKit.EqualWidth(UIKit.Button(bottom, L.Get("main_menu"), GoHome, "surfaceAlt", "textPrimary", icon: Icon.Home));
        UIKit.EqualWidth(UIKit.Button(bottom, L.Get("word_chain_modes"), Modes, "surfaceAlt", "textPrimary", icon: Icon.Grid));
    }

    private void Start()
    {
        if (!Won)
            SfxPlayer.Instance?.Play(Sfx.Lose);
        if (coinRow != null)
        {
            var from = coinRow;
            Tween.Run(0.01f, Ease.Linear, () => _ => { }, () => from != null,
                () => Effects.CoinFly(from, AppUI.Instance.CoinTarget, Mathf.Clamp(result.Coins / 5, 3, 10)), delay: 0.35f);
        }
    }

    private void Again()
    {
        Close();
        onAgain?.Invoke();
    }

    private void Modes()
    {
        Close();
        onModes?.Invoke();
    }

    private void GoHome()
    {
        Close();
        AppUI.Instance.ShowHome();
    }
}
