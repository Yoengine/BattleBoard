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
    /// Kahramana özel zarlarda her sayının sembolü: 1-2-3 → A, 4-5 → B, 6 → C.
    /// Sembollerin adı ve görseli kahramana göre değişir (HeroDice).
    /// </summary>
    public enum DiceSymbol { A, B, C }

    /// <summary>Kahramana özel zarın sembol adları (ör. A = Kılıç, B = Kalkan, C = Ateş).</summary>
    public sealed class HeroDice
    {
        public string[] Names { get; }
        public HeroDice(string a, string b, string c) { Names = new[] { a, b, c }; }

        public string Name(DiceSymbol s) => Names[(int)s];
        public string Name(DiceFace f) => Name(DiceSymbols.Of(f));
        /// <summary>Kısa gösterim: "3 (Kılıç)".</summary>
        public string Label(DiceFace f) => $"{(int)f} ({Name(f)})";
    }

    public static class DiceSymbols
    {
        public static DiceSymbol Of(DiceFace f)
        {
            int v = (int)f;
            return v <= 3 ? DiceSymbol.A : v <= 5 ? DiceSymbol.B : DiceSymbol.C;
        }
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
