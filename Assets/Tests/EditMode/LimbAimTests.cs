using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using SCoW.Core.Rules;
using SCoW.Core.Sewer;
using SCoW.Core.State;
using UnityEngine;

namespace SCoW.Tests
{
    /// <summary>LIMB-1 L8: 적 부위 조준(Aimed). 판정 1/2, 3종 효과, Parts 빈 적·끔 모드 거부, 솔로 E1 승률 변화 측정.</summary>
    public sealed class LimbAimTests
    {
        private sealed class ListRng : IRng
        {
            private readonly int[] _values;
            public int Consumed;

            public ListRng(params int[] values)
            {
                _values = values;
            }

            public int Next(int minInclusive, int maxExclusive)
            {
                if (maxExclusive <= minInclusive)
                {
                    return minInclusive;
                }
                int x = Consumed < _values.Length ? _values[Consumed] : minInclusive;
                Consumed++;
                return Math.Min(Math.Max(x, minInclusive), maxExclusive - 1);
            }
        }

        private static PartyMember Fabian(string weapon = null)
        {
            Dictionary<string, int> skills = new Dictionary<string, int>();
            for (int i = 0; i < CompanionDefs.SkillKeys.Length; i++)
            {
                skills[CompanionDefs.SkillKeys[i]] = 20;
            }
            skills[CounterKeys.martialArtsPoint] = 50;
            skills[CounterKeys.evasionPoint] = 30;
            skills[CounterKeys.gunShotPoint] = 40;
            return PartyMember.CreateLeader("fabian", 52, 52, 50, 60, 52, 52, skills, weapon == null ? new string[0] : new[] { weapon });
        }

        private static EnemyUnit Enemy(EnemyDef def, string id = "e1")
        {
            EnemyState s = new EnemyState(def);
            s.Str = 50;
            s.Intl = 50;
            s.Dex = 50;
            s.Mp = 10;
            s.FullHp = 100;
            s.NowHp = 100;
            s.San = 40;
            s.MartialArts = def.MartialArts;
            s.Swordsmanship = def.Swordsmanship;
            s.Evasion = def.Evasion;
            return new EnemyUnit(s, id);
        }

        private static LimbBattle LimbOn(LimbMode mode = LimbMode.Standard)
        {
            return new LimbBattle(mode, new LimbSet(), 10);
        }

        private static BattleField Field(EnemyUnit e, LimbBattle limb, string weapon = null)
        {
            BattleField f = new BattleField(new[] { Fabian(weapon) }, new[] { e });
            f.Limb = limb;
            return f;
        }

        private static int Count(List<BattleEvent> ev, BattleEventKind kind)
        {
            return ev.Count(x => x.Kind == kind);
        }

        // ---------- 순수 규칙 ----------

        [Test]
        public void AimTarget_IsHalfOfSkill()
        {
            Assert.AreEqual(30, EnemyPartRules.AimTarget(60));
            Assert.AreEqual(25, EnemyPartRules.AimTarget(51));
            Assert.AreEqual(0, EnemyPartRules.AimTarget(1));
        }

        [Test]
        public void Apply_EachPart_SetsEffectOnce_AndRollResets()
        {
            EnemyState s = Enemy(EnemyDefs.DeepOneHybrid1).State;
            Assert.IsTrue(EnemyPartRules.Apply(s, EnemyPart.Head));
            Assert.IsFalse(EnemyPartRules.Apply(s, EnemyPart.Head), "중첩 없음");
            Assert.IsTrue(EnemyPartRules.Apply(s, EnemyPart.Arm));
            Assert.IsTrue(EnemyPartRules.Apply(s, EnemyPart.Leg));
            Assert.IsTrue(s.HeadHit && s.ArmHit && s.LegHit);
            Assert.AreEqual(EnemyPartRules.SanBlockTurns, s.SanBlock);
            s.Roll(new ListRng());
            Assert.IsFalse(s.HeadHit || s.ArmHit || s.LegHit);
            Assert.AreEqual(0, s.SanBlock);
        }

        [Test]
        public void Effects_HeadArmLeg_Values()
        {
            EnemyState s = Enemy(EnemyDefs.DeepOneHybrid1).State;
            Assert.AreEqual(50, EnemyPartRules.AttackSkill(s, 50));
            Assert.AreEqual(5, EnemyPartRules.AdjustDamage(s, 5));
            Assert.AreEqual(1f, EnemyPartRules.GaugeFactor(s));
            Assert.AreEqual(0, EnemyPartRules.RunBonus(s));
            EnemyPartRules.Apply(s, EnemyPart.Head);
            EnemyPartRules.Apply(s, EnemyPart.Arm);
            EnemyPartRules.Apply(s, EnemyPart.Leg);
            Assert.AreEqual(40, EnemyPartRules.AttackSkill(s, 50));
            Assert.AreEqual(0, EnemyPartRules.AttackSkill(s, 6), "0 미만 없음");
            Assert.AreEqual(0.8f, EnemyPartRules.GaugeFactor(s));
            Assert.AreEqual(20, EnemyPartRules.RunBonus(s));
            // x0.7 반올림: 1->1(최소 1) 2->1 3->2 4->3 5->4 10->7
            Assert.AreEqual(1, EnemyPartRules.AdjustDamage(s, 1));
            Assert.AreEqual(1, EnemyPartRules.AdjustDamage(s, 2));
            Assert.AreEqual(2, EnemyPartRules.AdjustDamage(s, 3));
            Assert.AreEqual(3, EnemyPartRules.AdjustDamage(s, 4));
            Assert.AreEqual(4, EnemyPartRules.AdjustDamage(s, 5));
            Assert.AreEqual(7, EnemyPartRules.AdjustDamage(s, 10));
        }

        [Test]
        public void EmptyParts_CannotAim_NoApply()
        {
            EnemyDef boss = new EnemyDef { Id = "Boss", Kind = EnemyKind.DeepOne, Parts = new EnemyPart[0], MartialArts = 50, AttackDamage = BattleDamage.Hit1D3 };
            Assert.IsFalse(EnemyPartRules.CanAim(boss));
            Assert.IsTrue(EnemyPartRules.CanAim(EnemyDefs.DeepOne1));
            EnemyState s = Enemy(boss).State;
            Assert.IsFalse(EnemyPartRules.Apply(s, EnemyPart.Head));
        }

        [Test]
        public void Release_AllFiveEnemiesHaveThreeParts()
        {
            for (int i = 0; i < EnemyDefs.All.Length; i++)
            {
                Assert.AreEqual(3, EnemyDefs.All[i].Parts.Length);
            }
        }

        // ---------- 엔진 ----------

        [Test]
        public void Aimed_Success_AppliesPart_EventAfterHit()
        {
            EnemyUnit e = Enemy(EnemyDefs.DeepOneHybrid1);
            BattleField f = Field(e, LimbOn());
            ListRng rng = new ListRng(99, 99, 3);
            List<BattleEvent> ev = new List<BattleEvent>();
            f.Resolve(new BattleCommand(f.Leader, ActionKind.Melee, 0, SuccessLevel.CriticalSuccess, null, EnemyPart.Arm), rng, ev);
            Assert.AreEqual(1, Count(ev, BattleEventKind.Hit));
            Assert.AreEqual(1, Count(ev, BattleEventKind.EnemyPart));
            Assert.Greater(ev.FindIndex(x => x.Kind == BattleEventKind.EnemyPart), ev.FindIndex(x => x.Kind == BattleEventKind.Hit));
            Assert.AreEqual((int)EnemyPart.Arm, ev.First(x => x.Kind == BattleEventKind.EnemyPart).Value);
            Assert.IsTrue(e.State.ArmHit);
            Assert.IsFalse(e.State.HeadHit || e.State.LegHit);
        }

        [Test]
        public void Aimed_Miss_NoPartEffect()
        {
            EnemyUnit e = Enemy(EnemyDefs.DeepOneHybrid1);
            BattleField f = Field(e, LimbOn());
            List<BattleEvent> ev = new List<BattleEvent>();
            f.Resolve(new BattleCommand(f.Leader, ActionKind.Melee, 0, SuccessLevel.Failure, null, EnemyPart.Head), new ListRng(10), ev);
            Assert.AreEqual(1, Count(ev, BattleEventKind.Miss));
            Assert.AreEqual(0, Count(ev, BattleEventKind.EnemyPart));
            Assert.IsFalse(e.State.HeadHit);
        }

        [Test]
        public void Aimed_EngineRoll_UsesHalfTarget()
        {
            // 파비안 무술 50. 굴림 40 은 일반 공격(목표 50)에는 성공, 조준(목표 25)에는 실패. 적은 30(성공)이다.
            int[] roll40 = { 0, 4, 0, 0, 0, 0, 0, 3, 3 }; // 1의 자리 먼저, 10의 자리 다음
            EnemyUnit e1 = Enemy(EnemyDefs.DeepOneHybrid1, "a");
            BattleField f1 = Field(e1, LimbOn());
            List<BattleEvent> normal = new List<BattleEvent>();
            f1.Resolve(new BattleCommand(f1.Leader, ActionKind.Melee, 0), new ListRng(roll40), normal);
            Assert.AreEqual(1, Count(normal, BattleEventKind.Hit), "일반 공격은 성공");
            EnemyUnit e2 = Enemy(EnemyDefs.DeepOneHybrid1, "b");
            BattleField f2 = Field(e2, LimbOn());
            List<BattleEvent> aimed = new List<BattleEvent>();
            f2.Resolve(new BattleCommand(f2.Leader, ActionKind.Melee, 0, null, null, EnemyPart.Leg), new ListRng(roll40), aimed);
            Assert.AreEqual(1, Count(aimed, BattleEventKind.Miss), "조준은 같은 굴림에서 실패(목표치 1/2)");
            Assert.IsFalse(e2.State.LegHit);
            Assert.AreEqual(100, e2.State.NowHp);
        }

        [Test]
        public void Aimed_Refused_WhenLimbOffOrNull()
        {
            foreach (LimbBattle limb in new LimbBattle[] { null, new LimbBattle(LimbMode.Off, new LimbSet(), 10) })
            {
                EnemyUnit e = Enemy(EnemyDefs.DeepOneHybrid1);
                BattleField f = Field(e, limb);
                Assert.IsFalse(f.AimAvailable(f.Leader, ActionKind.Melee));
                Assert.AreEqual(0, f.AimTargets(f.Leader, ActionKind.Melee).Count);
                ListRng rng = new ListRng(1, 1, 1);
                List<BattleEvent> ev = new List<BattleEvent>();
                f.Resolve(new BattleCommand(f.Leader, ActionKind.Melee, 0, SuccessLevel.CriticalSuccess, null, EnemyPart.Head), rng, ev);
                Assert.AreEqual(BattleEventKind.Invalid, ev[0].Kind);
                Assert.AreEqual(0, rng.Consumed, "끔: 난수 소비 없음");
                Assert.AreEqual(100, e.State.NowHp);
            }
        }

        [Test]
        public void Aimed_Refused_ForEnemyWithoutParts_AndMenuHides()
        {
            EnemyDef boss = new EnemyDef { Id = "Boss", Kind = EnemyKind.DeepOne, Parts = new EnemyPart[0], MartialArts = 50, AttackDamage = BattleDamage.Hit1D3 };
            EnemyUnit e = Enemy(boss);
            BattleField f = Field(e, LimbOn());
            Assert.AreEqual(1, f.ValidTargets(f.Leader, ActionKind.Melee).Count);
            Assert.AreEqual(0, f.AimTargets(f.Leader, ActionKind.Melee).Count, "Parts 가 빈 적은 조준 대상이 아니다(메뉴 숨김)");
            ListRng rng = new ListRng(1, 1, 1);
            List<BattleEvent> ev = new List<BattleEvent>();
            f.Resolve(new BattleCommand(f.Leader, ActionKind.Melee, 0, SuccessLevel.CriticalSuccess, null, EnemyPart.Head), rng, ev);
            Assert.AreEqual(BattleEventKind.Invalid, ev[0].Kind);
            Assert.AreEqual(0, rng.Consumed);
        }

        [Test]
        public void Aimed_OnlyLeader_AndOnlyMeleeOrRanged()
        {
            EnemyUnit e = Enemy(EnemyDefs.DeepOneHybrid1);
            BattleField f = Field(e, LimbOn(), "Revolver");
            Assert.IsTrue(f.AimAvailable(f.Leader, ActionKind.Ranged));
            Assert.IsFalse(f.AimAvailable(f.Leader, ActionKind.Guard));
            Assert.IsFalse(f.AimAvailable(e, ActionKind.Melee));
        }

        [Test]
        public void Head_BlocksSanAttackTwice_ThenWorksAgain_WithoutDice()
        {
            EnemyUnit e = Enemy(EnemyDefs.DeepOne1);
            BattleField f = Field(e, LimbOn());
            EnemyPartRules.Apply(e.State, EnemyPart.Head);
            for (int i = 0; i < 2; i++)
            {
                ListRng rng = new ListRng(0, 0, 0);
                List<BattleEvent> ev = new List<BattleEvent>();
                f.Resolve(new BattleCommand(e, ActionKind.SanAttack, 0), rng, ev);
                Assert.AreEqual(1, Count(ev, BattleEventKind.Skip));
                Assert.AreEqual(BattleDetail.SanAttack, ev[0].Detail);
                Assert.AreEqual(0, rng.Consumed, "불발은 주사위를 쓰지 않는다");
            }
            List<BattleEvent> third = new List<BattleEvent>();
            f.Resolve(new BattleCommand(e, ActionKind.SanAttack, 0), new ListRng(99, 99, 0, 0, 0, 0), third);
            Assert.AreEqual(1, Count(third, BattleEventKind.ActionStart));
        }

        [Test]
        public void Arm_ReducesEnemyHitDamage()
        {
            // 같은 난수 -> 같은 기본 피해에 팔 효과만 다르다.
            int plain = HitValue(false);
            int armed = HitValue(true);
            EnemyState probe = Enemy(EnemyDefs.DeepOne1).State;
            EnemyPartRules.Apply(probe, EnemyPart.Arm);
            Assert.AreEqual(EnemyPartRules.AdjustDamage(probe, plain), armed);
            Assert.Less(armed, plain);
        }

        private static int HitValue(bool arm)
        {
            EnemyUnit e = Enemy(EnemyDefs.DeepOne1);
            BattleField f = Field(e, null);
            if (arm)
            {
                EnemyPartRules.Apply(e.State, EnemyPart.Arm);
            }
            List<BattleEvent> ev = new List<BattleEvent>();
            // 파비안 대응 6개(대실패 롤), 적 단순 판정 2개(성공), 피해 2d3 = 3,3
            f.Resolve(new BattleCommand(e, ActionKind.Melee, 0), new ListRng(9, 9, 0, 0, 0, 0, 0, 3, 3, 3), ev);
            return ev.First(x => x.Kind == BattleEventKind.Hit).Value;
        }

        [Test]
        public void Leg_SlowsEnemyTurns_AndAddsRunBonus()
        {
            int plain = EnemyTurns(false);
            int slow = EnemyTurns(true);
            Assert.Less(slow, plain, "다리 효과 적은 같은 시간에 차례가 적다");
            EnemyUnit e = Enemy(EnemyDefs.DeepOne1);
            BattleField f = Field(e, LimbOn());
            Assert.AreEqual(0, f.RunBonus());
            EnemyPartRules.Apply(e.State, EnemyPart.Leg);
            Assert.AreEqual(20, f.RunBonus());
        }

        private static int EnemyTurns(bool leg)
        {
            EnemyUnit e = Enemy(EnemyDefs.DeepOne1);
            BattleField f = Field(e, null);
            if (leg)
            {
                EnemyPartRules.Apply(e.State, EnemyPart.Leg);
            }
            int turns = 0;
            for (int i = 0; i < 60; i++)
            {
                IBattleUnit a = f.NextActor();
                if (a != null && a.Side == Side.Enemy)
                {
                    turns++;
                }
            }
            return turns;
        }

        // ---------- 시뮬: 솔로 E1 승률(조준 정책 전후) ----------

        private const int Trials = 400;

        /// <summary>0 = 조준 안 함, 1 = 적마다 팔, 2 = 적마다 다리, 3 = 적마다 머리, 4 = 팔-다리-머리 차례로.</summary>
        private static BattleOutcome Fight(int encounterNo, bool limbOn, int policy, IRng rng)
        {
            int[] idx = SewerPartyRules.EnemyIndices(encounterNo, 1);
            List<EnemyUnit> enemies = new List<EnemyUnit>();
            for (int i = 0; i < idx.Length; i++)
            {
                EnemyState es = new EnemyState(EnemyDefs.All[idx[i]]);
                es.Roll(rng);
                enemies.Add(new EnemyUnit(es, EnemyDefs.All[idx[i]].Id + "#" + i));
            }
            Dictionary<string, int> skills = new Dictionary<string, int>();
            for (int i = 0; i < CompanionDefs.SkillKeys.Length; i++)
            {
                skills[CompanionDefs.SkillKeys[i]] = 20;
            }
            skills[CounterKeys.martialArtsPoint] = 50;
            skills[CounterKeys.evasionPoint] = 30;
            skills[CounterKeys.medicinePoint] = 10;
            skills[CounterKeys.psychotherapyPoint] = 5;
            skills[CounterKeys.gunShotPoint] = 40;
            PartyMember leader = PartyMember.CreateLeader("fabian", 52, 52, 50, 50, 52, 52, skills, new[] { "Revolver" });
            BattleField f = new BattleField(new List<PartyMember> { leader }, enemies);
            if (limbOn)
            {
                f.Limb = LimbOn();
            }
            BattleOutcome outcome = BattleOutcome.None;
            for (int turn = 0; turn < 600 && !f.IsOver(out outcome); turn++)
            {
                IBattleUnit actor = f.NextActor();
                if (actor == null)
                {
                    break;
                }
                List<BattleEvent> events = new List<BattleEvent>();
                if (f.BeginTurn(actor, rng, events) && !f.IsOver(out outcome))
                {
                    BattleCommand cmd = actor.Side == Side.Enemy ? f.DecideEnemy((EnemyUnit)actor, rng) : LeaderPolicy(f, leader, policy);
                    f.Resolve(cmd, rng, events);
                }
            }
            f.IsOver(out outcome);
            return outcome;
        }

        private static BattleCommand LeaderPolicy(BattleField f, PartyMember m, int policy)
        {
            List<int> ranged = f.ValidTargets(m, ActionKind.Ranged);
            if (ranged.Count == 0)
            {
                return new BattleCommand(m, ActionKind.Guard, m.Rank);
            }
            int rank = ranged[0];
            if (policy > 0 && f.AimAvailable(m, ActionKind.Ranged))
            {
                EnemyUnit e = (EnemyUnit)f.At(Side.Enemy, rank);
                EnemyPart? want = null;
                EnemyPart[] order = policy == 1 ? new[] { EnemyPart.Arm } : policy == 2 ? new[] { EnemyPart.Leg } : policy == 3 ? new[] { EnemyPart.Head }
                    : new[] { EnemyPart.Arm, EnemyPart.Leg, EnemyPart.Head };
                for (int i = 0; i < order.Length && want == null; i++)
                {
                    if (!EnemyPartRules.IsHit(e.State, order[i]))
                    {
                        want = order[i];
                    }
                }
                if (want.HasValue)
                {
                    return new BattleCommand(m, ActionKind.Ranged, rank, null, null, want);
                }
            }
            return new BattleCommand(m, ActionKind.Ranged, rank);
        }

        private static int Wins(int encounterNo, bool limbOn, int policy)
        {
            int wins = 0;
            for (int t = 0; t < Trials; t++)
            {
                wins += Fight(encounterNo, limbOn, policy, new SeededRng(1000 * encounterNo + t)) == BattleOutcome.Win ? 1 : 0;
            }
            return wins;
        }

        [Test]
        public void PopCount_NegativeInput_Terminates()
        {
            Assert.AreEqual(32, LimbSpriteTable.PopCount(-1));
            Assert.AreEqual(1, LimbSpriteTable.PopCount(int.MinValue));
            Assert.AreEqual(0, LimbSpriteTable.PopCount(0));
            Assert.AreEqual(3, LimbSpriteTable.PopCount(7));
        }

        [Test]
        public void EnemyDef_DefaultParts_NotSharedBetweenInstances()
        {
            EnemyDef a = new EnemyDef();
            EnemyDef b = new EnemyDef();
            a.Parts[0] = EnemyPart.Leg;
            Assert.AreEqual(EnemyPart.Head, b.Parts[0]);
            Assert.AreEqual(EnemyPart.Head, EnemyPartRules.AllParts[0]);
        }

        [Test]
        public void LimbSet_SameStates_DetectsStageChangeOnly()
        {
            LimbSet x = new LimbSet();
            LimbSet y = x.Clone();
            Assert.IsTrue(x.SameStates(y));
            y.SetSince(LimbPart.HandR, 9);
            Assert.IsTrue(x.SameStates(y), "since 만 바뀌면 같은 단계");
            y.Set(LimbPart.HandR, LimbState.Hurt, 1);
            Assert.IsFalse(x.SameStates(y));
            Assert.IsFalse(x.SameStates(null));
        }

        [Test, Explicit("승률 시뮬: 느리고 Temp/LimbAimBalance.txt 를 쓴다. 밸런스 조정 때만 수동 실행")]
        public void Balance_SoloAimPolicies_WritesTable()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("솔로(파비안 리볼버) 승리 수 / " + Trials + "판, 시드 고정  (조준 정책 = 팔·다리·머리 각각 적마다 1회 시도, 연속 = 팔-다리-머리)");
            sb.AppendLine("조우 | 끔(출시판) | 표준 조준없음 | 팔 | 다리 | 머리 | 연속");
            int[] e1 = null;
            for (int no = 1; no <= 3; no++)
            {
                int off = Wins(no, false, 0);
                int std = Wins(no, true, 0);
                int arm = Wins(no, true, 1);
                int leg = Wins(no, true, 2);
                int head = Wins(no, true, 3);
                int all = Wins(no, true, 4);
                sb.AppendLine("E" + no + " | " + off + " | " + std + " | " + arm + " | " + leg + " | " + head + " | " + all);
                if (no == 1)
                {
                    e1 = new[] { off, std, arm, leg, head, all };
                }
            }
            string path = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Temp", "LimbAimBalance.txt");
            File.WriteAllText(path, sb.ToString());
            Debug.Log(sb.ToString());
            Assert.AreEqual(Wins(1, false, 0), e1[0], "끔 모드 시뮬은 재현된다(조준 없음)");
        }
    }
}
