#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

/// <summary>
/// Automated visual check (development builds only). Started with the command-line flag
/// "-wordysTour <folder>": walks through every screen, plays one round, saves a screenshot
/// of each step and every logged error/exception to errors.txt, then quits.
/// </summary>
public class ScreenshotTour : MonoBehaviour
{
    private string folder;
    private readonly StringBuilder errors = new StringBuilder();
    private int shot;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        var args = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(args, "-wordysTour");
        if (i < 0 || i + 1 >= args.Length)
            return;

        var tour = new GameObject("ScreenshotTour").AddComponent<ScreenshotTour>();
        tour.folder = args[i + 1];
        Directory.CreateDirectory(tour.folder);
    }

    private void OnEnable() => Application.logMessageReceived += OnLog;
    private void OnDisable() => Application.logMessageReceived -= OnLog;

    private void OnLog(string message, string stack, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            errors.Append('[').Append(type).Append("] ").AppendLine(message).AppendLine(stack);
    }

    private IEnumerator Start()
    {
        yield return Wait(2f);
        var ui = AppUI.Instance;

        yield return Shot("daily_reward_popup");
        ui.Popups.CloseAll();
        yield return Wait(0.5f);
        yield return Shot("home");

        foreach (var screen in new[] { AppScreen.Shop, AppScreen.Themes, AppScreen.Stats, AppScreen.Settings, AppScreen.Achievements })
        {
            ui.Show(screen);
            yield return Wait(0.6f);
            yield return Shot(screen.ToString().ToLowerInvariant());
        }

        ui.Popups.Show<CreditsPopup>();
        yield return Wait(0.6f);
        yield return Shot("credits");
        ui.Popups.CloseAll();

        // One journey round: a wrong guess, then the answer.
        ui.Show(AppScreen.Home);
        SaveStore.Instance.Data.Settings.TutorialSeen = false; // first round: "how to play" opens
        SaveStore.Instance.Data.Journey(Wordys.Core.GameLanguage.Turkish).Level = 30; // a hard level (every 10th)
        ui.Show(AppScreen.Settings);
        ui.Show(AppScreen.Home);
        yield return Wait(0.6f);
        yield return Shot("home_hard_level");
        ui.Menu.OnPlayJourney();
        yield return Wait(2.2f);
        yield return Shot("how_to_play");
        ui.Popups.CloseAll();
        SaveStore.Instance.Data.Settings.TutorialSeen = true; // as if "Got it" was tapped
        yield return Wait(0.4f);
        yield return Shot("game_start");

        var game = ui.Game;
        string target = game.Words.TargetWord;
        string wrong = null;
        foreach (var w in game.Words.Answers)
        {
            string upper = Wordys.Core.LanguageInfo.ToUpper(w, game.RoundLanguage);
            if (upper != target)
            {
                wrong = upper;
                break;
            }
        }

        if (wrong != null)
        {
            yield return Type(game.Grid, wrong);
            yield return Wait(2.5f); // flip animation
            yield return Shot("game_after_guess");
        }

        var hints = FindFirstObjectByType<HintManager>();
        CoinManager.Instance.AddCoins(200);
        hints.UseEliminate();
        yield return Wait(0.5f);
        yield return Shot("game_eliminate_hint");

        yield return Type(game.Grid, target);
        yield return Wait(target.Length * 0.25f + 0.5f);
        yield return Shot("game_win_effect");
        yield return Wait(1.5f);
        yield return Shot("result_popup");

        // Chapter chest: closed, mid-opening, open.
        ui.Popups.CloseAll();
        ui.Popups.Show<ChestPopup>(p => p.Setup(Wordys.Core.Chests.ForChapter(4), 4));
        yield return Wait(0.8f);
        yield return Shot("chest_closed");
        FindFirstObjectByType<ChestPopup>().OnBack(); // same as tapping the chest
        yield return Wait(0.95f);
        yield return Shot("chest_opening");
        yield return Wait(1.8f);
        yield return Shot("chest_open");
        ui.Popups.CloseAll();

        // Daily window (shields, archive), unlock offer and the starter pack.
        ui.Popups.Show<DailyArchivePopup>();
        yield return Wait(0.6f);
        yield return Shot("daily_archive");
        ui.Popups.CloseAll();
        ui.Popups.Show<UnlockPopup>(p => p.Setup(L.Get("shield_name"), L.Get("shield_offer"), 300, () => false,
            "streak_shield", null, Icon.Shield, DailyArchivePopup.ShieldColor));
        yield return Wait(0.6f);
        yield return Shot("unlock_shield");
        ui.Popups.CloseAll();
        ui.Popups.Show<StarterPackPopup>();
        yield return Wait(0.6f);
        yield return Shot("starter_pack");
        ui.Popups.CloseAll();

        // Home card in a later chapter (name and colour change per chapter).
        var journey = SaveStore.Instance.Data.Journey(Wordys.Core.GameLanguage.Turkish);
        int savedLevel = journey.Level;
        journey.Level = 88;
        ui.Show(AppScreen.Settings);
        ui.Show(AppScreen.Home);
        yield return Wait(0.8f);
        yield return Shot("home_chapter4");
        journey.Level = savedLevel;

        // Themes: preview Orman and Neon on the home screen.
        ui.Popups.CloseAll();
        ui.Show(AppScreen.Home);
        foreach (var theme in new[] { "aydinlik", "defter", "harf", "orman", "okyanus", "gece", "gunbatimi", "uzay", "neon", "cini" })
        {
            ThemeManager.Instance.Preview(theme);
            yield return Wait(1f);
            yield return Shot("home_" + theme);
        }
        foreach (var theme in new[] { "aydinlik", "defter", "harf", "orman", "okyanus", "gece", "gunbatimi", "uzay", "neon", "cini" })
        {
            ThemeManager.Instance.Preview(theme);
            // A fresh board each time (the tour's own save), so guesses never pile up into a lost round.
            SaveStore.Instance.Data.Journey(GameSettings.Language).CurrentGuesses.Clear();
            ui.Menu.OnPlayJourney();
            yield return Wait(1f);
            // One scored row (green, yellow and grey tiles) and two typed letters, so each theme's
            // tiles show in every state.
            var round = ui.Game;
            string guess = MixedGuess(round);
            if (guess != null)
            {
                yield return Type(round.Grid, guess);
                yield return Wait(2.6f);
                round.Grid.AddLetter(guess[0]);
                round.Grid.AddLetter(guess[1]);
                yield return Wait(0.3f);
            }
            yield return Shot("game_" + theme);
            round.Grid.RemoveLetter();
            round.Grid.RemoveLetter();
            ui.Show(AppScreen.Home);
            yield return Wait(0.3f);
        }
        ThemeManager.Instance.EndPreview();

        // English UI.
        ui.Show(AppScreen.Home);
        GameSettings.Language = Wordys.Core.GameLanguage.English;
        yield return Wait(0.8f);
        yield return Shot("home_english");
        GameSettings.Language = Wordys.Core.GameLanguage.Turkish;

        File.WriteAllText(Path.Combine(folder, "errors.txt"), errors.Length == 0 ? "no errors" : errors.ToString());
        yield return Wait(0.5f);
        Application.Quit();
    }

    /// <summary>An answer word that scores at least one correct, one misplaced and one absent letter.</summary>
    private static string MixedGuess(GameManager game)
    {
        string target = game.Words.TargetWord;
        string fallback = null;
        foreach (var w in game.Words.Answers)
        {
            string upper = Wordys.Core.LanguageInfo.ToUpper(w, game.RoundLanguage);
            if (upper == target || upper.Length != target.Length)
                continue;
            fallback ??= upper;
            var states = Wordys.Core.GuessScorer.Score(upper, target);
            bool c = false, p = false, a = false;
            foreach (var s in states)
            {
                c |= s == Wordys.Core.LetterState.Correct;
                p |= s == Wordys.Core.LetterState.WrongPlace;
                a |= s == Wordys.Core.LetterState.NotInWord;
            }
            if (c && p && a)
                return upper;
        }
        return fallback;
    }

    private static IEnumerator Type(GridManager grid, string word)
    {
        foreach (char c in word)
        {
            grid.AddLetter(c);
            yield return Wait(0.08f);
        }
        grid.SubmitRow();
    }

    private IEnumerator Shot(string name)
    {
        yield return new WaitForEndOfFrame();
        shot++;
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, $"{shot:00}_{name}.png"));
        yield return null;
        yield return null;
    }

    private static WaitForSecondsRealtime Wait(float s) => new WaitForSecondsRealtime(s);
}
#endif
