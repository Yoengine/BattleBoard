using System.Collections.Generic;
using NUnit.Framework;
using ZarDuello.Core;

namespace ZarDuello.Tests
{
    /// <summary>Tur aşamaları, Income el limiti ve maç içindeki tepki pencereleri.</summary>
    public class TurnPhaseTests
    {
        private static DiceFace[] F(params int[] v) => System.Array.ConvertAll(v, x => (DiceFace)x);

        private static MatchController NewMatch(HeroDef hero2 = null)
        {
            return new MatchController(
                new PlayerState(0, "Oyuncu 1", TestHeroes.Classic),
                new PlayerState(1, "Oyuncu 2", hero2 ?? TestHeroes.Classic),
                new SystemRandom(42));
        }

        /// <summary>Aktif oyuncu 4 Kılıç atar ve Kılıç Darbesi'ni (5 hasar) seçer.</summary>
        private static void SelectSwordAttack(MatchController m)
        {
            m.GoToBattle();
            m.CompleteRoll(new[] { 0, 1, 2, 3, 4 }, F(1, 1, 1, 1, 3));
            m.GoToAttack();
            Assert.IsTrue(m.SelectAbility(0));
        }

        private static void SetHand(PlayerState p, int count)
        {
            p.Deck.AddRange(p.Hand);
            p.Hand.Clear();
            for (int i = 0; i < count; i++) { p.Hand.Add(p.Deck[0]); p.Deck.RemoveAt(0); }
        }

        // ------------------------------------------------------------- aşamalar

        [Test]
        public void Phases_FollowTurnOrder_AndActiveChangesAfterEnd()
        {
            var m = NewMatch();
            var seen = new List<Phase>();
            m.PhaseChanged += seen.Add;
            m.Start();

            SelectSwordAttack(m);
            m.Pass(m.Players[1]);                                  // Battle tepkisi
            m.CompleteDefenseRoll(new[] { 0, 1, 2 }, F(3, 3, 3)); // savunma zarı
            m.Pass(m.Players[0]);                                  // Defence tepkisi
            m.Pass(m.Players[1]);
            m.Pass(m.Players[1]);                                  // Defence sonu
            Assert.IsTrue(m.EndTurn());

            CollectionAssert.AreEqual(new[]
            {
                Phase.Pre, Phase.Income, Phase.Main1, Phase.Battle, Phase.Defence, Phase.Main2, Phase.End,
                Phase.Pre, Phase.Income, Phase.Main1
            }, seen);
            Assert.AreEqual(1, m.ActiveIndex);
            Assert.AreEqual(2, m.TurnNumber);
        }

        [Test]
        public void EndTurn_OnlyFromMain2()
        {
            var m = NewMatch();
            m.Start();
            Assert.IsFalse(m.EndTurn());
            m.GoToBattle();
            Assert.IsFalse(m.EndTurn());
        }

        // ---------------------------------------------------------------- Income

        [Test]
        public void Income_DrawsUpToDefaultLimit()
        {
            var m = NewMatch();
            m.Start();
            var p2 = m.Players[1];
            SetHand(p2, 2);
            m.GoToBattle(); m.RollWithRng(); m.GoToAttack(); m.SkipAttack(); m.EndTurn();
            Assert.AreEqual(HeroDef.DefaultHandLimit, p2.Hand.Count, "2 karttan 5'e: 3 kart çekilmeli");
        }

        [Test]
        public void Income_DoesNotDraw_WhenHandAtOrOverLimit()
        {
            var m = NewMatch();
            m.Start();
            var p2 = m.Players[1];
            SetHand(p2, 6);
            m.GoToBattle(); m.RollWithRng(); m.GoToAttack(); m.SkipAttack(); m.EndTurn();
            Assert.AreEqual(6, p2.Hand.Count);
            Assert.AreEqual(0, p2.Energy, "Income'da enerji kazanılmaz");
        }

        [Test]
        public void Income_UsesHeroSpecificLimit()
        {
            var b = TestHeroes.Classic;
            var bigHand = new HeroDef("test", "Test", "Test", "Test", b.Abilities, b.SignatureCards, handLimit: 7);
            var m = NewMatch(bigHand);
            m.Start();
            var p2 = m.Players[1];
            SetHand(p2, 2);
            m.GoToBattle(); m.RollWithRng(); m.GoToAttack(); m.SkipAttack(); m.EndTurn();
            Assert.AreEqual(7, p2.Hand.Count);
        }

        // ------------------------------------------------ Battle tepki penceresi

        [Test]
        public void Battle_PassiveImmediatePass_AppliesAbility()
        {
            var m = NewMatch();
            m.Start();
            SelectSwordAttack(m);
            Assert.IsTrue(m.InResponse);
            Assert.AreSame(m.Players[1], m.Controller, "söz pasiften başlar");
            Assert.IsNotNull(m.Pending);

            Assert.IsTrue(m.Pass(m.Players[1]));
            Assert.IsFalse(m.InResponse);
            Assert.AreEqual(Phase.Defence, m.Phase, "yetenek uygulandı, savunmaya geçildi");
        }

        [Test]
        public void Battle_PassivePlays_ActivePasses_PassivePasses_AppliesAbility()
        {
            var m = NewMatch();
            m.Start();
            var passive = m.Players[1];
            passive.Hand.Clear();
            passive.Hand.Add(TestCards.Siper);
            SelectSwordAttack(m);
            passive.GainEnergy(2);

            Assert.IsTrue(m.PlayCard(passive, 0));
            Assert.AreSame(m.Players[0], m.Controller);
            Assert.AreEqual(4, m.Pending.ExtraBlock);

            Assert.IsTrue(m.Pass(m.Players[0]));
            Assert.AreSame(passive, m.Controller, "aktif pas geçince soru pasife döner");
            Assert.AreEqual(Phase.Battle, m.Phase);

            Assert.IsTrue(m.Pass(passive));
            Assert.AreEqual(Phase.Defence, m.Phase);
        }

        [Test]
        public void Battle_ActiveCanBoostPendingAttack_InResponse()
        {
            var m = NewMatch();
            m.Start();
            var active = m.Players[0];
            var passive = m.Players[1];
            passive.Hand.Clear();
            passive.Hand.Add(TestCards.Siper);
            active.Hand.Clear();
            active.Hand.Add(TestCards.KeskinKenar);
            SelectSwordAttack(m);
            passive.GainEnergy(2);
            active.GainEnergy(1);

            m.PlayCard(passive, 0);
            Assert.IsTrue(m.PlayCard(active, 0));
            Assert.AreEqual(7, m.Pending.Outcome.Damage, "5 + 2");
            Assert.AreSame(passive, m.Controller);
        }

        [Test]
        public void Battle_MainOnlyCard_CannotBePlayedAsResponse()
        {
            var m = NewMatch();
            m.Start();
            var passive = m.Players[1];
            passive.Hand.Clear();
            passive.Hand.Add(TestCards.AniDarbe);
            passive.GainEnergy(5);
            SelectSwordAttack(m);
            Assert.IsFalse(m.CanPlay(passive, TestCards.AniDarbe));
        }

        // ----------------------------------------------- Defence tepki penceresi

        private static MatchController AtDefenceResponse(out PlayerState active, out PlayerState passive)
        {
            var m = NewMatch();
            m.Start();
            active = m.Players[0];
            passive = m.Players[1];
            active.Hand.Clear();
            active.Hand.Add(TestCards.KeskinKenar);
            passive.Hand.Clear();
            passive.Hand.Add(TestCards.Siper);
            SelectSwordAttack(m);
            m.Pass(passive);
            m.CompleteDefenseRoll(new[] { 0, 1, 2 }, F(3, 3, 3)); // engel yok
            active.GainEnergy(1);
            passive.GainEnergy(2);
            Assert.AreEqual(Phase.Defence, m.Phase);
            Assert.AreSame(active, m.Controller, "Defence'ta söz aktiften başlar");
            return m;
        }

        [Test]
        public void Defence_ActivePass_PassivePass_Closes()
        {
            var m = AtDefenceResponse(out var active, out var passive);
            Assert.IsTrue(m.Pass(active));
            Assert.AreSame(passive, m.Controller);
            Assert.IsTrue(m.Pass(passive));
            CloseLastCall(m, passive);
            Assert.AreEqual(Phase.Main2, m.Phase);
            Assert.AreEqual(PlayerState.DefaultMaxHp - 5, passive.Hp);
        }

        [Test]
        public void Defence_ActivePass_PassivePlays_ActivePass_Closes()
        {
            var m = AtDefenceResponse(out var active, out var passive);
            m.Pass(active);
            Assert.IsTrue(m.PlayCard(passive, 0)); // Siper: +4 engel
            Assert.AreSame(active, m.Controller);
            Assert.IsTrue(m.Pass(active));
            CloseLastCall(m, passive);
            Assert.AreEqual(Phase.Main2, m.Phase);
            Assert.AreEqual(PlayerState.DefaultMaxHp - 1, passive.Hp);
        }

        [Test]
        public void Defence_ActivePlays_PassivePlays_ActivePass_Closes()
        {
            var m = AtDefenceResponse(out var active, out var passive);
            Assert.IsTrue(m.PlayCard(active, 0));  // Keskin Kenar: +2 hasar
            Assert.AreSame(passive, m.Controller);
            Assert.IsTrue(m.PlayCard(passive, 0)); // Siper: +4 engel
            Assert.AreSame(active, m.Controller);
            Assert.IsTrue(m.Pass(active));
            CloseLastCall(m, passive);
            Assert.AreEqual(Phase.Main2, m.Phase);
            Assert.AreEqual(PlayerState.DefaultMaxHp - 3, passive.Hp); // 7 - 4
        }

        /// <summary>Defence tepki penceresi kapandı: pasife son kez sorulur, o pas deyince savunma uygulanır.</summary>
        private static void CloseLastCall(MatchController m, PlayerState passive)
        {
            Assert.AreEqual(Phase.Defence, m.Phase);
            Assert.AreEqual(DefenceStep.LastCall, m.DefenceStep);
            Assert.AreSame(passive, m.Controller);
            Assert.IsTrue(m.Pass(passive));
        }

        [Test]
        public void Defence_LastCall_PassiveCanStillPlayDefenceCard()
        {
            var m = AtDefenceResponse(out var active, out var passive);
            m.Pass(active);
            m.Pass(passive);                          // tepki penceresi kapandı
            Assert.AreEqual(DefenceStep.LastCall, m.DefenceStep);
            Assert.IsFalse(m.CanPlay(active, TestCards.KeskinKenar), "son söz yalnızca pasifte");
            Assert.IsTrue(m.PlayCard(passive, 0));    // Siper: +4 engel
            Assert.AreSame(passive, m.Controller, "kart oynasa da söz pasifte kalır");
            Assert.IsTrue(m.Pass(passive));
            Assert.AreEqual(Phase.Main2, m.Phase);
            Assert.AreEqual(PlayerState.DefaultMaxHp - 1, passive.Hp);
        }

        [Test]
        public void Sacrifice_StillWorks_InResponseWindow()
        {
            var m = NewMatch();
            m.Start();
            var passive = m.Players[1];
            passive.Hand.Clear();
            passive.Hand.Add(TestCards.Siper);
            passive.Hand.Add(TestCards.AniDarbe);
            passive.Hand.Add(TestCards.ZehirliOk);
            SelectSwordAttack(m);
            Assert.IsTrue(m.SacrificeCard(passive, 1));
            Assert.IsTrue(m.SacrificeCard(passive, 1));
            Assert.AreSame(passive, m.Controller, "feda söz sırasını değiştirmez");
            Assert.IsTrue(m.PlayCard(passive, 0));
            Assert.IsFalse(m.SacrificeCard(passive, 0), "söz aktife geçti");
        }

        [Test]
        public void Sacrifice_IsHiddenFromOpponent_AndUndoRestoresPile()
        {
            var m = NewMatch();
            var log = new System.Collections.Generic.List<string>();
            m.Logged += log.Add;
            m.Start();
            var passive = m.Players[1];
            passive.Hand.Clear();
            passive.Hand.Add(TestCards.Siper);
            passive.Hand.Add(TestCards.AniDarbe);
            SelectSwordAttack(m);
            Assert.IsTrue(m.SacrificeCard(passive, 1));
            Assert.IsTrue(passive.DiscardTopHidden, "feda edilen kart kapalı durur");
            Assert.IsFalse(log.Exists(l => l.Contains(TestCards.AniDarbe.Name)), "feda edilen kartın adı yazılmaz");
            Assert.IsTrue(log.Exists(l => l.Contains("bir kartını feda etti")));
            Assert.IsTrue(m.UndoSacrifice(passive));
            Assert.AreEqual(0, passive.Discard.Count);
            Assert.AreEqual(0, passive.DiscardHidden.Count);
            Assert.IsTrue(log.Exists(l => l.Contains("seçili kartının fedasını geri aldı")));
            passive.Hand.Add(TestCards.ZehirliOk);
            Assert.IsTrue(m.SacrificeCard(passive, 2));
            Assert.IsTrue(m.SacrificeCard(passive, 1)); // enerji: oynamaya yetsin
            Assert.IsTrue(m.PlayCard(passive, 0));
            Assert.IsFalse(passive.DiscardTopHidden, "oynanan kart açık görünür");
        }

        // ------------------------------------------------------- bilgisayar

        [Test]
        public void AiVsAi_EveryHeroPair_FinishesWithoutGettingStuck()
        {
            const int maxSteps = 20000; // döngü sınırı
            int responses = 0;
            foreach (var a in HeroDatabase.All)
            foreach (var b in HeroDatabase.All)
            for (int seed = 1; seed <= 4; seed++)
            {
                var m = new MatchController(new PlayerState(0, "A", a), new PlayerState(1, "B", b), new SystemRandom(seed));
                m.Start();
                int steps = 0;
                while (m.Phase != Phase.GameOver && steps < maxSteps)
                {
                    if (m.InResponse) responses++;
                    var act = AiBrain.Decide(m);
                    Assert.AreNotEqual(AiBrain.ActionType.None, act.Type, $"{a} vs {b}: karar yok ({m.Phase})");
                    Assert.IsTrue(AiBrain.ExecuteHeadless(m, act), $"{a} vs {b}, seed {seed}: eylem başarısız {act} ({m.Phase})");
                    steps++;
                }
                Assert.AreEqual(Phase.GameOver, m.Phase, $"{a} vs {b}, seed {seed}: oyun {maxSteps} adımda bitmedi");
            }
            Assert.Greater(responses, 0, "tepki pencereleri hiç açılmadı");
        }
    }
}
