using NUnit.Framework;
using SCoW.Core.Rules;
using SCoW.Core.Ui;

namespace SCoW.Tests
{
    /// <summary>DX-S5: 림버스 강화 연출 켜짐 조건과 세기. ReduceFlash 우선, 꺼지면 옛 값, 박자(1.5초) 안.</summary>
    public sealed class LimbusFxPlanTests
    {
        private const int Crit = (int)SuccessLevel.CriticalSuccess;
        private const int Normal = (int)SuccessLevel.Success;

        [Test]
        public void HitStopHasFourTiersAndStaysInsideBeat()
        {
            float n = LimbusFxPlan.HitStop(DuelOutcome.Strike, Normal, false, true, false);
            float c = LimbusFxPlan.HitStop(DuelOutcome.Strike, Crit, false, true, false);
            float k = LimbusFxPlan.HitStop(DuelOutcome.Counter, Normal, false, true, false);
            float kc = LimbusFxPlan.HitStop(DuelOutcome.Counter, Crit, false, true, false);
            Assert.Less(n, k);
            Assert.Less(k, c);
            Assert.Less(c, kc);
            Assert.LessOrEqual(BattleDuelPlan.NominalSeconds(false) + kc, 1.5f); // 배너 0.2초는 턴 시작에 한 번만 별도
        }

        [Test]
        public void ReduceFlashKillsHitStopAndFlashElements()
        {
            Assert.AreEqual(0f, LimbusFxPlan.HitStop(DuelOutcome.Strike, Crit, false, true, true));
            Assert.IsFalse(LimbusFxPlan.FlashOn(true, true));
            Assert.IsTrue(LimbusFxPlan.DimOn(true));
            Assert.AreEqual(0, LimbusFxPlan.BurstRays(DuelOutcome.Strike, Crit, false));
            Assert.AreEqual(0, LimbusFxPlan.SpeedLines(DuelOutcome.Strike, false));
            Assert.IsFalse(LimbusFxPlan.CutIn(DuelOutcome.Strike, Crit, false));
        }

        [Test]
        public void OffFallsBackToOldPlan()
        {
            Assert.AreEqual(BattleDuelPlan.HitStop(DuelOutcome.Strike, true, false, false), LimbusFxPlan.HitStop(DuelOutcome.Strike, Crit, false, false, false));
            Assert.AreEqual(BattleDuelPlan.HitStop(DuelOutcome.Counter, false, true, false), LimbusFxPlan.HitStop(DuelOutcome.Counter, Normal, true, false, false));
            Assert.IsFalse(LimbusFxPlan.DimOn(false));
            Assert.IsFalse(LimbusFxPlan.FlashOn(false, false));
            Assert.IsFalse(LimbusFxPlan.PlateBreak(false));
        }

        [Test]
        public void CutInOnlyOnCriticalHits()
        {
            Assert.IsTrue(LimbusFxPlan.CutIn(DuelOutcome.Strike, Crit, true));
            Assert.IsFalse(LimbusFxPlan.CutIn(DuelOutcome.Strike, Normal, true));
            Assert.IsFalse(LimbusFxPlan.CutIn(DuelOutcome.Evade, Crit, true));
            Assert.IsFalse(LimbusFxPlan.CutIn(DuelOutcome.Miss, Crit, true));
        }

        [Test]
        public void BurstDenserOnCritAndOnlyOnHits()
        {
            Assert.Greater(LimbusFxPlan.BurstRays(DuelOutcome.Strike, Crit, true), LimbusFxPlan.BurstRays(DuelOutcome.Strike, Normal, true));
            Assert.AreEqual(0, LimbusFxPlan.BurstRays(DuelOutcome.Evade, Crit, true));
            Assert.IsTrue(LimbusFxPlan.Afterimage(DuelOutcome.Counter, true));
            Assert.IsFalse(LimbusFxPlan.Afterimage(DuelOutcome.Miss, true));
        }
    }
}
