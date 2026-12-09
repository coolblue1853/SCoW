using NUnit.Framework;
using SCoW.Core.Story;

namespace SCoW.Tests
{
    public sealed class SwimRuleTests
    {
        private const string Sub = "Fabian : Swimming";

        [Test]
        public void FirstTwoFailuresRetryWithHpLoss()
        {
            JudgeScene expect = JudgeScene.HpDown5 | JudgeScene.SwimRetry;
            Assert.AreEqual(expect, JudgeSceneRules.Plan(Sub, JudgeOutcome.Fail, 1));
            Assert.AreEqual(expect, JudgeSceneRules.Plan(Sub, JudgeOutcome.CritFail, 2));
        }

        [Test]
        public void ThirdFailureExhaustsWithoutRetry()
        {
            JudgeScene plan = JudgeSceneRules.Plan(Sub, JudgeOutcome.Fail, JudgeSceneRules.SwimMaxAttempts);
            Assert.AreEqual(JudgeScene.HpDown5 | JudgeScene.SwimExhausted, plan);
            Assert.AreEqual(JudgeScene.None, plan & JudgeScene.SwimRetry);
        }

        [Test]
        public void SuccessAndOtherJudgesAreUnchanged()
        {
            Assert.AreEqual(JudgeScene.None, JudgeSceneRules.Plan(Sub, JudgeOutcome.Success, 3));
            Assert.AreEqual(JudgeScene.HpDown5, JudgeSceneRules.Plan("Aiden : TakeAway", JudgeOutcome.Fail, 3));
        }
    }
}
