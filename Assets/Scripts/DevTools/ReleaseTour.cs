#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Wordys.Core;

/// <summary>
/// Development-only acceptance run for the 1.0.1 candidate. Started with "-wordysRelease &lt;folder&gt;";
/// run it twice: run 1 ends by killing the process in the middle of a daily chain, run 2 checks what
/// survived. Changes the local save: back it up first.
/// </summary>
public class ReleaseTour : MonoBehaviour
{
    private string folder;
    private int phase, shot;
    private readonly StringBuilder errors = new StringBuilder();
    private readonly StringBuilder log = new StringBuilder();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        var args = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(args, "-wordysRelease");
        if (i < 0 || i + 1 >= args.Length)
            return;
        Application.runInBackground = true;
        var tour = new GameObject("ReleaseTour").AddComponent<ReleaseTour>();
        tour.folder = args[i + 1];
        Directory.CreateDirectory(tour.folder);
        string marker = Path.Combine(tour.folder, "phase.txt");
        tour.phase = File.Exists(marker) ? int.Parse(File.ReadAllText(marker).Trim()) + 1 : 1;
        File.WriteAllText(marker, tour.phase.ToString());
    }

    private void OnEnable() => Application.logMessageReceived += OnLog;
    private void OnDisable() => Application.logMessageReceived -= OnLog;

    private void OnLog(string message, string stack, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            errors.Append('[').Append(type).Append("] ").AppendLine(message).AppendLine(stack);
    }

    private SaveData Data => SaveStore.Instance.Data;
    private AppUI UI => AppUI.Instance;
    private WordChainScreen Chain => (WordChainScreen)UI.Get(AppScreen.WordChain);
    private WordChainRound Round => Field<WordChainRound>(Chain, "round");
    private static int Today => DailyWord.DayNumber(DateTime.Now);

    private IEnumerator Start()
    {
        yield return Wait(2.5f);
        UI.Popups.CloseAll();
        Data.Onboarding.LanguageChosen = true;
        Data.Settings.TutorialSeen = true;
        GameSettings.Language = GameLanguage.Turkish;
        Screen.SetResolution(540, 1170, false);
        yield return Wait(1f);
        UI.Popups.CloseAll();

        if (phase == 1)
        {
            yield return Achievement();
            yield return HomeChest();
            yield return NeonAndHelp();
            yield return Records();
            yield return Duel();
            yield return Daily();
        }
        else
            yield return AfterRestart();
    }

    private IEnumerator Achievement()
    {
        Note("== achievements ==");
        foreach (var a in Achievements.All)
            Achievements.Claim(Data, a);
        Data.WordChain = new WordChainState { CompletedChains = 100, VersusWins = 100, LongestPlayerChain = 100 };
        var chainIds = Achievements.All.Where(a => a.Metric == AchievementMetric.CompletedWordChains
            || a.Metric == AchievementMetric.LongestWordChain || a.Metric == AchievementMetric.WordChainVersusWins).ToList();
        foreach (var a in chainIds)
            Data.Achievements.Claimed.Remove(a.Id);
        int waiting = Achievements.ClaimableCount(Data);
        Check(waiting >= 2, $"rewards waiting: {waiting}");

        // Coin icon on the claim buttons, theme by theme.
        foreach (var theme in new[] { "aydinlik", "defter", "okyanus", "gunbatimi", "klasik", "neon", "orman" })
        {
            ThemeManager.Instance.Preview(theme);
            UI.Show(AppScreen.Home);
            UI.Show(AppScreen.Achievements);
            yield return Wait(0.8f);
            yield return Shot("ach_coin_" + theme);
        }
        ThemeManager.Instance.EndPreview();
        UI.Show(AppScreen.Home);
        UI.Show(AppScreen.Achievements);
        yield return Wait(0.8f);
        yield return Shot("ach_ready");
        var screen = UI.Get(AppScreen.Achievements);
        var first = Achievements.All.First(a => Achievements.CanClaim(Data, a));
        var button = Buttons(screen, "+" + first.Reward).First();
        int coins = Data.Coins;
        yield return Press(button, "single claim");
        if (button != null)
            button.onClick.Invoke(); // second tap on the same button
        yield return Wait(1.5f);
        Check(Data.Coins == coins + first.Reward, $"single claim paid once: {coins} -> {Data.Coins}, reward {first.Reward}");
        yield return Shot("ach_after_single");

        coins = Data.Coins;
        int total = Achievements.All.Where(a => Achievements.CanClaim(Data, a)).Sum(a => a.Reward);
        var all = Buttons(screen, L.Get("claim_all")).First();
        yield return Press(all, "claim all");
        if (all != null && all.isActiveAndEnabled)
            all.onClick.Invoke();
        yield return Wait(2f);
        Check(Data.Coins == coins + total, $"claim all paid once: {coins} -> {Data.Coins}, expected +{total}");
        Check(Buttons(screen, L.Get("claim_all")).Count == 0, "ready section hidden after the last claim");
        yield return Shot("ach_after_all");

        // A new reward brings the section back.
        Data.Achievements.Claimed.Remove(chainIds[0].Id);
        UI.Show(AppScreen.Home);
        yield return Wait(0.4f);
        UI.Show(AppScreen.Achievements);
        yield return Wait(0.8f);
        Check(Buttons(screen, L.Get("claim_all")).Count == 1, "ready section returns with a new reward");
        yield return Press(Buttons(screen, L.Get("claim_all")).First(), "claim all again");
        yield return Wait(1.8f);
        File.WriteAllText(Path.Combine(folder, "coins.txt"), Data.Coins.ToString());
        File.WriteAllText(Path.Combine(folder, "claimed.txt"), Data.Achievements.Claimed.Count.ToString());
    }

    private IEnumerator HomeChest()
    {
        Note("== home chest ==");
        var journey = Data.Journey(GameLanguage.Turkish);
        foreach (int level in new[] { LevelRules.LevelsPerChapter, LevelRules.LevelsPerChapter + 1, 123456 })
        {
            journey.Level = journey.HighestLevel = level;
            journey.CurrentWord = null;
            journey.CurrentGuesses.Clear();
            UI.Show(AppScreen.Settings);
            UI.Show(AppScreen.Home);
            yield return Wait(0.8f);
            UI.Popups.CloseAll();
            yield return Wait(0.4f);
            yield return Shot("home_level_" + level);
        }
    }

    private IEnumerator NeonAndHelp()
    {
        Note("== neon keyboard and help ==");
        var journey = Data.Journey(GameLanguage.Turkish);
        ThemeManager.Instance.Preview("neon");
        Data.Coins += 5000;
        foreach (var language in new[] { GameLanguage.Turkish, GameLanguage.English })
        {
            GameSettings.Language = language;
            foreach (int level in new[] { 10, 123450 })
            {
                var j = Data.Journey(language);
                j.Level = j.HighestLevel = level;
                j.CurrentWord = null;
                j.CurrentGuesses.Clear();
                j.ExtraGuessUsed = false;
                UI.Show(AppScreen.Home);
                yield return Wait(0.4f);
                UI.Popups.CloseAll();
                UI.Menu.OnPlayJourney();
                yield return Wait(1.3f);
                yield return Shot($"neon_{language}_{level}_empty");
                if (level != 10)
                    continue;
                int rows = UI.Game.CurrentMaxGuesses;
                Check(rows == LevelRules.HardGuesses, $"level 10 has {rows} guesses");
                UI.Popups.Show<HowToPlayPopup>();
                yield return Wait(0.6f);
                Check(PopupText().Contains(L.Get("htp_intro", rows)), $"in-game help says {rows} ({language})");
                yield return Shot($"help_in_game_{language}");
                UI.Popups.CloseAll();
                yield return Type(UI.Game.Grid, WrongGuess(UI.Game));
                yield return Wait(2.8f);
                yield return Shot($"neon_{language}_after_guess");
                var remove = Buttons(UI.Get(AppScreen.Game), L.Get("hint_eliminate_name"));
                if (remove.Count > 0)
                {
                    yield return Press(remove[0], "eliminate");
                    yield return Wait(1.2f);
                    UI.Popups.CloseAll();
                    yield return Wait(0.4f);
                    yield return Shot($"neon_{language}_eliminated");
                }
                else
                    Note("eliminate button not found");
                j.CurrentGuesses.Clear();
            }
        }
        GameSettings.Language = GameLanguage.Turkish;
        UI.Show(AppScreen.Settings);
        yield return Wait(0.5f);
        UI.Popups.Show<HowToPlayPopup>();
        yield return Wait(0.5f);
        Check(PopupText().Contains(L.Get("htp_intro", LevelRules.NormalGuesses)), "help from Settings says 6");
        UI.Popups.CloseAll();
        UI.Show(AppScreen.Home);
    }

    private IEnumerator Records()
    {
        Note("== chain records ==");
        Data.WordChain = new WordChainState();
        UI.Show(AppScreen.Stats);
        yield return Wait(0.6f);
        yield return Press(Buttons(UI.Get(AppScreen.Stats), L.Get("tab_chain")).First(), "chain tab");
        yield return Wait(0.5f);
        yield return Shot("stats_chain_empty");

        WordChainScreen.Open(WordChainMode.Timed);
        yield return Wait(0.8f);
        var round = Round;
        for (int i = 0; i < 3; i++)
        {
            yield return TypeChain(NextWord(round));
            yield return Wait(0.2f);
        }
        Check(round.PlayerLinks == 3, $"timed: 3 words added ({round.PlayerLinks})");
        yield return Shot("timed_three");
        int score = round.Score;
        round.Advance(1000);
        yield return Wait(1.5f);
        var best = Data.WordChain.Best(GameLanguage.Turkish, WordChainMode.Timed);
        Check(best.Length - 1 == 3 && best.Score == score, $"timed record words={best.Length - 1} score={best.Score}/{score}");
        string result = PopupText();
        Check(UI.Popups.Has<ChainResultPopup>() && result.Contains(L.Get("word_chain_score", score))
              && result.Contains(L.Get("word_chain_word_count", 3)),
            "result window counts 3 words like Statistics: " + result.Replace('\n', '|'));
        yield return Shot("timed_result");
        UI.Popups.CloseAll();

        foreach (var mode in new[] { WordChainMode.Classic, WordChainMode.Endless })
        {
            WordChainScreen.Open(mode);
            yield return Wait(0.8f);
            round = Round;
            yield return TypeChain(NextWord(round));
            Check(round.PlayerLinks == 1, $"{mode}: word accepted");
            yield return Shot("mode_" + mode);
            UI.Back();
            yield return Wait(0.6f);
            Check(UI.Current == AppScreen.Home && !UI.Popups.IsOpen, $"{mode}: back leaves without a confirmation");
        }

        foreach (var banned in new[] { "TACİZ", "AZGIN", "AZGINCA", "AZGINLIK", "TACİZCİ", "TACİZCİLİK" })
        {
            var dictionary = Field<ILookup<char, string>>(Chain, "dictionary");
            Check(!dictionary[banned[0]].Contains(banned), "chain dictionary rejects " + banned);
        }

        UI.Show(AppScreen.Stats);
        yield return Wait(0.6f);
        yield return Press(Buttons(UI.Get(AppScreen.Stats), L.Get("tab_chain")).First(), "chain tab");
        yield return Wait(0.5f);
        yield return Shot("stats_chain_tr");
        GameSettings.Language = GameLanguage.English;
        yield return Wait(0.6f);
        UI.Show(AppScreen.Home);
        UI.Show(AppScreen.Stats);
        yield return Wait(0.6f);
        yield return Press(Buttons(UI.Get(AppScreen.Stats), L.Get("tab_chain")).First(), "chain tab en");
        yield return Wait(0.5f);
        Check(Data.WordChain.Best(GameLanguage.English, WordChainMode.Timed).Length == 0, "Turkish record does not move to English");
        yield return Shot("stats_chain_en");
        GameSettings.Language = GameLanguage.Turkish;
        yield return Wait(0.4f);

        UI.Show(AppScreen.Home);
        yield return Wait(0.4f);
        UI.Game.StartFreePlay(5);
        yield return Wait(1.2f);
        Check(!UI.Game.Words.IsValidWord("TACİZ") && !UI.Game.Words.IsValidWord("AZGIN"), "free play rejects the removed words");
        Check(UI.Game.Words.IsValidWord("KALEM"), "free play still accepts KALEM");
    }

    private IEnumerator Duel()
    {
        Note("== duel ==");
        foreach (var theme in new[] { "neon", "klasik" })
        {
            ThemeManager.Instance.Preview(theme);
            WordChainScreen.Open(WordChainMode.Versus);
            yield return Wait(0.9f);
            var round = Round;
            yield return Shot($"duel_{theme}_start");
            yield return TypeChain(NextWord(round));
            float seconds = round.Seconds;
            var keyboard = Field<CanvasGroup>(Chain, "keyboardInput");
            Check(round.ComputerTurn && !keyboard.interactable, theme + ": keyboard locked while the computer thinks");
            yield return Shot($"duel_{theme}_thinking");
            Check(Mathf.Approximately(seconds, round.Seconds), theme + ": clock stopped while the computer thinks");
            yield return Wait(2f);
            Check(!round.ComputerTurn && keyboard.interactable && round.Words.Count == 3, theme + ": computer answered");
            yield return Shot($"duel_{theme}_reply");

            // Win: the computer has no word left.
            var answers = Field<ILookup<char, string>>(Chain, "answersByLetter");
            int wins = Data.WordChain.VersusWins;
            yield return TypeChain(NextWord(round));
            Set(Chain, "answersByLetter", new string[0].ToLookup(w => w[0]));
            yield return Wait(3f);
            Set(Chain, "answersByLetter", answers);
            Check(round.WonVersus && Data.WordChain.VersusWins == wins + 1, theme + ": win when the computer has no reply");
            yield return Shot($"duel_{theme}_won");

            // Again, then lose on time.
            yield return Press(Buttons(UI.Popups, L.Get("word_chain_again")).First(), "again");
            yield return Wait(0.8f);
            round = Round;
            Check(round != null && round.Words.Count == 1, theme + ": 'again' opens a new match");
            int losses = Data.WordChain.VersusLosses;
            round.Advance(100);
            yield return Wait(1.5f);
            Check(Data.WordChain.VersusLosses == losses + 1, theme + ": timeout is a loss");
            yield return Shot($"duel_{theme}_timeout");

            // Lose all lives.
            yield return Press(Buttons(UI.Popups, L.Get("word_chain_again")).First(), "again");
            yield return Wait(0.8f);
            round = Round;
            losses = Data.WordChain.VersusLosses;
            for (int i = 0; i < 6 && !round.Complete; i++)
            {
                Set(Chain, "draft", round.NextLetter + "BBBB");
                Invoke(Chain, "Submit");
                yield return Wait(0.3f);
            }
            yield return Wait(1.2f);
            Check(UI.Popups.Has<ChainResultPopup>(), theme + ": result window in the middle");
            Check(round.Complete && Data.WordChain.VersusLosses == losses + 1, theme + ": running out of lives is a loss");
            yield return Shot($"duel_{theme}_lives");
            UI.Popups.CloseAll();
            UI.Show(AppScreen.Home);
            yield return Wait(0.4f);
        }

        // Short 16:9 phone and English.
        Screen.SetResolution(540, 960, false);
        GameSettings.Language = GameLanguage.English;
        ThemeManager.Instance.Preview("aydinlik");
        yield return Wait(1f);
        WordChainScreen.Open(WordChainMode.Versus);
        yield return Wait(0.9f);
        var en = Round;
        yield return TypeChain(NextWord(en));
        yield return Wait(2f);
        yield return Shot("duel_short_en");
        en.Advance(100);
        yield return Wait(1.5f);
        yield return Shot("duel_short_en_result");
        UI.Show(AppScreen.Home);
        yield return Wait(0.5f);
        yield return Shot("home_short_en");
        UI.Show(AppScreen.Achievements);
        yield return Wait(0.8f);
        yield return Shot("ach_short_en");
        GameSettings.Language = GameLanguage.Turkish;
        ThemeManager.Instance.Preview("neon");
        Screen.SetResolution(540, 1170, false);
        UI.Show(AppScreen.Home);
        yield return Wait(1f);
    }

    private IEnumerator Daily()
    {
        Note("== daily ==");
        Data.WordChain.DailyDay = null;
        SaveStore.Instance.Save(flushToDisk: true);

        WordChainScreen.Open(WordChainMode.Daily);
        yield return Wait(0.8f);
        UI.Back();
        yield return Wait(0.5f);
        Check(UI.Current == AppScreen.Home && Disk().WordChain.DailyDay == null, "back before the first word keeps the attempt");

        WordChainScreen.Open(WordChainMode.Daily);
        yield return Wait(0.8f);
        var round = Round;
        Set(Chain, "draft", round.NextLetter + "BBBB");
        Invoke(Chain, "Submit");
        yield return Wait(0.4f);
        UI.Popups.CloseAll();
        UI.Back();
        yield return Wait(0.5f);
        Check(UI.Current == AppScreen.Home && Disk().WordChain.DailyDay == null, "an invalid word keeps the attempt");

        WordChainScreen.Open(WordChainMode.Daily);
        yield return Wait(0.8f);
        Round.Advance(1000);
        yield return Wait(0.8f);
        Check(Data.WordChain.DailyDay == null && Buttons(Chain, L.Get("word_chain_again")).Count == 1,
            "timeout with no word keeps the attempt and offers a retry");
        yield return Shot("daily_timeout_empty");
        yield return Press(Buttons(Chain, L.Get("word_chain_again")).First(), "daily retry");
        yield return Wait(0.8f);
        round = Round;
        Check(round != null && round.Mode == WordChainMode.Daily, "retry starts the daily again");

        yield return TypeChain(NextWord(round));
        var disk = Disk();
        Check(disk.WordChain.DailyDay == Today && disk.WordChain.DailyLength == 1, "first valid word writes the attempt to disk");
        UI.Back();
        yield return Wait(0.6f);
        Check(UI.Popups.Has<DailyChainExitPopup>(), "back after the first word asks for confirmation");
        float seconds = round.Seconds;
        yield return Wait(2f);
        Check(Mathf.Abs(seconds - round.Seconds) < 0.05f, $"clock stopped under the confirmation ({seconds:0.00} -> {round.Seconds:0.00})");
        yield return Shot("daily_exit_popup");
        UI.Back(); // system back on the popup
        yield return Wait(0.6f);
        Check(!UI.Popups.IsOpen && Round == round && UI.Current == AppScreen.WordChain, "system back returns to the same round");
        UI.Back();
        yield return Wait(0.6f);
        yield return PressPopup(L.Get("word_chain_daily_exit_continue"));
        yield return Wait(1f);
        Check(Round == round && round.Seconds < seconds, "'keep playing' continues the clock");
        yield return TypeChain(NextWord(round));
        int score = round.Score;
        UI.Back();
        yield return Wait(0.6f);
        yield return PressPopup(L.Get("word_chain_daily_exit_confirm"));
        yield return Wait(0.8f);
        disk = Disk();
        Check(UI.Current == AppScreen.Home && !UI.Popups.IsOpen, "'end attempt' goes home with no popup left");
        Check(disk.WordChain.DailyFinished && disk.WordChain.DailyLength == 2 && disk.WordChain.DailyScore == score,
            $"ended attempt saved: words={disk.WordChain.DailyLength} score={disk.WordChain.DailyScore}/{score}");
        WordChainScreen.Open(WordChainMode.Daily);
        yield return Wait(0.8f);
        Check(Round == null && Buttons(Chain, L.Get("share")).Count == 1, "cannot play the daily again; result and share shown");
        yield return Shot("daily_done");
        UI.Show(AppScreen.Home);
        yield return Wait(0.4f);

        // Kill the app after the first word of a fresh attempt.
        Data.WordChain.DailyDay = null;
        WordChainScreen.Open(WordChainMode.Daily);
        yield return Wait(0.8f);
        yield return TypeChain(NextWord(Round));
        yield return Wait(0.3f);
        Finish(kill: true);
    }

    private IEnumerator AfterRestart()
    {
        Note("== after the process was killed ==");
        Check(Data.WordChain.DailyDay == Today && Data.WordChain.DailyLength == 1, "daily attempt survived the kill");
        string claimed = File.ReadAllText(Path.Combine(folder, "claimed.txt")).Trim();
        Check(Data.Achievements.Claimed.Count.ToString() == claimed, $"claimed rewards survived ({Data.Achievements.Claimed.Count}/{claimed})");
        Check(Data.WordChain.Best(GameLanguage.Turkish, WordChainMode.Timed).Length == 4, "timed record survived");
        WordChainScreen.Open(WordChainMode.Daily);
        yield return Wait(0.8f);
        Check(Round == null, "daily cannot be restarted after the kill");
        yield return Shot("daily_after_kill");
        UI.Show(AppScreen.Home);
        ThemeManager.Instance.EndPreview();
        yield return Wait(0.4f);
        Finish(kill: false);
    }

    // ---------- helpers ----------

    private static SaveData Disk() =>
        SaveSerializer.Deserialize(File.ReadAllText(Path.Combine(Application.persistentDataPath, "save.json")));

    private string NextWord(WordChainRound round)
    {
        var answers = Field<ILookup<char, string>>(Chain, "answersByLetter");
        return answers[round.NextLetter].First(word => !round.Words.Contains(word)
            && answers[word[word.Length - 1]].Count(reply => reply != word && !round.Words.Contains(reply)) > 2);
    }

    private IEnumerator TypeChain(string word)
    {
        foreach (char letter in word)
        {
            var key = Chain.GetComponentsInChildren<Button>().First(b => b.name == letter.ToString());
            yield return Press(key, letter.ToString());
        }
        yield return Press(Buttons(Chain, L.Get("word_chain_add")).First(), "add");
    }

    private static T Field<T>(object o, string name) =>
        (T)o.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(o);

    private static void Set(object o, string name, object value) =>
        o.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(o, value);

    private static void Invoke(object o, string name) =>
        o.GetType().GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(o, null);

    private static string WrongGuess(GameManager game)
    {
        string target = game.Words.TargetWord;
        return game.Words.Answers.Select(w => LanguageInfo.ToUpper(w, game.RoundLanguage))
            .First(w => w != target && w.Length == target.Length && !game.Grid.Guesses.Contains(w));
    }

    private static IEnumerator Type(GridManager grid, string word)
    {
        foreach (char ch in word)
        {
            grid.AddLetter(ch);
            yield return Wait(0.05f);
        }
        grid.SubmitRow();
    }

    private static string PopupText()
    {
        var popups = GameObject.Find("Popups");
        return popups == null ? "" : string.Join("\n", popups.GetComponentsInChildren<TMPro.TMP_Text>().Select(t => t.text));
    }

    private static List<Button> Buttons(Component root, string text) =>
        root.GetComponentsInChildren<TMPro.TMP_Text>()
            .Where(l => l.isActiveAndEnabled && l.text.IndexOf(text, StringComparison.CurrentCultureIgnoreCase) >= 0)
            .Select(l => l.GetComponentInParent<Button>()).Where(b => b != null).Distinct().ToList();

    /// <summary>Taps the button as a finger would; a covered button is reported.</summary>
    private IEnumerator Press(Button button, string what)
    {
        var scroll = button.GetComponentInParent<ScrollRect>();
        if (scroll != null)
        {
            Canvas.ForceUpdateCanvases();
            var view = scroll.viewport != null ? scroll.viewport : (RectTransform)scroll.transform;
            var target = (RectTransform)button.transform;
            float delta = view.TransformPoint(view.rect.center).y - target.TransformPoint(target.rect.center).y;
            if (scroll.vertical)
                scroll.content.position += new Vector3(0, delta, 0);
            scroll.velocity = Vector2.zero;
        }
        yield return null;
        yield return null;
        var rt = (RectTransform)button.transform;
        var canvas = rt.GetComponentInParent<Canvas>().rootCanvas;
        var cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var pointer = new PointerEventData(EventSystem.current)
            { position = RectTransformUtility.WorldToScreenPoint(cam, rt.TransformPoint(rt.rect.center)) };
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, hits);
        var top = hits.Count > 0 ? hits[0].gameObject : null;
        var handler = top != null ? ExecuteEvents.GetEventHandler<IPointerClickHandler>(top) : null;
        if (handler != button.gameObject)
        {
            Note($"COVERED '{what}' by {(top != null ? top.name : "nothing")}");
            button.onClick.Invoke();
        }
        else
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler);
        yield return Wait(0.08f);
    }

    private IEnumerator PressPopup(string text)
    {
        var found = Buttons(GameObject.Find("Popups").transform, text);
        Check(found.Count > 0, "popup button " + text);
        if (found.Count > 0)
            yield return Press(found[0], text);
    }

    private void Check(bool ok, string message)
    {
        Note((ok ? "PASS " : "FAIL ") + message);
        Flush();
    }

    private void Note(string line) => log.AppendLine(line);

    private void Flush()
    {
        File.WriteAllText(Path.Combine(folder, $"log{phase}.txt"), log.ToString());
        File.WriteAllText(Path.Combine(folder, $"errors{phase}.txt"), errors.Length == 0 ? "no errors" : errors.ToString());
    }

    private IEnumerator Shot(string name)
    {
        yield return new WaitForEndOfFrame();
        shot++;
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, $"p{phase}_{shot:00}_{name}.png"));
        yield return null;
        yield return null;
        Flush();
    }

    private void Finish(bool kill)
    {
        Note("DONE");
        Flush();
        if (kill)
            System.Diagnostics.Process.GetCurrentProcess().Kill();
        else
            Application.Quit();
    }

    private static WaitForSecondsRealtime Wait(float s) => new WaitForSecondsRealtime(s);
}
#endif
