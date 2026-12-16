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
        /// <summary>Yetenek uygulanınca bu kadar zar atılır; ExtraAttackCheck sağlanırsa ek atak kazanılır.</summary>
        public int ExtraAttackRollDice;
        public Func<DiceFace[], bool> ExtraAttackCheck;
        /// <summary>Saldıran üzerindeki bir olumsuz efekti (Zehir ya da Sersemletme) kaldırır.</summary>
        public bool RemoveOwnStatus;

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

    /// <summary>Savunma zarlarının sonucu: engel, yansıtma ve savunanın kazandığı can.</summary>
    public struct DefenceOutcome
    {
        public int Block;
        public int Reflect;
        public int Heal;
    }

    /// <summary>Kahramana özel savunma yeteneği: Defence'ta atılan zarlardan sonucu hesaplar.</summary>
    public sealed class DefenceAbilityDef
    {
        public string Name { get; }
        public string Requirement { get; }
        public string EffectText { get; }
        private readonly Func<DiceResult, DefenceOutcome> _effect;

        public DefenceAbilityDef(string name, string requirement, string effectText, Func<DiceResult, DefenceOutcome> effect)
        {
            Name = name; Requirement = requirement; EffectText = effectText; _effect = effect;
        }

        public DefenceOutcome Resolve(DiceResult r) => _effect(r);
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
        /// <summary>Kahramana özel savunma; null ise Kalkan 2 engel, Kılıç 1 yansıtma.</summary>
        public DefenceAbilityDef Defence { get; }

        public HeroDef(string id, string name, string title, string description,
            IReadOnlyList<AbilityDef> abilities, IReadOnlyList<CardDef> signatureCards,
            int handLimit = DefaultHandLimit, HeroDice dice = null, DefenceAbilityDef defence = null)
        {
            Dice = dice;
            Defence = defence;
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
    /// Oyunun özgün kahramanları. Her kahramanın yetenekleri ve 2 özel kartı vardır.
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

        /// <summary>
        /// Saldırgan kahraman, kendine özel zarıyla: 1-2-3 Kılıç, 4-5 Kalp, 6 Şimşek.
        /// Savunma zarı atılamayan vuruşlar ve yeniden saldırı; savunmada Kalp başına can kazanır.
        /// Yetenekler ve sayılar kullanıcının tasarımı (2026-12-16).
        /// </summary>
        public static readonly HeroDef KizilAkinci = new HeroDef("kizil_akinci", "Kızıl Akıncı", "Saldırgan akıncı",
            "Kılıç ve Şimşek ile savunma fırsatı vermeyen akınlar yapar, art arda saldırır. Savunmada Kalplerle can toplar.", new[]
        {
            new AbilityDef("Kanlı Kesik", "2 Kılıç + 2 Şimşek", "4 hasar, rakip savunma zarı atamaz (savunma kartı oynayabilir)",
                r => r.Count(DiceSymbol.A) >= 2 && r.Count(DiceSymbol.C) >= 2,
                r => new AbilityOutcome { Damage = 4, NoDefenceRoll = true }),

            new AbilityDef("Savaş Borusu", "3 Kılıç + 2 Şimşek", "3 zar at: en az biri 5 ya da 6 ise saldırıdan sonra yeniden atak",
                r => r.Count(DiceSymbol.A) >= 3 && r.Count(DiceSymbol.C) >= 2,
                r => new AbilityOutcome { ExtraAttackRollDice = 3, ExtraAttackCheck = SavasBorusuCheck }),

            new AbilityDef("Yara Sarma", "3+ Kalp", "3 can; 4 Kalp: 4 can, 5 Kalp: 6 can. 4 zar aynı sembolse bir efektini kaldırır",
                r => r.Count(DiceSymbol.B) >= 3,
                r => new AbilityOutcome
                {
                    Heal = r.Count(DiceSymbol.B) >= 5 ? 6 : r.Count(DiceSymbol.B) == 4 ? 4 : 3,
                    RemoveOwnStatus = r.MaxOfASymbol >= 4,
                }),

            new AbilityDef("Akın", "Küçük Seri (4 sıralı sayı)", "7 hasar",
                r => r.Has(ComboType.KucukSeri),
                r => new AbilityOutcome { Damage = 7 }),

            new AbilityDef("Kızıl Fırtına", "Büyük Seri (5 sıralı sayı)", "11 hasar",
                r => r.Has(ComboType.BuyukSeri),
                r => new AbilityOutcome { Damage = 11 }),

            new AbilityDef("Öfke Seli", "4 Şimşek", "5 hasar, rakip savunma zarı atamaz, yeniden atak",
                r => r.Count(DiceSymbol.C) >= 4,
                r => new AbilityOutcome { Damage = 5, NoDefenceRoll = true, ExtraAttack = true }),

            new AbilityDef("Kızıl Kıyamet", "5 Şimşek", "17 hasar, rakip savunma zarı atamaz",
                r => r.Count(DiceSymbol.C) >= 5,
                r => new AbilityOutcome { Damage = 17, NoDefenceRoll = true }),
        }, new[] { CardDatabase.SavasNarasi, CardDatabase.HucumEmri },
            dice: new HeroDice("Kılıç", "Kalp", "Şimşek"),
            defence: new DefenceAbilityDef("Diriliş", "3 zar", "Her Kalp için 4 can kazan",
                r => new DefenceOutcome { Heal = 4 * r.Count(DiceSymbol.B) }));

        /// <summary>Savaş Borusu: atılan 3 zardan en az biri 5 ya da 6 ise ek atak (kullanıcıya soruldu, değişebilir).</summary>
        private static bool SavasBorusuCheck(DiceFace[] faces)
        {
            foreach (var f in faces) if ((int)f >= 5) return true;
            return false;
        }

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
