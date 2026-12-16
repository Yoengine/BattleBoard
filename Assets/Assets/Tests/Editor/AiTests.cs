using NUnit.Framework;
using ZarDuello.Core;

namespace ZarDuello.Tests
{
    public class AiTests
    {
        [Test]
        public void AiVsAi_GamesFinish_WithoutGettingStuck()
        {
            for (int seed = 1; seed <= 25; seed++)
            {
                var m = new MatchController(
                    new PlayerState(0, "A", HeroDatabase.SinirBekcisi),
                    new PlayerState(1, "B", HeroDatabase.SinirBekcisi),
                    new SystemRandom(seed));
                m.Start();
                int steps = 0;
                while (m.Phase != Phase.GameOver && steps < 5000)
                {
                    var a = AiBrain.Decide(m);
                    Assert.IsTrue(AiBrain.ExecuteHeadless(m, a), $"seed {seed}: eylem başarısız {a} ({m.Phase})");
                    steps++;
                }
                Assert.AreEqual(Phase.GameOver, m.Phase, $"seed {seed}: oyun bitmedi");
                Assert.Less(m.TurnNumber, 200, $"seed {seed}: oyun çok uzun sürdü");
            }
        }

        [Test]
        public void Holds_KeepMostCommonFace()
        {
            var m = new MatchController(
                new PlayerState(0, "A", HeroDatabase.SinirBekcisi),
                new PlayerState(1, "B", HeroDatabase.SinirBekcisi),
                new SystemRandom(3));
            m.Start();
            m.GoToBattle();
            // Üç Kılıç: dörtlü/beşli için Kılıçları tut, gerisini yeniden at.
            m.CompleteRoll(new[] { 0, 1, 2, 3, 4 }, new[] { DiceFace.Kilic, DiceFace.Kurukafa, DiceFace.Kilic, DiceFace.Kalp, DiceFace.Kilic });
            var h = AiBrain.ChooseHolds(m);
            CollectionAssert.AreEqual(new[] { true, false, true, false, true }, h);
        }

        [Test]
        public void Holds_GoForStraight_WhenFourDistinctInWindow()
        {
            var m = new MatchController(
                new PlayerState(0, "A", HeroDatabase.SinirBekcisi),
                new PlayerState(1, "B", HeroDatabase.SinirBekcisi),
                new SystemRandom(3));
            m.Start();
            m.GoToBattle();
            m.CompleteRoll(new[] { 0, 1, 2, 3, 4 }, new[] { DiceFace.Kalkan, DiceFace.Kalp, DiceFace.Yildiz, DiceFace.Simsek, DiceFace.Simsek });
            var h = AiBrain.ChooseHolds(m);
            CollectionAssert.AreEqual(new[] { true, true, true, true, false }, h);
        }
    }
}
