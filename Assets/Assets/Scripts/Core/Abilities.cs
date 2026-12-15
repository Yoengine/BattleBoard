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
        public string Name { get; }
        public string Title { get; }
        public IReadOnlyList<AbilityDef> Abilities { get; }

        public HeroDef(string name, string title, IReadOnlyList<AbilityDef> abilities)
        {
            Name = name;
            Title = title;
            Abilities = abilities;
        }
    }

    /// <summary>Oyunun özgün kahramanları.</summary>
    public static class HeroDatabase
    {
        /// <summary>Dengeli başlangıç kahramanı. Her iki oyuncu da şimdilik bu seti kullanır.</summary>
        public static readonly HeroDef SinirBekcisi = new HeroDef("Sınır Bekçisi", "Dengeli savaşçı", new[]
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
        });
    }
}
