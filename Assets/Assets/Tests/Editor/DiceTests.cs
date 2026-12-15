using System.Collections.Generic;
using NUnit.Framework;
using ZarDuello.Core;

namespace ZarDuello.Tests
{
    /// <summary>Sırayla verilen değerleri döndüren sahte RNG.</summary>
    public sealed class FixedRandom : IRandom
    {
        private readonly Queue<int> _values;
        public FixedRandom(params int[] values) { _values = new Queue<int>(values); }
        public int Range(int minInclusive, int maxExclusive) => _values.Count > 0 ? _values.Dequeue() : minInclusive;
    }

    public class DiceTests
    {
        private static DiceResult R(params int[] v)
        {
            var faces = new DiceFace[v.Length];
            for (int i = 0; i < v.Length; i++) faces[i] = (DiceFace)v[i];
            return new DiceResult(faces);
        }

        [Test]
        public void Roll_DecrementsRollsAndSetsValues()
        {
            var set = new DiceSet();
            set.ResetTurn();
            set.Roll(new FixedRandom(1, 2, 3, 4, 5));
            Assert.AreEqual(2, set.RollsLeft);
            Assert.AreEqual(DiceFace.Simsek, set[4]);
        }

        [Test]
        public void HeldDice_AreNotRerolled()
        {
            var set = new DiceSet();
            set.ResetTurn();
            set.Roll(new FixedRandom(6, 6, 6, 1, 2));
            set.ToggleHold(0);
            set.ToggleHold(1);
            var rolled = set.Roll(new FixedRandom(3, 3, 3));
            Assert.AreEqual(3, rolled.Length);
            Assert.AreEqual(DiceFace.Kurukafa, set[0]);
            Assert.AreEqual(DiceFace.Kurukafa, set[1]);
            Assert.AreEqual(DiceFace.Kalp, set[2]);
        }

        [Test]
        public void CannotHoldBeforeFirstRoll_AndCannotRollPastLimit()
        {
            var set = new DiceSet();
            set.ResetTurn();
            Assert.IsFalse(set.ToggleHold(0));
            var rng = new SystemRandom(1);
            set.Roll(rng); set.Roll(rng); set.Roll(rng);
            Assert.IsFalse(set.CanRoll);
            Assert.AreEqual(0, set.Roll(rng).Length);
        }

        [Test]
        public void Combos_AreDetected()
        {
            Assert.IsTrue(R(1, 1, 1, 4, 5).Has(ComboType.Uclu));
            Assert.IsFalse(R(1, 1, 2, 4, 5).Has(ComboType.Uclu));
            Assert.IsTrue(R(2, 2, 2, 2, 5).Has(ComboType.Dortlu));
            Assert.IsTrue(R(3, 3, 3, 3, 3).Has(ComboType.Besli));
            Assert.IsTrue(R(3, 3, 3, 5, 5).Has(ComboType.Ful));
            Assert.IsFalse(R(3, 3, 3, 3, 5).Has(ComboType.Ful));
            Assert.IsTrue(R(1, 2, 3, 4, 6).Has(ComboType.KucukSeri));
            Assert.IsFalse(R(1, 2, 3, 4, 6).Has(ComboType.BuyukSeri));
            Assert.IsTrue(R(2, 3, 4, 5, 6).Has(ComboType.BuyukSeri));
            Assert.IsTrue(R(2, 3, 4, 5, 6).Has(ComboType.KucukSeri));
            Assert.IsTrue(R(1, 1, 4, 4, 6).Has(ComboType.IkiCift));
            Assert.AreEqual(2, R(6, 6, 1, 2, 3).Count(DiceFace.Kurukafa));
        }

        [Test]
        public void BestComboName_PrefersStrongest()
        {
            Assert.AreEqual("Büyük Seri", R(1, 2, 3, 4, 5).BestComboName);
            Assert.AreEqual("Ful", R(4, 4, 4, 2, 2).BestComboName);
            Assert.AreEqual("-", R(1, 2, 4, 5, 6).BestComboName);
        }
    }
}
