using NUnit.Framework;
using SCoW.Core.Rules;
using SCoW.Core.Ui;

namespace SCoW.Tests
{
    /// <summary>DX-S4: 대결 한 행동 박자(기본 1.5초·빠른 0.5초)와 결과별 연출 세기 표. ReduceFlash 는 히트스톱·기울기를 끈다.</summary>
    public sealed class BattleDuelPlanTests
    {
        [Test]
        public void NormalBeatIsAboutOnePointFiveSeconds()
        {
            float total = BattleDuelPlan.NominalSeconds(true) + BattleDuelPlan.HitStop(DuelOutcome.Strike, false, false, false);
            Assert.AreEqual(1.5f, total, 0.05f);
        }

        [Test]
        public void FastBeatIsAboutHalfSecond()
        {
            float total = (BattleDuelPlan.NominalSeconds(true) / BattleDuelPlan.Scale(true)) + BattleDuelPlan.HitStop(DuelOutcome.Strike, false, true, false);
            Assert.AreEqual(0.5f, total, 0.05f);
        }

        [Test]
        public void OutcomeFollowsEventKind()
        {
            Assert.AreEqual(DuelOutcome.Strike, BattleDuelPlan.OutcomeOf(BattleEventKind.Hit, (int)BattleDetail.None));
            Assert.AreEqual(DuelOutcome.Counter, BattleDuelPlan.OutcomeOf(BattleEventKind.Hit, (int)BattleDetail.Counter));
            Assert.AreEqual(DuelOutcome.Evade, BattleDuelPlan.OutcomeOf(BattleEventKind.Evade, 0));
            Assert.AreEqual(DuelOutcome.Miss, BattleDuelPlan.OutcomeOf(BattleEventKind.Miss, 0));
            Assert.AreEqual(DuelOutcome.None, BattleDuelPlan.OutcomeOf(BattleEventKind.Turn, 0));
        }

        [Test]
        public void ReduceFlashTurnsOffHitStopAndTilt()
        {
            Assert.AreEqual(0f, BattleDuelPlan.HitStop(DuelOutcome.Strike, true, false, true));
            Assert.AreEqual(0f, BattleDuelPlan.CameraTilt(DuelOutcome.Strike, 5, true, true));
            Assert.AreEqual(0f, BattleDuelPlan.WinnerTilt(DuelOutcome.Evade, true, true));
        }

        [Test]
        public void HitStopOnlyOnStrikesAndCriticalIsLonger()
        {
            Assert.AreEqual(0f, BattleDuelPlan.HitStop(DuelOutcome.Evade, false, false, false));
            Assert.AreEqual(0f, BattleDuelPlan.HitStop(DuelOutcome.Miss, true, false, false));
            Assert.Greater(BattleDuelPlan.HitStop(DuelOutcome.Strike, true, false, false), BattleDuelPlan.HitStop(DuelOutcome.Strike, false, false, false));
            Assert.Greater(BattleDuelPlan.HitStop(DuelOutcome.Strike, false, false, false), BattleDuelPlan.HitStop(DuelOutcome.Strike, false, true, false));
        }

        [Test]
        public void CameraTiltDirectionFollowsAttackerAndCounterFlips()
        {
            float ally = BattleDuelPlan.CameraTilt(DuelOutcome.Strike, 5, true, false);
            float foe = BattleDuelPlan.CameraTilt(DuelOutcome.Strike, 5, false, false);
            Assert.Less(ally, 0f);
            Assert.AreEqual(-ally, foe, 0.001f);
            Assert.AreEqual(-ally, BattleDuelPlan.CameraTilt(DuelOutcome.Counter, 5, true, false), 0.001f);
            Assert.GreaterOrEqual(System.Math.Abs(BattleDuelPlan.CameraTilt(DuelOutcome.Strike, 1, true, false)), 2f);
            Assert.AreEqual(0f, BattleDuelPlan.CameraTilt(DuelOutcome.Miss, 5, true, false));
        }

        [Test]
        public void CriticalLevelIsOnlyCriticalSuccess()
        {
            Assert.IsTrue(BattleDuelPlan.IsCritical((int)SuccessLevel.CriticalSuccess));
            Assert.IsFalse(BattleDuelPlan.IsCritical((int)SuccessLevel.Success));
            Assert.IsFalse(BattleDuelPlan.IsCritical(-1));
        }
    }
}
