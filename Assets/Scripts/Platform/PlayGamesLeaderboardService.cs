#if WORDYS_PGS && UNITY_ANDROID && !UNITY_EDITOR
using System;
using GooglePlayGames;
using GooglePlayGames.BasicApi;
using UnityEngine;

/// <summary>
/// Google Play Games leaderboards. Play Games signs returning players in by itself on launch; anyone else is
/// asked only when they open the leaderboards. Every call is guarded: Play Games must never take the game down.
/// </summary>
public class PlayGamesLeaderboardService : ILeaderboardService
{
    public bool Available => true;
    public bool SignedIn { get; private set; }

    public event Action SignedInChanged;

    public void Initialize()
    {
        try
        {
            PlayGamesPlatform.Activate();
            PlayGamesPlatform.Instance.Authenticate(OnSignIn);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Play Games sign-in failed: {e.Message}");
        }
    }

    private void OnSignIn(SignInStatus status) => MainThread.Post(() =>
    {
        bool was = SignedIn;
        SignedIn = status == SignInStatus.Success;
        if (!SignedIn)
            Debug.Log($"Play Games: not signed in ({status})");
        if (SignedIn != was)
            SignedInChanged?.Invoke();
    });

    public void Submit(string boardId, long score)
    {
        if (!SignedIn || string.IsNullOrEmpty(boardId) || score <= 0)
            return;
        try
        {
            PlayGamesPlatform.Instance.ReportScore(score, boardId, ok =>
            {
                if (!ok)
                    Debug.LogWarning($"Play Games: score for {boardId} not sent");
            });
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Play Games score failed: {e.Message}");
        }
    }

    public void ShowAll(Action<bool> onDone)
    {
        if (SignedIn)
        {
            Show(onDone);
            return;
        }
        try
        {
            PlayGamesPlatform.Instance.ManuallyAuthenticate(status =>
            {
                OnSignIn(status);
                MainThread.Post(() =>
                {
                    if (status == SignInStatus.Success)
                        Show(onDone);
                    else
                        onDone?.Invoke(false);
                });
            });
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Play Games sign-in failed: {e.Message}");
            onDone?.Invoke(false);
        }
    }

    private static void Show(Action<bool> onDone)
    {
        try
        {
            PlayGamesPlatform.Instance.ShowLeaderboardUI();
            onDone?.Invoke(true);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Play Games leaderboard UI failed: {e.Message}");
            onDone?.Invoke(false);
        }
    }
}
#endif
