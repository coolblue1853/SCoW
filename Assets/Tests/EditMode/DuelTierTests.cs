using System.Collections.Generic;
using NUnit.Framework;
using SCoW.Core.Rules;
using SCoW.Core.State;
using SCoW.Core.Ui;

namespace SCoW.Tests
{
    /// <summary>DX-9 성공 단계: BattleEvent·BattleCue 가 RollTier 를 싣고, 히트스톱·방사선·컷인이 단계 4단계로 갈린다(규칙·난수·로그 문장 불변).</summary>
    public sealed class DuelTierTests
    {
        private const int Regular = (int)RollTier.Regular;
        private const int Hard = (int)RollTier.Hard;
        private const int Extreme = (int)RollTier.Extreme;
        private const int Critical = (int)RollTier.Critical;
        private const int Success = (int)SuccessLevel.Success;

        private sealed class SeqRng : IRng
        {
            private readonly int[] _values;
            private int _i;
            public SeqRng(params int[] values) { _values = values; }
            public int Next(int minInclusive, int maxExclusive)
            {
                int v = _values[_i++ % _values.Length];
                return v < minInclusive ? minInclusive : (v >= maxExclusive ? maxExclusive - 1 : v);
            }
        }

        [Test]
        public void HitStop_FourTiersRiseAndStayInBeat()
        {
            float r = LimbusFxPlan.HitStop(DuelOutcome.Strike, Success, Regular, false, true, false);
            float h = LimbusFxPlan.HitStop(DuelOutcome.Strike, Success, Hard, false, true, false);
            float e = LimbusFxPlan.HitStop(DuelOutcome.Strike, Success, Extreme, false, true, false);
            float c = LimbusFxPlan.HitStop(DuelOutcome.Strike, Success, Critical, false, true, false);
            Assert.Less(r, h);
            Assert.Less(h, e);
            Assert.Less(e, c);
            Assert.LessOrEqual(c, 0.10f + 1e-6f);
            Assert.LessOrEqual(LimbusFxPlan.HitStop(DuelOutcome.Counter, Success, Critical, false, true, false), 0.10f + 1e-6f);
            Assert.Greater(LimbusFxPlan.HitStop(DuelOutcome.Counter, Success, Regular, false, true, false), r);
        }

        [Test]
        public void HitStop_FastHalves_ReduceFlashZero_NoTierFallsBack_FxOffUsesOld()
        {
            Assert.AreEqual(LimbusFxPlan.HitStop(DuelOutcome.Strike, Success, Hard, false, true, false) * 0.5f, LimbusFxPlan.HitStop(DuelOutcome.Strike, Success, Hard, true, true, false), 1e-6f);
            Assert.AreEqual(0f, LimbusFxPlan.HitStop(DuelOutcome.Strike, Success, Critical, false, true, true));
            Assert.AreEqual(0f, LimbusFxPlan.HitStop(DuelOutcome.Evade, Success, Critical, false, true, false));
            Assert.AreEqual(LimbusFxPlan.HitStop(DuelOutcome.Strike, Success, false, true, false), LimbusFxPlan.HitStop(DuelOutcome.Strike, Success, -1, false, true, false));
            Assert.AreEqual(LimbusFxPlan.HitStop(DuelOutcome.Strike, Success, false, false, false), LimbusFxPlan.HitStop(DuelOutcome.Strike, Success, Extreme, false, false, false));
        }

        [Test]
        public void BurstAndCutIn_FollowTier()
        {
            Assert.Greater(LimbusFxPlan.BurstRays(DuelOutcome.Strike, Success, Extreme, true), LimbusFxPlan.BurstRays(DuelOutcome.Strike, Success, Hard, true));
            Assert.Greater(LimbusFxPlan.BurstRays(DuelOutcome.Strike, Success, Critical, true), LimbusFxPlan.BurstRays(DuelOutcome.Strike, Success, Extreme, true));
            Assert.IsTrue(LimbusFxPlan.CutIn(DuelOutcome.Strike, Success, Critical, true));
            Assert.IsFalse(LimbusFxPlan.CutIn(DuelOutcome.Strike, Success, Extreme, true));
            Assert.IsFalse(LimbusFxPlan.CutIn(DuelOutcome.Strike, Success, Critical, false));
            Assert.IsTrue(LimbusFxPlan.CutIn(DuelOutcome.Strike, (int)SuccessLevel.CriticalSuccess, -1, true));
        }

        [Test]
        public void TierLabels_CoverAllSixTiers()
        {
            for (int t = 0; t <= Critical; t++)
            {
                Assert.IsNotEmpty(LimbusFxPlan.TierLabel(t));
            }
            Assert.IsEmpty(LimbusFxPlan.TierLabel(-1));
        }

        [Test]
        public void CueBuilder_CarriesTiersToDiceAndHitCues()
        {
            BattleEvent[] events =
            {
                new BattleEvent(BattleEventKind.Hit, "e1", "fabian", 4, BattleDetail.None, 2, 1, 1, 46, 50, 12, 70, Extreme, (int)RollTier.Failure)
            };
            List<BattleCue> cues = BattleCueBuilder.Build(events);
            BattleCue dice = cues.Find(c => c.Kind == BattleCueKind.Dice);
            BattleCue hit = cues.Find(c => c.Kind == BattleCueKind.Hit);
            Assert.AreEqual(Extreme, dice.TierA);
            Assert.AreEqual((int)RollTier.Failure, dice.TierB);
            Assert.AreEqual(Extreme, hit.Tier);
        }

        [Test]
        public void Layout_AspectFit_WideKeepsHeightNarrowFitsWidth()
        {
            float wide = BattleStageLayout.CameraSize(3, 21f / 9f);
            float std = BattleStageLayout.CameraSize(3, 16f / 9f);
            float narrow = BattleStageLayout.CameraSize(3, 4f / 3f);
            Assert.AreEqual(std, wide, 1e-4f);
            Assert.AreEqual(BattleStageLayout.CameraSize(3), std, 1e-4f);
            Assert.Greater(narrow, std);
            Assert.AreEqual(1f, BattleStageLayout.UiMatch(21f / 9f));
            Assert.AreEqual(1f, BattleStageLayout.UiMatch(16f / 9f));
            Assert.AreEqual(0f, BattleStageLayout.UiMatch(4f / 3f));
        }

        [Test]
        public void TooltipPlaceAbove_PrefersAboveThenFlipsBelow()
        {
            float x;
            float y;
            BattleTooltipText.PlaceAbove(100f, 120f, 20f, 200f, 50f, 1920f, 1080f, out x, out y);
            Assert.AreEqual(120f, y);
            BattleTooltipText.PlaceAbove(100f, 1060f, 960f, 200f, 50f, 1920f, 1080f, out x, out y);
            Assert.AreEqual(910f, y);
            Assert.GreaterOrEqual(x, 0f);
        }

        [Test]
        public void AllyAttack_EventsCarryTiersMatchingLevel()
        {
            Dictionary<string, int> skills = new Dictionary<string, int>();
            for (int i = 0; i < CompanionDefs.SkillKeys.Length; i++)
            {
                skills[CompanionDefs.SkillKeys[i]] = 20;
            }
            skills[CounterKeys.martialArtsPoint] = 50;
            PartyMember fabian = PartyMember.CreateLeader("fabian", 52, 52, 50, 50, 52, 52, skills, new string[0]);
            EnemyState s = new EnemyState(EnemyDefs.DeepOneHybrid1);
            s.Dex = 50;
            s.FullHp = 100;
            s.NowHp = 100;
            s.San = 40;
            s.MartialArts = 50;
            s.Evasion = 25;
            BattleField f = new BattleField(new[] { fabian }, new[] { new EnemyUnit(s, "e1") });
            List<BattleEvent> events = new List<BattleEvent>();
            f.Resolve(new BattleCommand(fabian, ActionKind.Melee, 0), new SeqRng(3, 1, 9, 9, 5, 5, 5, 5), events);
            BattleEvent contest = events.Find(e => e.Kind == BattleEventKind.Hit || e.Kind == BattleEventKind.Miss);
            Assert.AreNotEqual(default(BattleEvent).Kind == contest.Kind && contest.ActorId == null, true);
            Assert.GreaterOrEqual(contest.ActorTier, 0);
            Assert.GreaterOrEqual(contest.TargetTier, 0);
            Assert.AreEqual(contest.ActorLevel == (int)SuccessLevel.Failure, contest.ActorTier == (int)RollTier.Failure);
            Assert.AreEqual(contest.ActorLevel == (int)SuccessLevel.CriticalSuccess, contest.ActorTier == Critical);
        }
    }
}
