#if DEVELOPMENT_BUILD || UNITY_EDITOR || WORDYS_STORE_SHOTS
using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

/// <summary>
/// Automated visual check (development builds only). Started with the command-line flag
/// "-wordysTour <folder>": walks through every screen, plays one round, saves a screenshot
/// of each step and every logged error/exception to errors.txt, then quits.
/// "-wordysStore <folder>" instead takes the Play Store screenshots (9 scenes, Turkish then English,
/// 1080x2340) from a non-development build (BuildScript.BuildWindowsStore), so no watermark shows.
/// </summary>
public class ScreenshotTour : MonoBehaviour
{
    private string folder;
    private bool store;
    private readonly StringBuilder errors = new StringBuilder();
    private int shot;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        var args = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(args, "-wordysTour");
        int j = Array.IndexOf(args, "-wordysStore");
        bool store = j >= 0 && j + 1 < args.Length;
        if (!store && (i < 0 || i + 1 >= args.Length))
            return;

        // Keep going when another window takes the focus (the player pauses by default).
        Application.runInBackground = true;
        var tour = new GameObject("ScreenshotTour").AddComponent<ScreenshotTour>();
        tour.store = store;
        tour.folder = store ? args[j + 1] : args[i + 1];
        Directory.CreateDirectory(tour.folder);
    }

    private void OnEnable() => Application.logMessageReceived += OnLog;
    private void OnDisable() => Application.logMessageReceived -= OnLog;

    private void OnLog(string message, string stack, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            errors.Append('[').Append(type).Append("] ").AppendLine(message).AppendLine(stack);
    }

    /// <summary>The not-enough-coins window and the large keyboard; puts the tour's save back afterwards.</summary>
    private IEnumerator ComfortTour(AppUI ui, Wordys.Core.SaveData data)
    {
        int coins = data.Coins, tokens = data.HintTokens;
        data.Coins = 45;
        data.HintTokens = 0;
        ui.Popups.CloseAll();
        ui.Show(AppScreen.Home);
        ui.Menu.OnPlayJourney();
        yield return Wait(1.5f);
        yield return Shot("hint_prices");
        FindFirstObjectByType<GameHud>().RevealButton.onClick.Invoke();
        yield return Wait(0.8f);
        yield return Shot("hint_no_coins");
        ui.Popups.CloseAll();
        ui.Show(AppScreen.Themes);
        yield return Wait(0.5f);
        NoCoinsPopup.ForPurchase(800);
        yield return Wait(0.8f);
        yield return Shot("theme_no_coins");
        ui.Popups.CloseAll();
        ui.Popups.Show<UnlockPopup>(p => p.Setup(L.Get("shield_name"), L.Get("shield_offer"),
            Wordys.Core.EconomyConfig.Default.StreakShieldCost, () => false, "streak_shield", () => { }, Icon.Gift, Color.yellow));
        yield return Wait(0.8f);
        yield return Shot("shield_no_coins");
        ui.Popups.CloseAll();
        ui.Popups.Show<ExtraGuessPopup>(p => p.Setup(Wordys.Core.EconomyConfig.Default.ExtraGuessCost, false,
            () => false, done => done(false), () => { }));
        yield return Wait(0.8f);
        yield return Shot("extra_guess_no_coins");
        ui.Popups.CloseAll();
        ui.Popups.Show<HowToPlayPopup>();
        yield return Wait(2.5f);
        yield return Shot("how_to_play_hints");
        ui.Popups.CloseAll();
        ui.Show(AppScreen.Home);
        ui.Menu.OnPlayJourney();
        yield return Wait(1f);
        GameSettings.LargeKeys = true;
        yield return Wait(0.8f);
        yield return Shot("game_large_keys");
        ui.Show(AppScreen.Settings);
        yield return Wait(0.6f);
        yield return Shot("settings_large_keys");
        ui.Show(AppScreen.WordChain);
        yield return Wait(1.5f);
        yield return Shot("chain_large_keys");
        ui.Popups.CloseAll();
        GameSettings.LargeKeys = false;
        data.Coins = coins;
        data.HintTokens = tokens;
        ui.Show(AppScreen.Home);
        yield return Wait(0.5f);
        ui.Popups.CloseAll();
    }

    private IEnumerator Start()
    {
        if (store)
        {
            yield return StoreShots();
            yield break;
        }
        yield return Wait(2f);
        var ui = AppUI.Instance;
        var data = SaveStore.Instance.Data;

        ui.Popups.CloseAll();
        ui.Show(AppScreen.Settings);
        ui.Show(AppScreen.Home);
        if (!ui.Popups.Has<DailyRewardPopup>())
            ui.Popups.Show<DailyRewardPopup>();
        yield return Wait(0.6f);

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

        // A word not in the list: the toast offers to report it, which opens the report window.
        yield return Type(game.Grid, new string('Ğ', target.Length));
        yield return Wait(0.4f);
        yield return Shot("word_report_toast");
        yield return PressToastAction();
        yield return Wait(0.6f);
        yield return Shot("word_report_popup");
        ui.Popups.CloseAll();
        for (int n = 0; n < target.Length; n++)
            game.Grid.RemoveLetter();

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
        ui.Popups.Show<LengthUnlockPopup>(p => p.Setup(5));
        yield return Wait(1.0f);
        yield return Shot("length_unlock_5");
        ui.Popups.CloseAll();
        ui.Popups.Show<LengthUnlockPopup>(p => p.Setup(7));
        yield return Wait(1.0f);
        yield return Shot("length_unlock_7");
        ui.Popups.CloseAll();

        // First-round guide on level 1: suggested guess, colours, hints, then the welcome gift.
        {
            var j = data.Journey(Wordys.Core.GameLanguage.Turkish);
            int keepLevel = j.Level;
            j.Level = 1;
            j.CurrentWord = null;
            j.CurrentGuesses.Clear();
            data.Onboarding.GuideDone = false;
            data.Onboarding.WelcomeGiven = false;
            ThemeManager.Instance.Preview("aydinlik"); // a light theme (Klasik shows everywhere else)
            ui.Show(AppScreen.Home);
            ui.Menu.OnPlayJourney();
            yield return Wait(1.5f);
            yield return Shot("guide_type");
            var round = ui.Game;
            yield return Type(round.Grid, MixedGuess(round));
            yield return Wait(2.8f);
            yield return Shot("guide_colors");
            yield return PressGuideButton();
            yield return Wait(0.6f);
            yield return Shot("guide_keep_going");
            yield return PressGuideButton();
            yield return Type(round.Grid, round.Words.TargetWord);
            yield return Wait(round.Words.TargetWord.Length * 0.25f + 2f);
            yield return Shot("result_welcome");
            ui.Popups.CloseAll();
            ThemeManager.Instance.EndPreview();
            j.Level = keepLevel;
        }

        // Sözlüğüm: a few found words, then a search.
        foreach (var w in new[] { "KALEM", "DENİZ", "BULUT", "ELMAS", "KİTAP" })
            Wordys.Core.Vocabulary.Add(data, Wordys.Core.GameLanguage.Turkish, w);
        ui.Show(AppScreen.Stats);
        yield return Wait(0.4f);
        PressSegment(4);
        yield return Wait(0.6f);
        yield return Shot("stats_dictionary");
        var search = FindFirstObjectByType<TMPro.TMP_InputField>();
        if (search != null)
            search.text = "ka";
        yield return Wait(0.5f);
        yield return Shot("stats_dictionary_search");
        ThemeManager.Instance.Preview("gece");
        yield return Wait(0.6f);
        yield return Shot("stats_dictionary_gece");
        ThemeManager.Instance.EndPreview();
        PressSegment(0);

        yield return WeeklyQuestsTour(ui, data);
        yield return ComfortTour(ui, data);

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
        foreach (var theme in new[] { "klasik_aydinlik", "aydinlik", "defter", "harf", "orman", "okyanus", "gece", "gunbatimi", "uzay", "neon", "cini", "kalp" })
        {
            ThemeManager.Instance.Preview(theme);
            yield return Wait(1f);
            yield return Shot("home_" + theme);
        }
        foreach (var theme in new[] { "klasik_aydinlik", "aydinlik", "defter", "harf", "orman", "okyanus", "gece", "gunbatimi", "uzay", "neon", "cini", "kalp" })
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

        // A short 16:9 phone: the home page scrolls down to the weekly quests card.
        Screen.SetResolution(540, 960, false);
        ui.Show(AppScreen.Settings);
        ui.Show(AppScreen.Home);
        yield return Wait(1f);
        yield return Shot("home_short_top");
        var homeScroll = FindFirstObjectByType<HomeScreen>().GetComponentInChildren<UnityEngine.UI.ScrollRect>();
        if (homeScroll != null)
            homeScroll.verticalNormalizedPosition = 0;
        yield return Wait(0.5f);
        yield return Shot("home_short_bottom");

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

    /// <summary>
    /// Taps the toast's action button as a finger would: a raycast at its centre must hit the button
    /// (anything on top is logged as an error), then the click goes through the event system.
    /// </summary>
    private static IEnumerator PressToastAction()
    {
        var toasts = GameObject.Find("Toasts");
        var button = toasts != null ? toasts.GetComponentInChildren<UnityEngine.UI.Button>() : null;
        if (button == null)
        {
            Debug.LogError("Tour: the word toast has no action button");
            yield break;
        }
        var rt = (RectTransform)button.transform;
        var label = button.GetComponentInChildren<TMPro.TMP_Text>();
        if (label != null && rt.rect.width < label.preferredWidth)
            Debug.LogError($"Tour: toast button {rt.rect.width:0} wide, its label needs {label.preferredWidth:0}");
        var canvas = rt.GetComponentInParent<Canvas>().rootCanvas;
        var cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        Vector2 screen = RectTransformUtility.WorldToScreenPoint(cam, rt.TransformPoint(rt.rect.center));
        var data = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current) { position = screen };
        var hits = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
        UnityEngine.EventSystems.EventSystem.current.RaycastAll(data, hits);
        GameObject top = hits.Count > 0 ? hits[0].gameObject : null;
        var handler = top != null ? UnityEngine.EventSystems.ExecuteEvents.GetEventHandler<UnityEngine.EventSystems.IPointerClickHandler>(top) : null;
        if (handler != button.gameObject)
            Debug.LogError($"Tour: toast button covered by {(top != null ? top.name : "nothing")} at {screen}");
        else
            UnityEngine.EventSystems.ExecuteEvents.Execute(button.gameObject, data, UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
        yield return Wait(0.2f);
    }

    /// <summary>
    /// Play Store screenshots, the eight scenes of docs/gorevler/sohbet-02 in order, in Turkish then English,
    /// a mix of themes (Neon first), from a tidy save (no first-launch guide, no pop-ups opening by themselves).
    /// </summary>
    private IEnumerator StoreShots()
    {
        yield return Wait(2.5f);
        var ui = AppUI.Instance;
        var data = SaveStore.Instance.Data;
        data.Onboarding.LanguageChosen = data.Onboarding.GuideDone = data.Onboarding.WelcomeGiven = true;
        data.Settings.TutorialSeen = true;
        data.StarterOfferShown = true;
        data.Coins = 2450;
        data.HintTokens = 3;
        // Selected, not previewed: leaving the Themes screen ends a preview and the PC save's theme would come back.
        ThemeManager.Instance.Apply("klasik");

        foreach (var lang in new[] { Wordys.Core.GameLanguage.Turkish, Wordys.Core.GameLanguage.English })
        {
            GameSettings.Language = lang;
            yield return Wait(1.2f);
            ui = AppUI.Instance;
            string code = Wordys.Core.LanguageInfo.Code(lang);
            var journey = data.Journey(lang);
            journey.Level = 31;
            journey.HighestLevel = Math.Max(journey.HighestLevel, 120); // 6-letter free play unlocked
            journey.CurrentWord = null;
            journey.CurrentGuesses.Clear();
            journey.Hints = new Wordys.Core.RoundHints();
            data.DailyFor(lang).Streak = 12;
            journey.Streak = 12;
            data.FoundWords[code] = new System.Collections.Generic.List<string>(); // only the showcase words
            // Some found words with clear meanings, so My words looks lived in (English saves often have only a few).
            foreach (var w in lang == Wordys.Core.GameLanguage.English
                         ? new[] { "OCEAN", "BRAVE", "DREAM", "SMILE", "RIVER", "HONEY" }
                         : new[] { "ÇİÇEK", "BAHAR", "UMUT", "ORMAN", "DOST", "NEHİR" })
                Wordys.Core.Vocabulary.Add(data, lang, w);
            ui.Popups.CloseAll();

            // 1 · The game: two scored rows and a word being typed.
            ui.Show(AppScreen.Home);
            ui.Menu.OnPlayJourney();
            yield return Wait(1.2f);
            ui.Popups.CloseAll();
            var round = ui.Game;
            string target = round.Words.TargetWord;
            string first = MixedGuess(round);
            if (first != null)
            {
                yield return Type(round.Grid, first);
                yield return Wait(2.6f);
            }
            string second = CloserGuess(round, first);
            if (second != null)
            {
                yield return Type(round.Grid, second);
                yield return Wait(2.6f);
            }
            round.Grid.AddLetter(target[0]);
            round.Grid.AddLetter(target[1]);
            yield return Wait(0.4f);
            // The same board in three themes for the "Play your way" picture (tiles re-skin live).
            foreach (var theme in new[] { "klasik", "kalp", "neon" })
            {
                UseTheme(theme);
                yield return Wait(0.8f);
                yield return Shot(code + "_1_game_" + theme);
            }
            yield return Shot(code + "_1_game");

            // 4 · Meanings: win the round; the result shows the meaning and "added to My words".
            UseTheme("orman");
            yield return Wait(0.6f);
            round.Grid.RemoveLetter();
            round.Grid.RemoveLetter();
            yield return Type(round.Grid, target);
            yield return Wait(target.Length * 0.25f + 2.5f);
            yield return Shot(code + "_4_meaning");
            ui.Popups.CloseAll();

            // 8 · Hints: the next level, one scored row, letters ruled out and one revealed.
            UseTheme("neon");
            ui.Show(AppScreen.Home);
            yield return Wait(0.4f);
            ui.Popups.CloseAll();
            ui.Menu.OnPlayJourney();
            yield return Wait(1.2f);
            ui.Popups.CloseAll();
            round = ui.Game;
            string opener = MixedGuess(round);
            if (opener != null)
            {
                yield return Type(round.Grid, opener);
                yield return Wait(2.6f);
            }
            var hints = FindFirstObjectByType<HintManager>();
            hints.UseEliminate();
            yield return Wait(0.6f);
            hints.UseHint();
            yield return Wait(0.8f);
            yield return Shot(code + "_8_hints");
            data.Coins = 2450;

            // 2 · Daily word with the streak.
            UseTheme("gunbatimi");
            ui.Show(AppScreen.Home);
            yield return Wait(0.6f);
            ui.Popups.CloseAll();
            ui.Popups.Show<DailyArchivePopup>();
            yield return Wait(0.8f);
            yield return Shot(code + "_2_daily");
            ui.Popups.CloseAll();

            // 3 · Journey: the chapter chest opening.
            UseTheme("uzay");
            yield return Wait(0.6f);
            ui.Popups.Show<ChestPopup>(p => p.Setup(Wordys.Core.Chests.ForChapter(2), 2));
            yield return Wait(0.8f);
            FindFirstObjectByType<ChestPopup>().OnBack();
            yield return Wait(2.6f);
            yield return Shot(code + "_3_journey");
            ui.Popups.CloseAll();

            // 5 · Weekly quests: one quest ready, one half way.
            UseTheme("klasik");
            var quests = data.Quests;
            quests.Week = 0;
            Wordys.Core.WeeklyQuests.EnsureWeek(quests, DateTime.Now, Wordys.Core.QuestRewards.HighestLevel(data));
            quests.Entries[0].Progress = Wordys.Core.WeeklyQuests.GetDefinition(quests.Entries[0].Id).Target;
            quests.Entries[1].Progress = Wordys.Core.WeeklyQuests.GetDefinition(quests.Entries[1].Id).Target / 2;
            ui.Show(AppScreen.Settings);
            ui.Show(AppScreen.Home);
            yield return Wait(0.6f);
            ui.Popups.CloseAll();
            ui.Popups.Show<WeeklyQuestsPopup>();
            yield return Wait(0.8f);
            yield return Shot(code + "_5_weekly");
            ui.Popups.CloseAll();

            // 6 · Themes: the player's own list, so the themes granted for the shots go back first.
            UseTheme("klasik");
            foreach (var granted in grantedThemes)
                data.Themes.Owned.Remove(granted);
            grantedThemes.Clear();
            ui.Show(AppScreen.Themes);
            yield return Wait(0.8f);
            yield return Shot(code + "_6_themes");

            // 7 · Free play.
            UseTheme("cini");
            ui.Show(AppScreen.Home);
            yield return Wait(0.6f);
            ui.Popups.CloseAll();
            ui.Popups.Show<GameModesPopup>();
            yield return Wait(0.8f);
            yield return Shot(code + "_7_free_play");
            ui.Popups.CloseAll();

            // 9 · Word Chain: a match against the computer, a few moves in.
            UseTheme("klasik");
            UnityEngine.Random.InitState(lang == Wordys.Core.GameLanguage.English ? 11 : 7); // same starter word every run
            WordChainScreen.Open(Wordys.Core.WordChainMode.Versus);
            yield return Wait(1.2f);
            var chain = (WordChainScreen)ui.Get(AppScreen.WordChain);
            // Same computer moves on every run, so the store picture can be checked once and kept.
            typeof(WordChainScreen).GetField("computerRandom", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .SetValue(chain, new System.Random(lang == Wordys.Core.GameLanguage.English ? 11 : 7));
            for (int move = 0; move < 4; move++)
            {
                var chainRound = Private<Wordys.Core.WordChainRound>(chain, "round");
                string word = chainRound == null || chainRound.Complete ? null : ChainWord(chain, chainRound);
                if (word == null)
                    break;
                foreach (char c in word)
                    chain.SendMessage("TypeLetter", c);
                yield return Wait(0.3f);
                chain.SendMessage("Submit");
                yield return Wait(2.4f); // the computer answers 0.8-1.5 s in
            }
            // The next word half typed, so the entry box shows a word being written.
            var lastRound = Private<Wordys.Core.WordChainRound>(chain, "round");
            string nextWord = lastRound == null || lastRound.Complete ? null : ChainWord(chain, lastRound);
            if (nextWord != null)
                for (int k = 0; k < Math.Min(3, nextWord.Length - 1); k++)
                    chain.SendMessage("TypeLetter", nextWord[k]);
            yield return Wait(1.5f); // let the letter trail effect finish
            yield return Shot(code + "_9_chain");
            ui.Show(AppScreen.Home);
            yield return Wait(0.4f);
            ui.Popups.CloseAll();

            // My words (alternative for 4 if the result shot is too busy).
            UseTheme("klasik");
            ui.Show(AppScreen.Stats);
            yield return Wait(0.4f);
            PressSegment(4);
            yield return Wait(0.6f);
            yield return Shot(code + "_4b_my_words");
            PressSegment(0);
        }

        foreach (var granted in grantedThemes)
            data.Themes.Owned.Remove(granted);
        ThemeManager.Instance.Apply("klasik");
        ThemeManager.Instance.EndPreview();
        GameSettings.Language = Wordys.Core.GameLanguage.Turkish;
        File.WriteAllText(Path.Combine(folder, "errors.txt"), errors.Length == 0 ? "no errors" : errors.ToString());
        yield return Wait(0.5f);
        Application.Quit();
    }

    private readonly System.Collections.Generic.List<string> grantedThemes = new System.Collections.Generic.List<string>();

    /// <summary>Select a theme for a store scene, owning it for the shot (taken back before the Themes screen and at the end).</summary>
    private void UseTheme(string id)
    {
        var owned = SaveStore.Instance.Data.Themes.Owned;
        if (!ThemeManager.Instance.Catalog.IsOwned(SaveStore.Instance.Data, id))
        {
            owned.Add(id);
            grantedThemes.Add(id);
        }
        ThemeManager.Instance.Apply(id);
    }

    private static T Private<T>(object target, string name) =>
        (T)target.GetType().GetField(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(target);

    /// <summary>A 4-6 letter answer for the chain that the computer can still reply to (a showcase chain, not a dead end).</summary>
    private static string ChainWord(WordChainScreen screen, Wordys.Core.WordChainRound round)
    {
        var answers = Private<System.Linq.ILookup<char, string>>(screen, "answersByLetter");
        foreach (var word in answers[round.NextLetter])
            if (word.Length >= 4 && word.Length <= 6 && !System.Linq.Enumerable.Contains(round.Words, word)
                && System.Linq.Enumerable.Any(answers[word[word.Length - 1]], reply => reply != word && !System.Linq.Enumerable.Contains(round.Words, reply)))
                return word;
        return null;
    }

    /// <summary>A second guess sharing more letters with the answer than the first (a board getting close).</summary>
    private static string CloserGuess(GameManager game, string first)
    {
        string target = game.Words.TargetWord;
        string best = null;
        int bestScore = -1;
        foreach (var w in game.Words.Answers)
        {
            string upper = Wordys.Core.LanguageInfo.ToUpper(w, game.RoundLanguage);
            if (upper == target || upper == first || upper.Length != target.Length)
                continue;
            int score = 0;
            foreach (var st in Wordys.Core.GuessScorer.Score(upper, target))
                score += st == Wordys.Core.LetterState.Correct ? 3 : st == Wordys.Core.LetterState.WrongPlace ? 1 : 0;
            if (score > bestScore && score < 3 * target.Length - 3)
            {
                best = upper;
                bestScore = score;
            }
        }
        return best;
    }

    /// <summary>
    /// Weekly quests: a fresh week, one quest ready to claim (three themes), the window, all claimed with the
    /// chest ready, the chest opening, and the card on the week's last day.
    /// </summary>
    private IEnumerator WeeklyQuestsTour(AppUI ui, Wordys.Core.SaveData data)
    {
        var quests = data.Quests;
        quests.Week = 0; // start this week afresh
        Wordys.Core.WeeklyQuests.EnsureWeek(quests, DateTime.Now, Wordys.Core.QuestRewards.HighestLevel(data));
        ui.Popups.CloseAll();
        ui.Show(AppScreen.Settings);
        ui.Show(AppScreen.Home);
        yield return Wait(0.8f);
        yield return Shot("weekly_home_new");

        var defs = new Wordys.Core.QuestDef[3];
        for (int i = 0; i < 3; i++)
            defs[i] = Wordys.Core.WeeklyQuests.GetDefinition(quests.Entries[i].Id);
        quests.Entries[0].Progress = defs[0].Target * 3 / 5;
        quests.Entries[1].Progress = defs[1].Target;
        quests.Entries[2].Progress = 1;
        ui.Show(AppScreen.Settings);
        ui.Show(AppScreen.Home);
        yield return Wait(0.8f);
        yield return Shot("weekly_home_claimable");
        foreach (var theme in new[] { "aydinlik", "gece" })
        {
            ThemeManager.Instance.Preview(theme);
            yield return Wait(0.8f);
            yield return Shot("weekly_home_" + theme);
        }
        ThemeManager.Instance.EndPreview();

        ui.Popups.Show<WeeklyQuestsPopup>();
        yield return Wait(0.8f);
        yield return Shot("weekly_popup");
        // Tap "200 AL" as a finger would.
        yield return PressButtonWithText(FindFirstObjectByType<WeeklyQuestsPopup>(), L.Get("weekly_claim"));
        yield return Wait(1.2f);
        yield return Shot("weekly_popup_claimed");
        ui.Popups.CloseAll();

        foreach (var entry in quests.Entries)
            entry.Progress = Wordys.Core.WeeklyQuests.GetDefinition(entry.Id).Target;
        foreach (var entry in quests.Entries)
            Wordys.Core.QuestRewards.ClaimQuest(data, DateTime.Now, entry.Id);
        ui.Show(AppScreen.Settings);
        ui.Show(AppScreen.Home);
        yield return Wait(0.8f);
        yield return Shot("weekly_home_chest_ready");
        ui.Popups.Show<WeeklyQuestsPopup>();
        yield return Wait(0.8f);
        yield return Shot("weekly_popup_chest");
        yield return PressButtonWithText(FindFirstObjectByType<WeeklyQuestsPopup>(), L.Get("weekly_open_chest"));
        yield return Wait(0.9f);
        FindFirstObjectByType<ChestPopup>()?.OnBack(); // tap the chest
        yield return Wait(2.6f);
        yield return Shot("weekly_chest_open");
        ui.Popups.CloseAll();

        // Last day of the week: Sunday evening of this week.
        var today = DateTime.Today;
        var sunday = today.AddDays(6 - ((int)today.DayOfWeek + 6) % 7).AddHours(20);
        quests.ChestClaimed = false;
        foreach (var entry in quests.Entries)
            entry.Claimed = false;
        ui.Show(AppScreen.Settings);
        ui.Show(AppScreen.Home);
        yield return Wait(0.5f);
        FindFirstObjectByType<WeeklyQuestCard>().Refresh(data, sunday);
        yield return Wait(0.5f);
        yield return Shot("weekly_home_last_day");

        // Home left open past midnight into Monday: the once-a-second check rolls the card to the new week.
        var card = FindFirstObjectByType<WeeklyQuestCard>();
        var monday = sunday.Date.AddDays(1).AddMinutes(1);
        card.RefreshIfDayChanged(data, sunday);
        int week = quests.Week;
        card.RefreshIfDayChanged(data, monday);
        if (quests.Week != week + 1 || quests.Entries.Exists(e => e.Progress > 0 || e.Claimed))
            Debug.LogError($"Tour: weekly card did not roll over at midnight (week {week} -> {quests.Week})");
        yield return Wait(0.5f);
        yield return Shot("weekly_home_next_week");
    }

    /// <summary>Taps the first visible button under root whose label contains the text (raycast-checked like a finger).</summary>
    private static IEnumerator PressButtonWithText(Component root, string text)
    {
        if (root == null)
        {
            Debug.LogError($"Tour: nothing to press '{text}' in");
            yield break;
        }
        foreach (var label in root.GetComponentsInChildren<TMPro.TMP_Text>())
        {
            if (!label.isActiveAndEnabled || !label.text.Contains(text))
                continue;
            var button = label.GetComponentInParent<UnityEngine.UI.Button>();
            if (button == null || !button.interactable)
                continue;
            var rt = (RectTransform)button.transform;
            var canvas = rt.GetComponentInParent<Canvas>().rootCanvas;
            var cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(cam, rt.TransformPoint(rt.rect.center));
            var pointer = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current) { position = screen };
            var hits = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
            UnityEngine.EventSystems.EventSystem.current.RaycastAll(pointer, hits);
            var top = hits.Count > 0 ? hits[0].gameObject : null;
            var handler = top != null ? UnityEngine.EventSystems.ExecuteEvents.GetEventHandler<UnityEngine.EventSystems.IPointerClickHandler>(top) : null;
            if (handler != button.gameObject)
                Debug.LogError($"Tour: button '{text}' covered by {(top != null ? top.name : "nothing")}");
            else
                UnityEngine.EventSystems.ExecuteEvents.Execute(button.gameObject, pointer, UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
            yield return Wait(0.2f);
            yield break;
        }
        Debug.LogError($"Tour: no button with '{text}'");
    }

    private static IEnumerator PressGuideButton()
    {
        var guide = FindFirstObjectByType<FirstRoundGuide>();
        var button = guide != null ? guide.GetComponentInChildren<UnityEngine.UI.Button>() : null;
        if (button != null)
            button.onClick.Invoke();
        yield return Wait(0.2f);
    }

    /// <summary>Taps a tab of the Statistics screen.</summary>
    private static void PressSegment(int index)
    {
        var stats = FindFirstObjectByType<StatsScreen>();
        if (stats == null)
            return;
        foreach (var hl in stats.GetComponentsInChildren<UnityEngine.UI.HorizontalLayoutGroup>())
            if (hl.name == "Segmented")
            {
                hl.transform.GetChild(index).GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
                return;
            }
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
        // Store shots: the 540x1170 window rendered at twice the size, 1080x2340.
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, $"{shot:00}_{name}.png"), store ? 2 : 1);
        yield return null;
        yield return null;
    }

    private static WaitForSecondsRealtime Wait(float s) => new WaitForSecondsRealtime(s);
}
#endif
