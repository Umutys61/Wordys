using System.Collections.Generic;

namespace Wordys.Core
{
    /// <summary>
    /// How a theme draws its buttons, keyboard keys and letter tiles (each theme has its own character).
    /// A theme file names a preset ("buttons": { "style": "rim" }) and may override a few values.
    /// Colours come from the element's role (accent, coin, tileCorrect...), so presets work in any palette.
    /// </summary>
    public class ButtonLook
    {
        public string Style = "raised";

        /// <summary>rounded | pill | chamfer (cut corners)</summary>
        public string Shape = "rounded";
        /// <summary>Corner radius as a fraction of the height (rounded only).</summary>
        public float Radius = 0.3f;
        /// <summary>Bottom edge depth relative to the element's usual edge (0 = flat on the page).</summary>
        public float EdgeScale = 1f;

        /// <summary>raised (current glossy look) | gradient | flat | dark | translucent</summary>
        public string Face = "raised";
        /// <summary>Dark faces: how far coloured fills move towards black (0..1).</summary>
        public float Darken;
        /// <summary>Translucent faces: fill opacity.</summary>
        public float FaceAlpha = 1f;
        /// <summary>Horizontal gradient: coloured buttons fade from their role colour into this colour.</summary>
        public Rgba? GradientTo;

        /// <summary>Line around the face, in canvas units (0 = none).</summary>
        public float RimWidth;
        /// <summary>role | light | dark | ink | #RRGGBB</summary>
        public string RimColor = "role";
        /// <summary>Rim colour for neutral (grey) elements; null = derived from the element's colour.</summary>
        public Rgba? NeutralRim;
        /// <summary>A second thin light line this far inside the face (ceramic double frame); 0 = none.</summary>
        public float InsetRim;

        /// <summary>Soft halo in the element's colour around big buttons and scored tiles (alpha).</summary>
        public float Glow;
        /// <summary>Glow just inside the rim (alpha).</summary>
        public float InnerGlow;
        /// <summary>none | soft | hard (offset ink shadow, like a sticker)</summary>
        public string Shadow = "none";

        /// <summary>White gloss strength (alpha) and where it sits: top (upper half) | spot (bubble highlight).</summary>
        public float Gloss;
        public string GlossShape = "top";

        /// <summary>Label effect: none | glow | shadow | outline</summary>
        public string Text = "none";
        /// <summary>Coloured elements: text tinted towards the element colour (rim / neon looks) instead of plain white.</summary>
        public bool TintText;

        /// <summary>Wood grain on neutral buttons and keys.</summary>
        public bool Wood;
        /// <summary>Little stars at both ends of big buttons.</summary>
        public bool Ornaments;
        /// <summary>Hero button tilt in degrees (sticker look).</summary>
        public float Tilt;

        private static readonly Dictionary<string, System.Func<ButtonLook>> Presets = new Dictionary<string, System.Func<ButtonLook>>
        {
            // The original Kabarık 3D look (glossy face, darker bottom edge, crisp outline).
            ["raised"] = () => new ButtonLook { Style = "raised", Face = "raised", Gloss = 0.15f },
            // F5 · glowing rim: dark fill, bright coloured line, glow, glowing text.
            ["rim"] = () => new ButtonLook
            {
                Style = "rim", Radius = 0.3f, Face = "dark", Darken = 0.86f, RimWidth = 2.5f,
                Glow = 0.45f, InnerGlow = 0.22f, Text = "glow", TintText = true
            },
            // Flat and cheerful: plain colour, thick bottom edge, no gloss.
            ["flat"] = () => new ButtonLook { Style = "flat", Radius = 0.28f, Face = "flat" },
            // Sticker: ink outline and a hard offset shadow, no bottom edge.
            ["sticker"] = () => new ButtonLook
            {
                Style = "sticker", Radius = 0.14f, EdgeScale = 0f, Face = "flat", RimWidth = 2.5f, RimColor = "ink",
                Shadow = "hard", Tilt = -0.6f
            },
            // Candy: big gloss, thick dark outline, outlined text.
            ["candy"] = () => new ButtonLook
            {
                Style = "candy", Radius = 0.45f, EdgeScale = 1.15f, Face = "gradient", RimWidth = 3f, RimColor = "dark",
                Gloss = 0.5f, Text = "outline"
            },
            // Wood: pill shapes, brown frame, wood grain on neutral elements.
            ["wood"] = () => new ButtonLook
            {
                Style = "wood", Shape = "pill", Face = "gradient", RimWidth = 3f, RimColor = "#5A3A1C",
                NeutralRim = Rgba.Parse("#5A3A1C"), Wood = true, Text = "shadow"
            },
            // Bubble: fully round, light rim, a bright highlight spot, soft glow.
            ["bubble"] = () => new ButtonLook
            {
                Style = "bubble", Shape = "pill", Face = "gradient", RimWidth = 2f, RimColor = "light",
                Glow = 0.4f, Gloss = 0.55f, GlossShape = "spot"
            },
            // Frosted glass: see-through fill, thin light rim, soft glow.
            ["glass"] = () => new ButtonLook
            {
                Style = "glass", Radius = 0.32f, EdgeScale = 0f, Face = "translucent", FaceAlpha = 0.55f,
                RimWidth = 1.5f, RimColor = "light", Glow = 0.3f, Gloss = 0.22f, Text = "shadow"
            },
            // Gradient pill: colour flows sideways into a second colour, warm glow.
            ["gradient"] = () => new ButtonLook
            {
                Style = "gradient", Shape = "pill", Face = "gradient", Glow = 0.35f, Text = "shadow"
            },
            // Sci-fi panels: cut corners, dark fill, coloured line.
            ["scifi"] = () => new ButtonLook
            {
                Style = "scifi", Shape = "chamfer", EdgeScale = 0.6f, Face = "dark", Darken = 0.72f, RimWidth = 2f,
                Glow = 0.3f, Text = "glow", TintText = true
            },
            // Neon tube: almost no fill, thick glowing line.
            ["tube"] = () => new ButtonLook
            {
                Style = "tube", Radius = 0.28f, EdgeScale = 0f, Face = "dark", Darken = 0.9f, FaceAlpha = 0.6f,
                RimWidth = 3f, Glow = 0.7f, InnerGlow = 0.45f, Text = "glow", TintText = true
            },
            // Ceramic tile: glazed face, double frame (dark line + light line inside), little stars.
            ["ceramic"] = () => new ButtonLook
            {
                Style = "ceramic", Radius = 0.14f, EdgeScale = 0.6f, Face = "gradient", RimWidth = 2f, RimColor = "dark",
                InsetRim = 5f, Ornaments = true
            },
        };

        public static IEnumerable<string> PresetNames => Presets.Keys;

        public static bool IsPreset(string style) => style != null && Presets.ContainsKey(style);

        /// <summary>An independent copy (the theme's keys and tiles start from its buttons).</summary>
        public ButtonLook Clone() => (ButtonLook)MemberwiseClone();

        /// <summary>A fresh copy of a preset (unknown names fall back to "raised").</summary>
        public static ButtonLook Preset(string style) =>
            style != null && Presets.TryGetValue(style, out var make) ? make() : Presets["raised"]();
    }
}
