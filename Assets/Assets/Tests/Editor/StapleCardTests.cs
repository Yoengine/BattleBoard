using NUnit.Framework;
using ZarDuello.Core;

namespace ZarDuello.Tests
{
    /// <summary>Her kahramanda bulunan ortak (staple) kartlar, beyaz kartlar ve enerji kuralı.</summary>
    public class StapleCardTests
    {
        private static DiceFace[] F(params int[] v) => System.Array.ConvertAll(v, x => (DiceFace)x);

        private static MatchController NewMatch()
        {
            var m = new MatchController(
                new PlayerState(0, "Oyuncu 1", HeroDatabase.SinirBekcisi),
                new PlayerState(1, "Oyuncu 2", HeroDatabase.SinirBekcisi),
                new SystemRandom(11));
            m.Start();
            return m;
        }

        private static void Hand(PlayerState p, params CardDef[] cards) { p.Hand.Clear(); p.Hand.AddRange(cards); }

        /// <summary>Battle'a geçer ve zarları verilen yüzlerle atar (yetenek seçilmez).</summary>
        private static void RollBattle(MatchController m, params int[] faces)
        {
            m.GoToBattle();
            m.CompleteRoll(new[] { 0, 1, 2, 3, 4 }, F(faces));
        }

        /// <summary>Aktif 4 Kılıçla Kılıç Darbesi'ni (5 hasar) seçer; Battle tepki penceresi açılır.</summary>
        private static void SwordAttack(MatchController m)
        {
            RollBattle(m, 1, 1, 1, 1, 3);
            m.GoToAttack();
            Assert.IsTrue(m.SelectAbility(0));
        }

        // ------------------------------------------------------------- deste

        [Test]
        public void Deck_Is18Staples_Plus2Signatures()
        {
            int staples = 0;
            foreach (var s in CardDatabase.Staples) staples += s.Count;
            Assert.AreEqual(18, staples);
            Assert.AreEqual(18, CardDatabase.StarterDeck().Count);
            foreach (var h in HeroDatabase.All)
                Assert.AreEqual(20, CardDatabase.DeckFor(h).Count);
        }

        // ----------------------------------------------------------- enerji

        [Test]
        public void Energy_LeftoverVanishes_AfterPlayingACard()
        {
            var m = NewMatch();
            var p = m.Players[0];
            Hand(p, CardDatabase.HizliDusunce, CardDatabase.DegerliGanimet);
            Assert.IsTrue(m.SacrificeCard(p, 1)); // Ganimet: 2 enerji
            Assert.AreEqual(2, p.Energy);
            Assert.IsTrue(m.PlayCard(p, 0));     // Hızlı Düşünce: 1 enerji
            Assert.AreEqual(0, p.Energy, "artan 1 enerji yok olur");
        }

        [Test]
        public void Energy_Vanishes_OnPhaseChange_NotOnPriorityChange()
        {
            var m = NewMatch();
            var active = m.Players[0];
            var passive = m.Players[1];
            active.GainEnergy(3);
            m.GoToBattle();
            Assert.AreEqual(0, active.Energy, "aşama değişince enerji yok olur");

            m.CompleteRoll(new[] { 0, 1, 2, 3, 4 }, F(1, 1, 1, 1, 3));
            m.GoToAttack();
            m.SelectAbility(0);
            passive.GainEnergy(2);
            active.GainEnergy(2);
            Hand(passive, CardDatabase.HizliDusunce);
            m.Pass(passive);  // pencere kapanır, Defence'a geçilir (aşama değişti)
            Assert.AreEqual(0, passive.Energy);
        }

        [Test]
        public void DegerliGanimet_CannotBePlayed_ButGivesTwoEnergy()
        {
            var m = NewMatch();
            var p = m.Players[0];
            Hand(p, CardDatabase.DegerliGanimet);
            p.GainEnergy(5);
            Assert.IsFalse(m.CanPlay(p, CardDatabase.DegerliGanimet));
            p.ResetEnergy();
            Assert.IsTrue(m.SacrificeCard(p, 0));
            Assert.AreEqual(2, p.Energy);
            Assert.IsTrue(m.UndoSacrifice(p));
            Assert.AreEqual(0, p.Energy);
        }

        // --------------------------------------------------------- zar kartları

        [Test]
        public void KaderDegistir_SetsTwoDice()
        {
            var m = NewMatch();
            var p = m.Players[0];
            Hand(p, CardDatabase.KaderDegistir);
            RollBattle(m, 1, 2, 3, 4, 5);
            p.GainEnergy(3);
            var t = new CardTarget { Dice = new[] { 1, 2 }, Faces = F(1, 1) };
            Assert.IsTrue(m.PlayCard(p, 0, t));
            Assert.AreEqual(DiceFace.Kilic, m.Dice[1]);
            Assert.AreEqual(DiceFace.Kilic, m.Dice[2]);
            Assert.AreEqual(0, p.Energy);
        }

        [Test]
        public void ZarKartlari_NeedRolledDice_AndValidTarget()
        {
            var m = NewMatch();
            var p = m.Players[0];
            Hand(p, CardDatabase.ZarBuyusu);
            m.GoToBattle();
            p.GainEnergy(2);
            Assert.IsFalse(m.CanPlay(p, CardDatabase.ZarBuyusu), "zar atılmadan hedef yok");
            m.CompleteRoll(new[] { 0, 1, 2, 3, 4 }, F(1, 2, 3, 4, 5));
            Assert.IsFalse(m.PlayCard(p, 0, null), "hedefsiz oynanmaz");
            Assert.IsFalse(m.PlayCard(p, 0, new CardTarget { Dice = new[] { 9 }, Faces = F(1) }));
            Assert.IsTrue(m.PlayCard(p, 0, new CardTarget { Dice = new[] { 4 }, Faces = F(6) }));
            Assert.AreEqual(DiceFace.Kurukafa, m.Dice[4]);
        }

        [Test]
        public void InceAyar_ChangesByOne_WithinOneToSix()
        {
            var m = NewMatch();
            var p = m.Players[0];
            Hand(p, CardDatabase.InceAyar);
            RollBattle(m, 1, 2, 3, 4, 6);
            p.GainEnergy(1);
            Assert.IsFalse(m.PlayCard(p, 0, new CardTarget { Dice = new[] { 0 }, Delta = -1 }), "1'in altı olmaz");
            Assert.IsFalse(m.PlayCard(p, 0, new CardTarget { Dice = new[] { 4 }, Delta = 1 }), "6'nın üstü olmaz");
            Assert.IsFalse(m.PlayCard(p, 0, new CardTarget { Dice = new[] { 2 }, Delta = 2 }));
            Assert.IsTrue(m.PlayCard(p, 0, new CardTarget { Dice = new[] { 2 }, Delta = -1 }));
            Assert.AreEqual(DiceFace.Kalkan, m.Dice[2]);
        }

        [Test]
        public void AynaZar_CopiesAnotherDie()
        {
            var m = NewMatch();
            var p = m.Players[0];
            Hand(p, CardDatabase.AynaZar);
            RollBattle(m, 1, 2, 3, 4, 5);
            p.GainEnergy(1);
            Assert.IsFalse(m.PlayCard(p, 0, new CardTarget { Dice = new[] { 3 }, Source = 3 }));
            Assert.IsTrue(m.PlayCard(p, 0, new CardTarget { Dice = new[] { 3 }, Source = 0 }));
            Assert.AreEqual(DiceFace.Kilic, m.Dice[3]);
        }

        [Test]
        public void BlueDiceCards_OnlyOwnDice_RedCanTouchOpponents()
        {
            var m = NewMatch();
            var active = m.Players[0];
            var passive = m.Players[1];
            SwordAttack(m);
            m.Pass(passive);
            m.CompleteDefenseRoll(new[] { 0, 1, 2 }, F(3, 3, 3));
            Assert.AreEqual(Phase.Defence, m.Phase);
            active.GainEnergy(5);
            // Defence'ta zarlar pasifin: aktifin mavi Usta Eli oynanamaz, kırmızı Zar Büyüsü oynanır.
            Assert.IsFalse(m.CanPlay(active, CardDatabase.UstaEli));
            Assert.IsTrue(m.CanPlay(active, CardDatabase.ZarBuyusu));
            // Sarsıntı yalnızca rakibin zarına: Battle'da aktif kendi zarına oynayamaz.
            var m2 = NewMatch();
            RollBattle(m2, 1, 2, 3, 4, 5);
            m2.Players[0].GainEnergy(5);
            Assert.IsFalse(m2.CanPlay(m2.Players[0], CardDatabase.Sarsinti));
        }

        [Test]
        public void Sarsinti_RerollsOpponentDie_DuringBattleResponse()
        {
            var m = NewMatch();
            var passive = m.Players[1];
            Hand(passive, CardDatabase.Sarsinti);
            SwordAttack(m);
            passive.GainEnergy(1);
            Assert.IsTrue(m.PlayCard(passive, 0, new CardTarget { Dice = new[] { 0 } }));
            Assert.AreEqual(0, passive.Energy);
        }

        [Test]
        public void ChangingDice_InBattleResponse_CanFizzleTheAbility()
        {
            var m = NewMatch();
            var active = m.Players[0];
            var passive = m.Players[1];
            Hand(passive, CardDatabase.ZarBuyusu);
            RollBattle(m, 1, 1, 1, 3, 3);   // 3 Kılıç: tam sınırda
            m.GoToAttack();
            Assert.IsTrue(m.SelectAbility(0));
            passive.GainEnergy(2);
            Assert.IsTrue(m.PlayCard(passive, 0, new CardTarget { Dice = new[] { 0 }, Faces = F(3) }));
            Assert.IsTrue(m.Pending.Fizzled);
            m.Pass(active);
            m.Pass(passive);
            Assert.AreEqual(Phase.Main2, m.Phase, "yetenek boşa gitti");
            Assert.AreEqual(PlayerState.DefaultMaxHp, passive.Hp);
        }

        [Test]
        public void ChangingDice_InBattleResponse_RecalculatesDamage()
        {
            // Pasif bir zarı değiştirir, söz aktife geçer; aktif de kendi zarını değiştirir.
            var m2 = NewMatch();
            var a2 = m2.Players[0];
            var p2 = m2.Players[1];
            Hand(a2, CardDatabase.UstaEli);
            Hand(p2, CardDatabase.HizliDusunce);
            p2.Hand.Add(CardDatabase.InceAyar);
            SwordAttack(m2);                 // 4 Kılıç: 5 hasar
            p2.GainEnergy(1);
            Assert.IsTrue(m2.PlayCard(p2, 1, new CardTarget { Dice = new[] { 4 }, Delta = 1 })); // Kalp → Yıldız
            a2.GainEnergy(1);
            Assert.IsTrue(m2.PlayCard(a2, 0, new CardTarget { Dice = new[] { 4 }, Faces = F(1) }));
            Assert.AreEqual(7, m2.Pending.Outcome.Damage, "5 Kılıç: 7 hasar");
        }

        [Test]
        public void ChangingDefenceDice_RescoresBlock()
        {
            var m = NewMatch();
            var active = m.Players[0];
            var passive = m.Players[1];
            Hand(passive, CardDatabase.ZarBuyusu); // kırmızı: pasif de oynar
            SwordAttack(m);
            m.Pass(passive);
            m.CompleteDefenseRoll(new[] { 0, 1, 2 }, F(3, 3, 3));
            Assert.AreEqual(0, m.TotalBlock);
            m.Pass(active);
            passive.GainEnergy(2);
            Assert.IsTrue(m.PlayCard(passive, 0, new CardTarget { Dice = new[] { 0 }, Faces = F(2) }));
            Assert.AreEqual(MatchController.BlockPerShieldFace, m.TotalBlock);
        }

        // ------------------------------------------------------ çekme ve durum

        [Test]
        public void BilgeKitabi_DrawsThree()
        {
            var m = NewMatch();
            var p = m.Players[0];
            Hand(p, CardDatabase.BilgeKitabi);
            p.GainEnergy(2);
            Assert.IsTrue(m.PlayCard(p, 0));
            Assert.AreEqual(3, p.Hand.Count);
        }

        [Test]
        public void Arinma_RemovesStatus_FromEitherPlayer()
        {
            var m = NewMatch();
            var p = m.Players[0];
            Hand(p, CardDatabase.Arinma, CardDatabase.Arinma);
            Assert.IsFalse(m.CanPlay(p, CardDatabase.Arinma), "kaldırılacak efekt yok");
            m.Players[1].AddStatus(StatusType.Kalkan, 2);
            Assert.IsTrue(m.PlayCard(p, 0, new CardTarget { Player = 1, Status = StatusType.Kalkan }));
            Assert.AreEqual(0, m.Players[1].Status(StatusType.Kalkan));
        }

        [Test]
        public void LanetAktarimi_MovesStatus_ToOtherPlayer()
        {
            var m = NewMatch();
            var p = m.Players[0];
            Hand(p, CardDatabase.LanetAktarimi);
            p.AddStatus(StatusType.Zehir, 2);
            p.GainEnergy(1);
            Assert.IsTrue(m.PlayCard(p, 0, new CardTarget { Player = 0, Status = StatusType.Zehir }));
            Assert.AreEqual(0, p.Status(StatusType.Zehir));
            Assert.AreEqual(2, m.Players[1].Status(StatusType.Zehir));
        }

        // ------------------------------------------------------- beyaz kartlar

        [Test]
        public void DemirKalkan_And_KucukKalkan_BlockDamage_OnlyForDefender()
        {
            var m = NewMatch();
            var active = m.Players[0];
            var passive = m.Players[1];
            Hand(passive, CardDatabase.DemirKalkan, CardDatabase.KucukKalkan);
            Hand(active, CardDatabase.KucukKalkan);
            SwordAttack(m);                         // 5 hasar
            passive.GainEnergy(1);
            Assert.IsTrue(m.PlayCard(passive, 1));  // Küçük Kalkan: 0 enerji, +2 engel
            Assert.IsFalse(m.CanPlay(active, CardDatabase.KucukKalkan), "saldıran kendi saldırısını engelleyemez");
            m.Pass(active);
            passive.GainEnergy(1);
            Assert.IsTrue(m.PlayCard(passive, 0));  // Demir Kalkan: +6 engel
            Assert.AreEqual(8, m.Pending.ExtraBlock);
        }

        [Test]
        public void KoruyucuMuska_BlocksIncomingPoison()
        {
            var m = NewMatch();
            var active = m.Players[0];
            var passive = m.Players[1];
            Hand(passive, CardDatabase.KoruyucuMuska);
            RollBattle(m, 6, 6, 6, 3, 3);          // Zehirli Diken: 2 hasar + 2 Zehir
            m.GoToAttack();
            Assert.IsTrue(m.SelectAbility(3));
            Assert.IsTrue(m.PlayCard(passive, 0, new CardTarget { Status = StatusType.Zehir, BlockIncoming = true }));
            m.Pass(active);
            m.Pass(passive);
            m.CompleteDefenseRoll(new[] { 0, 1, 2 }, F(3, 3, 3));
            m.Pass(active);
            m.Pass(passive);
            m.Pass(passive);
            Assert.AreEqual(Phase.Main2, m.Phase);
            Assert.AreEqual(0, passive.Status(StatusType.Zehir), "zehir engellendi");
            Assert.AreEqual(PlayerState.DefaultMaxHp - 2, passive.Hp);
        }

        [Test]
        public void KoruyucuMuska_CannotBlock_WhatIsNotComing()
        {
            var m = NewMatch();
            var passive = m.Players[1];
            Hand(passive, CardDatabase.KoruyucuMuska);
            SwordAttack(m);                         // yalnız hasar, efekt yok
            Assert.IsFalse(m.CanPlay(passive, CardDatabase.KoruyucuMuska));
            passive.AddStatus(StatusType.Sersemletme, 1);
            Assert.IsTrue(m.PlayCard(passive, 0, new CardTarget { Player = 1, Status = StatusType.Sersemletme }));
            Assert.AreEqual(0, passive.Status(StatusType.Sersemletme));
        }
    }
}
