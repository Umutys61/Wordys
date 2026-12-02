using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Wordys.Core;

/// <summary>
/// "How to play": opens by itself the first time a round starts, and again from the game screen's
/// "?" button. The example tiles teach the colours and symbols used on the board.
/// </summary>
public class HowToPlayPopup : Popup
{
    private struct Example
    {
        public string Word;
        public int Index;
        public LetterState State;
        public string Key;
    }

    private static readonly Example[] Turkish =
    {
        new Example { Word = "KALEM", Index = 0, State = LetterState.Correct, Key = "htp_correct" },
        new Example { Word = "MASAL", Index = 2, State = LetterState.WrongPlace, Key = "htp_wrong_place" },
        new Example { Word = "DOLAP", Index = 4, State = LetterState.NotInWord, Key = "htp_absent" },
    };

    private static readonly Example[] English =
    {
        new Example { Word = "CRANE", Index = 0, State = LetterState.Correct, Key = "htp_correct" },
        new Example { Word = "PLUMB", Index = 2, State = LetterState.WrongPlace, Key = "htp_wrong_place" },
        new Example { Word = "STORY", Index = 3, State = LetterState.NotInWord, Key = "htp_absent" },
    };

    private const float TileSize = 100;

    private readonly RectTransform[] reveal = new RectTransform[3];
    private readonly LetterState[] revealState = new LetterState[3];

    public override void OnBack() => Done();

    public override Color? Accent => (Color)new Color32(0x7A, 0x4F, 0xD6, 255);
    public override Icon? Badge => Icon.Help;

    public override void Build(RectTransform card)
    {
        UIKit.Label(card, L.Get("how_to_play"), UIKit.TitleSize, "textPrimary", style: FontStyles.Bold);
        var app = AppUI.Instance;
        int guesses = app.Current == AppScreen.Game ? app.Game.CurrentMaxGuesses : LevelRules.NormalGuesses;
        UIKit.Label(card, L.Get("htp_intro", guesses), UIKit.BodySize - 2, "textSecondary");

        var examples = GameSettings.Language == GameLanguage.Turkish ? Turkish : English;
        for (int i = 0; i < examples.Length; i++)
        {
            var ex = examples[i];
            var block = UIKit.VStack(card, 10, null, "Example" + i, TextAnchor.MiddleCenter);
            var row = UIKit.HStack(block, 10, null, "Tiles", TextAnchor.MiddleCenter, expandWidth: false);
            UIKit.Size(row, height: TileSize);
            for (int c = 0; c < ex.Word.Length; c++)
            {
                var tile = Tile(row, ex.Word[c]);
                if (c == ex.Index)
                {
                    reveal[i] = tile;
                    revealState[i] = ex.State;
                }
            }
            UIKit.Label(block, L.Get(ex.Key, ex.Word[ex.Index]), UIKit.BodySize - 4, "textPrimary");
        }

        var notes = UIKit.Panel(card, "surfaceAlt", "Notes", Look.Inset, 0.2f);
        var v = notes.gameObject.AddComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(28, 28, 20, 20);
        v.spacing = 12;
        v.childControlWidth = v.childControlHeight = true;
        v.childForceExpandHeight = false;
        UIKit.Label(notes, L.Get("htp_hard", LevelRules.HardGuesses), UIKit.CaptionSize, "textPrimary", TextAlignmentOptions.Left);
        UIKit.Label(notes, L.Get("htp_hints"), UIKit.CaptionSize, "textPrimary", TextAlignmentOptions.Left);

        UIKit.Button(card, L.Get("got_it"), Done, size: BtnSize.Large, icon: Icon.Check);
    }

    /// <summary>Letter tile as it looks typed but not yet checked.</summary>
    private static RectTransform Tile(Transform parent, char letter)
    {
        var tile = UIKit.Rect(parent, letter.ToString());
        var img = tile.gameObject.AddComponent<Image>();
        ThemedGraphic.Attach(tile.gameObject, "tileEmpty", Look.Tile, edge: 8);
        UIKit.Size(img, height: TileSize, width: TileSize);
        var label = UIKit.Label(tile, letter.ToString(), TileSize * 0.55f, "textPrimary", style: FontStyles.Bold);
        UIKit.Stretch((RectTransform)label.transform, 0, 0, 0, 8);
        return tile;
    }

    private void Start()
    {
        // The marked tile in each example flips over to its colour, one after another.
        for (int i = 0; i < reveal.Length; i++)
        {
            var tile = reveal[i];
            LetterState state = revealState[i];
            if (tile == null)
                continue;
            float delay = 0.45f + i * 0.4f;
            Tween.Run(0.14f, Ease.Linear, () => k => tile.localScale = new Vector3(1, 1 - k, 1), () => tile != null, () =>
            {
                tile.GetComponent<ThemedGraphic>().Role = ThemeColors.StateRole(state, "tileEmpty");
                Color ink = ThemeColors.ScoredInk(tile.GetComponent<Image>().color);
                tile.GetComponentInChildren<TMP_Text>().GetComponent<ThemedGraphic>().FixedColor = ink;
                Image marker = null;
                LetterCell.ShowStateMarker(tile, ref marker, state, ink);
                SfxPlayer.Instance?.Play(Sfx.Flip);
                Tween.Run(0.14f, Ease.Linear, () => k => tile.localScale = new Vector3(1, k, 1), () => tile != null);
            }, delay);
        }
    }

    private void Done()
    {
        var data = SaveStore.Instance.Data;
        if (!data.Settings.TutorialSeen)
        {
            data.Settings.TutorialSeen = true;
            SaveStore.Instance.MarkDirty();
        }
        Close();
    }
}
