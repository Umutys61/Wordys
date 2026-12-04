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
/// Development-only check of the theme trial and the word chain. Started with
/// "-wordysFeatures &lt;folder&gt;"; run it three times in a row. Run 1 leaves a trial half-way and
/// kills the process (as Android would), run 2 resumes / wins / loses trials, run 3 checks what
/// was saved and plays the word chain. Screenshots, log.txt and errors.txt go to the folder.
/// </summary>
public class FeatureTour : MonoBehaviour
{
    private string folder;
    private int phase;
    private readonly StringBuilder errors = new StringBuilder();
    private readonly StringBuilder log = new StringBuilder();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        var args = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(args, "-wordysFeatures");
        if (i < 0 || i + 1 >= args.Length)
            return;
        Application.runInBackground = true;
        var tour = new GameObject("FeatureTour").AddComponent<FeatureTour>();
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
    private string ThemeNow => ThemeManager.Instance.Current.Id;

    private IEnumerator Start()
    {
        yield return Wait(2.5f);
        UI.Popups.CloseAll();
        Data.Onboarding.LanguageChosen = true;
        Data.Settings.TutorialSeen = true;
        GameSettings.Language = GameLanguage.Turkish;
        yield return Wait(0.5f);
        UI.Popups.CloseAll();

        if (phase == 1) yield return Phase1();
        else if (phase == 2) yield return Phase2();
        else yield return Phase3();
    }

    // ---------- Run 1: half a trial, then the process dies ----------

    private IEnumerator Phase1()
    {
        Data.Themes.Trials.Clear();
        Data.Themes.Owned.RemoveAll(id => id == "kalp" || id == "neon" || id == "cini");
        if (!Data.Themes.Owned.Contains("orman"))
            Data.Themes.Owned.Add("orman");
        ThemeManager.Instance.Apply("orman");
        SaveStore.Instance.Save(flushToDisk: true);
        File.WriteAllText(Path.Combine(folder, "snapshot_before.json"), Snapshot());
        Note($"before: coins={Data.Coins} theme={ThemeNow}");

        UI.Show(AppScreen.Themes);
        yield return Wait(0.8f);
        yield return Shot("themes_trial_buttons");

        var buttons = Buttons(UI.Get(AppScreen.Themes), "Ücretsiz Dene");
        Note($"trial buttons: {buttons.Count}");
        Check(buttons.Count == 3, "expected 3 'Ücretsiz Dene' buttons (kalp, neon, cini)");
        yield return Press(buttons[0], "Ücretsiz Dene");
        yield return Wait(1.5f);
        string trialTheme = ThemeNow;
        Note($"trial started: theme={trialTheme} mode={UI.Game.Mode} word={UI.Game.Words.TargetWord}");
        Check(UI.Game.Mode == PlayMode.ThemeTrial, "first button did not start a trial");
        Check(UI.Current == AppScreen.Game, "trial is not on the game screen");
        File.WriteAllText(Path.Combine(folder, "trial_theme.txt"), trialTheme);
        yield return Shot("trial_start_" + trialTheme);

        string guess = WrongGuess(UI.Game);
        yield return Type(UI.Game.Grid, guess);
        yield return Wait(2.8f);
        yield return Shot("trial_one_guess");
        Note($"guess 1 = {guess}; saved guesses = {string.Join(",", Data.Themes.Trials[trialTheme].Guesses)}");

        // Let the end-of-frame save run, then die without OnApplicationQuit (like Android killing the app).
        yield return Wait(0.5f);
        Finish(kill: true);
    }

    // ---------- Run 2: resume, win one trial, lose another, leave a third half-way ----------

    private IEnumerator Phase2()
    {
        string a = File.ReadAllText(Path.Combine(folder, "trial_theme.txt")).Trim();
        Note($"relaunch: theme={ThemeNow} (expected orman), selected={Data.Themes.Selected}");
        Check(ThemeNow == "orman", "after relaunch the trial theme is still shown");
        Check(Data.Themes.Trials.TryGetValue(a, out var saved) && saved.Guesses.Count == 1 && !saved.Completed,
            "trial with one guess was not saved across the kill");

        UI.Show(AppScreen.Themes);
        yield return Wait(0.8f);
        yield return Shot("themes_resume_button");
        var resume = Buttons(UI.Get(AppScreen.Themes), "Denemeye Devam Et");
        Check(resume.Count == 1, $"expected 1 'Denemeye Devam Et' button, found {resume.Count}");
        if (resume.Count > 0)
            yield return Press(resume[0], "Denemeye Devam Et");
        yield return Wait(1.5f);
        var game = UI.Game;
        Note($"resumed: theme={ThemeNow} row={game.Grid.CurrentRow} grid guesses={string.Join(",", game.Grid.Guesses)} word={game.Words.TargetWord}");
        Check(ThemeNow == a && game.Mode == PlayMode.ThemeTrial, "resume did not open the trial theme");
        Check(game.Grid.CurrentRow == 1 && game.Grid.Guesses.Count == 1, "resumed board does not show the earlier guess");
        Check(game.Words.TargetWord == saved?.Word, "resumed trial has a different word");
        yield return Shot("trial_resumed");

        // Win.
        yield return Type(game.Grid, game.Words.TargetWord);
        yield return Wait(3.5f);
        yield return Shot("trial_win_result");
        Check(Data.Themes.Trials[a].Completed, "won trial is not marked completed");
        Check(!ThemeManager.Instance.Catalog.CanTry(Data, a), "won trial can still be tried");
        yield return PressPopup("Efekti Göster");
        yield return Wait(0.35f);
        yield return Shot("trial_win_effect");
        yield return Wait(1.5f);
        yield return PressPopup("Temalara Dön");
        yield return Wait(0.8f);
        Note($"after win back: screen={UI.Current} theme={ThemeNow}");
        Check(UI.Current == AppScreen.Themes && ThemeNow == "orman", "back from a won trial did not restore the theme / screen");
        yield return Shot("themes_after_win");

        // Lose a second trial with six wrong guesses.
        string b = new[] { "kalp", "neon", "cini" }.First(id => id != a);
        game.StartThemeTrial(b);
        yield return Wait(1.5f);
        Note($"trial 2: theme={ThemeNow} word={game.Words.TargetWord}");
        Check(game.Words.TargetWord != Data.Themes.Trials[a].Word, "second trial reuses the first trial's word");
        for (int i = 0; i < LevelRules.NormalGuesses; i++)
        {
            yield return Type(game.Grid, WrongGuess(game));
            yield return Wait(2.6f);
        }
        yield return Wait(1.5f);
        yield return Shot("trial_lose_result");
        Check(Data.Themes.Trials[b].Completed, "lost trial is not marked completed");
        yield return PressPopup("Efekti Göster");
        yield return Wait(0.35f);
        yield return Shot("trial_lose_effect");
        yield return Wait(1.5f);
        yield return PressPopup("Temalara Dön");
        yield return Wait(0.8f);
        Check(ThemeNow == "orman", "back from a lost trial did not restore the theme");

        // Third trial: one guess, then leave through Android back / home.
        string c = new[] { "kalp", "neon", "cini" }.First(id => id != a && id != b);
        game.StartThemeTrial(c);
        yield return Wait(1.5f);
        yield return Type(game.Grid, WrongGuess(game));
        yield return Wait(2.8f);
        UI.Show(AppScreen.Home);
        yield return Wait(0.8f);
        Note($"left trial 3 via home: screen={UI.Current} theme={ThemeNow}");
        Check(ThemeNow == "orman", "leaving a trial for Home did not restore the theme");
        yield return Shot("home_after_leaving_trial");
        File.WriteAllText(Path.Combine(folder, "trial_themes.txt"), $"{a} {b} {c}");
        Finish(kill: false);
    }

    // ---------- Run 3: saved trial state, unchanged stats, word chain ----------

    private IEnumerator Phase3()
    {
        var ids = File.ReadAllText(Path.Combine(folder, "trial_themes.txt")).Split(' ');
        foreach (var id in ids)
        {
            Data.Themes.Trials.TryGetValue(id, out var t);
            Note($"saved trial {id}: completed={t?.Completed} guesses={t?.Guesses.Count} canTry={ThemeManager.Instance.Catalog.CanTry(Data, id)}");
        }
        Check(Data.Themes.Trials[ids[0]].Completed && Data.Themes.Trials[ids[1]].Completed, "completed trials lost after restart");
        Check(!Data.Themes.Trials[ids[2]].Completed && Data.Themes.Trials[ids[2]].Guesses.Count == 1, "half trial lost after restart");
        File.WriteAllText(Path.Combine(folder, "snapshot_after.json"), Snapshot());
        Note($"after: coins={Data.Coins} theme={ThemeNow}");
        UI.Show(AppScreen.Themes);
        yield return Wait(0.8f);
        yield return Shot("themes_after_restart");
        Check(Buttons(UI.Get(AppScreen.Themes), "Ücretsiz Dene").Count == 0, "a completed trial still offers 'Ücretsiz Dene'");
        Check(Buttons(UI.Get(AppScreen.Themes), "Denemeye Devam Et").Count == 1, "half trial does not offer resume");

        // Shop: the half trial can be resumed there too.
        UI.Show(AppScreen.Shop);
        yield return Wait(0.8f);
        var shopResume = Buttons(UI.Get(AppScreen.Shop), "Denemeye Devam Et");
        Check(shopResume.Count == 1, $"shop shows {shopResume.Count} resume buttons");
        if (shopResume.Count > 0) Reveal(shopResume[0]);
        yield return Wait(0.3f);
        yield return Shot("shop_trial_resume");

        // Tile markers off, then on, on a Neon board.
        GameSettings.ShowTileMarkers = false;
        UI.Show(AppScreen.Settings);
        yield return Wait(0.6f);
        yield return Shot("settings_markers_off");
        ThemeManager.Instance.Preview("neon");
        Data.Journey(GameLanguage.Turkish).CurrentGuesses.Clear();
        UI.Menu.OnPlayJourney();
        yield return Wait(1.2f);
        yield return Type(UI.Game.Grid, WrongGuess(UI.Game));
        yield return Wait(2.8f);
        yield return Shot("neon_markers_off");
        GameSettings.ShowTileMarkers = true;
        UI.Show(AppScreen.Home);
        Data.Journey(GameLanguage.Turkish).CurrentGuesses.Clear();
        UI.Menu.OnPlayJourney();
        yield return Wait(1.2f);
        yield return Type(UI.Game.Grid, WrongGuess(UI.Game));
        yield return Wait(2.8f);
        yield return Shot("neon_markers_on");
        Effects.WinBurst(UI.Game.Grid.GridRect, ThemeManager.Instance.Current);
        yield return Wait(0.4f);
        yield return Shot("neon_effect");
        UI.Show(AppScreen.Home);
        ThemeManager.Instance.Preview("cini");
        yield return Wait(0.5f);
        Effects.WinBurst((RectTransform)UI.Get(AppScreen.Home).transform, ThemeManager.Instance.Current);
        yield return Wait(0.5f);
        yield return Shot("cini_effect");
        ThemeManager.Instance.EndPreview();
        Data.Journey(GameLanguage.Turkish).CurrentGuesses.Clear();

        // Finish the half trial from the Shop and buy the theme with coins from the result window.
        string half = ids[2];
        int coinsBefore = Data.Coins;
        UI.Show(AppScreen.Shop);
        yield return Wait(0.6f);
        var again = Buttons(UI.Get(AppScreen.Shop), "Denemeye Devam Et");
        if (again.Count > 0)
            yield return Press(again[0], "Denemeye Devam Et");
        yield return Wait(1.5f);
        for (int i = UI.Game.Grid.CurrentRow; i < LevelRules.NormalGuesses; i++)
        {
            yield return Type(UI.Game.Grid, WrongGuess(UI.Game));
            yield return Wait(2.6f);
        }
        yield return Wait(1.5f);
        yield return Shot("trial_result_buy");
        var price = ThemeManager.Instance.Catalog.Get(half).CoinPrice;
        yield return PressPopup(price.ToString());
        yield return Wait(1f);
        Note($"bought {half}: owned={ThemeManager.Instance.Catalog.IsOwned(Data, half)} selected={Data.Themes.Selected} theme={ThemeNow} screen={UI.Current} coins {coinsBefore}->{Data.Coins}");
        Check(ThemeManager.Instance.Catalog.IsOwned(Data, half) && Data.Themes.Selected == half && ThemeNow == half,
            "buying from the trial result did not unlock and select the theme");
        Check(UI.Current == AppScreen.Shop, "after buying, not back on the Shop");
        Check(Data.Coins == coinsBefore - price, "coin price not charged exactly once");
        yield return Shot("shop_after_trial_buy");
        // Undo for the next tour run.
        Data.Themes.Owned.Remove(half);
        ThemeManager.Instance.Apply("orman");
        Data.Coins = coinsBefore;
        SaveStore.Instance.MarkDirty();

        // The Free Play card says "new" until Word Chain is opened.
        Data.Onboarding.WordChainSeen = false;
        UI.Show(AppScreen.Settings);
        UI.Show(AppScreen.Home);
        yield return Wait(0.6f);
        Check(Buttons(UI.Get(AppScreen.Home), "Yeni: Kelime Zinciri").Count >= 1, "Free Play card does not mention the new Word Chain");
        yield return Shot("home_new_chain");

        yield return WordChain();
        UI.Show(AppScreen.Home);
        yield return Wait(0.4f);
        Check(Data.Onboarding.WordChainSeen && Buttons(UI.Get(AppScreen.Home), "Yeni: Kelime Zinciri").Count == 0, "'new' note stays after opening Word Chain");
        Finish(kill: false);
    }

    private IEnumerator OpenModes()
    {
        UI.Show(AppScreen.Home);
        yield return Wait(0.6f);
        var free = Buttons(UI.Get(AppScreen.Home), "OYUN MODLARI");
        Check(free.Count >= 1, "no 'Oyun Modları' card on Home");
        if (free.Count > 0)
            yield return Press(free[0], "OYUN MODLARI");
        yield return Wait(0.8f);
    }

    private string ChainWord(WordChainScreen screen, WordChainRound round)
    {
        var answers = Field<ILookup<char, string>>(screen, "answersByLetter");
        foreach (var word in answers[round.NextLetter])
            if (!round.Words.Contains(word) && answers[word[word.Length - 1]].Any(reply =>
                reply != word && !round.Words.Contains(reply)))
                return word;
        return null;
    }

    private IEnumerator TypeChain(WordChainScreen screen, string word)
    {
        for (int i = 0; i < word.Length; i++)
        {
            var key = System.Array.Find(screen.GetComponentsInChildren<Button>(), b => b.name == word[i].ToString());
            yield return Press(key, word[i].ToString());
        }
        yield return Press(Buttons(screen, "Ekle")[0], "Ekle");
    }

    private IEnumerator WordChain()
    {
        Data.WordChain.DailyDay = null; // fresh daily attempt on every tour run
        UI.Show(AppScreen.Home);
        yield return Wait(0.8f);
        Check(Buttons(UI.Get(AppScreen.Home), "Kelime Zinciri").Count == (Data.Onboarding.WordChainSeen ? 0 : 1), "Kelime Zinciri should no longer be a Home button");
        yield return OpenModes();
        yield return Shot("game_modes_popup");
        Check(Buttons(GameObject.Find("Popups").transform, "Klasik").Count == 0, "Klasik should be gone from Game Modes");
        yield return PressPopup("Sonsuz");
        yield return Wait(0.8f);
        Check(UI.Current == AppScreen.WordChain, "Sonsuz button did not open Word Chain");
        var screen = (WordChainScreen)UI.Get(AppScreen.WordChain);
        var round = Field<WordChainRound>(screen, "round");
        Check(round != null && round.Mode == WordChainMode.Endless, "Sonsuz did not start an endless round straight away");
        yield return Shot("chain_start");
        Check(Field<string>(screen, "draft") == "", "draft should be empty before typing");
        string next = ChainWord(screen, round);
        Check(next != null, "no valid continuation");
        if (next != null)
        {
            yield return TypeChain(screen, next);
            Check(round.Words.Count == 2 && round.Words[1] == next, "on-screen keyboard submission failed");
            yield return Shot("chain_added");
        }

        // Versus: keyboard locks while the computer thinks, then the 15 s clock resets.
        int losses = Data.WordChain.VersusLosses;
        yield return OpenModes();
        yield return PressPopup("Bilgisayara");
        yield return Wait(0.6f);
        round = Field<WordChainRound>(screen, "round");
        Check(round != null && round.Mode == WordChainMode.Versus, "versus did not start");
        yield return Wait(2f);
        Check(round.Seconds < 15, "versus clock not running");
        next = ChainWord(screen, round);
        if (next != null)
        {
            yield return TypeChain(screen, next);
            var keyboard = Field<CanvasGroup>(screen, "keyboardInput");
            Check(round.ComputerTurn && !keyboard.interactable, "keyboard not locked during the computer's turn");
            yield return Shot("chain_versus_thinking");
            yield return Wait(2f);
            Check(!round.ComputerTurn && keyboard.interactable && round.Words.Count == 3, "computer did not answer");
            // The computer answers 0.8-1.5 s in and the clock runs again from 15 until this check.
            Check(round.Seconds > 12.5f, $"clock not reset to 15 (was {round.Seconds:0.0})");
            yield return Shot("chain_versus_reply");
        }
        UI.Show(AppScreen.Home);
        yield return Wait(0.3f);
        Check(Data.WordChain.VersusLosses == losses + 1, "leaving a versus match did not count as a loss");

        // Daily: one attempt, the second tap shows the result and Share.
        yield return OpenModes();
        yield return PressPopup("Günlük Zincir");
        yield return Wait(0.6f);
        round = Field<WordChainRound>(screen, "round");
        Check(round != null && round.Mode == WordChainMode.Daily, "daily did not start");
        Check(!Buttons(screen, "İpucu").Exists(b => b.gameObject.activeInHierarchy), "hint visible in daily");
        yield return Shot("chain_daily");
        var onDisk = SaveSerializer.Deserialize(System.IO.File.ReadAllText(System.IO.Path.Combine(Application.persistentDataPath, "save.json")));
        Check(onDisk.WordChain.DailyDay == null, "daily attempt used before the first valid word");
        next = ChainWord(screen, round);
        yield return TypeChain(screen, next);
        onDisk = SaveSerializer.Deserialize(System.IO.File.ReadAllText(System.IO.Path.Combine(Application.persistentDataPath, "save.json")));
        Check(onDisk.WordChain.DailyDay == DailyWord.DayNumber(System.DateTime.Now), "daily attempt not on disk after the first valid word");
        UI.Back();
        yield return Wait(0.5f);
        yield return PressPopup(L.Get("word_chain_daily_exit_confirm"));
        yield return Wait(0.5f);
        UI.Popups.CloseAll();
        yield return OpenModes();
        Check(Buttons(GameObject.Find("Popups").transform, "Yarın yeni zincir").Count == 1, "popup does not show the daily as used");
        yield return Shot("game_modes_daily_used");
        yield return PressPopup("Günlük Zincir");
        yield return Wait(0.6f);
        Check(Field<WordChainRound>(screen, "round") == null && Buttons(screen, "PAYLAŞ").Count == 1, "second daily tap should show the result with Share");
        string share = L.Get("word_chain_daily_share", Data.WordChain.DailyDay, Data.WordChain.DailyLength, Data.WordChain.DailyScore, ShareText.StoreUrl);
        Note("daily share: " + share.Replace('\n', '|'));
        yield return Shot("chain_daily_done");

        // Small 16:9 phone, timed.
        yield return OpenModes();
        yield return PressPopup("Süreli");
        Screen.SetResolution(540, 960, false);
        yield return Wait(1f);
        yield return Shot("chain_small");
        yield return OpenModes();
        yield return Shot("game_modes_small");
        UI.Show(AppScreen.Home);
        yield return Wait(0.6f);
        var homeScroll = UI.Get(AppScreen.Home).GetComponentInChildren<ScrollRect>();
        yield return Shot("home_small_top");
        if (homeScroll != null) homeScroll.verticalNormalizedPosition = 0;
        yield return Wait(0.4f);
        yield return Shot("home_small_bottom");

        // English.
        GameSettings.Language = GameLanguage.English;
        yield return Wait(1f);
        WordChainScreen.Open(WordChainMode.Endless);
        yield return Wait(0.8f);
        var enRound = Field<WordChainRound>((WordChainScreen)UI.Get(AppScreen.WordChain), "round");
        Check(enRound != null && enRound.Mode == WordChainMode.Endless, "English endless round did not start");
        if (enRound != null)
            Note($"english chain starter: {string.Join(",", enRound.Words)}");
        yield return Shot("chain_english");
        UI.Show(AppScreen.Home);
        GameSettings.Language = GameLanguage.Turkish;
    }

    // ---------- helpers ----------


    private string Snapshot()
    {
        var copy = SaveSerializer.Deserialize(SaveSerializer.Serialize(Data));
        copy.Themes.Trials.Clear();
        return SaveSerializer.Serialize(copy);
    }

    private static T Field<T>(object o, string name) =>
        (T)o.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(o);

    private static string WrongGuess(GameManager game)
    {
        string target = game.Words.TargetWord;
        var used = new HashSet<string>(game.Grid.Guesses);
        foreach (var w in game.Words.Answers)
        {
            string upper = LanguageInfo.ToUpper(w, game.RoundLanguage);
            if (upper != target && upper.Length == target.Length && !used.Contains(upper))
                return upper;
        }
        return null;
    }

    private static List<Button> Buttons(Component root, string text)
    {
        var list = new List<Button>();
        if (root == null)
            return list;
        foreach (var label in root.GetComponentsInChildren<TMPro.TMP_Text>())
        {
            if (!label.isActiveAndEnabled || label.text.IndexOf(text, StringComparison.CurrentCultureIgnoreCase) < 0)
                continue;
            var b = label.GetComponentInParent<Button>();
            if (b != null && !list.Contains(b))
                list.Add(b);
        }
        return list;
    }

    /// <summary>Scrolls the enclosing list so the element is in the middle of its viewport.</summary>
    private static void Reveal(Component c)
    {
        var scroll = c.GetComponentInParent<ScrollRect>();
        if (scroll == null)
            return;
        Canvas.ForceUpdateCanvases();
        var rt = (RectTransform)c.transform;
        var view = scroll.viewport != null ? scroll.viewport : (RectTransform)scroll.transform;
        Vector3 target = view.TransformPoint(view.rect.center);
        Vector3 here = rt.TransformPoint(rt.rect.center);
        scroll.content.position += new Vector3(0, target.y - here.y, 0);
        scroll.velocity = Vector2.zero;
    }

    /// <summary>Taps the button as a finger would (raycast must reach it).</summary>
    private IEnumerator Press(Button button, string what)
    {
        Reveal(button);
        yield return null;
        var rt = (RectTransform)button.transform;
        var canvas = rt.GetComponentInParent<Canvas>().rootCanvas;
        var cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        Vector2 screen = RectTransformUtility.WorldToScreenPoint(cam, rt.TransformPoint(rt.rect.center));
        var pointer = new PointerEventData(EventSystem.current) { position = screen };
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, hits);
        var top = hits.Count > 0 ? hits[0].gameObject : null;
        var handler = top != null ? ExecuteEvents.GetEventHandler<IPointerClickHandler>(top) : null;
        if (handler != button.gameObject)
        {
            Debug.LogError($"FeatureTour: '{what}' covered by {(top != null ? top.name : "nothing")}; clicking anyway");
            button.onClick.Invoke();
        }
        else
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler);
        yield return Wait(0.2f);
    }

    private IEnumerator PressPopup(string text)
    {
        var popups = GameObject.Find("Popups");
        var found = Buttons(popups != null ? popups.transform : null, text);
        if (found.Count == 0)
        {
            Debug.LogError($"FeatureTour: no popup button '{text}'");
            yield break;
        }
        yield return Press(found[0], text);
    }

    private static IEnumerator Type(GridManager grid, string word)
    {
        if (word == null)
        {
            Debug.LogError("FeatureTour: no word to type");
            yield break;
        }
        foreach (char ch in word)
        {
            grid.AddLetter(ch);
            yield return Wait(0.05f);
        }
        grid.SubmitRow();
    }

    private void Check(bool ok, string message)
    {
        Note((ok ? "PASS " : "FAIL ") + message);
        if (!ok)
            Debug.LogError("FeatureTour FAIL: " + message);
    }

    private void Note(string line) => log.AppendLine(line);

    private int shot;

    private IEnumerator Shot(string name)
    {
        yield return new WaitForEndOfFrame();
        shot++;
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, $"p{phase}_{shot:00}_{name}.png"));
        yield return null;
        yield return null;
    }

    private void Finish(bool kill)
    {
        File.WriteAllText(Path.Combine(folder, $"log{phase}.txt"), log.ToString());
        File.WriteAllText(Path.Combine(folder, $"errors{phase}.txt"), errors.Length == 0 ? "no errors" : errors.ToString());
        if (kill)
            System.Diagnostics.Process.GetCurrentProcess().Kill();
        else
            Application.Quit();
    }

    private static WaitForSecondsRealtime Wait(float s) => new WaitForSecondsRealtime(s);
}
#endif
