using Wordys.Core;

/// <summary>
/// Sends the journey scores to the four Play Games boards (highest level and this week's levels, per language).
/// The counts live in the save, so nothing is lost while signed out: signing in sends them all.
/// </summary>
public static class LeaderboardSync
{
    // Leaderboard IDs from Play Console (Play Games Services → Leaderboards). Empty until they are created.
    private const string HighestTr = "";
    private const string WeeklyTr = "";
    private const string HighestEn = "";
    private const string WeeklyEn = "";

    public static string BoardId(GameLanguage lang, Leaderboards.Board board) => lang == GameLanguage.Turkish
        ? (board == Leaderboards.Board.HighestLevel ? HighestTr : WeeklyTr)
        : (board == Leaderboards.Board.HighestLevel ? HighestEn : WeeklyEn);

    /// <summary>Hooked up once by Services: a sign-in sends every score the save holds.</summary>
    public static void Attach(ILeaderboardService service)
    {
        service.SignedInChanged += () =>
        {
            if (service.SignedIn)
                foreach (GameLanguage lang in System.Enum.GetValues(typeof(GameLanguage)))
                    Push(lang);
        };
    }

    /// <summary>A journey level was won: count it for the week and send both scores.</summary>
    public static void OnLevelWon(SaveData data, GameLanguage lang)
    {
        Leaderboards.RecordLevelUp(data, lang, Services.Now);
        Push(lang);
    }

    public static void Push(GameLanguage lang)
    {
        var service = Services.Boards;
        var save = SaveStore.Instance;
        if (service == null || !service.SignedIn || save == null)
            return;
        service.Submit(BoardId(lang, Leaderboards.Board.HighestLevel), Leaderboards.HighestLevel(save.Data, lang));
        service.Submit(BoardId(lang, Leaderboards.Board.WeeklyLevels), Leaderboards.ThisWeek(save.Data, lang, Services.Now));
    }
}
