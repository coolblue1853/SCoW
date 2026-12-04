using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using NUnit.Framework;
using SCoW.Core.Rules;
using SCoW.Core.Sewer;
using SCoW.Core.State;
using SCoW.Core.Ui;
using UnityEngine;

namespace SCoW.Tests
{
    /// <summary>GP-6: SAN 스트레스 4구간·상태이상 3종·행동 4묶음·호흡 정리. 기본 옵션(StressEnabled 꺼짐)은 옛 시드 로그와 같아야 한다(골든 테스트가 보증).</summary>
    public sealed class StressTests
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

        private sealed class CountingRng : IRng
        {
            public int Draws;

            public int Next(int minInclusive, int maxExclusive)
            {
                Draws++;
                return minInclusive;
            }
        }

        private static readonly int[] RollFumble = { 9, 9, 0, 0, 0, 0 };

        private static PartyMember Fabian(int hp = 50, int san = 52)
        {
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
            return PartyMember.CreateLeader("fabian", 52, 52, 50, hp, 52, san, skills, new[] { "Revolver" });
        }

        private static PartyMember Albert(int hp = 75, int san = 55)
        {
            return PartyMember.FromCompanion(CompanionDefs.Albert, hp, san);
        }

        private static PartyMember Maeve(int hp = 55, int san = 65)
        {
            return PartyMember.FromCompanion(CompanionDefs.Maeve, hp, san);
        }

        private static EnemyUnit Enemy(EnemyDef def, string id, int hp = 100)
        {
            EnemyState s = new EnemyState(def);
            s.Str = 50;
            s.Intl = 50;
            s.Dex = 50;
            s.Mp = 10;
            s.FullHp = hp;
            s.NowHp = hp;
            s.San = 40;
            s.MartialArts = def.MartialArts;
            s.Swordsmanship = def.Swordsmanship;
            s.Evasion = def.Evasion;
            return new EnemyUnit(s, id);
        }

        private static BattleField Field(bool stress, bool leaderPanic, PartyMember[] allies, params EnemyUnit[] enemies)
        {
            return new BattleField(allies, enemies, new BattleOptions { StressEnabled = stress, LeaderStressPanic = leaderPanic });
        }

        private static List<BattleEvent> Do(BattleField f, IBattleUnit actor, ActionKind kind, int rank, IRng rng, SuccessLevel? pre = null)
        {
            List<BattleEvent> events = new List<BattleEvent>();
            f.Resolve(new BattleCommand(actor, kind, rank, pre), rng, events);
            return events;
        }

        private static bool Has(List<BattleEvent> events, BattleEventKind kind)
        {
            for (int i = 0; i < events.Count; i++)
            {
                if (events[i].Kind == kind)
                {
                    return true;
                }
            }
            return false;
        }

        // ---------- StressRules ----------

        [Test]
        public void TierOf_Boundaries()
        {
            Assert.AreEqual(StressTier.Stable, StressRules.TierOf(100, 100));
            Assert.AreEqual(StressTier.Stable, StressRules.TierOf(75, 100));
            Assert.AreEqual(StressTier.Uneasy, StressRules.TierOf(74, 100));
            Assert.AreEqual(StressTier.Uneasy, StressRules.TierOf(50, 100));
            Assert.AreEqual(StressTier.Shaken, StressRules.TierOf(49, 100));
            Assert.AreEqual(StressTier.Shaken, StressRules.TierOf(25, 100));
            Assert.AreEqual(StressTier.Crisis, StressRules.TierOf(24, 100));
            Assert.AreEqual(StressTier.Crisis, StressRules.TierOf(0, 100));
            Assert.AreEqual(StressTier.Stable, StressRules.TierOf(10, 0), "최대 SAN 0 은 안정(0 나눗셈 방지)");
            Assert.AreEqual(StressTier.Shaken, StressRules.TierOf(20, 55), "36%");
        }

        [Test]
        public void RollPanic_StableAndUneasy_ConsumeNoRandom()
        {
            CountingRng rng = new CountingRng();
            Assert.AreEqual(PanicOutcome.None, StressRules.RollPanic(rng, 90, StressTier.Stable));
            Assert.AreEqual(PanicOutcome.None, StressRules.RollPanic(rng, 60, StressTier.Uneasy));
            Assert.AreEqual(0, rng.Draws);
        }

        [Test]
        public void RollPanic_Shaken_FailsAboveSan_ResolveOnlyOnSuccess()
        {
            Assert.AreEqual(PanicOutcome.Panic, StressRules.RollPanic(new ListRng(41), 40, StressTier.Shaken), "d100 41 > SAN 40");
            Assert.AreEqual(PanicOutcome.None, StressRules.RollPanic(new ListRng(40, 50), 40, StressTier.Shaken), "d100 = SAN 은 성공, 결의 굴림 50 은 실패");
            Assert.AreEqual(PanicOutcome.Resolve, StressRules.RollPanic(new ListRng(40, 9), 40, StressTier.Shaken), "결의 굴림 9 < 10");
        }

        [Test]
        public void RollPanic_Crisis_UsesHalfSan_NoResolve()
        {
            Assert.AreEqual(PanicOutcome.Panic, StressRules.RollPanic(new ListRng(11), 20, StressTier.Crisis), "d100 11 > 20/2");
            ListRng ok = new ListRng(10, 0);
            Assert.AreEqual(PanicOutcome.None, StressRules.RollPanic(ok, 20, StressTier.Crisis));
            Assert.AreEqual(1, ok.Consumed, "위기는 결의 굴림이 없다");
        }

        [Test]
        public void RollPanic_Distribution_MatchesSanAndHalfSan()
        {
            SeededRng rng = new SeededRng(7);
            const int n = 20000;
            int shakenPanic = 0;
            int resolve = 0;
            int crisisPanic = 0;
            for (int i = 0; i < n; i++)
            {
                PanicOutcome a = StressRules.RollPanic(rng, 40, StressTier.Shaken);
                shakenPanic += a == PanicOutcome.Panic ? 1 : 0;
                resolve += a == PanicOutcome.Resolve ? 1 : 0;
                crisisPanic += StressRules.RollPanic(rng, 20, StressTier.Crisis) == PanicOutcome.Panic ? 1 : 0;
            }
            Assert.AreEqual(0.60, shakenPanic / (double)n, 0.02, "동요 SAN 40: 공황 60%");
            Assert.AreEqual(0.40 * 0.10, resolve / (double)n, 0.01, "결의: 성공 40% x 10%");
            Assert.AreEqual(0.90, crisisPanic / (double)n, 0.02, "위기 SAN 20: d100 > 10 이면 공황 90%");
        }

        [Test]
        public void CapLevel_OnlyShakenAndBelow_DowngradesCritical()
        {
            Assert.AreEqual(SuccessLevel.CriticalSuccess, StressRules.CapLevel(StressTier.Uneasy, SuccessLevel.CriticalSuccess));
            Assert.AreEqual(SuccessLevel.Success, StressRules.CapLevel(StressTier.Shaken, SuccessLevel.CriticalSuccess));
            Assert.AreEqual(SuccessLevel.Success, StressRules.CapLevel(StressTier.Crisis, SuccessLevel.CriticalSuccess));
            Assert.AreEqual(SuccessLevel.Failure, StressRules.CapLevel(StressTier.Crisis, SuccessLevel.Failure));
        }

        [Test]
        public void GazeWeightBonus_FromUneasy()
        {
            Assert.AreEqual(0, StressRules.GazeWeightBonusOf(StressTier.Stable));
            Assert.AreEqual(1, StressRules.GazeWeightBonusOf(StressTier.Uneasy));
            Assert.AreEqual(1, StressRules.GazeWeightBonusOf(StressTier.Crisis));
        }

        // ---------- StatusEffect ----------

        [Test]
        public void Status_ListsThreeKinds_AndDoesNotStack()
        {
            PartyMember m = Albert();
            Assert.AreEqual(0, StatusRules.Of(m).Count);
            m.Poison = 3;
            m.Bout = BoutKind.Freeze;
            m.BoutTurns = 1;
            Assert.IsTrue(StatusRules.ApplyWeakened(m));
            Assert.IsFalse(StatusRules.ApplyWeakened(m), "같은 약화는 쌓이지 않는다");
            List<StatusEffect> list = StatusRules.Of(m);
            Assert.AreEqual(StatusRules.MaxEffects, list.Count);
            Assert.AreEqual(StatusKind.Poison, list[0].Kind);
            Assert.AreEqual(StatusKind.Panic, list[1].Kind);
            Assert.AreEqual(StatusKind.Weakened, list[2].Kind);
            Assert.AreEqual(StatusRules.WeakenedTurns, list[2].Turns);
        }

        [Test]
        public void Weakened_TicksDownAndEnds()
        {
            PartyMember m = Albert();
            StatusRules.ApplyWeakened(m);
            Assert.IsFalse(StatusRules.TickWeakened(m));
            Assert.AreEqual(1, m.Weakened);
            Assert.IsTrue(StatusRules.TickWeakened(m));
            Assert.AreEqual(0, m.Weakened);
            Assert.IsFalse(StatusRules.TickWeakened(m));
        }

        [Test]
        public void NetBonus_WeakMinusOne_ResolvePlusOne()
        {
            PartyMember m = Albert();
            Assert.AreEqual(0, StatusRules.NetBonus(m));
            m.Weakened = 2;
            Assert.AreEqual(-1, StatusRules.NetBonus(m));
            m.ResolveCharge = true;
            Assert.AreEqual(0, StatusRules.NetBonus(m));
            m.Weakened = 0;
            Assert.AreEqual(1, StatusRules.NetBonus(m));
        }

        // ---------- 행동 4묶음 ----------

        [Test]
        public void ActionGroups_EveryAllyKindReachable_EnemyKindsNot()
        {
            HashSet<ActionGroup> seen = new HashSet<ActionGroup>();
            for (int i = 0; i < ActionGroups.AllyKinds.Length; i++)
            {
                ActionGroup g = ActionGroups.GroupOf(ActionGroups.AllyKinds[i]);
                Assert.AreNotEqual(ActionGroup.None, g, ActionGroups.AllyKinds[i] + " 는 어느 묶음에든 들어간다");
                seen.Add(g);
            }
            Assert.AreEqual(ActionGroups.Count, seen.Count, "묶음 4개가 모두 쓰인다");
            Assert.AreEqual(ActionGroup.None, ActionGroups.GroupOf(ActionKind.SanAttack));
            Assert.AreEqual(ActionGroup.None, ActionGroups.GroupOf(ActionKind.PoisonAttack));
            foreach (ActionKind k in Enum.GetValues(typeof(ActionKind)))
            {
                bool ally = Array.IndexOf(ActionGroups.AllyKinds, k) >= 0;
                Assert.AreEqual(ally, ActionGroups.GroupOf(k) != ActionGroup.None, k + ": 새 ActionKind 는 묶음 매핑에 넣어야 한다");
            }
        }

        [Test]
        public void ActionGroups_DpadAndKeyOrder_Agree()
        {
            Assert.AreEqual(ActionGroup.Attack, ActionGroups.FromDpad(0));
            Assert.AreEqual(ActionGroup.Assist, ActionGroups.FromDpad(1));
            Assert.AreEqual(ActionGroup.Hold, ActionGroups.FromDpad(2));
            Assert.AreEqual(ActionGroup.Withdraw, ActionGroups.FromDpad(3));
            Assert.AreEqual(ActionGroup.None, ActionGroups.FromDpad(4));
        }

        // ---------- BattleField 통합 ----------

        [Test]
        public void Gaze_FailedSanCheck_AppliesWeakened_OnlyWhenStressEnabled()
        {
            foreach (bool on in new[] { false, true })
            {
                PartyMember albert = Albert();
                BattleField f = Field(on, false, new[] { albert, Fabian() }, Enemy(EnemyDefs.DeepOne1, "e"));
                List<BattleEvent> ev = Do(f, f.At(Side.Enemy, 0), ActionKind.SanAttack, 0, new ListRng(RollFumble));
                Assert.IsTrue(Has(ev, BattleEventKind.SanLoss));
                Assert.AreEqual(on, Has(ev, BattleEventKind.Weakened));
                Assert.AreEqual(on ? StatusRules.WeakenedTurns : 0, albert.Weakened);
            }
        }

        [Test]
        public void Weakened_LowersAttackCondition_ResolveRaisesIt()
        {
            PartyMember albert = Albert();
            BattleField f = Field(true, false, new[] { albert, Fabian() }, Enemy(EnemyDefs.DeepOne1, "e"));
            Assert.AreEqual(Condition.Nomal, f.PreviewAttack(albert, ActionKind.Melee, 0).Condition);
            albert.Weakened = 2;
            Assert.AreEqual(Condition.Worst, f.PreviewAttack(albert, ActionKind.Melee, 0).Condition);
            albert.ResolveCharge = true;
            Assert.AreEqual(Condition.Nomal, f.PreviewAttack(albert, ActionKind.Melee, 0).Condition);
            albert.Weakened = 0;
            Assert.AreEqual(Condition.Best, f.PreviewAttack(albert, ActionKind.Melee, 0).Condition);
        }

        [Test]
        public void Weakened_DisabledOption_IgnoredByPreview()
        {
            PartyMember albert = Albert();
            BattleField f = Field(false, false, new[] { albert, Fabian() }, Enemy(EnemyDefs.DeepOne1, "e"));
            albert.Weakened = 2;
            Assert.AreEqual(Condition.Nomal, f.PreviewAttack(albert, ActionKind.Melee, 0).Condition);
        }

        [Test]
        public void Guard_ClearsWeakened_AttackTicksIt()
        {
            PartyMember albert = Albert();
            BattleField f = Field(true, false, new[] { albert, Fabian() }, Enemy(EnemyDefs.DeepOne1, "e"));
            albert.Weakened = 2;
            List<BattleEvent> ev = Do(f, albert, ActionKind.Guard, albert.Rank, new ListRng());
            Assert.AreEqual(0, albert.Weakened);
            Assert.IsTrue(Has(ev, BattleEventKind.StatusEnd));

            albert.Weakened = 2;
            ev = Do(f, albert, ActionKind.Melee, 0, new ListRng(RollFumble));
            Assert.AreEqual(1, albert.Weakened, "행동 하나로 한 턴 줄어든다");
            Assert.IsFalse(Has(ev, BattleEventKind.StatusEnd));
            Do(f, albert, ActionKind.Melee, 0, new ListRng(RollFumble));
            Assert.AreEqual(0, albert.Weakened);
        }

        [Test]
        public void Panic_StartOfTurn_ShakenCompanion_StartsOneTurnBout()
        {
            PartyMember albert = Albert(75, 20); // 36%
            BattleField f = Field(true, false, new[] { Fabian(), albert }, Enemy(EnemyDefs.DeepOne1, "e"));
            List<BattleEvent> ev = new List<BattleEvent>();
            bool acts = f.BeginTurn(albert, new ListRng(99, 2), ev); // d100 99 > 20 -> 공황, 종류 2 = 얼어붙음
            Assert.IsFalse(acts, "공황 차례는 자동으로 끝난다");
            Assert.IsTrue(Has(ev, BattleEventKind.BoutStart));
            Assert.IsTrue(Has(ev, BattleEventKind.BoutEnd), "1턴짜리라 같은 차례에 해소");
            Assert.AreEqual(BoutKind.None, albert.Bout);
        }

        [Test]
        public void Panic_Resolve_GrantsBonusUntilActionEnds()
        {
            PartyMember albert = Albert(75, 30); // 54% 불안이 아니라 동요가 되도록 낮춘다
            albert.San = 20;
            BattleField f = Field(true, false, new[] { Fabian(), albert }, Enemy(EnemyDefs.DeepOne1, "e"));
            List<BattleEvent> ev = new List<BattleEvent>();
            bool acts = f.BeginTurn(albert, new ListRng(10, 3), ev); // 성공, 결의 3 < 10
            Assert.IsTrue(acts);
            Assert.IsTrue(Has(ev, BattleEventKind.Resolve));
            Assert.IsTrue(albert.ResolveCharge);
            Assert.AreEqual(Condition.Best, f.PreviewAttack(albert, ActionKind.Melee, 0).Condition);
            Do(f, albert, ActionKind.Melee, 0, new ListRng(RollFumble));
            Assert.IsFalse(albert.ResolveCharge, "행동을 마치면 결의는 사라진다");
        }

        [Test]
        public void Panic_Leader_SkippedUnlessLeaderStressPanic()
        {
            PartyMember fabian = Fabian(50, 10);
            BattleField off = Field(true, false, new[] { fabian, Albert() }, Enemy(EnemyDefs.DeepOne1, "e"));
            CountingRng rng = new CountingRng();
            List<BattleEvent> ev = new List<BattleEvent>();
            Assert.IsTrue(off.BeginTurn(fabian, rng, ev));
            Assert.AreEqual(0, rng.Draws, "파비안은 기본적으로 공황 판정을 받지 않는다");

            PartyMember fabian2 = Fabian(50, 10);
            BattleField on = Field(true, true, new[] { fabian2, Albert() }, Enemy(EnemyDefs.DeepOne1, "e"));
            ev.Clear();
            Assert.IsFalse(on.BeginTurn(fabian2, new ListRng(99, 2), ev));
            Assert.IsTrue(Has(ev, BattleEventKind.BoutStart));
        }

        [Test]
        public void Panic_DisabledOption_NoRandomAtTurnStart()
        {
            PartyMember albert = Albert(75, 5);
            BattleField f = Field(false, false, new[] { Fabian(), albert }, Enemy(EnemyDefs.DeepOne1, "e"));
            CountingRng rng = new CountingRng();
            Assert.IsTrue(f.BeginTurn(albert, rng, new List<BattleEvent>()));
            Assert.AreEqual(0, rng.Draws);
        }

        [Test]
        public void Panic_AlreadyInBout_NoNewRoll()
        {
            PartyMember albert = Albert(75, 20);
            albert.Bout = BoutKind.Freeze;
            albert.BoutTurns = 2;
            BattleField f = Field(true, false, new[] { Fabian(), albert }, Enemy(EnemyDefs.DeepOne1, "e"));
            CountingRng rng = new CountingRng();
            f.BeginTurn(albert, rng, new List<BattleEvent>());
            Assert.AreEqual(1, albert.BoutTurns, "기존 발작만 한 턴 소진, 공황 굴림 없음");
            Assert.AreEqual(0, rng.Draws);
        }

        [Test]
        public void Crisis_BlocksRanged_AllowsCalmAndGuard()
        {
            PartyMember fabian = Fabian(50, 10); // 19%
            BattleField f = Field(true, false, new[] { fabian, Albert() }, Enemy(EnemyDefs.DeepOne1, "e"));
            Assert.AreEqual(0, f.ValidTargets(fabian, ActionKind.Ranged).Count);
            Assert.AreEqual(1, f.ValidTargets(fabian, ActionKind.Guard).Count);
            Assert.IsTrue(f.ValidTargets(fabian, ActionKind.Melee).Count > 0);
            PartyMember healthy = Fabian(50, 52);
            BattleField g = Field(true, false, new[] { healthy, Albert() }, Enemy(EnemyDefs.DeepOne1, "e"));
            Assert.IsTrue(g.ValidTargets(healthy, ActionKind.Ranged).Count > 0);
            BattleField off = Field(false, false, new[] { Fabian(50, 10), Albert() }, Enemy(EnemyDefs.DeepOne1, "e"));
            Assert.IsTrue(off.ValidTargets(off.Leader, ActionKind.Ranged).Count > 0, "옵션 꺼짐 = 옛 규칙");
        }

        [Test]
        public void Breathe_RecoversSan_TwoUses_StopsAtMax_NoRandom()
        {
            PartyMember albert = Albert(75, 20);
            BattleField f = Field(true, false, new[] { Fabian(), albert }, Enemy(EnemyDefs.DeepOne1, "e"));
            CountingRng rng = new CountingRng();
            List<BattleEvent> ev = Do(f, albert, ActionKind.Breathe, albert.Rank, rng);
            Assert.AreEqual(25, albert.San);
            Assert.IsTrue(Has(ev, BattleEventKind.Breathe));
            Assert.AreEqual(0, rng.Draws, "호흡 정리는 판정이 없다");
            Do(f, albert, ActionKind.Breathe, albert.Rank, rng);
            Assert.AreEqual(30, albert.San);
            Assert.AreEqual(0, f.ValidTargets(albert, ActionKind.Breathe).Count, "전투당 2회");
            List<BattleEvent> invalid = Do(f, albert, ActionKind.Breathe, albert.Rank, rng);
            Assert.IsTrue(Has(invalid, BattleEventKind.Invalid));
            Assert.AreEqual(30, albert.San);

            PartyMember full = Maeve(55, 65);
            full.San = full.MaxSan;
            BattleField g = Field(true, false, new[] { Fabian(), full }, Enemy(EnemyDefs.DeepOne1, "e"));
            Assert.AreEqual(0, g.ValidTargets(full, ActionKind.Breathe).Count, "SAN 이 가득이면 쓸 수 없다");
        }

        [Test]
        public void Breathe_Disabled_WhenStressOff()
        {
            PartyMember albert = Albert(75, 20);
            BattleField f = Field(false, false, new[] { Fabian(), albert }, Enemy(EnemyDefs.DeepOne1, "e"));
            Assert.AreEqual(0, f.ValidTargets(albert, ActionKind.Breathe).Count);
        }

        [Test]
        public void TierChange_EmitsStressEvent_OnSanLossAndRecovery()
        {
            PartyMember albert = Albert(75, 55); // 100%
            BattleField f = Field(true, false, new[] { Fabian(), albert }, Enemy(EnemyDefs.DeepOne1, "e"));
            // 시선 대실패: 손실 5 -> 50/55 = 90% 안정 유지 -> 이벤트 없음
            List<BattleEvent> ev = Do(f, f.At(Side.Enemy, 0), ActionKind.SanAttack, 1, new ListRng(RollFumble));
            Assert.IsFalse(Has(ev, BattleEventKind.Stress));
            albert.San = 42; // 76%
            ev = Do(f, f.At(Side.Enemy, 0), ActionKind.SanAttack, 1, new ListRng(RollFumble)); // 손실 5 -> 37 = 67% 불안
            Assert.IsTrue(Has(ev, BattleEventKind.Stress));
            for (int i = 0; i < ev.Count; i++)
            {
                if (ev[i].Kind == BattleEventKind.Stress)
                {
                    Assert.AreEqual((int)StressTier.Uneasy, ev[i].Value);
                }
            }
            albert.San = 27; // 49% 동요
            albert.BreatheUses = 0;
            ev = Do(f, albert, ActionKind.Breathe, albert.Rank, new ListRng());
            Assert.AreEqual(32, albert.San); // 58% 불안
            Assert.IsTrue(Has(ev, BattleEventKind.Stress), "동요 -> 불안으로 올라가도 알린다");
        }

        [Test]
        public void Gaze_TargetWeight_FavorsStressedAllies()
        {
            int[] count = new int[2];
            for (int mode = 0; mode < 2; mode++)
            {
                SeededRng rng = new SeededRng(11);
                for (int i = 0; i < 3000; i++)
                {
                    PartyMember a = Albert(75, 55);
                    PartyMember b = Maeve(55, 65);
                    b.San = 20; // 위기 구간(시선 가중 +1)
                    BattleField f = Field(mode == 1, false, new[] { a, b }, Enemy(EnemyDefs.DeepOne1, "e"));
                    EnemyUnit e = (EnemyUnit)f.At(Side.Enemy, 0);
                    e.Planned = new BattleCommand(e, ActionKind.SanAttack, -1); // 대상 칸이 잘못돼 다시 뽑는다
                    BattleCommand cmd = f.DecideEnemy(e, rng);
                    count[mode] += cmd.TargetRank == 1 ? 1 : 0;
                }
            }
            Assert.Greater(count[1], count[0], "스트레스 켬: SAN 낮은 칸이 시선에 더 자주 뽑힌다 (끔 " + count[0] + " / 켬 " + count[1] + ")");
        }

        // ---------- 밸런스 시뮬(수동) ----------

        private const int Trials = 300;

        private static BattleCommand Policy(BattleField f, PartyMember m, bool breathe)
        {
            if (breathe && StressRules.TierOf(m.San, m.MaxSan) >= StressTier.Shaken && f.ValidTargets(m, ActionKind.Breathe).Count > 0)
            {
                return new BattleCommand(m, ActionKind.Breathe, m.Rank);
            }
            List<int> aid = f.ValidTargets(m, ActionKind.FirstAid);
            if (aid.Count > 0 && ((PartyMember)f.At(Side.Ally, aid[0])).Status == UnitStatus.Downed)
            {
                return new BattleCommand(m, ActionKind.FirstAid, aid[0]);
            }
            List<int> calm = f.ValidTargets(m, ActionKind.Calm);
            if (calm.Count > 0)
            {
                return new BattleCommand(m, ActionKind.Calm, calm[0]);
            }
            if (breathe && m.Weakened > 0)
            {
                return new BattleCommand(m, ActionKind.Guard, m.Rank);
            }
            List<int> ranged = f.ValidTargets(m, ActionKind.Ranged);
            if (ranged.Count > 0)
            {
                return new BattleCommand(m, ActionKind.Ranged, ranged[0]);
            }
            List<int> melee = f.ValidTargets(m, ActionKind.Melee);
            if (melee.Count > 0)
            {
                return new BattleCommand(m, ActionKind.Melee, melee[0]);
            }
            return new BattleCommand(m, ActionKind.Guard, m.Rank);
        }

        private static BattleOutcome Fight(List<PartyMember> allies, int encounterNo, bool stress, IRng rng, out int actions)
        {
            int[] idx = SewerPartyRules.EnemyIndices(encounterNo, allies.Count);
            List<EnemyUnit> enemies = new List<EnemyUnit>();
            for (int i = 0; i < idx.Length; i++)
            {
                EnemyState es = new EnemyState(EnemyDefs.All[idx[i]]);
                es.Roll(rng);
                enemies.Add(new EnemyUnit(es, EnemyDefs.All[idx[i]].Id + "#" + i));
            }
            BattleField f = new BattleField(allies, enemies, new BattleOptions { StressEnabled = stress });
            BattleOutcome outcome = BattleOutcome.None;
            actions = 0;
            for (int turn = 0; turn < 600 && !f.IsOver(out outcome); turn++)
            {
                f.PlanIntents(rng);
                IBattleUnit actor = f.NextActor();
                if (actor == null)
                {
                    break;
                }
                List<BattleEvent> events = new List<BattleEvent>();
                if (f.BeginTurn(actor, rng, events) && !f.IsOver(out outcome))
                {
                    BattleCommand cmd = actor.Side == Side.Enemy ? f.DecideEnemy((EnemyUnit)actor, rng) : Policy(f, (PartyMember)actor, stress);
                    f.Resolve(cmd, rng, events);
                }
                if (actor.Side == Side.Ally)
                {
                    actions++;
                }
            }
            f.IsOver(out outcome);
            f.Settle(new List<BattleEvent>());
            return outcome;
        }

        private static List<PartyMember> Roster(int size)
        {
            List<PartyMember> r = new List<PartyMember> { Fabian() };
            if (size >= 2)
            {
                r.Add(PartyMember.FromCompanion(CompanionDefs.Albert));
            }
            if (size >= 3)
            {
                r.Add(PartyMember.FromCompanion(CompanionDefs.Maeve));
            }
            return r;
        }

        [Test, Explicit("GP-6 승률·길이 시뮬: 느리고 Temp/StressBalance.txt 를 쓴다. 밸런스 조정 때만 수동 실행")]
        public void Balance_StressOffVsOn_WritesTable()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("조우 x 인원 | 끔: 승/평균 아군 행동 수 | 켬: 승/평균 아군 행동 수  (각 " + Trials + "판, 시드 동일)");
            for (int no = 1; no <= 3; no++)
            {
                for (int size = 1; size <= 3; size++)
                {
                    int[] wins = new int[2];
                    int[] acts = new int[2];
                    for (int mode = 0; mode < 2; mode++)
                    {
                        for (int t = 0; t < Trials; t++)
                        {
                            int a;
                            SeededRng rng = new SeededRng(1000 * no + 77 * size + t);
                            wins[mode] += Fight(Roster(size), no, mode == 1, rng, out a) == BattleOutcome.Win ? 1 : 0;
                            acts[mode] += a;
                        }
                    }
                    sb.AppendLine("E" + no + " x" + size + " | " + wins[0] + " / " + (acts[0] / (float)Trials).ToString("F1") + " | " + wins[1] + " / " + (acts[1] / (float)Trials).ToString("F1"));
                }
            }
            string path = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Temp", "StressBalance.txt");
            File.WriteAllText(path, sb.ToString());
            Debug.Log(sb.ToString());
        }

        [Test]
        public void Fight_WithStress_TerminatesAndAvoidsUnboundedLoops()
        {
            int a;
            for (int t = 0; t < 30; t++)
            {
                BattleOutcome o = Fight(Roster(3), 1 + t % 3, true, new SeededRng(500 + t), out a);
                Assert.AreNotEqual(BattleOutcome.None, o, "시드 " + (500 + t));
                Assert.Less(a, 300);
            }
        }
    }
}
