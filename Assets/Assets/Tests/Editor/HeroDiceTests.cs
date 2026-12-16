using NUnit.Framework;
using ZarDuello.Core;

namespace ZarDuello.Tests
{
    /// <summary>Kahramana özel zar sembolleri, "savunma zarı atılamaz" ve ek atak altyapısı.</summary>
    public class HeroDiceTests
    {
        private static DiceFace[] F(params int[] v) => System.Array.ConvertAll(v, x => (DiceFace)x);

        /// <summary>Test kahramanı: 0) 2A+2C → 4 hasar, savunma zarı yok. 1) 4C → 5 hasar, savunma zarı yok, ek atak.</summary>
        private static readonly HeroDef TestHero = new HeroDef("test", "Test", "", "", new[]
        {
            new AbilityDef("Zarsız Vuruş", "AACC", "4 hasar, savunma zarı atılamaz",
                r => r.Count(DiceSymbol.A) >= 2 && r.Count(DiceSymbol.C) >= 2,
                r => new AbilityOutcome { Damage = 4, NoDefenceRoll = true }),
            new AbilityDef("Tekrar Vur", "CCCC", "5 hasar, savunma zarı atılamaz, yeniden atak",
                r => r.Count(DiceSymbol.C) >= 4,
                r => new AbilityOutcome { Damage = 5, NoDefenceRoll = true, ExtraAttack = true }),
        }, null, dice: new HeroDice("Kılıç", "Kalkan", "Ateş"));

        private static MatchController NewMatch()
        {
            var m = new MatchController(
                new PlayerState(0, "Oyuncu 1", TestHero),
                new PlayerState(1, "Oyuncu 2", HeroDatabase.SinirBekcisi),
                new SystemRandom(3));
            m.Start();
            return m;
        }

        [Test]
        public void Symbols_MapNumbers_OneToThreeA_FourFiveB_SixC()
        {
            var r = new DiceResult(F(1, 2, 3, 4, 6));
            Assert.AreEqual(3, r.Count(DiceSymbol.A));
            Assert.AreEqual(1, r.Count(DiceSymbol.B));
            Assert.AreEqual(1, r.Count(DiceSymbol.C));
            Assert.AreEqual(3, r.MaxOfASymbol);
            Assert.IsTrue(new DiceResult(F(1, 2, 3, 4, 5)).Has(ComboType.BuyukSeri), "seri sayılarla kontrol edilir");
            Assert.AreEqual("Ateş", TestHero.Dice.Name(DiceFace.Kurukafa));
        }

        [Test]
        public void NoDefenceRoll_SkipsDice_ButAllowsDefenceCards()
        {
            var m = NewMatch();
            var passive = m.Players[1];
            passive.Hand.Clear();
            passive.Hand.Add(CardDatabase.KucukKalkan);
            m.GoToBattle();
            m.CompleteRoll(new[] { 0, 1, 2, 3, 4 }, F(1, 2, 6, 6, 4));
            m.GoToAttack();
            Assert.IsTrue(m.SelectAbility(0));
            m.Pass(passive);                               // Battle tepkisi kapandı
            Assert.AreEqual(Phase.Defence, m.Phase);
            Assert.AreEqual(DefenceStep.Response, m.DefenceStep, "savunma zarı adımı atlandı");
            Assert.AreEqual(0, m.BeginDefenseRoll().Length);
            Assert.IsTrue(m.Pass(m.Players[0]));           // söz aktiften başlar
            Assert.IsTrue(m.PlayCard(passive, 0));         // Küçük Kalkan: 2 engel
            Assert.IsTrue(m.Pass(m.Players[0]));
            Assert.IsTrue(m.Pass(passive));                // Defence sonu
            Assert.AreEqual(Phase.Main2, m.Phase);
            Assert.AreEqual(PlayerState.DefaultMaxHp - 2, passive.Hp);
        }

        [Test]
        public void ExtraAttack_StartsNewBattle_OncePerTurn()
        {
            var m = NewMatch();
            var passive = m.Players[1];
            passive.Hand.Clear();
            for (int attack = 0; attack < 2; attack++)
            {
                if (attack == 0) m.GoToBattle();
                Assert.AreEqual(Phase.Battle, m.Phase);
                Assert.AreEqual(BattleStep.Roll, m.BattleStep);
                m.CompleteRoll(new[] { 0, 1, 2, 3, 4 }, F(6, 6, 6, 6, 1));
                m.GoToAttack();
                Assert.IsTrue(m.SelectAbility(1));
                m.Pass(passive);           // Battle tepkisi
                m.Pass(m.Players[0]);      // Defence tepkisi (aktif)
                m.Pass(passive);           // pasif
                m.Pass(passive);           // Defence sonu
            }
            Assert.AreEqual(Phase.Main2, m.Phase, "ek atak turda bir kez");
            Assert.AreEqual(PlayerState.DefaultMaxHp - 10, passive.Hp);
        }
    }
}
