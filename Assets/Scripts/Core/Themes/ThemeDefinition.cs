using System;
using System.Collections.Generic;
using System.Globalization;

namespace Wordys.Core
{
    /// <summary>A colour parsed from "#RRGGBB" or "#RRGGBBAA".</summary>
    public struct Rgba
    {
        public byte R, G, B, A;

        public Rgba(byte r, byte g, byte b, byte a = 255)
        {
            R = r; G = g; B = b; A = a;
        }

        public static Rgba Parse(string hex)
        {
            if (hex == null || hex.Length < 1 || hex[0] != '#' || (hex.Length != 7 && hex.Length != 9))
                throw new FormatException($"Colour must look like #RRGGBB or #RRGGBBAA: '{hex}'");

            byte Part(int i) => byte.Parse(hex.Substring(i, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            try
            {
                return new Rgba(Part(1), Part(3), Part(5), hex.Length == 9 ? Part(7) : (byte)255);
            }
            catch (FormatException)
            {
                throw new FormatException($"Colour has non-hex digits: '{hex}'");
            }
        }
    }

    public class TileStyle
    {
        /// <summary>rounded | circle | square</summary>
        public string Shape = "rounded";
        /// <summary>Corner radius as a fraction of the tile size (rounded only).</summary>
        public float Radius = 0.18f;
        /// <summary>Coloured glow around scored tiles (neon look).</summary>
        public bool Glow;
        /// <summary>
        /// Empty and typed cells: inset (a slot sunk into the board) | outline (a flat cell with a line
        /// in tileBorder, the line turns tileFilledBorder once a letter is typed).
        /// </summary>
        public string Empty = "inset";
        /// <summary>
        /// Played once when a correct letter is revealed: none | highlighter (marker sweeps across) |
        /// flicker (neon sign switching on) | shine (glaze glint) | scan (a scan line runs down).
        /// </summary>
        public string Reveal = "none";
        /// <summary>A letter that is not in the word gets a line through it (notebook look).</summary>
        public bool Strike;
        /// <summary>Cells sit at slightly different angles, like hand-drawn boxes.</summary>
        public bool Wobble;
    }

    public class BackgroundStyle
    {
        /// <summary>solid | gradient</summary>
        public string Type = "solid";
        public Rgba Top;
        /// <summary>Optional middle stop of a gradient (sunset); null = straight from top to bottom.</summary>
        public Rgba? Middle;
        public Rgba Bottom;
    }

    /// <summary>One theme: the whole look of the game (spec §8.1). Loaded from Resources/Themes/{id}.json.</summary>
    public class ThemeDefinition
    {
        public string Id;
        public Dictionary<string, string> Names = new Dictionary<string, string>();

        /// <summary>free | chapter | coins | premium</summary>
        public string UnlockType = "free";
        public int UnlockChapter;
        /// <summary>Coin price; for premium themes 0 means "purchase only".</summary>
        public int CoinPrice;
        public string ProductId;

        public Dictionary<string, Rgba> Colors = new Dictionary<string, Rgba>();
        public TileStyle Tile = new TileStyle();
        public BackgroundStyle Background = new BackgroundStyle();
        /// <summary>How buttons are drawn ("buttons" in the theme file).</summary>
        public ButtonLook Buttons = ButtonLook.Preset("raised");
        /// <summary>Keyboard keys ("keys"); the button look unless the theme gives its own.</summary>
        public ButtonLook Keys = ButtonLook.Preset("raised");
        /// <summary>Scored and typed letter tiles ("tiles"); the button look unless the theme gives its own.</summary>
        public ButtonLook Tiles = ButtonLook.Preset("raised");
        /// <summary>none | leaves | stars | bubbles | night | space | paper | cini | letters | bokeh</summary>
        public string Decor = "none";
        /// <summary>
        /// A second background layer under the decor: none | sunlight | neonGrid | sunset | caustics |
        /// rosette | warp.
        /// </summary>
        public string Backdrop = "none";
        /// <summary>confetti | leaves | sparks</summary>
        public string WinEffect = "confetti";
        /// <summary>soft | wood | synth</summary>
        public string SoundPreset = "soft";

        public string Name(GameLanguage lang)
        {
            if (Names.TryGetValue(LanguageInfo.Code(lang), out var name) && !string.IsNullOrEmpty(name))
                return name;
            foreach (var any in Names.Values)
                return any;
            return Id;
        }

        /// <summary>Colour for a role; magenta if the role is missing (easy to spot on screen).</summary>
        public Rgba Color(string role) =>
            Colors.TryGetValue(role, out var c) ? c : new Rgba(255, 0, 255);
    }
}
