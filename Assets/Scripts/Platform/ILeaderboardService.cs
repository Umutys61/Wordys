using System;

/// <summary>Online leaderboards (Google Play Games on Android). Scores are only sent while signed in.</summary>
public interface ILeaderboardService
{
    /// <summary>Leaderboards exist in this build (Play Games set up); false hides the button.</summary>
    bool Available { get; }

    bool SignedIn { get; }

    /// <summary>Quiet sign-in on launch (Play Games signs returning players in by itself).</summary>
    void Initialize();

    void Submit(string boardId, long score);

    /// <summary>Shows the list of boards; signs in first if needed. onDone(false): could not sign in.</summary>
    void ShowAll(Action<bool> onDone);

    /// <summary>Signed in (or out): time to send the current scores.</summary>
    event Action SignedInChanged;
}

/// <summary>No leaderboards: builds without Play Games. In the editor it pretends to exist so the button can be seen.</summary>
public class NoLeaderboardService : ILeaderboardService
{
    private readonly bool pretend;

    public NoLeaderboardService(bool pretend)
    {
        this.pretend = pretend;
    }

    public bool Available => pretend;
    public bool SignedIn => false;
    public event Action SignedInChanged { add { } remove { } }

    public void Initialize() { }

    public void Submit(string boardId, long score) =>
        UnityEngine.Debug.Log($"[Leaderboard] {boardId} = {score}");

    public void ShowAll(Action<bool> onDone) => onDone?.Invoke(false);
}
