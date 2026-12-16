using System.Collections.Generic;
using NUnit.Framework;
using ZarDuello.Core;

namespace ZarDuello.Tests
{
    /// <summary>Çöl Tüccarı: aabccd zarı, Kervan, Su, Kasırga, kart atarak hasar ve tur sonu el sınırı.</summary>
    public class MerchantTests
    {
        private static DiceFace[] F(params int[] v) => System.Array.ConvertAll(v, x => (DiceFace)x);
        private static HeroDef Merchant => HeroDatabase.ColTuccari;

        private static int Ability(string name)
        {
            for (int i = 0; i < Merchant.Abilities.Count; i++) if (Merchant.Abilities[i].Name == name) return i;
            throw new System.ArgumentException(name);
        }

        /// <summary>Tüccar (0) klasik test kahramanına (1) karşı.</summary>
        private static MatchController NewMatch(int first = 0)
        {
            var m = new MatchController(
                new PlayerState(0, "Tüccar", Merchant),
                new PlayerState(1, "Rakip", TestHeroes.Classic),
                new SystemRandom(7));
            m.Start(first);
            return m;
        }

        private static void Attack(MatchController m, int[] faces, int ability, AbilityOptions opt = null)
        {
            m.GoToBattle();
            m.CompleteRoll(new[] { 0, 1, 2, 3, 4 }, F(faces));
            m.GoToAttack();
            Assert.IsTrue(m.SelectAbility(ability, opt), "yetenek seçilebilmeli");
        }

        [Test]
        public void Dice_Layout_aabccd()
        {
            var r = new DiceResult(F(1, 2, 3, 4, 6), Merchant.Dice);
            Assert.AreEqual(2, r.Count(DiceSymbol.A));
            Assert.AreEqual(1, r.Count(DiceSymbol.B));
            Assert.AreEqual(1, r.Count(DiceSymbol.C));
            Assert.AreEqual(1, r.Count(DiceSymbol.D));
            Assert.AreEqual(7, Merchant.Abilities.Count);
            Assert.AreEqual(4, Merchant.Defence.DiceCount);
        }

        [Test]
        public void HandLimit_Kervan_Up_Kasirga_Down()
        {
            var p = new PlayerState(0, "A", Merchant);
            Assert.AreEqual(5, MatchController.HandLimitOf(p));
            p.AddStatus(StatusType.Kervan, 3);
            Assert.AreEqual(8, MatchController.HandLimitOf(p), "Kervan sınırsız birikir");
            p.AddStatus(StatusType.Kasirga, 3);
            Assert.AreEqual(7, MatchController.HandLimitOf(p), "her 3 Kasırga -1");
            p.AddStatus(StatusType.Su, 5);
            Assert.AreEqual(3, p.Status(StatusType.Su), "Su en fazla 3");
        }

        [Test]
        public void Pazarlik_DiscardedCards_AddTwoEach()
        {
            var m = NewMatch();
            var me = m.Players[0];
            int hand = me.Hand.Count;
            Attack(m, new[] { 3, 3, 3, 1, 4 }, Ability("Pazarlık"), new AbilityOptions { DiscardCards = new List<int> { 0, 1 } });
            Assert.AreEqual(4 + 4, m.Pending.Outcome.Damage);
            Assert.AreEqual(hand - 2, me.Hand.Count);
        }

        [Test]
        public void VahaMolasi_GivesKervanAndSu_SuHealsInPre()
        {
            var m = NewMatch();
            var me = m.Players[0];
            Attack(m, new[] { 4, 5, 4, 1, 2 }, Ability("Vaha Molası"));
            m.Pass(m.Players[1]);
            Assert.AreEqual(1, me.Status(StatusType.Kervan));
            Assert.AreEqual(1, me.Status(StatusType.Su));
            me.TakeDamage(10);
            m.EndTurn();                                    // rakibin turu
            m.GoToBattle(); m.RollWithRng(); m.GoToAttack(); m.SkipAttack(); m.EndTurn();
            Assert.AreEqual(0, me.Index == m.ActiveIndex ? 0 : 1);
            Assert.AreEqual(PlayerState.DefaultMaxHp - 10 + MatchController.WaterHeal, me.Hp, "Pre'de Su 2 can verir");
            Assert.AreEqual(6, me.Hand.Count, "Kervan: el 6'ya kadar dolar");
        }

        [Test]
        public void KumFirtinasi_GivesKasirga()
        {
            var m = NewMatch();
            Attack(m, new[] { 1, 2, 3, 4, 4 }, Ability("Kum Fırtınası"));
            Assert.AreEqual(1, m.Pending.Outcome.Kasirga);
            m.Pass(m.Players[1]);
            m.CompleteDefenseRoll(new[] { 0, 1, 2 }, F(3, 3, 3));     // klasik zar: engel yok
            m.Pass(m.Players[0]); m.Pass(m.Players[1]); m.Pass(m.Players[0]); m.Pass(m.Players[1]);
            Assert.AreEqual(1, m.Players[1].Status(StatusType.Kasirga));
        }

        [Test]
        public void Defence_FourDice_AltinThree_DeveFive()
        {
            var o = MatchController.ScoreDefence(Merchant, F(3, 6, 1, 4));
            Assert.AreEqual(8, o.Block);
        }

        [Test]
        public void EndOfTurn_DiscardsDownToLimit()
        {
            var m = NewMatch();
            var me = m.Players[0];
            m.Draw(me, 3);                                  // 5 + 3 = 8 kart
            m.GoToBattle(); m.RollWithRng(); m.GoToAttack(); m.SkipAttack();
            Assert.AreEqual(3, m.HandOverflow(me));
            var keep = me.Hand[0];
            Assert.IsTrue(m.EndTurn(new List<int> { 1, 2, 3 }));
            Assert.AreEqual(5, me.Hand.Count);
            Assert.AreSame(keep, me.Hand[0], "oyuncunun seçmediği kart elde kalır");
        }
    }
}
