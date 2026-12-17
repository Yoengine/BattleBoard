using System;
using System.Collections.Generic;

namespace ZarDuello.Core
{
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
        Kirmizi,    // mavi gibi; ayrıca pasif oyuncu da Battle ve Defence tepki penceresinde oynar
        Beyaz       // sabit kuralı yok: ne zaman oynanacağını kartın kendisi söyler
    }

    public static class CardColorInfo
    {
        /// <summary>Rengin karşılık geldiği zamanlama (beyaz kartlar kendi zamanlamasını taşır).</summary>
        public static CardTiming TimingOf(CardColor c)
        {
            switch (c)
            {
                case CardColor.Yesil: return CardTiming.Main;
                case CardColor.Mavi: return CardTiming.Battle | CardTiming.ResponseOwnTurn;
                // Kırmızı: mavinin yaptığını yapar, ayrıca pasifken (rakibin turunda) de oynanır.
                case CardColor.Kirmizi: return CardTiming.Battle | CardTiming.Response;
                default: return CardTiming.None;
            }
        }

        public static string Name(CardColor c)
        {
            switch (c)
            {
                case CardColor.Yesil: return "Yeşil";
                case CardColor.Mavi: return "Mavi";
                case CardColor.Kirmizi: return "Kırmızı";
                default: return "Beyaz";
            }
        }

        /// <summary>Kartın üzerinde yazan kısa etiket (ANA / SAVAŞ / SAVUNMA / ÖZEL).</summary>
        public static string Label(CardColor c)
        {
            switch (c)
            {
                case CardColor.Yesil: return "ANA";
                case CardColor.Mavi: return "SAVAŞ";
                case CardColor.Kirmizi: return "SAVUNMA";
                default: return "ÖZEL";
            }
        }
    }

    public static class CardTimingInfo
    {
        /// <summary>Zamanlamanın okunabilir hali, ör. "Main 1, Main 2, Tepki (rakip turu)".</summary>
        public static string Describe(CardTiming t)
        {
            var parts = new List<string>();
            if ((t & CardTiming.Main1) != 0) parts.Add("1. Ana Faz");
            if ((t & CardTiming.Main2) != 0) parts.Add("2. Ana Faz");
            if ((t & CardTiming.Battle) != 0) parts.Add("Saldırı Fazı");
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
        PreventDamage,      // saldırıya uğrayan oyuncu: bu saldırıdan X hasar engelle
        PermanentDamage,    // kalıcı +X saldırı hasarı
        PermanentBlock,     // kalıcı +X savunma engeli

        // --- hedef seçtiren efektler (CardTarget ile) ---
        SetDiceFace,        // X zarı dilediğin yüze çevir
        AdjustDie,          // bir zarın değerini 1 artır ya da azalt (1-6 arası)
        CopyDie,            // bir zarı başka bir zarla aynı yüze getir
        ForceReroll,        // rakibin bir zarını yeniden attır
        RemoveStatus,       // bir oyuncudaki bir durum efektini kaldır
        TransferStatus,     // bir durum efektini bir oyuncudan diğerine aktar
        RemoveOrBlockStatus // bir durum efektini kaldır ya da sana verilmek üzere olanı engelle
    }

    /// <summary>Zar efektinin hangi zarlara uygulanabileceği.</summary>
    public enum DiceScope
    {
        Any,        // o anki zarların sahibi kim olursa olsun
        Own,        // yalnızca kendi zarların
        Opponent    // yalnızca rakibin zarları
    }

    public readonly struct CardEffect
    {
        public readonly CardEffectKind Kind;
        public readonly int Amount;
        public readonly DiceScope Scope;
        public CardEffect(CardEffectKind kind, int amount = 0, DiceScope scope = DiceScope.Any)
        {
            Kind = kind; Amount = amount; Scope = scope;
        }

        /// <summary>Bu efekt oynanırken hedef seçmeyi gerektirir mi?</summary>
        public bool NeedsTarget => Kind >= CardEffectKind.SetDiceFace;
        public bool IsDiceEffect => Kind >= CardEffectKind.SetDiceFace && Kind <= CardEffectKind.ForceReroll;
    }

    /// <summary>
    /// Hedef seçtiren bir kartın seçimleri. Zar indeksleri o anki zar setine göredir
    /// (Battle'da saldırı zarları, Defence'ta savunma zarları).
    /// </summary>
    public sealed class CardTarget
    {
        public int[] Dice = Array.Empty<int>();             // seçilen zarlar
        public DiceFace[] Faces = Array.Empty<DiceFace>();  // SetDiceFace: her zarın yeni yüzü
        public int Delta;                                   // AdjustDie: +1 ya da -1
        public int Source = -1;                             // CopyDie: örnek alınan zar
        public int Player = -1;                             // durum kartları: hedef (aktarmada kaynak) oyuncu
        public StatusType Status;
        public bool BlockIncoming;                          // RemoveOrBlockStatus: gelen efekti engelle

        public override string ToString() =>
            $"zar[{string.Join(",", Dice)}] yüz[{string.Join(",", Faces)}] d{Delta} k{Source} o{Player} {Status}{(BlockIncoming ? " engelle" : "")}";
    }

    public sealed class CardDef
    {
        public string Id { get; }
        public string Name { get; }
        public int Cost { get; }
        /// <summary>Kartın rengi (yeşil / mavi / kırmızı / beyaz).</summary>
        public CardColor Color { get; }
        /// <summary>Ne zaman oynanabileceği: renkten gelir; beyaz kartlarda kartın kendisi belirler.</summary>
        public CardTiming Timing { get; }
        /// <summary>Feda edilince verdiği enerji (çoğu kart 1).</summary>
        public int SacrificeValue { get; }
        public string Text { get; }
        public IReadOnlyList<CardEffect> Effects { get; }

        public CardDef(string id, string name, int cost, CardColor color, string text, params CardEffect[] effects)
            : this(id, name, cost, color, CardColorInfo.TimingOf(color), 1, text, effects) { }

        /// <summary>Beyaz kart: zamanlaması ve feda değeri kartın kendisinde yazar.</summary>
        public static CardDef White(string id, string name, int cost, CardTiming timing, int sacrificeValue, string text,
            params CardEffect[] effects) => new CardDef(id, name, cost, CardColor.Beyaz, timing, sacrificeValue, text, effects);

        private CardDef(string id, string name, int cost, CardColor color, CardTiming timing, int sacrificeValue,
            string text, CardEffect[] effects)
        {
            Id = id; Name = name; Cost = cost; Color = color; Timing = timing;
            SacrificeValue = sacrificeValue; Text = text; Effects = effects;
        }

        /// <summary>Kartı oynarken hedef seçmek gerekiyor mu?</summary>
        public bool NeedsTarget
        {
            get { foreach (var e in Effects) if (e.NeedsTarget) return true; return false; }
        }

        /// <summary>Hedef seçtiren efekt (yoksa null).</summary>
        public CardEffect? TargetEffect
        {
            get { foreach (var e in Effects) if (e.NeedsTarget) return e; return null; }
        }

        public override string ToString() => Name;
    }

    /// <summary>Oyunun özgün kartları ve başlangıç destesi.</summary>
    public static class CardDatabase
    {
        private static CardEffect E(CardEffectKind k, int a = 0, DiceScope s = DiceScope.Any) => new CardEffect(k, a, s);
        // Renkler: Yeşil = aktif, Main; Mavi = aktif, Battle/Defence; Kırmızı = Battle/Defence, aktif ya da pasif; Beyaz = kartta yazar.
        private const CardColor G = CardColor.Yesil, B = CardColor.Mavi, R = CardColor.Kirmizi;

        // ------------------------------------------------ ortak (staple) kartlar
        // Her kahramanın destesinde aynı sayıda bulunur.

        public static readonly CardDef KaderDegistir = new CardDef("kader_degistir", "Kader Değiştir", 3, R,
            "İki zarı dilediğin yüze çevir.", E(CardEffectKind.SetDiceFace, 2));
        public static readonly CardDef ZarBuyusu = new CardDef("zar_buyusu", "Zar Büyüsü", 2, R,
            "Bir zarı dilediğin yüze çevir.", E(CardEffectKind.SetDiceFace, 1));
        public static readonly CardDef DegerliGanimet = CardDef.White("degerli_ganimet", "Değerli Ganimet", 0, CardTiming.None, 2,
            "Oynanmaz. Feda edilince 2 enerji verir.");
        public static readonly CardDef UstaEli = new CardDef("usta_eli", "Usta Eli", 1, B,
            "Kendi zarlarından birini dilediğin yüze çevir.", E(CardEffectKind.SetDiceFace, 1, DiceScope.Own));
        public static readonly CardDef InceAyar = new CardDef("ince_ayar", "İnce Ayar", 1, R,
            "Bir zarın değerini 1 artır ya da azalt (1'in altına, 6'nın üstüne çıkamaz).", E(CardEffectKind.AdjustDie, 1));
        public static readonly CardDef AynaZar = new CardDef("ayna_zar", "Ayna Zar", 1, B,
            "Zarlarından birini, başka bir zarınla aynı yüze getir.", E(CardEffectKind.CopyDie, 1, DiceScope.Own));
        public static readonly CardDef BilgeKitabi = new CardDef("bilge_kitabi", "Bilge Kitabı", 2, G,
            "3 kart çek.", E(CardEffectKind.Draw, 3));
        public static readonly CardDef HizliDusunce = new CardDef("hizli_dusunce", "Hızlı Düşünce", 1, G,
            "2 kart çek.", E(CardEffectKind.Draw, 2));
        public static readonly CardDef Sarsinti = new CardDef("sarsinti", "Sarsıntı", 1, R,
            "Rakibin bir zarını yeniden atmasını zorunlu kıl.", E(CardEffectKind.ForceReroll, 1, DiceScope.Opponent));
        public static readonly CardDef DemirKalkan = CardDef.White("demir_kalkan", "Demir Kalkan", 1, CardTiming.Response, 1,
            "Saldırıya uğrarken (tepki sırasında): bu saldırıdan 6 hasar engelle.", E(CardEffectKind.PreventDamage, 6));
        public static readonly CardDef KucukKalkan = CardDef.White("kucuk_kalkan", "Küçük Kalkan", 0, CardTiming.Battle | CardTiming.Response, 1,
            "Saldırıya uğrarken (tepki sırasında): bu saldırıdan 2 hasar engelle.", E(CardEffectKind.PreventDamage, 2));
        public static readonly CardDef KoruyucuMuska = CardDef.White("koruyucu_muska", "Koruyucu Muska", 0, CardTiming.Battle | CardTiming.Response, 1,
            "Bir durum efektini kaldır ya da sana verilmek üzere olan bir efekti engelle.", E(CardEffectKind.RemoveOrBlockStatus));
        public static readonly CardDef Arinma = new CardDef("arinma", "Arınma", 0, G,
            "Sende ya da rakipte bir durum efektini kaldır.", E(CardEffectKind.RemoveStatus));
        public static readonly CardDef LanetAktarimi = new CardDef("lanet_aktarimi", "Lanet Aktarımı", 1, G,
            "Bir durum efektini bir oyuncudan alıp diğerine ver.", E(CardEffectKind.TransferStatus));

        // --- Kahramana özel kartlar (yalnızca o kahramanın destesine girer) ---

        // Çöl Tüccarı (kartlar eski Sınır Bekçisi'nden kaldı; kimlikleri aynı)
        public static readonly CardDef BekciYemini = new CardDef("bekci_yemini", "Bekçi Yemini", 2, G,
            "2 Kalkan ve 2 can kazan.", E(CardEffectKind.Shield, 2), E(CardEffectKind.Heal, 2));
        public static readonly CardDef SaglamDurus = new CardDef("saglam_durus", "Sağlam Duruş", 1, R,
            "Saldırıya uğrarken: bu saldırıdan 3 hasar engelle.", E(CardEffectKind.PreventDamage, 3));

        // Adalet Şövalyesi
        public static readonly CardDef SavasNarasi = new CardDef("savas_narasi", "Savaş Narası", 1, B,
            "Sonraki saldırına +3 hasar.", E(CardEffectKind.NextAttackBonus, 3));
        public static readonly CardDef HucumEmri = new CardDef("hucum_emri", "Hücum Emri", 2, G,
            "Rakibe 2 hasar ver, sonraki saldırına +2 hasar.", E(CardEffectKind.DirectDamage, 2), E(CardEffectKind.NextAttackBonus, 2));

        // Kara Büyücü (eski Bataklık Cadısı)
        public static readonly CardDef ZehirKazani = new CardDef("zehir_kazani", "Zehir Kazanı", 2, G,
            "Rakibe 2 Zehir, 1 kart çek.", E(CardEffectKind.Poison, 2), E(CardEffectKind.Draw, 1));
        public static readonly CardDef KaraBuyu = new CardDef("kara_buyu", "Kara Büyü", 1, G,
            "Rakibe 1 Zehir ve Sersemletme.", E(CardEffectKind.Poison, 1), E(CardEffectKind.Stun, 1));

        /// <summary>Ortak kartlar ve destedeki adetleri.</summary>
        public static readonly IReadOnlyList<(CardDef Card, int Count)> Staples = new[]
        {
            (KaderDegistir, 1), (ZarBuyusu, 1), (DegerliGanimet, 2), (UstaEli, 2), (InceAyar, 2), (AynaZar, 1),
            (BilgeKitabi, 1), (HizliDusunce, 1), (Sarsinti, 1), (DemirKalkan, 1), (Arinma, 2), (LanetAktarimi, 1),
            (KucukKalkan, 1), (KoruyucuMuska, 1),
        };

        /// <summary>Ortak kartlar (kahramana özel kartlar hariç), her biri bir kez.</summary>
        public static IEnumerable<CardDef> All
        {
            get { foreach (var s in Staples) yield return s.Card; }
        }

        /// <summary>Her kahramanda aynı olan ortak deste (16 kart).</summary>
        public static List<CardDef> StarterDeck()
        {
            var deck = new List<CardDef>();
            foreach (var s in Staples)
                for (int i = 0; i < s.Count; i++) deck.Add(s.Card);
            return deck;
        }

        /// <summary>Kahramanın destesi: ortak deste + kahramanın özel kartları.</summary>
        public static List<CardDef> DeckFor(HeroDef hero)
        {
            var deck = StarterDeck();
            if (hero != null) deck.AddRange(hero.SignatureCards);
            return deck;
        }
    }
}
