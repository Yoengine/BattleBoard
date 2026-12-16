using System;
using System.Collections.Generic;

namespace ZarDuello.Core
{
    /// <summary>Bir yeteneğin zar sonucuna göre ürettiği etki.</summary>
    public struct AbilityOutcome
    {
        public int Damage;
        public int Heal;
        public int Shield;
        public int Poison;
        public int Stun;
        public bool Unblockable;
        /// <summary>Rakip savunma zarı atamaz ama tepki penceresinde savunma kartı oynayabilir.</summary>
        public bool NoDefenceRoll;
        /// <summary>Saldırı bitince (Defence'tan sonra) aynı turda yeni bir atak (Battle) başlar.</summary>
        public bool ExtraAttack;

        public bool TargetsOpponent => Damage > 0 || Poison > 0 || Stun > 0;
    }

    /// <summary>Kahraman yeteneği: zar şartı ve etkisi.</summary>
    public sealed class AbilityDef
    {
        public string Name { get; }
        public string Requirement { get; }
        public string EffectText { get; }
        private readonly Func<DiceResult, bool> _check;
        private readonly Func<DiceResult, AbilityOutcome> _effect;

        public AbilityDef(string name, string requirement, string effectText,
            Func<DiceResult, bool> check, Func<DiceResult, AbilityOutcome> effect)
        {
            Name = name;
            Requirement = requirement;
            EffectText = effectText;
            _check = check;
            _effect = effect;
        }

        public bool IsMet(DiceResult r) => _check(r);
        public AbilityOutcome Resolve(DiceResult r) => _effect(r);
    }

    public sealed class HeroDef
    {
        /// <summary>Kahraman özel bir limit tanımlamazsa Income'da elin tamamlandığı kart sayısı.</summary>
        public const int DefaultHandLimit = 5;

        public string Id { get; }
        public string Name { get; }
        public string Title { get; }
        /// <summary>Seçim ekranında görünen kısa oyun tarzı açıklaması.</summary>
        public string Description { get; }
        public IReadOnlyList<AbilityDef> Abilities { get; }
        /// <summary>Kahramana özel kartlar: ortak başlangıç destesine eklenir.</summary>
        public IReadOnlyList<CardDef> SignatureCards { get; }
        /// <summary>El limiti: Income'da el bu sayıya ulaşana kadar kart çekilir.</summary>
        public int HandLimit { get; }
        /// <summary>Kahramana özel zar sembolleri; null ise eski 6 yüzlü zar (Kılıç, Kalkan…).</summary>
        public HeroDice Dice { get; }

        public HeroDef(string id, string name, string title, string description,
            IReadOnlyList<AbilityDef> abilities, IReadOnlyList<CardDef> signatureCards,
            int handLimit = DefaultHandLimit, HeroDice dice = null)
        {
            Dice = dice;
            HandLimit = handLimit;
            Id = id;
            Name = name;
            Title = title;
            Description = description;
            Abilities = abilities;
            SignatureCards = signatureCards ?? Array.Empty<CardDef>();
        }

        public override string ToString() => Name;
    }

    /// <summary>
    /// Oyunun özgün kahramanları. Her kahramanın 6 yeteneği ve 2 özel kartı vardır.
    /// Sınır Bekçisi dengeli/savunmacı, Kızıl Akıncı saldırgan, Bataklık Cadısı zehir/durum odaklı.
    /// </summary>
    public static class HeroDatabase
    {
        /// <summary>Dengeli ve savunmacı kahraman: kalkan, şifa ve her şeyden biraz.</summary>
        public static readonly HeroDef SinirBekcisi = new HeroDef("sinir_bekcisi", "Sınır Bekçisi", "Dengeli savaşçı",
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

        /// <summary>Saldırgan kahraman: Kılıç ve Şimşek ile yüksek hasar, savunması zayıf.</summary>
        public static readonly HeroDef KizilAkinci = new HeroDef("kizil_akinci", "Kızıl Akıncı", "Saldırgan akıncı",
            "Hep saldırır. Kılıç ve Şimşek ile ağır darbeler vurur ama kendini korumakta zayıftır.", new[]
        {
            new AbilityDef("Yarma", "3+ Kılıç", "4 hasar; 4 Kılıç: 7, 5 Kılıç: 10",
                r => r.Count(DiceFace.Kilic) >= 3,
                r => new AbilityOutcome { Damage = 4 + 3 * (r.Count(DiceFace.Kilic) - 3) }),

            new AbilityDef("Çifte Hücum", "2 Kılıç + 2 Şimşek", "6 hasar",
                r => r.Count(DiceFace.Kilic) >= 2 && r.Count(DiceFace.Simsek) >= 2,
                r => new AbilityOutcome { Damage = 6 }),

            new AbilityDef("Yıldırım Hamlesi", "3+ Şimşek", "3 hasar + Sersemletme (+2 hasar her ek)",
                r => r.Count(DiceFace.Simsek) >= 3,
                r => new AbilityOutcome { Damage = 3 + 2 * (r.Count(DiceFace.Simsek) - 3), Stun = 1 }),

            new AbilityDef("Kan Hırsı", "3+ Kalp", "3 hasar + 2 can (+1 her ek)",
                r => r.Count(DiceFace.Kalp) >= 3,
                r => new AbilityOutcome { Damage = 3, Heal = 2 + (r.Count(DiceFace.Kalp) - 3) }),

            new AbilityDef("Öfke Patlaması", "Ful", "7 hasar",
                r => r.Has(ComboType.Ful),
                r => new AbilityOutcome { Damage = 7 }),

            new AbilityDef("Kızıl Fırtına", "Büyük Seri", "11 hasar, savunulamaz",
                r => r.Has(ComboType.BuyukSeri),
                r => new AbilityOutcome { Damage = 11, Unblockable = true }),
        }, new[] { CardDatabase.SavasNarasi, CardDatabase.HucumEmri });

        /// <summary>Zehir ve durum efekti kahramanı: az doğrudan hasar, uzun vadede yıpratır.</summary>
        public static readonly HeroDef BataklikCadisi = new HeroDef("bataklik_cadisi", "Bataklık Cadısı", "Zehir ustası",
            "Rakibini zehirle ve sersemletmeyle yavaşça eritir. Kurukafa ve Yıldız onun gücüdür.", new[]
        {
            new AbilityDef("Zehirli Nefes", "3+ Kurukafa", "2 Zehir (+1 her ek)",
                r => r.Count(DiceFace.Kurukafa) >= 3,
                r => new AbilityOutcome { Poison = 2 + (r.Count(DiceFace.Kurukafa) - 3) }),

            new AbilityDef("Lanet", "2 Kurukafa + 2 Yıldız", "1 Zehir + Sersemletme",
                r => r.Count(DiceFace.Kurukafa) >= 2 && r.Count(DiceFace.Yildiz) >= 2,
                r => new AbilityOutcome { Poison = 1, Stun = 1 }),

            new AbilityDef("Yıldız Büyüsü", "3+ Yıldız", "2 hasar + Sersemletme (+2 hasar her ek)",
                r => r.Count(DiceFace.Yildiz) >= 3,
                r => new AbilityOutcome { Damage = 2 + 2 * (r.Count(DiceFace.Yildiz) - 3), Stun = 1 }),

            new AbilityDef("Şifalı Otlar", "3+ Kalp", "3 can + 1 Kalkan (+1 can her ek)",
                r => r.Count(DiceFace.Kalp) >= 3,
                r => new AbilityOutcome { Heal = 3 + (r.Count(DiceFace.Kalp) - 3), Shield = 1 }),

            new AbilityDef("Sis Perdesi", "Küçük Seri", "2 hasar + 2 Zehir + 1 Kalkan",
                r => r.Has(ComboType.KucukSeri),
                r => new AbilityOutcome { Damage = 2, Poison = 2, Shield = 1 }),

            new AbilityDef("Kara Veba", "Büyük Seri", "3 hasar + 4 Zehir, savunulamaz",
                r => r.Has(ComboType.BuyukSeri),
                r => new AbilityOutcome { Damage = 3, Poison = 4, Unblockable = true }),
        }, new[] { CardDatabase.ZehirKazani, CardDatabase.KaraBuyu });

        /// <summary>Seçim ekranındaki sırayla tüm kahramanlar.</summary>
        public static readonly IReadOnlyList<HeroDef> All = new[] { SinirBekcisi, KizilAkinci, BataklikCadisi };

        public static HeroDef ById(string id)
        {
            foreach (var h in All) if (h.Id == id) return h;
            return null;
        }
    }
}
