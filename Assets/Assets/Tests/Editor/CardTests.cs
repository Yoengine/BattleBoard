using NUnit.Framework;
using ZarDuello.Core;

namespace ZarDuello.Tests
{
    public class CardTests
    {
        private static MatchController NewMatch()
        {
            var m = new MatchController(
                new PlayerState(0, "Oyuncu 1", HeroDatabase.SinirBekcisi),
                new PlayerState(1, "Oyuncu 2", HeroDatabase.SinirBekcisi),
                new SystemRandom(7));
            m.Start();
            return m;
        }

        private static void GiveCard(PlayerState p, CardDef c) { p.Hand.Clear(); p.Hand.Add(c); }

        [Test]
        public void Start_DealsStartingHands_AndIncomeDraws()
        {
            var m = NewMatch();
            // 1. oyuncu ilk Income'da elini 5'e tamamlar (4 + 1).
            Assert.AreEqual(MatchController.StartingHand + 1, m.Players[0].Hand.Count);
            Assert.AreEqual(MatchController.StartingHand, m.Players[1].Hand.Count);
            Assert.AreEqual(CardDatabase.DeckFor(HeroDatabase.SinirBekcisi).Count, m.Players[1].Hand.Count + m.Players[1].Deck.Count);
        }

        [Test]
        public void Sacrifice_GivesEnergy_ThenCardCanBePlayed()
        {
            var m = NewMatch();
            var p = m.Players[0];
            p.Hand.Clear();
            p.Hand.Add(TestCards.AniDarbe);
            p.Hand.Add(TestCards.SifaliIksir);
            p.Hand.Add(TestCards.KalkanKaldir);
            Assert.IsFalse(m.CanPlay(p, TestCards.AniDarbe));
            Assert.IsTrue(m.SacrificeCard(p, 1));
            Assert.IsTrue(m.SacrificeCard(p, 1));
            Assert.AreEqual(2, p.Energy);
            Assert.IsTrue(m.PlayCard(p, 0));
            Assert.AreEqual(0, p.Energy);
            Assert.AreEqual(PlayerState.DefaultMaxHp - 3, m.Players[1].Hp);
            Assert.AreEqual(3, p.Discard.Count);
        }

        [Test]
        public void OpponentCannotPlay_OnActiveTurn_ButCanAsResponse()
        {
            var m = NewMatch();
            var def = m.Players[1];
            GiveCard(def, TestCards.Siper);
            def.GainEnergy(5);
            Assert.IsFalse(m.CanPlay(def, TestCards.Siper));

            m.GoToBattle();
            m.CompleteRoll(new[] { 0, 1, 2, 3, 4 }, new[] { DiceFace.Kilic, DiceFace.Kilic, DiceFace.Kilic, DiceFace.Kilic, DiceFace.Kilic });
            m.GoToAttack();
            m.SelectAbility(0); // 7 hasar, tepki penceresi açılır (söz pasifte)
            def.GainEnergy(2);                 // enerji aşama değişince yok olduğu için şimdi verilir
            Assert.IsTrue(m.PlayCard(def, 0)); // +4 engel
            Assert.IsTrue(m.Pass(m.Players[0]));
            Assert.IsTrue(m.Pass(def));
            m.CompleteDefenseRoll(new[] { 0, 1, 2 }, new[] { DiceFace.Kalp, DiceFace.Kalp, DiceFace.Kalp });
            Assert.IsTrue(m.Pass(m.Players[0]));
            Assert.IsTrue(m.Pass(def));
            Assert.IsTrue(m.Pass(def)); // Defence sonu
            Assert.AreEqual(PlayerState.DefaultMaxHp - 3, def.Hp);
        }

        [Test]
        public void AttackBonus_AndPermanentUpgrade_AddDamage()
        {
            var m = NewMatch();
            var p = m.Players[0];
            p.GainEnergy(10);
            p.Hand.Clear();
            p.Hand.Add(TestCards.BilemeTasi);
            p.Hand.Add(TestCards.KeskinKenar);
            Assert.IsTrue(m.PlayCard(p, 0));   // Bileme Taşı (yeşil, Main)
            Assert.IsFalse(m.CanPlay(p, TestCards.KeskinKenar), "mavi kart Main'de oynanmaz");
            m.GoToBattle();
            p.GainEnergy(1);
            Assert.IsTrue(m.PlayCard(p, 0));   // Keskin Kenar (mavi, Battle)
            m.CompleteRoll(new[] { 0, 1, 2, 3, 4 }, new[] { DiceFace.Kilic, DiceFace.Kilic, DiceFace.Kilic, DiceFace.Kalp, DiceFace.Kalp });
            m.GoToAttack();
            m.SelectAbility(0); // 3 + 2 + 1
            Assert.AreEqual(6, m.Pending.Outcome.Damage);
            Assert.AreEqual(0, p.NextAttackBonus);
        }

        [Test]
        public void ExtraRoll_InRollPhase_AddsRoll()
        {
            var m = NewMatch();
            var p = m.Players[0];
            GiveCard(p, TestCards.SansTilsimi);
            m.GoToBattle();
            p.GainEnergy(1);
            Assert.IsTrue(m.PlayCard(p, 0));
            Assert.AreEqual(4, m.Dice.RollsLeft);
        }

        // ------------------------------------------------------- feda geri alma

        [Test]
        public void UndoSacrifice_RestoresHandAndEnergy()
        {
            var m = NewMatch();
            var p = m.Players[0];
            p.Hand.Clear();
            p.Hand.Add(TestCards.AniDarbe);
            p.Hand.Add(TestCards.SifaliIksir);
            p.Hand.Add(TestCards.KalkanKaldir);
            int discardBefore = p.Discard.Count;

            Assert.IsFalse(m.CanUndoSacrifice(p));
            Assert.IsTrue(m.SacrificeCard(p, 1));
            Assert.IsTrue(m.CanUndoSacrifice(p));
            Assert.IsTrue(m.UndoSacrifice(p));

            CollectionAssert.AreEqual(new[] { TestCards.AniDarbe, TestCards.SifaliIksir, TestCards.KalkanKaldir }, p.Hand);
            Assert.AreEqual(0, p.Energy);
            Assert.AreEqual(discardBefore, p.Discard.Count);
            Assert.IsFalse(m.CanUndoSacrifice(p));
        }

        [Test]
        public void UndoSacrifice_IsLastInFirstOut()
        {
            var m = NewMatch();
            var p = m.Players[0];
            p.Hand.Clear();
            p.Hand.Add(TestCards.AniDarbe);
            p.Hand.Add(TestCards.SifaliIksir);
            Assert.IsTrue(m.SacrificeCard(p, 0)); // Ani Darbe
            Assert.IsTrue(m.SacrificeCard(p, 0)); // Şifalı İksir
            Assert.AreEqual(2, m.UndoableSacrifices(p));

            Assert.IsTrue(m.UndoSacrifice(p));
            CollectionAssert.AreEqual(new[] { TestCards.SifaliIksir }, p.Hand);
            Assert.IsTrue(m.UndoSacrifice(p));
            CollectionAssert.AreEqual(new[] { TestCards.AniDarbe, TestCards.SifaliIksir }, p.Hand);
            Assert.AreEqual(0, p.Energy);
            Assert.IsFalse(m.UndoSacrifice(p));
        }

        [Test]
        public void UndoSacrifice_NotAllowed_AfterEnergySpent()
        {
            var m = NewMatch();
            var p = m.Players[0];
            p.Hand.Clear();
            p.Hand.Add(CardDatabase.HizliDusunce);
            p.Hand.Add(TestCards.SifaliIksir);
            Assert.IsTrue(m.SacrificeCard(p, 1));
            Assert.IsTrue(m.PlayCard(p, 0)); // 1 enerji harcandı (2 kart çekildi)
            Assert.IsFalse(m.CanUndoSacrifice(p));
            Assert.IsFalse(m.UndoSacrifice(p));
            Assert.AreEqual(2, p.Hand.Count);
        }

        [Test]
        public void UndoSacrifice_NotAllowed_AfterPhaseChange()
        {
            var m = NewMatch();
            var p = m.Players[0];
            Assert.IsTrue(m.SacrificeCard(p, 0));
            Assert.IsTrue(m.GoToBattle()); // aşama değişti
            Assert.IsFalse(m.CanUndoSacrifice(p));
            Assert.IsFalse(m.UndoSacrifice(p));
            Assert.AreEqual(0, p.Energy, "kullanılmayan enerji aşama değişince yok olur");
        }

        [Test]
        public void UndoSacrifice_OnlyByTheSamePlayer()
        {
            var m = NewMatch();
            Assert.IsTrue(m.SacrificeCard(m.Players[0], 0));
            Assert.IsFalse(m.UndoSacrifice(m.Players[1]));
            Assert.IsTrue(m.CanUndoSacrifice(m.Players[0]));
        }

        [Test]
        public void DeckReshufflesDiscard_WhenEmpty()
        {
            var m = NewMatch();
            var p = m.Players[0];
            p.Discard.AddRange(p.Deck);
            p.Deck.Clear();
            p.Hand.Clear();
            m.Draw(p, 2);
            Assert.AreEqual(2, p.Hand.Count);
            Assert.AreEqual(0, p.Discard.Count);
        }

        // ------------------------------------------------------------ renkler

        [Test]
        public void Colors_DefineWhoAndWhen()
        {
            var m = NewMatch();
            var active = m.Players[0];
            var passive = m.Players[1];
            active.GainEnergy(10);
            passive.GainEnergy(10);

            // Main 1: yalnızca aktifin yeşil kartları.
            Assert.IsTrue(m.CanPlay(active, TestCards.AniDarbe));
            Assert.IsFalse(m.CanPlay(active, TestCards.KeskinKenar));
            Assert.IsFalse(m.CanPlay(active, TestCards.Siper));
            Assert.IsFalse(m.CanPlay(passive, TestCards.KalkanKaldir));

            // Battle: aktifin mavi kartları.
            m.GoToBattle();
            active.GainEnergy(10);
            passive.GainEnergy(10);
            Assert.IsTrue(m.CanPlay(active, TestCards.SansTilsimi));
            Assert.IsTrue(m.CanPlay(active, TestCards.KalkanKaldir), "kırmızı aktifken de oynanır");
            Assert.IsFalse(m.CanPlay(active, TestCards.AniDarbe));
            m.CompleteRoll(new[] { 0, 1, 2, 3, 4 }, new[] { DiceFace.Kilic, DiceFace.Kilic, DiceFace.Kilic, DiceFace.Kilic, DiceFace.Kalp });
            m.GoToAttack();
            m.SelectAbility(0);

            // Tepki: pasif kırmızı oynar, mavi oynayamaz; aktif kendi saldırısını engelleyemez.
            Assert.IsTrue(m.CanPlay(passive, TestCards.KalkanKaldir));
            Assert.IsFalse(m.CanPlay(passive, TestCards.KeskinKenar));
            Assert.IsTrue(m.Pass(passive));
            m.CompleteDefenseRoll(new[] { 0, 1, 2 }, new[] { DiceFace.Kalp, DiceFace.Kalp, DiceFace.Kalp });
            active.GainEnergy(10);
            passive.GainEnergy(10);
            Assert.IsTrue(m.CanPlay(active, TestCards.KeskinKenar));
            Assert.IsFalse(m.CanPlay(active, TestCards.Siper));
        }
    }
}
