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
    }

    public class BackgroundStyle
    {
        /// <summary>solid | gradient</summary>
        public string Type = "solid";
        public Rgba Top;
        public Rgba Bottom;
        /// <summary>
        /// Background "B · Hafif ışıma": the accent glows softly from the top-left corner and this
        /// colour ("glow", default the accent) from the bottom-right one.
        /// </summary>
        public Rgba Glow;
        /// <summary>0 = no glow, 1 = full ("glowStrength"; light themes use less).</summary>
        public float GlowStrength = 1f;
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
        /// <summary>How buttons, keys and tiles are drawn ("buttons" in the theme file).</summary>
        public ButtonLook Buttons = ButtonLook.Preset("raised");
        /// <summary>none | leaves | stars | bubbles</summary>
        public string Decor = "none";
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
