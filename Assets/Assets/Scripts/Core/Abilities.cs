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
        /// <summary>Saldıran bu kadar kart çeker.</summary>
        public int Draw;
        /// <summary>Saldıranın kazandığı tokenler (ör. 1 Kervan + 1 Su).</summary>
        public (StatusType Token, int Amount)[] GainTokens;
        /// <summary>Saldıran bu tokenlerden birini seçip kazanır (seçim yetenek seçilirken yapılır).</summary>
        public StatusType[] TokenChoice;
        /// <summary>Rakibe verilen Kasırga.</summary>
        public int Kasirga;
        /// <summary>Yetenek seçilirken elden istenen sayıda kart atılır; her kart bu kadar hasar ekler.</summary>
        public int DiscardDamagePerCard;
        /// <summary>Yetenek uygulanınca bu kadar zar atılır; her zarın sembolü RewardTable'daki ödülü verir.</summary>
        public int RewardRollDice;
        /// <summary>Sembol (A, B, C, D) başına ödül.</summary>
        public RollReward[] RewardTable;

        public bool TargetsOpponent => Damage > 0 || Poison > 0 || Stun > 0 || Kasirga > 0;
    }

    /// <summary>Ödül zarında bir sembolün verdiği: kendine token, kart, bu saldırıya hasar ya da rakibe Kasırga.</summary>
    public struct RollReward
    {
        public StatusType? Token;
        public int Draw;
        public int Damage;
        public int Kasirga;

        public static RollReward Gain(StatusType t) => new RollReward { Token = t };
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
        public int Draw;
    }

    /// <summary>Kahramana özel savunma yeteneği: Defence'ta atılan zarlardan sonucu hesaplar.</summary>
    public sealed class DefenceAbilityDef
    {
        public string Name { get; }
        public string Requirement { get; }
        public string EffectText { get; }
        /// <summary>Defence'ta atılan zar sayısı.</summary>
        public int DiceCount { get; }
        private readonly Func<DiceResult, DefenceOutcome> _effect;

        public DefenceAbilityDef(string name, string requirement, string effectText, Func<DiceResult, DefenceOutcome> effect, int diceCount = 3)
        {
            Name = name; Requirement = requirement; EffectText = effectText; _effect = effect; DiceCount = diceCount;
        }

        public DefenceOutcome Resolve(DiceResult r) => _effect(r);
    }

    /// <summary>Kahramanın pasif özelliği (bir yetenek kutusunu doldurur).</summary>
    public enum PassiveKind
    {
        /// <summary>Kendi attığı bir zarı, 1 kart feda ederek 1 artırır ya da azaltır (1-6 arasında).</summary>
        NudgeDie
    }

    public sealed class PassiveDef
    {
        public string Name { get; }
        public string Text { get; }
        public PassiveKind Kind { get; }
        public PassiveDef(string name, string text, PassiveKind kind) { Name = name; Text = text; Kind = kind; }
    }

    /// <summary>Yetenek seçilirken verilen kararlar: harcanacak tokenler ve seçilen token ödülü.</summary>
    public sealed class AbilityOptions
    {
        /// <summary>Harcanacak Büyü Çemberi sayısı (her biri +4 hasar).</summary>
        public int Circles;
        /// <summary>Ateş tokeni harcansın mı (saldırı 6 ve üstüyse rakip savunma zarı atamaz).</summary>
        public bool Fire;
        /// <summary>TokenChoice olan yetenekte seçilen token.</summary>
        public StatusType? TokenPick;
        /// <summary>DiscardDamagePerCard olan yetenekte atılacak kartların eldeki sıraları.</summary>
        public System.Collections.Generic.List<int> DiscardCards;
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
        /// <summary>Pasif özellik; yoksa null.</summary>
        public PassiveDef Passive { get; }

        public HeroDef(string id, string name, string title, string description,
            IReadOnlyList<AbilityDef> abilities, IReadOnlyList<CardDef> signatureCards,
            int handLimit = DefaultHandLimit, HeroDice dice = null, DefenceAbilityDef defence = null,
            PassiveDef passive = null)
        {
            Passive = passive;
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
    /// Çöl Tüccarı kart ve el odaklı, Adalet Şövalyesi saldırgan, Kara Büyücü token ve zar bükme odaklı.
    /// </summary>
    public static class HeroDatabase
    {
        /// <summary>
        /// Çöl Tüccarı, kendine özel zarıyla: 1-2 Hançer, 3 Altın, 4-5 Vaha, 6 Deve.
        /// Kervan tokeniyle el sınırını büyütür, Su ile her tur can toplar, rakibe Kasırga verip elini küçültür.
        /// Kullanıcının tasarımı (2026-12-17). Eski Sınır Bekçisi'nin yerini aldı (özel kartları onunki).
        /// </summary>
        public static readonly HeroDef ColTuccari = new HeroDef("col_tuccari", "Çöl Tüccarı", "Kervan sahibi",
            "Kervanlarla elini büyütür, kartlarını hasara çevirir, rakibine kasırga gönderip elini küçültür.", new[]
        {
            new AbilityDef("Pazarlık", "3 Altın", "4 hasar; elinden istediğin kadar kart at, her kart +2 hasar",
                r => r.Count(DiceSymbol.B) >= 3,
                r => new AbilityOutcome { Damage = 4, DiscardDamagePerCard = 2 }),

            new AbilityDef("Vaha Molası", "3 Vaha", "1 Kervan ve 1 Su tokeni kazan",
                r => r.Count(DiceSymbol.C) >= 3,
                r => new AbilityOutcome { GainTokens = new[] { (StatusType.Kervan, 1), (StatusType.Su, 1) } }),

            new AbilityDef("Kum Fırtınası", "Küçük Seri (4 sıralı sayı)", "6 hasar, rakibe 1 Kasırga",
                r => r.Has(ComboType.KucukSeri),
                r => new AbilityOutcome { Damage = 6, Kasirga = 1 }),

            new AbilityDef("Büyük Kasırga", "Büyük Seri (5 sıralı sayı)", "8 hasar, rakibe 2 Kasırga",
                r => r.Has(ComboType.BuyukSeri),
                r => new AbilityOutcome { Damage = 8, Kasirga = 2 }),

            new AbilityDef("Kervan Yolu", "4 Deve", "2 hasar, 2 Kervan tokeni kazan",
                r => r.Count(DiceSymbol.D) >= 4,
                r => new AbilityOutcome { Damage = 2, GainTokens = new[] { (StatusType.Kervan, 2) } }),

            new AbilityDef("Büyük Kervan", "5 Deve", "8 hasar, 2 Kervan tokeni kazan",
                r => r.Count(DiceSymbol.D) >= 5,
                r => new AbilityOutcome { Damage = 8, GainTokens = new[] { (StatusType.Kervan, 2) } }),

            new AbilityDef("Hançer Ustası", "3 Hançer + 1 Vaha", "5 hasar ve 1 zar at: Hançer → Su, Altın → rakibe Kasırga, Vaha → +5 hasar, Deve → Kervan",
                r => r.Count(DiceSymbol.A) >= 3 && r.Count(DiceSymbol.C) >= 1,
                r => new AbilityOutcome
                {
                    Damage = 5,
                    RewardRollDice = 1,
                    RewardTable = new[]
                    {
                        RollReward.Gain(StatusType.Su), new RollReward { Kasirga = 1 },
                        new RollReward { Damage = 5 }, RollReward.Gain(StatusType.Kervan),
                    },
                }),
        }, new[] { CardDatabase.BekciYemini, CardDatabase.SaglamDurus },
            dice: new HeroDice("aabccd", "Hançer", "Altın", "Vaha", "Deve"),
            defence: new DefenceAbilityDef("Kum Duvarı", "4 zar", "Her Altın için 3, her Deve için 5 engel",
                r => new DefenceOutcome { Block = 3 * r.Count(DiceSymbol.B) + 5 * r.Count(DiceSymbol.D) }, diceCount: 4));

        /// <summary>
        /// Saldırgan kahraman, kendine özel zarıyla: 1-2-3 Kılıç, 4-5 Kalp, 6 Şimşek.
        /// Savunma zarı atılamayan vuruşlar ve yeniden saldırı; savunmada Kalp başına can kazanır.
        /// Yetenekler ve sayılar kullanıcının tasarımı (2026-12-16).
        /// </summary>
        public static readonly HeroDef KizilAkinci = new HeroDef("kizil_akinci", "Adalet Şövalyesi", "Saldırgan şövalye",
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

        /// <summary>
        /// Kara Büyücü, kendine özel zarıyla: 1-2 Ateş, 3-4 Çember, 5 Kalkan, 6 Kitap.
        /// Token toplar (Koruma, Ateş, Büyü Çemberi; her birinden en fazla 1) ve onları saldırı ve savunmada harcar.
        /// (Kimliği eski Bataklık Cadısı'ndan kalma: "bataklik_cadisi".)
        /// Pasifi: kart feda ederek kendi zarını ±1 değiştirir. Kullanıcının tasarımı (2026-12-16).
        /// </summary>
        public static readonly HeroDef BataklikCadisi = new HeroDef("bataklik_cadisi", "Kara Büyücü", "Rün ustası",
            "Token toplar, büyü çemberiyle saldırısını büyütür, ateşle savunma zarını engeller. Kart feda ederek zarlarını eğip büker.", new[]
        {
            new AbilityDef("Koruma Büyüsü", "3 Ateş + 1 Kitap", "1 kart çek, 1 Koruma tokeni kazan",
                r => r.Count(DiceSymbol.A) >= 3 && r.Count(DiceSymbol.D) >= 1,
                r => new AbilityOutcome { Draw = 1, GainTokens = new[] { (StatusType.Koruma, 1) } }),

            new AbilityDef("Rün Çizimi", "3 Çember + 1 Kitap", "Ateş ya da Büyü Çemberi tokeni seç",
                r => r.Count(DiceSymbol.B) >= 3 && r.Count(DiceSymbol.D) >= 1,
                r => new AbilityOutcome { TokenChoice = new[] { StatusType.Ates, StatusType.BuyuCemberi } }),

            // Küçük ve büyük seri tek kutuda (kullanıcı isteği): büyük seride daha güçlü.
            new AbilityDef("Alev Oku", "Küçük / Büyük Seri", "Küçük Seri: 6 hasar, 1 can; Büyük Seri: 8 hasar, 3 can",
                r => r.Has(ComboType.KucukSeri) || r.Has(ComboType.BuyukSeri),
                r => r.Has(ComboType.BuyukSeri)
                    ? new AbilityOutcome { Damage = 8, Heal = 3 }
                    : new AbilityOutcome { Damage = 6, Heal = 1 }),

            new AbilityDef("Kehanet", "2 Kalkan", "Her Kalkan için 1 zar at: Ateş → Ateş, Çember → Büyü Çemberi, Kalkan → Koruma tokeni, Kitap → 2 kart",
                r => r.Count(DiceSymbol.C) >= 2,
                r => new AbilityOutcome
                {
                    RewardRollDice = r.Count(DiceSymbol.C),
                    RewardTable = new[]
                    {
                        RollReward.Gain(StatusType.Ates), RollReward.Gain(StatusType.BuyuCemberi),
                        RollReward.Gain(StatusType.Koruma), new RollReward { Draw = 2 },
                    },
                }),

            new AbilityDef("Büyü Kitabı", "4 Kitap", "8 hasar, istediğin tokeni kazan (Ateş, Büyü Çemberi ya da Koruma)",
                r => r.Count(DiceSymbol.D) >= 4,
                r => new AbilityOutcome { Damage = 8, TokenChoice = new[] { StatusType.Ates, StatusType.BuyuCemberi, StatusType.Koruma } }),

            new AbilityDef("Yıkım Büyüsü", "5 Kitap", "10 hasar, savunulamaz, 10 can",
                r => r.Count(DiceSymbol.D) >= 5,
                r => new AbilityOutcome { Damage = 10, Unblockable = true, Heal = 10 }),
        }, new[] { CardDatabase.ZehirKazani, CardDatabase.KaraBuyu },
            dice: new HeroDice("aabbcd", "Ateş", "Çember", "Kalkan", "Kitap"),
            defence: new DefenceAbilityDef("Büyü Kalkanı", "3 zar", "Her Kalkan için 5 can, her Kitap için 1 kart",
                r => new DefenceOutcome { Heal = 5 * r.Count(DiceSymbol.C), Draw = r.Count(DiceSymbol.D) }),
            passive: new PassiveDef("Zar Bükücü", "Pasif: 1 kart feda et, attığın bir zarı 1 artır ya da azalt (1-6 arası)",
                PassiveKind.NudgeDie));

        /// <summary>Seçim ekranındaki sırayla tüm kahramanlar.</summary>
        public static readonly IReadOnlyList<HeroDef> All = new[] { ColTuccari, KizilAkinci, BataklikCadisi };

        public static HeroDef ById(string id)
        {
            foreach (var h in All) if (h.Id == id) return h;
            return null;
        }
    }
}
