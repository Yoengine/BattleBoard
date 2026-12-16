using System;
using System.Collections.Generic;

namespace ZarDuello.Core
{
    [Flags]
    public enum ComboType
    {
        None = 0,
        Ikili = 1 << 0,       // aynı yüzden 2
        IkiCift = 1 << 1,     // iki farklı ikili
        Uclu = 1 << 2,        // aynı yüzden 3
        Ful = 1 << 3,         // üçlü + ikili
        Dortlu = 1 << 4,      // aynı yüzden 4
        Besli = 1 << 5,       // aynı yüzden 5
        KucukSeri = 1 << 6,   // ardışık 4 değer
        BuyukSeri = 1 << 7    // ardışık 5 değer
    }

    /// <summary>Zar sonuçlarından sembol sayıları ve kombinasyonları çıkarır.</summary>
    public readonly struct DiceResult
    {
        private readonly int[] _counts; // indeks 1..6
        private readonly string _layout; // kahraman zarının sembol dizilimi

        public ComboType Combos { get; }
        public int DiceCount { get; }

        /// <param name="dice">Zarı atan kahramanın zarı (sembol sayımı için); null ise varsayılan dizilim.</param>
        public DiceResult(IReadOnlyList<DiceFace> faces, HeroDice dice = null)
        {
            _layout = dice?.Layout ?? HeroDice.DefaultLayout;
            _counts = new int[7];
            foreach (var f in faces) _counts[(int)f]++;
            DiceCount = faces.Count;
            Combos = Evaluate(_counts);
        }

        public int Count(DiceFace face) => _counts[(int)face];

        /// <summary>Kahraman zarında bu sembolden kaç tane var (dizilim kahramana göre).</summary>
        public int Count(DiceSymbol s)
        {
            int n = 0;
            for (int i = 1; i <= 6; i++) if (DiceSymbols.Of((DiceFace)i, _layout) == s) n += _counts[i];
            return n;
        }

        /// <summary>En çok tekrar eden sembolün adedi.</summary>
        public int MaxOfASymbol =>
            Math.Max(Math.Max(Count(DiceSymbol.A), Count(DiceSymbol.B)), Math.Max(Count(DiceSymbol.C), Count(DiceSymbol.D)));
        public bool Has(ComboType combo) => (Combos & combo) == combo;

        /// <summary>En çok tekrar eden yüzün adedi.</summary>
        public int MaxOfAKind
        {
            get
            {
                int m = 0;
                for (int i = 1; i <= 6; i++) m = Math.Max(m, _counts[i]);
                return m;
            }
        }

        public int LongestRun
        {
            get
            {
                int best = 0, run = 0;
                for (int i = 1; i <= 6; i++)
                {
                    run = _counts[i] > 0 ? run + 1 : 0;
                    best = Math.Max(best, run);
                }
                return best;
            }
        }

        private static ComboType Evaluate(int[] counts)
        {
            var c = ComboType.None;
            int pairs = 0;
            bool hasThreeExact = false, hasTwoExact = false;
            int max = 0;
            for (int i = 1; i <= 6; i++)
            {
                int n = counts[i];
                max = Math.Max(max, n);
                if (n >= 2) pairs++;
                if (n == 3) hasThreeExact = true;
                if (n == 2) hasTwoExact = true;
            }

            if (max >= 2) c |= ComboType.Ikili;
            if (pairs >= 2) c |= ComboType.IkiCift;
            if (max >= 3) c |= ComboType.Uclu;
            if (max >= 4) c |= ComboType.Dortlu;
            if (max >= 5) c |= ComboType.Besli;
            if (hasThreeExact && hasTwoExact) c |= ComboType.Ful;

            int best = 0, run = 0;
            for (int i = 1; i <= 6; i++)
            {
                run = counts[i] > 0 ? run + 1 : 0;
                best = Math.Max(best, run);
            }
            if (best >= 4) c |= ComboType.KucukSeri;
            if (best >= 5) c |= ComboType.BuyukSeri;
            return c;
        }

        public static string ComboName(ComboType combo)
        {
            switch (combo)
            {
                case ComboType.Ikili: return "İkili";
                case ComboType.IkiCift: return "İki Çift";
                case ComboType.Uclu: return "Üçlü";
                case ComboType.Ful: return "Ful";
                case ComboType.Dortlu: return "Dörtlü";
                case ComboType.Besli: return "Beşli";
                case ComboType.KucukSeri: return "Küçük Seri";
                case ComboType.BuyukSeri: return "Büyük Seri";
                default: return "-";
            }
        }

        /// <summary>Sonuçtaki en değerli kombinasyonun adı (HUD için).</summary>
        public string BestComboName
        {
            get
            {
                ComboType[] order =
                {
                    ComboType.Besli, ComboType.BuyukSeri, ComboType.Dortlu, ComboType.KucukSeri,
                    ComboType.Ful, ComboType.Uclu, ComboType.IkiCift, ComboType.Ikili
                };
                foreach (var o in order) if (Has(o)) return ComboName(o);
                return "-";
            }
        }
    }
}
