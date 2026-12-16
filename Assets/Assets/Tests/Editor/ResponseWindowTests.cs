using NUnit.Framework;
using ZarDuello.Core;

namespace ZarDuello.Tests
{
    /// <summary>Tepki penceresinin söz sırası ve kapanma kuralları (MatchController olmadan).</summary>
    public class ResponseWindowTests
    {
        private const int Active = 0, Passive = 1;

        // ---------------------------------------------------------------- Battle

        [Test]
        public void Battle_StartsWithPassive_PassiveImmediatePass_Closes()
        {
            var w = new ResponseWindow(ResponseKind.Battle, Active);
            Assert.AreEqual(Passive, w.Holder);
            Assert.IsTrue(w.Pass(Passive));
            Assert.IsFalse(w.IsOpen);
        }

        [Test]
        public void Battle_PassivePlays_ActivePasses_PassivePasses_Closes()
        {
            var w = new ResponseWindow(ResponseKind.Battle, Active);
            Assert.IsTrue(w.Play(Passive));
            Assert.AreEqual(Active, w.Holder);
            Assert.IsTrue(w.Pass(Active));
            Assert.IsTrue(w.IsOpen, "aktifin pası pencereyi kapatmaz");
            Assert.AreEqual(Passive, w.Holder);
            Assert.IsTrue(w.Pass(Passive));
            Assert.IsFalse(w.IsOpen);
        }

        [Test]
        public void Battle_ActivePlays_QuestionReturnsToPassive()
        {
            var w = new ResponseWindow(ResponseKind.Battle, Active);
            w.Play(Passive);
            Assert.IsTrue(w.Play(Active));
            Assert.AreEqual(Passive, w.Holder);
            Assert.IsTrue(w.IsOpen);
        }

        [Test]
        public void OnlyHolder_CanAnswer()
        {
            var w = new ResponseWindow(ResponseKind.Battle, Active);
            Assert.IsFalse(w.Pass(Active));
            Assert.IsFalse(w.Play(Active));
            Assert.AreEqual(Passive, w.Holder);
        }

        // --------------------------------------------------------------- Defence

        [Test]
        public void Defence_StartsWithActive_ActivePass_PassivePass_Closes()
        {
            var w = new ResponseWindow(ResponseKind.Defence, Active);
            Assert.AreEqual(Active, w.Holder);
            Assert.IsTrue(w.Pass(Active));
            Assert.IsTrue(w.IsOpen);
            Assert.AreEqual(Passive, w.Holder);
            Assert.IsTrue(w.Pass(Passive));
            Assert.IsFalse(w.IsOpen);
        }

        [Test]
        public void Defence_ActivePass_PassivePlays_ActivePass_Closes()
        {
            var w = new ResponseWindow(ResponseKind.Defence, Active);
            w.Pass(Active);
            Assert.IsTrue(w.Play(Passive));
            Assert.AreEqual(Active, w.Holder);
            Assert.IsTrue(w.Pass(Active));
            Assert.IsFalse(w.IsOpen);
        }

        [Test]
        public void Defence_ActivePlays_PassivePlays_ActivePass_Closes()
        {
            var w = new ResponseWindow(ResponseKind.Defence, Active);
            Assert.IsTrue(w.Play(Active));
            Assert.AreEqual(Passive, w.Holder);
            Assert.IsTrue(w.Play(Passive));
            Assert.AreEqual(Active, w.Holder);
            Assert.IsTrue(w.Pass(Active));
            Assert.IsFalse(w.IsOpen);
        }

        [Test]
        public void Defence_ActivePlays_PassivePasses_AskedActiveAgain()
        {
            var w = new ResponseWindow(ResponseKind.Defence, Active);
            w.Play(Active);
            Assert.IsTrue(w.Pass(Passive));
            Assert.IsTrue(w.IsOpen);
            Assert.AreEqual(Active, w.Holder);
            Assert.IsTrue(w.Pass(Active));
            Assert.IsFalse(w.IsOpen);
        }

        [Test]
        public void LastDefence_OnlyPassive_PlayKeepsPriority_PassCloses()
        {
            var w = new ResponseWindow(ResponseKind.LastDefence, Active);
            Assert.AreEqual(Passive, w.Holder);
            Assert.IsTrue(w.Play(Passive));
            Assert.AreEqual(Passive, w.Holder);
            Assert.IsFalse(w.Pass(Active));
            Assert.IsTrue(w.Pass(Passive));
            Assert.IsFalse(w.IsOpen);
        }

        [Test]
        public void Events_AreRaised()
        {
            var w = new ResponseWindow(ResponseKind.Defence, Active);
            int played = 0, passed = 0, priority = 0, closed = 0;
            w.Played += _ => played++;
            w.Passed += _ => passed++;
            w.PriorityChanged += _ => priority++;
            w.Closed += () => closed++;
            w.Play(Active);   // söz pasife
            w.Pass(Passive);  // söz aktife
            w.Pass(Active);   // kapanır
            Assert.AreEqual(1, played);
            Assert.AreEqual(2, passed);
            Assert.AreEqual(2, priority);
            Assert.AreEqual(1, closed);
        }
    }
}
