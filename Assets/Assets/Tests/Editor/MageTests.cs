using NUnit.Framework;
using ZarDuello.Core;

namespace ZarDuello.Tests
{
    /// <summary>Kara Büyücü: aabbcd zarı, tokenler (Koruma, Ateş, Büyü Çemberi) ve zar bükme pasifi.</summary>
    public class MageTests
    {
        private static DiceFace[] F(params int[] v) => System.Array.ConvertAll(v, x => (DiceFace)x);
        private static HeroDef Mage => HeroDatabase.BataklikCadisi;

        private static int Ability(string name)
        {
            for (int i = 0; i < Mage.Abilities.Count; i++) if (Mage.Abilities[i].Name == name) return i;
            throw new System.ArgumentException(name);
        }

        /// <summary>Kara Büyücü (0) klasik test kahramanına (1) karşı; büyücü başlar.</summary>
        private static MatchController NewMatch(int first = 0)
        {
            var m = new MatchController(
                new PlayerState(0, "Kara Büyücü", Mage),
                new PlayerState(1, "Bekçi", TestHeroes.Classic),
                new SystemRandom(5));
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
        public void Dice_Layout_aabbcd()
        {
            var r = new DiceResult(F(1, 2, 3, 5, 6), Mage.Dice);
            Assert.AreEqual(2, r.Count(DiceSymbol.A));
            Assert.AreEqual(1, r.Count(DiceSymbol.B));
            Assert.AreEqual(1, r.Count(DiceSymbol.C));
            Assert.AreEqual(1, r.Count(DiceSymbol.D));
            Assert.AreEqual("Kara Büyücü", Mage.Name);
            Assert.AreEqual(6, Mage.Abilities.Count);
            Assert.IsNotNull(Mage.Passive);
            Assert.IsNotNull(Mage.Defence);
        }

        [Test]
        public void Tokens_AreCappedAtOne()
        {
            var p = new PlayerState(0, "A", Mage);
            p.AddStatus(StatusType.Ates, 3);
            Assert.AreEqual(1, p.Status(StatusType.Ates), "fazlası yok olur");
            p.AddStatus(StatusType.Zehir, 3);
            Assert.AreEqual(3, p.Status(StatusType.Zehir), "eski efektlerin sınırı değişmedi");
        }

        [Test]
        public void KorumaBuyusu_DrawsAndGivesProtection()
        {
            var m = NewMatch();
            var me = m.Players[0];
            int hand = me.Hand.Count;
            Attack(m, new[] { 1, 2, 1, 6, 3 }, Ability("Koruma Büyüsü"));
            m.Pass(m.Players[1]);
            Assert.AreEqual(1, me.Status(StatusType.Koruma));
            Assert.AreEqual(hand + 1, me.Hand.Count);
            Assert.AreEqual(Phase.Main2, m.Phase, "rakibi hedeflemiyor: Defence atlanır");
        }

        [Test]
        public void RunCizimi_GivesChosenToken()
        {
            var m = NewMatch();
            Attack(m, new[] { 3, 4, 3, 6, 1 }, Ability("Rün Çizimi"), new AbilityOptions { TokenPick = StatusType.BuyuCemberi });
            m.Pass(m.Players[1]);
            Assert.AreEqual(1, m.Players[0].Status(StatusType.BuyuCemberi));
            Assert.AreEqual(0, m.Players[0].Status(StatusType.Ates));
        }

        [Test]
        public void Kehanet_RollsOneDiePerKalkan()
        {
            var m = NewMatch();
            var me = m.Players[0];
            int hand = me.Hand.Count;
            // a c c c d: 3 Kalkan → 3 zar atılır, her biri bir ödül verir.
            Attack(m, new[] { 1, 5, 5, 5, 6 }, Ability("Kehanet"));
            Assert.AreEqual(3, m.Pending.Outcome.RewardRollDice);
            m.Pass(m.Players[1]);
            int rewards = me.Status(StatusType.Ates) + me.Status(StatusType.BuyuCemberi) + me.Status(StatusType.Koruma)
                          + (me.Hand.Count - hand) / 2;
            Assert.GreaterOrEqual(rewards, 1, "en az bir ödül alınır (tokenlerin sınırı 1)");
        }

        [Test]
        public void FlameBolt_SmallAndLargeStraight_InOneBox()
        {
            var bolt = Mage.Abilities[Ability("Alev Oku")];
            var small = bolt.Resolve(new DiceResult(F(1, 2, 3, 4, 4), Mage.Dice));
            Assert.AreEqual(6, small.Damage);
            Assert.AreEqual(1, small.Heal);
            var large = bolt.Resolve(new DiceResult(F(1, 2, 3, 4, 5), Mage.Dice));
            Assert.AreEqual(8, large.Damage);
            Assert.AreEqual(3, large.Heal);
        }

        [Test]
        public void Circle_AddsFour_Fire_BlocksDefenceRoll()
        {
            var m = NewMatch();
            var me = m.Players[0];
            me.AddStatus(StatusType.BuyuCemberi, 1);
            me.AddStatus(StatusType.Ates, 1);
            // Küçük Seri: 6 hasar + 4 (çember) = 10, Ateş ile savunma zarı atılamaz.
            Attack(m, new[] { 1, 2, 3, 4, 4 }, Ability("Alev Oku"), new AbilityOptions { Circles = 1, Fire = true });
            Assert.AreEqual(10, m.Pending.Outcome.Damage);
            Assert.IsTrue(m.Pending.Outcome.NoDefenceRoll);
            Assert.AreEqual(0, me.Status(StatusType.BuyuCemberi));
            Assert.AreEqual(0, me.Status(StatusType.Ates));
            m.Pass(m.Players[1]);
            Assert.AreEqual(DefenceStep.Response, m.DefenceStep, "savunma zarı adımı atlandı");
        }

        [Test]
        public void Fire_ThresholdIsSix()
        {
            Assert.IsFalse(MatchController.FireApplies(5));
            Assert.IsTrue(MatchController.FireApplies(6), "6 ve üstü");
        }

        [Test]
        public void Protection_BlocksHalf_RoundedUp()
        {
            // Bekçi saldırır, büyücü Koruma tokeniyle savunur.
            var m = NewMatch(first: 1);
            var mage = m.Players[0];
            mage.AddStatus(StatusType.Koruma, 1);
            mage.Hand.Clear();
            m.GoToBattle();
            m.CompleteRoll(new[] { 0, 1, 2, 3, 4 }, F(1, 1, 1, 1, 1));   // Kılıç Darbesi: 5 Kılıç → 7 hasar
            m.GoToAttack();
            Assert.IsTrue(m.SelectAbility(0));
            Assert.AreEqual(7, m.Pending.Outcome.Damage);
            Assert.IsTrue(m.UseProtection(mage), "Battle tepkisinde savunma kartı yerine kullanılır");
            Assert.IsFalse(m.CanUseProtection(mage), "token tükendi");
            Assert.IsTrue(m.Pass(m.Players[1]));
            Assert.IsTrue(m.Pass(mage));
            // Savunma zarı: hepsi Kitap (6) → 0 can, 3 kart.
            Assert.AreEqual(Phase.Defence, m.Phase);
            m.CompleteDefenseRoll(new[] { 0, 1, 2 }, F(6, 6, 6));
            Assert.AreEqual(4, m.TotalBlock, "7'nin yarısı yukarı yuvarlanır: 4");
            m.Pass(m.Players[1]); m.Pass(mage); m.Pass(m.Players[1]); m.Pass(mage);
            Assert.AreEqual(Phase.Main2, m.Phase);
            Assert.AreEqual(PlayerState.DefaultMaxHp - 3, mage.Hp);
            Assert.AreEqual(3, mage.Hand.Count, "her Kitap 1 kart");
        }

        [Test]
        public void Defence_HealsFivePerKalkan()
        {
            var o = MatchController.ScoreDefence(Mage, F(5, 5, 1));
            Assert.AreEqual(10, o.Heal);
            Assert.AreEqual(0, o.Draw);
        }

        [Test]
        public void Passive_SacrificesCard_ToNudgeOwnDie()
        {
            var m = NewMatch();
            var me = m.Players[0];
            m.GoToBattle();
            m.CompleteRoll(new[] { 0, 1, 2, 3, 4 }, F(1, 2, 3, 4, 4));
            int hand = me.Hand.Count;
            Assert.IsTrue(m.CanNudgeDice(me));
            Assert.IsFalse(m.CanNudgeDice(m.Players[1]), "rakip başkasının zarını bükemez");
            Assert.IsTrue(m.NudgeDie(me, 0, 4, 1));                      // 4 → 5
            Assert.AreEqual(DiceFace.Simsek, m.Dice[4]);
            Assert.AreEqual(hand - 1, me.Hand.Count);
            Assert.AreEqual(0, me.Energy, "feda enerji vermez");
            Assert.IsFalse(m.NudgeDie(me, 0, 0, -1), "1'in altına inemez");
            Assert.IsTrue(m.CurrentResult.Has(ComboType.BuyukSeri));
        }

        [Test]
        public void TokenRemoval_OnlyFromOpponent()
        {
            var m = NewMatch();
            var me = m.Players[0];
            me.AddStatus(StatusType.Ates, 1);
            var foe = m.Players[1];
            Assert.IsTrue(MatchController.CanTargetStatus(foe, me, StatusType.Ates, CardEffectKind.RemoveStatus));
            Assert.IsFalse(MatchController.CanTargetStatus(me, me, StatusType.Ates, CardEffectKind.RemoveStatus));
            Assert.IsFalse(MatchController.CanTargetStatus(foe, me, StatusType.Ates, CardEffectKind.TransferStatus));
        }
    }
}
