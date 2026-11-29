using System;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Wordys.Core
{
    public class ThemeFormatException : Exception
    {
        public ThemeFormatException(string message, Exception inner = null) : base(message, inner) { }
    }

    /// <summary>
    /// Reads a theme JSON file. Shape:
    /// { "id", "names": {"tr","en"}, "unlock": {"type","chapter","coins","productId"},
    ///   "colors": { role: "#RRGGBB" }, "tile": {"shape","radius","glow"},
    ///   "background": {"type","top","bottom"}, "decor", "winEffect", "sounds" }
    /// </summary>
    public static class ThemeParser
    {
        public static readonly string[] RequiredRoles =
        {
            "background", "surface", "surfaceAlt", "textPrimary", "textSecondary", "accent", "accentText",
            "coin", "danger", "tileEmpty", "tileBorder", "tileFilledBorder", "tileText", "tileCorrect",
            "tileWrongPlace", "tileAbsent", "keyDefault", "keyText", "keyDisabled"
        };

        public static ThemeDefinition Parse(string json)
        {
            JObject root;
            try
            {
                root = JObject.Parse(json ?? "");
            }
            catch (JsonException e)
            {
                throw new ThemeFormatException("Theme is not valid JSON: " + e.Message, e);
            }

            var t = new ThemeDefinition { Id = (string)root["id"] };
            if (string.IsNullOrWhiteSpace(t.Id))
                throw new ThemeFormatException("Theme has no id.");

            if (root["names"] is JObject names)
                foreach (var p in names.Properties())
                    t.Names[p.Name] = (string)p.Value;

            if (root["unlock"] is JObject unlock)
            {
                t.UnlockType = (string)unlock["type"] ?? "free";
                t.UnlockChapter = (int?)unlock["chapter"] ?? 0;
                t.CoinPrice = (int?)unlock["coins"] ?? 0;
                t.ProductId = (string)unlock["productId"];
            }

            var colors = root["colors"] as JObject;
            foreach (var role in RequiredRoles)
            {
                string hex = (string)colors?[role];
                if (hex == null)
                    throw new ThemeFormatException($"Theme '{t.Id}' is missing colour '{role}'.");
                t.Colors[role] = ParseColor(t.Id, role, hex);
            }

            if (root["tile"] is JObject tile)
            {
                t.Tile.Shape = (string)tile["shape"] ?? t.Tile.Shape;
                t.Tile.Radius = (float?)tile["radius"] ?? t.Tile.Radius;
                t.Tile.Glow = (bool?)tile["glow"] ?? false;
                t.Tile.Empty = OneOf(t.Id, "tile.empty", (string)tile["empty"] ?? "inset", "inset", "outline");
                t.Tile.Reveal = OneOf(t.Id, "tile.reveal", (string)tile["reveal"] ?? "none",
                    "none", "highlighter", "flicker", "shine", "scan");
                t.Tile.Strike = (bool?)tile["strike"] ?? false;
                t.Tile.Wobble = (bool?)tile["wobble"] ?? false;
            }

            var bg = t.Colors["background"];
            t.Background.Top = bg;
            t.Background.Bottom = bg;
            if (root["background"] is JObject background)
            {
                t.Background.Type = (string)background["type"] ?? "solid";
                if (background["top"] != null) t.Background.Top = ParseColor(t.Id, "background.top", (string)background["top"]);
                if (background["middle"] != null) t.Background.Middle = ParseColor(t.Id, "background.middle", (string)background["middle"]);
                if (background["bottom"] != null) t.Background.Bottom = ParseColor(t.Id, "background.bottom", (string)background["bottom"]);
            }

            t.Decor = (string)root["decor"] ?? "none";
            t.Backdrop = OneOf(t.Id, "backdrop", (string)root["backdrop"] ?? "none",
                "none", "sunlight", "neonGrid", "sunset", "caustics", "rosette", "warp");
            t.WinEffect = (string)root["winEffect"] ?? "confetti";
            t.SoundPreset = (string)root["sounds"] ?? "soft";

            // "buttons": { "style": "rim", ...optional overrides }; "keys" and "tiles" start from the
            // button look and may name their own style and overrides.
            t.Buttons = ParseLook(t.Id, "buttons", root["buttons"] as JObject, ButtonLook.Preset("raised"));
            t.Keys = ParseLook(t.Id, "keys", root["keys"] as JObject, t.Buttons);
            t.Tiles = ParseLook(t.Id, "tiles", root["tiles"] as JObject, t.Buttons);
            return t;
        }

        private static ButtonLook ParseLook(string id, string field, JObject o, ButtonLook basis)
        {
            if (o == null)
                return basis.Clone();
            string style = (string)o["style"];
            if (style != null && !ButtonLook.IsPreset(style))
                throw new ThemeFormatException($"Theme '{id}' has unknown {field} style '{style}'.");
            var b = style != null ? ButtonLook.Preset(style) : basis.Clone();

            if (o["shape"] != null) b.Shape = OneOf(id, field + ".shape", (string)o["shape"], "rounded", "pill", "chamfer");
            if (o["radius"] != null) b.Radius = (float)o["radius"];
            if (o["edgeScale"] != null) b.EdgeScale = (float)o["edgeScale"];
            if (o["face"] != null) b.Face = OneOf(id, field + ".face", (string)o["face"], "raised", "gradient", "flat", "dark", "translucent");
            if (o["darken"] != null) b.Darken = (float)o["darken"];
            if (o["faceAlpha"] != null) b.FaceAlpha = (float)o["faceAlpha"];
            if (o["gradientTo"] != null) b.GradientTo = ParseColor(id, field + ".gradientTo", (string)o["gradientTo"]);
            if (o["rimWidth"] != null) b.RimWidth = (float)o["rimWidth"];
            if (o["rimColor"] != null) b.RimColor = (string)o["rimColor"];
            if (o["neutralRim"] != null) b.NeutralRim = ParseColor(id, field + ".neutralRim", (string)o["neutralRim"]);
            if (o["insetRim"] != null) b.InsetRim = (float)o["insetRim"];
            if (o["glow"] != null) b.Glow = (float)o["glow"];
            if (o["innerGlow"] != null) b.InnerGlow = (float)o["innerGlow"];
            if (o["shadow"] != null) b.Shadow = OneOf(id, field + ".shadow", (string)o["shadow"], "none", "soft", "hard");
            if (o["gloss"] != null) b.Gloss = (float)o["gloss"];
            if (o["glossShape"] != null) b.GlossShape = OneOf(id, field + ".glossShape", (string)o["glossShape"], "top", "spot");
            if (o["text"] != null) b.Text = OneOf(id, field + ".text", (string)o["text"], "none", "glow", "shadow", "outline");
            if (o["tintText"] != null) b.TintText = (bool)o["tintText"];
            if (o["wood"] != null) b.Wood = (bool)o["wood"];
            if (o["ornaments"] != null) b.Ornaments = (bool)o["ornaments"];
            if (o["tilt"] != null) b.Tilt = (float)o["tilt"];
            return b;
        }

        private static string OneOf(string id, string field, string value, params string[] allowed)
        {
            if (Array.IndexOf(allowed, value) < 0)
                throw new ThemeFormatException($"Theme '{id}' {field}: '{value}' is not one of {string.Join(", ", allowed)}.");
            return value;
        }

        private static Rgba ParseColor(string id, string role, string hex)
        {
            try
            {
                return Rgba.Parse(hex);
            }
            catch (FormatException e)
            {
                throw new ThemeFormatException($"Theme '{id}' colour '{role}': {e.Message}", e);
            }
        }
    }
}
