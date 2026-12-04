using System;

namespace Wordys.Core
{
    /// <summary>Key sizes for a keyboard row of the given width; "large" keys are taller with tighter gaps.</summary>
    public static class KeyboardMetrics
    {
        public static (float KeyWidth, float KeyHeight, float Side, float Gap) Fit(float width, int maxLetters, bool large)
        {
            float side = large ? 6f : 14f, gap = large ? 7f : 10f;
            float keyWidth = (width - 2 * side - (maxLetters - 1) * gap) / maxLetters;
            float keyHeight = large
                ? Math.Max(135f, Math.Min(185f, keyWidth * 1.75f))
                : Math.Max(110f, Math.Min(150f, keyWidth * 1.42f));
            return (keyWidth, keyHeight, side, gap);
        }
    }
}
