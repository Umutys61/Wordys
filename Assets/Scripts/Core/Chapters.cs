namespace Wordys.Core
{
    public class ChapterInfo
    {
        public int Number;
        public string NameTr;
        public string NameEn;
        /// <summary>Chapter accent colour as #RRGGBB; the same on every theme.</summary>
        public string Color;

        public string Name(GameLanguage lang) => lang == GameLanguage.Turkish ? NameTr : NameEn;
    }

    /// <summary>
    /// Chapter names and accent colours (spec §5.2). Twenty names repeat for the endless journey,
    /// with a Roman numeral from the second round on ("Orman Yolu II").
    /// </summary>
    public static class Chapters
    {
        private static readonly (string tr, string en, string color)[] Names =
        {
            ("İlk Harfler",       "First Letters",      "#1FB57F"),
            ("Sessiz Köy",        "Quiet Village",      "#E8894A"),
            ("Rüzgârlı Tepe",     "Windy Hill",         "#3FA7D6"),
            ("Orman Yolu",        "Forest Path",        "#4E9F3D"),
            ("Kayıp Göl",         "Hidden Lake",        "#2EB8B0"),
            ("Taş Köprü",         "Stone Bridge",       "#8A7BD8"),
            ("Bulut Vadisi",      "Cloud Valley",       "#5C8DF0"),
            ("Eski Kütüphane",    "Old Library",        "#C0874F"),
            ("Mercan Kıyısı",     "Coral Coast",        "#F06A7A"),
            ("Kum Fırtınası",     "Sandstorm",          "#E0A526"),
            ("Fener Adası",       "Lighthouse Isle",    "#E35D4F"),
            ("Buzul Geçidi",      "Glacier Pass",       "#4FB3E8"),
            ("Yıldız Gözlemevi",  "Star Observatory",   "#7A6CF0"),
            ("Çınar Meydanı",     "Plane Tree Square",  "#6FA83A"),
            ("Volkan Ağzı",       "Volcano Rim",        "#E5533D"),
            ("Gizli Bahçe",       "Secret Garden",      "#D16BC4"),
            ("Rüya Çarşısı",      "Dream Bazaar",       "#B06AE0"),
            ("Şimşek Dağı",       "Thunder Peak",       "#D9B31F"),
            ("Ay Limanı",         "Moon Harbour",       "#5A7BD6"),
            ("Kelime Kalesi",     "Word Castle",        "#C9A13B"),
        };

        private static readonly string[] Roman = { "", " II", " III", " IV", " V", " VI", " VII", " VIII", " IX", " X" };

        public static int Count => Names.Length;

        public static ChapterInfo Get(int chapter)
        {
            if (chapter < 1)
                chapter = 1;
            int index = (chapter - 1) % Names.Length;
            int round = (chapter - 1) / Names.Length;
            string suffix = round < Roman.Length ? Roman[round] : " " + (round + 1);
            var n = Names[index];
            return new ChapterInfo
            {
                Number = chapter,
                NameTr = n.tr + suffix,
                NameEn = n.en + suffix,
                Color = n.color
            };
        }
    }
}
