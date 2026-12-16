using System.Collections.Generic;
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
                Assert.GreaterOrEqual(h.Abilities.Count, 6, h.Name);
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
            // Kızıl Akıncı (kendi zarı): iki 6 (Şimşek) Şimşek yeteneklerinin anahtarı; tutulmalı.
            var m = new MatchController(
                new PlayerState(0, "A", HeroDatabase.KizilAkinci),
                new PlayerState(1, "B", HeroDatabase.SinirBekcisi),
                new SystemRandom(3));
            m.Start();
            m.GoToBattle();
            m.CompleteRoll(new[] { 0, 1, 2, 3, 4 }, new[] { (DiceFace)1, (DiceFace)6, (DiceFace)4, (DiceFace)2, (DiceFace)6 });
            var h = AiBrain.ChooseHolds(m);
            Assert.IsTrue(h[1] && h[4], "Şimşekler (6) tutulmalı");
        }
    }
}
