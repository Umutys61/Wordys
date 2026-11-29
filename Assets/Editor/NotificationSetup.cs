using Unity.Notifications;
using UnityEditor;
using UnityEngine;

namespace Wordys.EditorTools
{
    /// <summary>
    /// Registers the notification small icon (white silhouette, Assets/Textures/NotificationIcon.png)
    /// with the Mobile Notifications package and keeps reminders after a phone restart.
    /// Called from BuildScript.ApplyPlayerSettings; also under Wordys/Setup notifications.
    /// </summary>
    internal static class NotificationSetup
    {
        private const string IconPath = "Assets/Textures/NotificationIcon.png";
        public const string SmallIconId = "wordys_small";

        [MenuItem("Wordys/Setup notifications")]
        public static void Apply()
        {
            if (AssetImporter.GetAtPath(IconPath) is TextureImporter importer)
            {
                bool changed = !importer.isReadable || !importer.alphaIsTransparency ||
                               importer.textureCompression != TextureImporterCompression.Uncompressed;
                if (changed)
                {
                    importer.textureType = TextureImporterType.Default;
                    importer.isReadable = true;
                    importer.alphaIsTransparency = true;
                    importer.mipmapEnabled = false;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.SaveAndReimport();
                }
            }

            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (icon == null)
            {
                Debug.LogWarning($"Notification icon missing at {IconPath}.");
                return;
            }
            NotificationSettings.AndroidSettings.RemoveDrawableResource(SmallIconId);
            NotificationSettings.AndroidSettings.AddDrawableResource(SmallIconId, icon, NotificationIconType.Small);
            NotificationSettings.AndroidSettings.RescheduleOnDeviceRestart = true;
        }
    }
}
