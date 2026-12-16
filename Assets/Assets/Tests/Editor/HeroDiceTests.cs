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
        public void ExtraAttack_StartsNewBattle_EveryTime()
        {
            var m = NewMatch();
            var passive = m.Players[1];
            passive.Hand.Clear();
            m.GoToBattle();
            for (int attack = 0; attack < 3; attack++)
            {
                Assert.AreEqual(Phase.Battle, m.Phase, "ek atak sınırsız");
                Assert.AreEqual(BattleStep.Roll, m.BattleStep);
                Assert.AreEqual(DiceSet.DefaultRolls, m.Dice.RollsLeft, "zarlar baştan atılır");
                m.CompleteRoll(new[] { 0, 1, 2, 3, 4 }, F(6, 6, 6, 6, 1));
                m.GoToAttack();
                Assert.IsTrue(m.SelectAbility(1));
                m.Pass(passive);           // Battle tepkisi
                m.Pass(m.Players[0]);      // Defence tepkisi (aktif)
                m.Pass(passive);           // pasif
                m.Pass(passive);           // Defence sonu
            }
            Assert.AreEqual(3, m.ExtraAttacksThisTurn);
            Assert.AreEqual(PlayerState.DefaultMaxHp - 15, passive.Hp);
        }

        // ------------------------------------------------------ Kızıl Akıncı

        private static MatchController AkinciMatch(HeroDef foe = null)
        {
            var m = new MatchController(
                new PlayerState(0, "Akıncı", HeroDatabase.KizilAkinci),
                new PlayerState(1, "Rakip", foe ?? HeroDatabase.KizilAkinci),
                new SystemRandom(5));
            m.Start();
            m.Players[0].Hand.Clear();
            m.Players[1].Hand.Clear();
            return m;
        }

        private static int Ability(string name)
        {
            var list = HeroDatabase.KizilAkinci.Abilities;
            for (int i = 0; i < list.Count; i++) if (list[i].Name == name) return i;
            Assert.Fail(name);
            return -1;
        }

        [Test]
        public void Akinci_HasOwnDice_SevenAttacks_AndDefence()
        {
            var h = HeroDatabase.KizilAkinci;
            Assert.IsNotNull(h.Dice);
            Assert.AreEqual("Kalp", h.Dice.Name(DiceFace.Simsek));   // 5 → B
            Assert.AreEqual(7, h.Abilities.Count);
            Assert.IsNotNull(h.Defence);
        }

        [TestCase(new[] { 4, 4, 5, 1, 2 }, 3)]
        [TestCase(new[] { 4, 4, 5, 5, 2 }, 4)]
        [TestCase(new[] { 4, 4, 5, 5, 4 }, 6)]
        public void Akinci_YaraSarma_HealsByCount(int[] faces, int heal)
        {
            var o = HeroDatabase.KizilAkinci.Abilities[Ability("Yara Sarma")].Resolve(new DiceResult(F(faces)));
            Assert.AreEqual(heal, o.Heal);
            Assert.AreEqual(heal >= 4, o.RemoveOwnStatus, "4 aynı sembolde efekt kaldırır");
        }

        [Test]
        public void Akinci_Straights_UseNumbers()
        {
            var h = HeroDatabase.KizilAkinci;
            Assert.IsTrue(h.Abilities[Ability("Akın")].IsMet(new DiceResult(F(2, 3, 4, 5, 5))));
            Assert.AreEqual(11, h.Abilities[Ability("Kızıl Fırtına")].Resolve(new DiceResult(F(2, 3, 4, 5, 6))).Damage);
            Assert.AreEqual(17, h.Abilities[Ability("Kızıl Kıyamet")].Resolve(new DiceResult(F(6, 6, 6, 6, 6))).Damage);
        }

        [Test]
        public void Akinci_Defence_HealsFourPerHeart()
        {
            var m = AkinciMatch();
            var foe = m.Players[1];
            foe.TakeDamage(20);
            m.GoToBattle();
            m.CompleteRoll(new[] { 0, 1, 2, 3, 4 }, F(1, 2, 3, 4, 5));   // Büyük Seri: 11 hasar
            m.GoToAttack();
            Assert.IsTrue(m.SelectAbility(Ability("Kızıl Fırtına")));
            m.Pass(foe);
            m.CompleteDefenseRoll(new[] { 0, 1, 2 }, F(4, 5, 1));        // 2 Kalp: 8 can
            Assert.AreEqual(8, m.Pending.DefenceHeal);
            m.Pass(m.Players[0]);
            m.Pass(foe);
            m.Pass(foe);
            Assert.AreEqual(PlayerState.DefaultMaxHp - 20 + 8 - 11, foe.Hp);
        }

        [Test]
        public void Akinci_YaraSarma_RemovesOwnStatus()
        {
            var m = AkinciMatch();
            var p = m.Players[0];
            p.AddStatus(StatusType.Zehir, 2);
            m.Players[0].AddStatus(StatusType.Sersemletme, 0);
            m.GoToBattle();
            m.CompleteRoll(new[] { 0, 1, 2, 3, 4 }, F(4, 4, 5, 5, 1));
            m.GoToAttack();
            Assert.IsTrue(m.SelectAbility(Ability("Yara Sarma")));
            m.Pass(m.Players[1]);
            Assert.AreEqual(0, p.Status(StatusType.Zehir));
            Assert.AreEqual(Phase.Main2, m.Phase, "rakibi hedeflemiyor: Defence atlanır");
        }

        [Test]
        public void Akinci_SavasBorusu_RollsForExtraAttack()
        {
            int extra = 0, none = 0;
            for (int seed = 0; seed < 30; seed++)
            {
                var m = new MatchController(
                    new PlayerState(0, "Akıncı", HeroDatabase.KizilAkinci),
                    new PlayerState(1, "Rakip", HeroDatabase.SinirBekcisi),
                    new SystemRandom(seed));
                m.Start();
                m.Players[1].Hand.Clear();
                m.GoToBattle();
                m.CompleteRoll(new[] { 0, 1, 2, 3, 4 }, F(1, 2, 3, 6, 6));
                m.GoToAttack();
                Assert.IsTrue(m.SelectAbility(Ability("Savaş Borusu")));
                m.Pass(m.Players[1]);
                if (m.Phase == Phase.Battle) extra++; else { Assert.AreEqual(Phase.Main2, m.Phase); none++; }
            }
            Assert.Greater(extra, 0);
            Assert.Greater(none, 0);
        }
    }
}
