using Newtonsoft.Json;

namespace Wordys.Core
{
    public static class SaveSerializer
    {
        private static readonly JsonSerializerSettings Settings = new JsonSerializerSettings
        {
            // Replace default-initialised lists (e.g. Owned = {"klasik"}) instead of appending to them.
            ObjectCreationHandling = ObjectCreationHandling.Replace,
            MissingMemberHandling = MissingMemberHandling.Ignore,
            NullValueHandling = NullValueHandling.Include,
            Formatting = Formatting.Indented
        };

        public static string Serialize(SaveData data) => JsonConvert.SerializeObject(data, Settings);

        /// <summary>Returns null when the text is empty or not a valid save.</summary>
        public static SaveData Deserialize(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return null;
            try
            {
                return JsonConvert.DeserializeObject<SaveData>(json, Settings)?.Repair();
            }
            catch (JsonException)
            {
                return null;
            }
        }
    }
}
