using NUnit.Framework;
using SCoW.Core.Rules;

namespace SCoW.Tests
{
    public class RollOddsTests
    {
        [TestCase(Condition.Nomal, 50, 0)]
        [TestCase(Condition.Good, 60, 0)]
        [TestCase(Condition.Worst, 45, 0)]
        [TestCase(Condition.Nomal, 70, 1)]
        [TestCase(Condition.Best, 30, 2)]
        public void Regular_MatchesSuccessPercent(Condition c, int target, int assist)
        {
            RollOdds o = RollOdds.Compute(c, target, false, assist);
            Assert.AreEqual(SkillCheck.SuccessPercent(c, target, false, assist), o.RegularPercent);
        }

        [Test]
        public void Nomal_TiersAreHalfAndFifth()
        {
            RollOdds o = RollOdds.Compute(Condition.Nomal, 50);
            Assert.AreEqual(50, o.RegularPercent);
            Assert.AreEqual(25, o.HardTarget);
            Assert.AreEqual(25, o.HardPercent);
            Assert.AreEqual(10, o.ExtremeTarget);
            Assert.AreEqual(10, o.ExtremePercent);
        }

        [Test]
        public void Tiers_AreMonotonic()
        {
            RollOdds o = RollOdds.Compute(Condition.Bad, 80, false, 1);
            Assert.GreaterOrEqual(o.RegularPercent, o.HardPercent);
            Assert.GreaterOrEqual(o.HardPercent, o.ExtremePercent);
        }

        [Test]
        public void Dice_CountsConditionAndAssist()
        {
            Assert.AreEqual(0, RollOdds.Compute(Condition.Nomal, 50).BonusDice);
            Assert.AreEqual(1, RollOdds.Compute(Condition.Good, 50).BonusDice);
            Assert.AreEqual(2, RollOdds.Compute(Condition.Best, 50, false, 2).BonusDice);
            RollOdds w = RollOdds.Compute(Condition.Worst, 50);
            Assert.AreEqual(1, w.PenaltyDice);
            Assert.AreEqual(0, w.BonusDice);
        }

        [Test]
        public void Target_Clamped()
        {
            Assert.AreEqual(90, RollOdds.Compute(Condition.Nomal, 120).Target);
        }

        [Test]
        public void Perfectionism_OnlyCriticalCounts()
        {
            RollOdds o = RollOdds.Compute(Condition.Nomal, 60, true);
            Assert.AreEqual(SkillCheck.SuccessPercent(Condition.Nomal, 60, true), o.RegularPercent);
            Assert.Less(o.RegularPercent, 60);
        }
    }
}
