using LacViet.Gameplay;
using NUnit.Framework;

namespace LacViet.Tests
{
    public class ArenaMatchRulesTests
    {
        [Test] // TC-M2-30
        public void StaysPlaying_WhileBothSidesAlive()
        {
            var r = new ArenaMatchRules(3);
            Assert.IsFalse(r.Tick(0.1f, true, 3));
            Assert.IsFalse(r.Tick(0.1f, true, 2));
            Assert.AreEqual(MatchOutcome.Playing, r.Outcome);
            Assert.AreEqual(1, r.Defeated);
        }

        [Test] // TC-M2-30
        public void Victory_WhenEveryOpponentDown()
        {
            var r = new ArenaMatchRules(3);
            r.Tick(1f, true, 1);
            Assert.IsTrue(r.Tick(1f, true, 0), "decided on this frame");
            Assert.AreEqual(MatchOutcome.Victory, r.Outcome);
            Assert.AreEqual(3, r.Defeated);
            Assert.AreEqual(2f, r.ElapsedSeconds, 1e-4f);
        }

        [Test] // TC-M2-31
        public void Defeat_WhenPlayerFalls_EvenIfLastOpponentFallsSameFrame()
        {
            var r = new ArenaMatchRules(2);
            Assert.IsTrue(r.Tick(0.1f, false, 0));
            Assert.AreEqual(MatchOutcome.Defeat, r.Outcome);
        }

        [Test] // TC-M2-31
        public void OutcomeIsFinal()
        {
            var r = new ArenaMatchRules(1);
            r.Tick(0.1f, false, 1);
            Assert.IsFalse(r.Tick(0.1f, true, 0), "no second decision");
            Assert.AreEqual(MatchOutcome.Defeat, r.Outcome);
            Assert.AreEqual(0.1f, r.ElapsedSeconds, 1e-4f, "clock stops at the result");
        }

        [Test]
        public void NoOpponents_NeverAutoWins()
        {
            var r = new ArenaMatchRules(0);
            Assert.IsFalse(r.Tick(1f, true, 0));
        }
    }
}
