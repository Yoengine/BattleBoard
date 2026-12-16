using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using ZarDuello.Core;

namespace ZarDuello.Tests
{
    public class HeroTests
    {
        [Test]
        public void EveryHero_HasSixAbilities_AndSignatureCards()
        {
            var ids = new HashSet<string>();
            foreach (var h in HeroDatabase.All)
            {
                Assert.IsTrue(ids.Add(h.Id), $"{h.Name}: Id tekrar ediyor");
                Assert.AreEqual(6, h.Abilities.Count, h.Name);
                Assert.IsNotEmpty(h.Description, h.Name);
                Assert.GreaterOrEqual(h.SignatureCards.Count, 1, h.Name);
                Assert.AreSame(h, HeroDatabase.ById(h.Id));
            }
            Assert.AreEqual(3, HeroDatabase.All.Count);
        }

        [Test]
        public void Deck_ContainsOnlyOwnSignatureCards()
        {
            var m = new MatchController(
                new PlayerState(0, "A", HeroDatabase.KizilAkinci),
                new PlayerState(1, "B", HeroDatabase.BataklikCadisi),
                new SystemRandom(5));
            m.Start();
            var a = new List<CardDef>(m.Players[0].Deck); a.AddRange(m.Players[0].Hand);
            var b = new List<CardDef>(m.Players[1].Deck); b.AddRange(m.Players[1].Hand);
            CollectionAssert.Contains(a, CardDatabase.SavasNarasi);
            CollectionAssert.DoesNotContain(a, CardDatabase.ZehirKazani);
            CollectionAssert.Contains(b, CardDatabase.ZehirKazani);
            CollectionAssert.DoesNotContain(b, CardDatabase.HucumEmri);
        }

        [Test]
        public void Computer_PicksDifferentHero()
        {
            var rng = new SystemRandom(11);
            foreach (var h in HeroDatabase.All)
                for (int i = 0; i < 20; i++)
                    Assert.AreNotSame(h, AiBrain.ChooseHero(h, rng));
        }

        [Test]
        public void Ai_HoldsForHeroSpecificAbility()
        {
            // Kızıl Akıncı: 2 Kılıç + 2 Şimşek zaten "Çifte Hücum"; tutulan zarlar bu dördünü korumalı.
            var m = new MatchController(
                new PlayerState(0, "A", HeroDatabase.KizilAkinci),
                new PlayerState(1, "B", HeroDatabase.SinirBekcisi),
                new SystemRandom(3));
            m.Start();
            m.GoToBattle();
            m.CompleteRoll(new[] { 0, 1, 2, 3, 4 }, new[] { DiceFace.Kilic, DiceFace.Simsek, DiceFace.Kalkan, DiceFace.Kilic, DiceFace.Simsek });
            var h = AiBrain.ChooseHolds(m);
            Assert.IsTrue(h[0] && h[1] && h[3] && h[4], "Kılıç ve Şimşekler tutulmalı");
        }

        /// <summary>
        /// Basit denge testi: her kahraman çifti bilgisayar vs bilgisayar olarak N maç oynar
        /// (başlayan oyuncu sırayla değişir). Kazanma oranları log'a yazılır ve çok uçta olmamalı.
        /// </summary>
        [Test]
        public void Balance_EveryHeroPair_WinRatesNotExtreme()
        {
            const int gamesPerPair = 60;
            const float min = 0.25f, max = 0.75f;
            var heroes = HeroDatabase.All;
            var report = new StringBuilder("[Denge] Bilgisayar vs bilgisayar, çift başına " + gamesPerPair + " maç\n");
            var failures = new List<string>();

            for (int i = 0; i < heroes.Count; i++)
            for (int j = i + 1; j < heroes.Count; j++)
            {
                int winsA = 0, winsB = 0, draws = 0, turns = 0;
                for (int g = 0; g < gamesPerPair; g++)
                {
                    var m = PlayAiGame(heroes[i], heroes[j], seed: 1000 + g, firstPlayer: g % 2);
                    turns += m.TurnNumber;
                    if (m.Winner == null) draws++;
                    else if (m.Winner.Index == 0) winsA++;
                    else winsB++;
                }
                float rate = (float)winsA / gamesPerPair;
                report.AppendLine($"{heroes[i].Name} vs {heroes[j].Name}: {winsA}-{winsB} (berabere {draws}), " +
                                  $"{heroes[i].Name} kazanma oranı %{rate * 100:0}, ort. {turns / (float)gamesPerPair:0.0} tur");
                if (rate < min || rate > max) failures.Add($"{heroes[i].Name} vs {heroes[j].Name}: %{rate * 100:0}");
            }

            UnityEngine.Debug.Log(report.ToString());
            TestContext.WriteLine(report.ToString());
            Assert.IsEmpty(failures, "Dengesiz eşleşmeler: " + string.Join(", ", failures));
        }

        private static MatchController PlayAiGame(HeroDef a, HeroDef b, int seed, int firstPlayer)
        {
            var m = new MatchController(new PlayerState(0, "A", a), new PlayerState(1, "B", b), new SystemRandom(seed));
            m.Start(firstPlayer);
            int steps = 0;
            while (m.Phase != Phase.GameOver && steps < 5000)
            {
                var act = AiBrain.Decide(m);
                Assert.IsTrue(AiBrain.ExecuteHeadless(m, act), $"{a.Name} vs {b.Name}, seed {seed}: eylem başarısız {act} ({m.Phase})");
                steps++;
            }
            Assert.AreEqual(Phase.GameOver, m.Phase, $"{a.Name} vs {b.Name}, seed {seed}: oyun bitmedi");
            return m;
        }
    }
}
