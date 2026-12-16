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

    /// <summary>
    /// Kartın ne zaman oynanabileceği. Bayraklar birleştirilebilir (ör. Main1 | Main2).
    /// Main 1, Main 2 ve Battle yalnızca kendi turunda geçerlidir; tepki bayrakları
    /// tepki penceresinde söz sende iken geçerlidir.
    /// </summary>
    [Flags]
    public enum CardTiming
    {
        None = 0,
        Main1 = 1 << 0,             // kendi turunda, Main 1
        Main2 = 1 << 1,             // kendi turunda, Main 2
        Battle = 1 << 2,            // kendi turunda, Battle'da zar atarken (yetenek seçmeden önce)
        ResponseOwnTurn = 1 << 3,   // tepki penceresinde, kendi turundayken (aktif oyuncu)
        ResponseFoeTurn = 1 << 4,   // tepki penceresinde, rakibin turundayken (pasif oyuncu)

        Main = Main1 | Main2,
        Response = ResponseOwnTurn | ResponseFoeTurn,
    }

    /// <summary>
    /// Kartın rengi; kartın ne zaman ve kim tarafından oynanabileceğini belirler.
    /// </summary>
    public enum CardColor
    {
        Yesil,      // aktif oyuncu, Main 1 ve Main 2
        Mavi,       // aktif oyuncu, Battle ve Defence (zar atarken ve tepki sırasında)
        Kirmizi     // pasif oyuncu, Battle ve Defence tepki penceresinde
    }

    public static class CardColorInfo
    {
        /// <summary>Rengin karşılık geldiği zamanlama.</summary>
        public static CardTiming TimingOf(CardColor c)
        {
            switch (c)
            {
                case CardColor.Yesil: return CardTiming.Main;
                case CardColor.Mavi: return CardTiming.Battle | CardTiming.ResponseOwnTurn;
                default: return CardTiming.ResponseFoeTurn;
            }
        }

        public static string Name(CardColor c)
        {
            switch (c)
            {
                case CardColor.Yesil: return "Yeşil";
                case CardColor.Mavi: return "Mavi";
                default: return "Kırmızı";
            }
        }

        /// <summary>Kartın üzerinde yazan kısa etiket.</summary>
        public static string Label(CardColor c)
        {
            switch (c)
            {
                case CardColor.Yesil: return "ANA";
                case CardColor.Mavi: return "SAVAŞ";
                default: return "TEPKİ";
            }
        }
    }

    public static class CardTimingInfo
    {
        /// <summary>Zamanlamanın okunabilir hali, ör. "Main 1, Main 2, Tepki (rakip turu)".</summary>
        public static string Describe(CardTiming t)
        {
            var parts = new List<string>();
            if ((t & CardTiming.Main1) != 0) parts.Add("Main 1");
            if ((t & CardTiming.Main2) != 0) parts.Add("Main 2");
            if ((t & CardTiming.Battle) != 0) parts.Add("Battle");
            if ((t & CardTiming.ResponseOwnTurn) != 0) parts.Add("Tepki (kendi turun)");
            if ((t & CardTiming.ResponseFoeTurn) != 0) parts.Add("Tepki (rakip turu)");
            return parts.Count == 0 ? "hiçbir zaman" : string.Join(", ", parts);
        }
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
        /// <summary>Kartın rengi (yeşil / mavi / kırmızı).</summary>
        public CardColor Color { get; }
        /// <summary>Ne zaman oynanabileceği: renkten gelir.</summary>
        public CardTiming Timing => CardColorInfo.TimingOf(Color);
        public string Text { get; }
        public IReadOnlyList<CardEffect> Effects { get; }

        public CardDef(string id, string name, CardType type, int cost, CardColor color, string text, params CardEffect[] effects)
        {
            Id = id; Name = name; Type = type; Cost = cost; Color = color; Text = text; Effects = effects;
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
        // Renkler: Yeşil = aktif, Main; Mavi = aktif, Battle/Defence; Kırmızı = pasif, tepki.
        private const CardColor G = CardColor.Yesil, B = CardColor.Mavi, R = CardColor.Kirmizi;

        public static readonly CardDef KeskinKenar = new CardDef("keskin_kenar", "Keskin Kenar", CardType.Saldiri, 1, B,
            "Sonraki saldırına +2 hasar.", E(CardEffectKind.NextAttackBonus, 2));
        public static readonly CardDef AniDarbe = new CardDef("ani_darbe", "Ani Darbe", CardType.Saldiri, 2, G,
            "Rakibe 3 hasar ver.", E(CardEffectKind.DirectDamage, 3));
        public static readonly CardDef ZehirliOk = new CardDef("zehirli_ok", "Zehirli Ok", CardType.Saldiri, 2, G,
            "Rakibe 2 Zehir.", E(CardEffectKind.Poison, 2));
        public static readonly CardDef SersemleticiVurus = new CardDef("sersemletici", "Sersemletici Vuruş", CardType.Saldiri, 2, G,
            "Rakibi sersemlet (sonraki zar aşamasında 1 atış eksik).", E(CardEffectKind.Stun, 1));

        public static readonly CardDef KalkanKaldir = new CardDef("kalkan_kaldir", "Kalkan Kaldır", CardType.Savunma, 1, R,
            "3 Kalkan kazan.", E(CardEffectKind.Shield, 3));
        public static readonly CardDef Siper = new CardDef("siper", "Siper", CardType.Savunma, 2, R,
            "Savunmada: bu saldırıdan 4 hasar engelle.", E(CardEffectKind.PreventDamage, 4));

        public static readonly CardDef SansTilsimi = new CardDef("sans_tilsimi", "Şans Tılsımı", CardType.Yardimci, 1, B,
            "+1 zar atış hakkı.", E(CardEffectKind.ExtraRoll, 1));
        public static readonly CardDef SifaliIksir = new CardDef("sifali_iksir", "Şifalı İksir", CardType.Yardimci, 2, G,
            "4 can kazan.", E(CardEffectKind.Heal, 4));
        public static readonly CardDef Panzehir = new CardDef("panzehir", "Panzehir", CardType.Yardimci, 0, G,
            "Zehir ve Sersemletmeyi temizle.", E(CardEffectKind.Cleanse));
        public static readonly CardDef HizliDusunce = new CardDef("hizli_dusunce", "Hızlı Düşünce", CardType.Yardimci, 1, G,
            "2 kart çek.", E(CardEffectKind.Draw, 2));

        public static readonly CardDef BilemeTasi = new CardDef("bileme_tasi", "Bileme Taşı", CardType.Gelistirme, 3, G,
            "Kalıcı: saldırıların +1 hasar verir.", E(CardEffectKind.PermanentDamage, 1));
        public static readonly CardDef DemirZirh = new CardDef("demir_zirh", "Demir Zırh", CardType.Gelistirme, 3, G,
            "Kalıcı: savunmada +1 engel.", E(CardEffectKind.PermanentBlock, 1));

        // --- Kahramana özel kartlar (yalnızca o kahramanın destesine girer) ---

        // Sınır Bekçisi
        public static readonly CardDef BekciYemini = new CardDef("bekci_yemini", "Bekçi Yemini", CardType.Savunma, 2, G,
            "2 Kalkan ve 2 can kazan.", E(CardEffectKind.Shield, 2), E(CardEffectKind.Heal, 2));
        public static readonly CardDef SaglamDurus = new CardDef("saglam_durus", "Sağlam Duruş", CardType.Savunma, 1, R,
            "Savunmada: bu saldırıdan 3 hasar engelle.", E(CardEffectKind.PreventDamage, 3));

        // Kızıl Akıncı
        public static readonly CardDef SavasNarasi = new CardDef("savas_narasi", "Savaş Narası", CardType.Saldiri, 1, B,
            "Sonraki saldırına +3 hasar.", E(CardEffectKind.NextAttackBonus, 3));
        public static readonly CardDef HucumEmri = new CardDef("hucum_emri", "Hücum Emri", CardType.Saldiri, 2, G,
            "Rakibe 2 hasar ver, sonraki saldırına +2 hasar.", E(CardEffectKind.DirectDamage, 2), E(CardEffectKind.NextAttackBonus, 2));

        // Bataklık Cadısı
        public static readonly CardDef ZehirKazani = new CardDef("zehir_kazani", "Zehir Kazanı", CardType.Saldiri, 2, G,
            "Rakibe 2 Zehir, 1 kart çek.", E(CardEffectKind.Poison, 2), E(CardEffectKind.Draw, 1));
        public static readonly CardDef KaraBuyu = new CardDef("kara_buyu", "Kara Büyü", CardType.Saldiri, 1, G,
            "Rakibe 1 Zehir ve Sersemletme.", E(CardEffectKind.Poison, 1), E(CardEffectKind.Stun, 1));

        /// <summary>Ortak kartlar (kahramana özel kartlar hariç).</summary>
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

        /// <summary>Kahramanın destesi: ortak başlangıç destesi + her özel karttan 1 tane.</summary>
        public static List<CardDef> DeckFor(HeroDef hero)
        {
            var deck = StarterDeck();
            if (hero != null) deck.AddRange(hero.SignatureCards);
            return deck;
        }
    }
}
