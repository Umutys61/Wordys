using System.Linq;

namespace Wordys.Core
{
    /// <summary>
    /// A brand-new player whose phone is in light mode starts in the light classic theme. Looked at once;
    /// nobody who has already played or picked a theme is touched, and the phone is not followed later.
    /// </summary>
    public static class StartTheme
    {
        public const string LightId = "klasik_aydinlik";

        /// <param name="phoneIsLight">null when the device cannot say.</param>
        /// <returns>True when the save changed (it has to be written).</returns>
        public static bool Apply(SaveData d, bool? phoneIsLight)
        {
            if (d.Settings.StartThemeChecked)
                return false;
            d.Settings.StartThemeChecked = true;
            bool fresh = !d.Settings.TutorialSeen && !d.Onboarding.GuideDone && !d.Onboarding.WordChainSeen &&
                         d.Themes.Selected == ThemeCatalog.DefaultId &&
                         d.Journeys.Values.All(j => j == null || j.Level <= 1 && j.Played == 0);
            if (fresh && phoneIsLight == true)
                d.Themes.Selected = LightId;
            return true;
        }
    }
}
