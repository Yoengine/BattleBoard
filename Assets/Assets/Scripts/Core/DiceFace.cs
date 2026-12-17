namespace ZarDuello.Core
{
    /// <summary>Zar yüzleri. Sayısal değer seri (straight) hesabında kullanılır.</summary>
    public enum DiceFace
    {
        Kilic = 1,
        Kalkan = 2,
        Kalp = 3,
        Yildiz = 4,
        Simsek = 5,
        Kurukafa = 6
    }

    /// <summary>
    /// Kahramana özel zarlarda her sayının sembolü. Hangi sayının hangi sembol olduğu
    /// kahramana göre değişir (ör. Adalet Şövalyesi "aaabbc": 1-3 A, 4-5 B, 6 C).
    /// </summary>
    public enum DiceSymbol { A, B, C, D }

    /// <summary>Kahramana özel zar: sayıların sembol dizilimi ve sembol adları.</summary>
    public sealed class HeroDice
    {
        /// <summary>Varsayılan dizilim: 1-2-3 A, 4-5 B, 6 C.</summary>
        public const string DefaultLayout = "aaabbc";

        public string[] Names { get; }
        /// <summary>1..6 sayılarının sembolleri, ör. "aabbcd".</summary>
        public string Layout { get; }

        public HeroDice(string a, string b, string c) : this(DefaultLayout, a, b, c) { }

        public HeroDice(string layout, params string[] names)
        {
            Layout = layout;
            Names = names;
        }

        public DiceSymbol Of(DiceFace f) => DiceSymbols.Of(f, Layout);
        public string Name(DiceSymbol s) => Names[(int)s];
        public string Name(DiceFace f) => Name(Of(f));
        /// <summary>Kısa gösterim: "3 (Kılıç)".</summary>
        public string Label(DiceFace f) => $"{(int)f} ({Name(f)})";
        /// <summary>"1-3 Kılıç, 4-5 Kalp, 6 Şimşek" gibi açıklama.</summary>
        public string Describe()
        {
            var parts = new System.Collections.Generic.List<string>();
            for (int s = 0; s < Names.Length; s++)
            {
                int lo = 0, hi = 0;
                for (int v = 1; v <= 6; v++)
                    if (Layout[v - 1] - 'a' == s) { if (lo == 0) lo = v; hi = v; }
                if (lo == 0) continue;
                parts.Add((lo == hi ? $"{lo}" : $"{lo}-{hi}") + " " + Names[s]);
            }
            return string.Join(", ", parts);
        }
    }

    public static class DiceSymbols
    {
        public static DiceSymbol Of(DiceFace f, string layout = HeroDice.DefaultLayout) =>
            (DiceSymbol)(layout[(int)f - 1] - 'a');
    }

    public static class DiceFaceInfo
    {
        /// <summary>Kahramana özel zarda "3 (Kılıç)", eski zarda yüzün adı.</summary>
        public static string Name(DiceFace face, HeroDice dice) => dice != null ? dice.Label(face) : Name(face);

        public static string Name(DiceFace face)
        {
            switch (face)
            {
                case DiceFace.Kilic: return "Kılıç";
                case DiceFace.Kalkan: return "Kalkan";
                case DiceFace.Kalp: return "Kalp";
                case DiceFace.Yildiz: return "Yıldız";
                case DiceFace.Simsek: return "Şimşek";
                case DiceFace.Kurukafa: return "Kurukafa";
                default: return face.ToString();
            }
        }
    }
}
