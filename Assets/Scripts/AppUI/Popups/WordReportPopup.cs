using System;
using TMPro;
using UnityEngine;
using Wordys.Core;

/// <summary>Offers an editable support draft without submitting a report in the game.</summary>
public sealed class WordReportPopup : Popup
{
    private string word;
    private string report;

    public void Setup(string rejectedWord, GameLanguage language)
    {
        word = rejectedWord;
        report = L.Get("word_report_body", word, LanguageInfo.Code(language), Application.version);
    }

    public override Color? Accent => (Color)new Color32(0x14, 0x9C, 0xB8, 255);
    public override Icon? Badge => Icon.Mail;

    public override void Build(RectTransform card)
    {
        UIKit.Label(card, L.Get("report_word"), UIKit.TitleSize, "textPrimary", style: FontStyles.Bold);
        UIKit.Label(card, word, UIKit.HeadingSize, "accent", style: FontStyles.Bold);
        UIKit.Label(card, SettingsScreen.ContactEmail, UIKit.CaptionSize, "textSecondary");
        UIKit.Button(card, L.Get("word_report_email"), OpenDraft, icon: Icon.Mail);
        UIKit.Button(card, L.Get("word_report_copy"), CopyReport, "surfaceAlt", "textPrimary");
        UIKit.Button(card, L.Get("close"), Close, "surfaceAlt", "textPrimary");
    }

    private void CopyReport()
    {
        GUIUtility.systemCopyBuffer = report;
        Effects.Toast(L.Get("word_report_copied"));
    }

    private void OpenDraft()
    {
        string subject = Uri.EscapeDataString(L.Get("word_report_subject"));
        string body = Uri.EscapeDataString(report.Replace("\n", "\r\n"));
        string mailto = $"mailto:{SettingsScreen.ContactEmail}?subject={subject}&body={body}";
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using var uriClass = new AndroidJavaClass("android.net.Uri");
            using var uri = uriClass.CallStatic<AndroidJavaObject>("parse", mailto);
            using var intent = new AndroidJavaObject("android.content.Intent", "android.intent.action.SENDTO", uri);
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            activity.Call("startActivity", intent);
        }
        catch (AndroidJavaException)
        {
            Effects.Toast(L.Get("word_report_no_mail"));
        }
#else
        Application.OpenURL(mailto);
#endif
    }
}
