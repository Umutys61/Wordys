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
            }

            var bg = t.Colors["background"];
            t.Background.Top = bg;
            t.Background.Bottom = bg;
            if (root["background"] is JObject background)
            {
                t.Background.Type = (string)background["type"] ?? "solid";
                if (background["top"] != null) t.Background.Top = ParseColor(t.Id, "background.top", (string)background["top"]);
                if (background["bottom"] != null) t.Background.Bottom = ParseColor(t.Id, "background.bottom", (string)background["bottom"]);
            }

            t.Decor = (string)root["decor"] ?? "none";
            t.WinEffect = (string)root["winEffect"] ?? "confetti";
            t.SoundPreset = (string)root["sounds"] ?? "soft";
            return t;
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
