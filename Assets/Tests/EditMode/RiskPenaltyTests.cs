using NUnit.Framework;
using SCoW.Core.Sewer;
using SCoW.Core.State;
using SCoW.Core.Story;

namespace SCoW.Tests
{
    /// <summary>GP-10 후속(Q-GP-15): 조사 지점 실패 대가 적용 규칙. 성공 보상은 기존 단서 플래그가 처리해 동작 불변.</summary>
    public sealed class RiskPenaltyTests
    {
        [Test]
        public void Success_and_non_check_results_cost_nothing_for_every_point()
        {
            foreach (RiskRewardDef d in RiskRewards.All)
            {
                Assert.IsTrue(RiskPenalties.Plan(d, JudgeOutcome.Success).IsNone, d.PointId);
                Assert.IsTrue(RiskPenalties.Plan(d, JudgeOutcome.CritSuccess).IsNone, d.PointId);
                Assert.IsTrue(RiskPenalties.Plan(d, JudgeOutcome.None).IsNone, d.PointId);
            }
            Assert.IsTrue(RiskPenalties.Plan(null, JudgeOutcome.Fail).IsNone);
        }

        [Test]
        public void Fail_and_fumble_return_table_cost()
        {
            PointPenalty g = RiskPenalties.Plan(RiskRewards.ForPoint("graffiti"), JudgeOutcome.Fail);
            Assert.AreEqual(CostKind.Time, g.Kind);
            Assert.AreEqual(1, g.Amount);
            Assert.AreEqual(CostKind.Ambush, RiskPenalties.Plan(RiskRewards.ForPoint("footprints"), JudgeOutcome.CritFail).Kind);
            Assert.AreEqual(CostKind.San, RiskPenalties.Plan(RiskRewards.ForPoint("signboard"), JudgeOutcome.Fail).Kind);
            Assert.IsTrue(RiskPenalties.Plan(RiskRewards.ForPoint("workwear"), JudgeOutcome.Fail).IsNone);
            Assert.IsTrue(RiskPenalties.Plan(RiskRewards.ForPoint("log"), JudgeOutcome.Fail).IsNone);
        }

        [Test]
        public void Success_rewards_are_already_given_by_clue_flags()
        {
            foreach (SewerRoomDef r in SewerGraph.Create(3).Rooms)
            {
                foreach (SewerPoint p in r.Points)
                {
                    Assert.IsNotNull(p.Risk, p.Id);
                    Assert.IsFalse(string.IsNullOrEmpty(p.ClueFlag), p.Id);
                    Assert.AreNotEqual(RewardKind.None, p.Risk.Reward, p.Id);
                }
            }
        }

        [Test]
        public void FindByTopic_matches_check_points_only()
        {
            SewerGraph g = SewerGraph.Create(3);
            SewerRoomDef room = g.Get("z2b_2");
            SewerPoint p = RiskPenalties.FindByTopic(room, "Sewer : Footprints");
            Assert.IsNotNull(p);
            Assert.AreEqual("footprints", p.Id);
            Assert.IsNull(RiskPenalties.FindByTopic(room, "Sewer : Signboard"));
            Assert.IsNull(RiskPenalties.FindByTopic(g.Get("z2a_3"), "Sewer_Z2a_Log"));
            Assert.IsNull(RiskPenalties.FindByTopic(null, "x"));
            Assert.IsNull(RiskPenalties.FindByTopic(room, null));
        }

        [Test]
        public void Time_and_san_apply_to_state_with_floor()
        {
            GameState s = GameState.New();
            int t0 = s.GetCounter(CounterKeys.timeCount);
            RiskPenalties.AdvanceTime(s, 1);
            Assert.AreEqual(t0 + 1, s.GetCounter(CounterKeys.timeCount));
            RiskPenalties.AdvanceTime(s, 0);
            Assert.AreEqual(t0 + 1, s.GetCounter(CounterKeys.timeCount));

            s.SetCounter(CounterKeys.nowSan, 3);
            Assert.AreEqual(1, RiskPenalties.LoseSan(s, 1));
            Assert.AreEqual(2, s.GetCounter(CounterKeys.nowSan));
            Assert.AreEqual(2, RiskPenalties.LoseSan(s, 5));
            Assert.AreEqual(0, s.GetCounter(CounterKeys.nowSan));
            Assert.AreEqual(0, RiskPenalties.LoseSan(s, 1));
        }

        [Test]
        public void Ambush_picks_next_unmet_encounter_and_caps()
        {
            GameState s = GameState.New();
            Assert.AreEqual(1, RiskPenalties.AmbushEncounter(s));
            SewerState.SetEncounter(s, SewerGraph.EncounterRoom(1), 1);
            Assert.AreEqual(2, RiskPenalties.AmbushEncounter(s));
            for (int i = 1; i <= SewerGraph.EncounterCount; i++)
            {
                SewerState.SetEncounter(s, SewerGraph.EncounterRoom(i), i);
            }
            Assert.AreEqual(SewerGraph.EncounterCount, RiskPenalties.AmbushEncounter(s));
        }
    }
}
