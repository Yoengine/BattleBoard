using NUnit.Framework;
using ZarDuello.Core;

namespace ZarDuello.Tests
{
    public class MatchTests
    {
        private static MatchController NewMatch()
        {
            var m = new MatchController(
                new PlayerState(0, "Oyuncu 1", HeroDatabase.SinirBekcisi),
                new PlayerState(1, "Oyuncu 2", HeroDatabase.SinirBekcisi),
                new SystemRandom(42));
            m.Start();
            return m;
        }

        private static DiceFace[] F(params int[] v) => System.Array.ConvertAll(v, x => (DiceFace)x);

        [Test]
        public void Turn_FlowsThroughPhases()
        {
            var m = NewMatch();
            Assert.AreEqual(Phase.Main1, m.Phase);
            Assert.IsTrue(m.GoToRoll());
            Assert.AreEqual(Phase.Roll, m.Phase);
            Assert.IsFalse(m.GoToAttack(), "atmadan saldırıya geçilemez");
            Assert.IsTrue(m.RollWithRng());
            Assert.IsTrue(m.GoToAttack());
            Assert.IsTrue(m.SkipAttack());
            Assert.AreEqual(Phase.Main2, m.Phase);
            Assert.IsTrue(m.EndTurn());
            Assert.AreEqual(1, m.ActiveIndex);
            Assert.AreEqual(Phase.Main1, m.Phase);
        }

        [Test]
        public void SwordAbility_DealsDamage_DefenseBlocksAndReflects()
        {
            var m = NewMatch();
            m.GoToRoll();
            m.CompleteRoll(new[] { 0, 1, 2, 3, 4 }, F(1, 1, 1, 1, 3)); // 4 kılıç
            m.GoToAttack();
            Assert.Contains(0, m.AvailableAbilities());
            Assert.IsTrue(m.SelectAbility(0));
            Assert.AreEqual(Phase.Defense, m.Phase);
            // savunma: 1 kalkan (2 engel), 1 kılıç (1 yansıtma)
            m.CompleteDefenseRoll(new[] { 0, 1, 2 }, F(2, 1, 3));
            Assert.AreEqual(PlayerState.DefaultMaxHp - 3, m.Players[1].Hp); // 5 - 2
            Assert.AreEqual(PlayerState.DefaultMaxHp - 1, m.Players[0].Hp);
            Assert.AreEqual(Phase.Main2, m.Phase);
        }

        [Test]
        public void ShieldStatus_AbsorbsDamage_PoisonIgnoresShield()
        {
            var p = new PlayerState(0, "T", HeroDatabase.SinirBekcisi);
            p.AddStatus(StatusType.Kalkan, 3);
            Assert.AreEqual(2, p.TakeDamage(5));
            Assert.AreEqual(0, p.Status(StatusType.Kalkan));
            p.AddStatus(StatusType.Kalkan, 3);
            Assert.AreEqual(2, p.TakeDamage(2, ignoreShield: true));
            Assert.AreEqual(3, p.Status(StatusType.Kalkan));
        }

        [Test]
        public void Poison_TicksAtIncome_AndDecays()
        {
            var m = NewMatch();
            m.Players[1].AddStatus(StatusType.Zehir, 3);
            m.GoToRoll(); m.RollWithRng(); m.GoToAttack(); m.SkipAttack(); m.EndTurn();
            Assert.AreEqual(PlayerState.DefaultMaxHp - 3, m.Players[1].Hp);
            Assert.AreEqual(2, m.Players[1].Status(StatusType.Zehir));
        }

        [Test]
        public void Stun_RemovesOneRoll()
        {
            var m = NewMatch();
            m.Players[0].AddStatus(StatusType.Sersemletme, 1);
            m.GoToRoll();
            Assert.AreEqual(2, m.Dice.RollsLeft);
            Assert.AreEqual(0, m.Players[0].Status(StatusType.Sersemletme));
        }

        [Test]
        public void LargeStraight_IsUnblockable_AndCanEndGame()
        {
            var m = NewMatch();
            m.Players[1].TakeDamage(PlayerState.DefaultMaxHp - 5);
            PlayerState winner = null;
            m.GameEnded += w => winner = w;
            m.GoToRoll();
            m.CompleteRoll(new[] { 0, 1, 2, 3, 4 }, F(2, 3, 4, 5, 6));
            m.GoToAttack();
            Assert.IsTrue(m.SelectAbility(5));
            Assert.AreEqual(Phase.GameOver, m.Phase);
            Assert.AreSame(m.Players[0], winner);
        }

        [Test]
        public void HealAbility_DoesNotGoToDefense()
        {
            var m = NewMatch();
            m.Players[0].TakeDamage(10);
            m.GoToRoll();
            m.CompleteRoll(new[] { 0, 1, 2, 3, 4 }, F(3, 3, 3, 1, 2));
            m.GoToAttack();
            Assert.IsTrue(m.SelectAbility(2));
            Assert.AreEqual(Phase.Main2, m.Phase);
            Assert.AreEqual(PlayerState.DefaultMaxHp - 6, m.Players[0].Hp);
        }
    }
}
