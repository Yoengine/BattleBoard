using System;
using System.Collections.Generic;

namespace ZarDuello.Core
{
    public enum CardType
    {
        Saldiri,
        Savunma,
        Yardimci,
        Gelistirme
    }

    [Flags]
    public enum CardTiming
    {
        None = 0,
        Main = 1 << 0,      // Kart Oynama 1 ve 2
        Roll = 1 << 1,      // Zar Atma aşaması
        Defense = 1 << 2,   // Savunan oyuncu, savunma aşamasında
    }

    public enum CardEffectKind
    {
        NextAttackBonus,    // sonraki saldırıya +X hasar
        DirectDamage,       // rakibe X hasar (kalkan emer)
        Poison,             // rakibe X zehir
        Stun,               // rakibe X sersemletme
        Shield,             // kendine X kalkan
        Heal,               // X can
        Cleanse,            // zehir ve sersemletmeyi temizle
        Draw,               // X kart çek
        ExtraRoll,          // +X zar atış hakkı
        PreventDamage,      // savunmada X ek engel
        PermanentDamage,    // kalıcı +X saldırı hasarı
        PermanentBlock      // kalıcı +X savunma engeli
    }

    public readonly struct CardEffect
    {
        public readonly CardEffectKind Kind;
        public readonly int Amount;
        public CardEffect(CardEffectKind kind, int amount = 0) { Kind = kind; Amount = amount; }
    }

    public sealed class CardDef
    {
        public string Id { get; }
        public string Name { get; }
        public CardType Type { get; }
        public int Cost { get; }
        public CardTiming Timing { get; }
        public string Text { get; }
        public IReadOnlyList<CardEffect> Effects { get; }

        public CardDef(string id, string name, CardType type, int cost, CardTiming timing, string text, params CardEffect[] effects)
        {
            Id = id; Name = name; Type = type; Cost = cost; Timing = timing; Text = text; Effects = effects;
        }

        public override string ToString() => Name;

        public static string TypeName(CardType t)
        {
            switch (t)
            {
                case CardType.Saldiri: return "Saldırı";
                case CardType.Savunma: return "Savunma";
                case CardType.Yardimci: return "Yardımcı";
                default: return "Geliştirme";
            }
        }
    }

    /// <summary>Oyunun özgün kartları ve başlangıç destesi.</summary>
    public static class CardDatabase
    {
        private static CardEffect E(CardEffectKind k, int a = 0) => new CardEffect(k, a);
        private const CardTiming MainOrRoll = CardTiming.Main | CardTiming.Roll;

        public static readonly CardDef KeskinKenar = new CardDef("keskin_kenar", "Keskin Kenar", CardType.Saldiri, 1, MainOrRoll,
            "Sonraki saldırına +2 hasar.", E(CardEffectKind.NextAttackBonus, 2));
        public static readonly CardDef AniDarbe = new CardDef("ani_darbe", "Ani Darbe", CardType.Saldiri, 2, CardTiming.Main,
            "Rakibe 3 hasar ver.", E(CardEffectKind.DirectDamage, 3));
        public static readonly CardDef ZehirliOk = new CardDef("zehirli_ok", "Zehirli Ok", CardType.Saldiri, 2, CardTiming.Main,
            "Rakibe 2 Zehir.", E(CardEffectKind.Poison, 2));
        public static readonly CardDef SersemleticiVurus = new CardDef("sersemletici", "Sersemletici Vuruş", CardType.Saldiri, 2, CardTiming.Main,
            "Rakibi sersemlet (sonraki zar aşamasında 1 atış eksik).", E(CardEffectKind.Stun, 1));

        public static readonly CardDef KalkanKaldir = new CardDef("kalkan_kaldir", "Kalkan Kaldır", CardType.Savunma, 1, CardTiming.Main | CardTiming.Defense,
            "3 Kalkan kazan.", E(CardEffectKind.Shield, 3));
        public static readonly CardDef Siper = new CardDef("siper", "Siper", CardType.Savunma, 2, CardTiming.Defense,
            "Savunmada: bu saldırıdan 4 hasar engelle.", E(CardEffectKind.PreventDamage, 4));

        public static readonly CardDef SansTilsimi = new CardDef("sans_tilsimi", "Şans Tılsımı", CardType.Yardimci, 1, MainOrRoll,
            "+1 zar atış hakkı.", E(CardEffectKind.ExtraRoll, 1));
        public static readonly CardDef SifaliIksir = new CardDef("sifali_iksir", "Şifalı İksir", CardType.Yardimci, 2, CardTiming.Main,
            "4 can kazan.", E(CardEffectKind.Heal, 4));
        public static readonly CardDef Panzehir = new CardDef("panzehir", "Panzehir", CardType.Yardimci, 0, CardTiming.Main,
            "Zehir ve Sersemletmeyi temizle.", E(CardEffectKind.Cleanse));
        public static readonly CardDef HizliDusunce = new CardDef("hizli_dusunce", "Hızlı Düşünce", CardType.Yardimci, 1, CardTiming.Main,
            "2 kart çek.", E(CardEffectKind.Draw, 2));

        public static readonly CardDef BilemeTasi = new CardDef("bileme_tasi", "Bileme Taşı", CardType.Gelistirme, 3, CardTiming.Main,
            "Kalıcı: saldırıların +1 hasar verir.", E(CardEffectKind.PermanentDamage, 1));
        public static readonly CardDef DemirZirh = new CardDef("demir_zirh", "Demir Zırh", CardType.Gelistirme, 3, CardTiming.Main,
            "Kalıcı: savunmada +1 engel.", E(CardEffectKind.PermanentBlock, 1));

        public static IEnumerable<CardDef> All => new[]
        {
            KeskinKenar, AniDarbe, ZehirliOk, SersemleticiVurus, KalkanKaldir, Siper,
            SansTilsimi, SifaliIksir, Panzehir, HizliDusunce, BilemeTasi, DemirZirh
        };

        public static List<CardDef> StarterDeck()
        {
            var deck = new List<CardDef>();
            void Add(CardDef c, int n) { for (int i = 0; i < n; i++) deck.Add(c); }
            Add(KeskinKenar, 3); Add(AniDarbe, 2); Add(ZehirliOk, 2); Add(SersemleticiVurus, 1);
            Add(KalkanKaldir, 3); Add(Siper, 2);
            Add(SansTilsimi, 2); Add(SifaliIksir, 2); Add(Panzehir, 1); Add(HizliDusunce, 1);
            Add(BilemeTasi, 1); Add(DemirZirh, 1);
            return deck;
        }
    }
}
