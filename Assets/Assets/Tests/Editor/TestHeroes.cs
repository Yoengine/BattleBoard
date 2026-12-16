using ZarDuello.Core;

namespace ZarDuello.Tests
{
    /// <summary>
    /// Testlerde kullanılan eski, klasik 6 yüzlü zarlı kahraman (eski Sınır Bekçisi).
    /// Oyunda artık yok; kart ve tur kuralları testleri bilinen yeteneklerle çalışsın diye burada duruyor.
    /// </summary>
    public static class TestHeroes
    {
        /// <summary>Kılıç Darbesi, Kalkan Duvarı, Şifa Işığı, Zehirli Diken, Şimşek Zinciri, Yıldız Fırtınası.</summary>
        public static readonly HeroDef Classic = new HeroDef("sinir_bekcisi", "Sınır Bekçisi", "Dengeli savaşçı",
            "Dengeli ve dayanıklı. Kalkan kurar, can yeniler, fırsatını bekleyip sağlam vurur.", new[]
        {
            new AbilityDef("Kılıç Darbesi", "3+ Kılıç", "3 hasar; 4 Kılıç: 5, 5 Kılıç: 7",
                r => r.Count(DiceFace.Kilic) >= 3,
                r => new AbilityOutcome { Damage = 3 + 2 * (r.Count(DiceFace.Kilic) - 3) }),

            new AbilityDef("Kalkan Duvarı", "3+ Kalkan", "3 Kalkan kazan (+1 her ek), 2 hasar",
                r => r.Count(DiceFace.Kalkan) >= 3,
                r => new AbilityOutcome { Shield = r.Count(DiceFace.Kalkan), Damage = 2 }),

            new AbilityDef("Şifa Işığı", "3+ Kalp", "4 can kazan (+2 her ek Kalp)",
                r => r.Count(DiceFace.Kalp) >= 3,
                r => new AbilityOutcome { Heal = 4 + 2 * (r.Count(DiceFace.Kalp) - 3) }),

            new AbilityDef("Zehirli Diken", "3+ Kurukafa", "2 hasar + 2 Zehir (+1 her ek)",
                r => r.Count(DiceFace.Kurukafa) >= 3,
                r => new AbilityOutcome { Damage = 2, Poison = 2 + (r.Count(DiceFace.Kurukafa) - 3) }),

            new AbilityDef("Şimşek Zinciri", "Küçük Seri", "5 hasar + Sersemletme",
                r => r.Has(ComboType.KucukSeri),
                r => new AbilityOutcome { Damage = 5, Stun = 1 }),

            new AbilityDef("Yıldız Fırtınası", "Büyük Seri", "9 hasar, savunulamaz",
                r => r.Has(ComboType.BuyukSeri),
                r => new AbilityOutcome { Damage = 9, Unblockable = true }),
        }, new[] { CardDatabase.BekciYemini, CardDatabase.SaglamDurus });
    }
}
