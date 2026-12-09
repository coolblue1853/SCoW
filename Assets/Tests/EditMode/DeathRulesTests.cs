using NUnit.Framework;
using SCoW.Core.Rules;
using SCoW.Core.Save;

namespace SCoW.Tests
{
    /// <summary>GP 잔여 버그: 빈 새 상태 사망 오판, 엔딩 회차 중복 집계.</summary>
    public class DeathRulesTests
    {
        [Test]
        public void Uncreated_character_is_not_dead()
        {
            Assert.IsFalse(DeathRules.IsDead(0, 0, 0, 0));
        }

        [Test]
        public void Created_character_dies_at_zero_hp_or_san()
        {
            Assert.IsFalse(DeathRules.IsDead(60, 60, 65, 65));
            Assert.IsTrue(DeathRules.IsDead(60, 0, 65, 65));
            Assert.IsTrue(DeathRules.IsDead(60, 60, 65, 0));
        }

        [Test]
        public void Loss_by_zero_san_keeps_hp_so_cause_is_sanity()
        {
            Assert.AreEqual(30, DeathRules.HpAfterLoss(30, 0));
            Assert.AreEqual(0, DeathRules.HpAfterLoss(30, 10));
            Assert.AreEqual(0, DeathRules.HpAfterLoss(0, 0));
            Assert.AreEqual(-3, DeathRules.HpAfterLoss(-3, 5));
        }

        [Test]
        public void Run_counts_once_per_ending_per_run_even_when_scene_reloads()
        {
            EndingRecord r = new EndingRecord();
            r.BeginRun();
            Assert.IsTrue(r.CountRunOnce(EndingCatalog.Symbol));
            Assert.IsFalse(r.CountRunOnce(EndingCatalog.Symbol));
            Assert.AreEqual(1, r.Runs);
            r.BeginRun();
            Assert.IsTrue(r.CountRunOnce(EndingCatalog.Symbol));
            Assert.AreEqual(2, r.Runs);
        }
    }
}
