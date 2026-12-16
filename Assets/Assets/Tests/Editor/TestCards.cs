using ZarDuello.Core;

namespace ZarDuello.Tests
{
    /// <summary>
    /// Yalnızca testlerde kullanılan kartlar. Desteden çıkarılan eski ortak kartların
    /// etkileriyle aynıdır; böylece kural testleri deste içeriğine bağlı kalmaz.
    /// </summary>
    public static class TestCards
    {
        private static CardEffect E(CardEffectKind k, int a = 0) => new CardEffect(k, a);
        private const CardColor G = CardColor.Yesil, B = CardColor.Mavi, R = CardColor.Kirmizi;

        public static readonly CardDef KeskinKenar = new CardDef("t_keskin_kenar", "Keskin Kenar", 1, B,
            "Sonraki saldırına +2 hasar.", E(CardEffectKind.NextAttackBonus, 2));
        public static readonly CardDef AniDarbe = new CardDef("t_ani_darbe", "Ani Darbe", 2, G,
            "Rakibe 3 hasar ver.", E(CardEffectKind.DirectDamage, 3));
        public static readonly CardDef ZehirliOk = new CardDef("t_zehirli_ok", "Zehirli Ok", 2, G,
            "Rakibe 2 Zehir.", E(CardEffectKind.Poison, 2));
        public static readonly CardDef KalkanKaldir = new CardDef("t_kalkan_kaldir", "Kalkan Kaldır", 1, R,
            "3 Kalkan kazan.", E(CardEffectKind.Shield, 3));
        public static readonly CardDef Siper = new CardDef("t_siper", "Siper", 2, R,
            "Bu saldırıdan 4 hasar engelle.", E(CardEffectKind.PreventDamage, 4));
        public static readonly CardDef SansTilsimi = new CardDef("t_sans_tilsimi", "Şans Tılsımı", 1, B,
            "+1 zar atış hakkı.", E(CardEffectKind.ExtraRoll, 1));
        public static readonly CardDef SifaliIksir = new CardDef("t_sifali_iksir", "Şifalı İksir", 2, G,
            "4 can kazan.", E(CardEffectKind.Heal, 4));
        public static readonly CardDef BilemeTasi = new CardDef("t_bileme_tasi", "Bileme Taşı", 3, G,
            "Kalıcı: saldırıların +1 hasar verir.", E(CardEffectKind.PermanentDamage, 1));
    }
}
