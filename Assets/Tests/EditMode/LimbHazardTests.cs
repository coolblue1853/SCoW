using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SCoW.Core.Rules;
using SCoW.Core.State;
using SCoW.Core.Story;

namespace SCoW.Tests
{
    /// <summary>LIMB-1 L7: 함정·이벤트(limb.step)·광기 자해·동료 LimbSet(절단 불가·Recovering). 끔이면 난수를 쓰지 않는다.</summary>
    public sealed class LimbHazardTests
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

        private static GameState On(LimbMode mode, int time = 10)
        {
            GameState s = new GameState();
            LimbStore.SetMode(s, mode);
            s.SetCounter(CounterKeys.timeCount, time);
            return s;
        }

        // ---- 함정 ----

        [Test]
        public void Trap_FailedAvoid_RaisesPartByStepsAndSaves()
        {
            GameState s = On(LimbMode.Standard);
            LimbHit hit = LimbRuntime.TriggerTrap(s, new LimbTrap(LimbPart.LegR, 2, 40), false);
            Assert.IsFalse(hit.Cancelled);
            Assert.AreEqual(LimbState.Sound, hit.Before);
            Assert.AreEqual(LimbState.Crippled, hit.After);
            Assert.AreEqual(LimbState.Crippled, LimbStore.Load(s).Get(LimbPart.LegR));
        }

        [Test]
        public void Trap_Avoided_NoChange()
        {
            GameState s = On(LimbMode.Standard);
            LimbHit hit = LimbRuntime.TriggerTrap(s, new LimbTrap(LimbPart.LegR, 2, 40), true);
            Assert.IsTrue(hit.Cancelled);
            Assert.AreEqual(LimbState.Sound, LimbStore.Load(s).Get(LimbPart.LegR));
        }

        [Test]
        public void Trap_Off_NoChangeNoKeys()
        {
            GameState s = On(LimbMode.Off);
            LimbHit hit = LimbRuntime.TriggerTrap(s, new LimbTrap(LimbPart.ArmL, 2, 40), false);
            Assert.IsTrue(hit.Cancelled);
            Assert.AreEqual(0, s.GetCounter(LimbKeys.Part(LimbPart.ArmL)));
        }

        [Test]
        public void Trap_Mild_StopsAtCrippled()
        {
            GameState s = On(LimbMode.Mild);
            LimbRuntime.TriggerTrap(s, new LimbTrap(LimbPart.HandR, 3, 40), false);
            Assert.AreEqual(LimbState.Crippled, LimbStore.Load(s).Get(LimbPart.HandR));
        }

        // ---- 이벤트 효과 limb.step ----

        [Test]
        public void LimbStepEffect_ParsesAndRaisesPart()
        {
            ParseOutcome<Effect[]> p = EffectParser.Parse("limb.step:armr,1;set:x");
            Assert.IsTrue(p.Ok, p.Error);
            GameState s = On(LimbMode.Standard);
            GameStateAccess acc = new GameStateAccess(s);
            EffectRunner.ApplyAll(p.Value, acc, acc, null);
            Assert.AreEqual(LimbState.Hurt, LimbStore.Load(s).Get(LimbPart.ArmR));
            Assert.IsTrue(s.GetFlag("x"));
        }

        [Test]
        public void LimbStepEffect_Off_DoesNothing()
        {
            ParseOutcome<Effect[]> p = EffectParser.Parse("limb.step:legl,2");
            GameState s = On(LimbMode.Off);
            GameStateAccess acc = new GameStateAccess(s);
            EffectRunner.ApplyAll(p.Value, acc, acc, null);
            Assert.AreEqual(0, s.GetCounter(LimbKeys.Part(LimbPart.LegL)));
        }

        [Test]
        public void LimbStepEffect_BadArguments_AreParseErrors()
        {
            Assert.IsFalse(EffectParser.Parse("limb.step:foot,1").Ok);
            Assert.IsFalse(EffectParser.Parse("limb.step:armr").Ok);
            Assert.IsFalse(EffectParser.Parse("limb.step:armr,0").Ok);
            Assert.IsFalse(EffectParser.Parse("limb.step:armr,9").Ok);
        }

        // ---- 광기 자해 ----

        [Test]
        public void SelfHarm_Triggered_OnlyHurtOnArmOrLeg()
        {
            for (int pick = 0; pick < 4; pick++)
            {
                GameState s = On(LimbMode.Standard);
                LimbHit hit;
                bool triggered = LimbRuntime.TrySelfHarm(s, new ListRng(1, pick), out hit);
                Assert.IsTrue(triggered);
                Assert.IsFalse(hit.Cancelled);
                Assert.AreEqual(LimbState.Hurt, hit.After);
                Assert.IsTrue(hit.Part == LimbPart.ArmR || hit.Part == LimbPart.ArmL || hit.Part == LimbPart.LegR || hit.Part == LimbPart.LegL);
                LimbSet set = LimbStore.Load(s);
                int changed = 0;
                for (int i = 0; i < LimbDefs.PartCount; i++)
                {
                    if (set.Get((LimbPart)i) != LimbState.Sound)
                    {
                        changed++;
                    }
                }
                Assert.AreEqual(1, changed);
            }
        }

        [Test]
        public void SelfHarm_NeverCripplesOrCutsAlreadyHurtParts()
        {
            GameState s = On(LimbMode.Standard);
            LimbSet set = new LimbSet();
            set.Set(LimbPart.ArmR, LimbState.Hurt, 1);
            set.Set(LimbPart.ArmL, LimbState.Hurt, 1);
            set.Set(LimbPart.LegR, LimbState.Hurt, 1);
            set.Set(LimbPart.LegL, LimbState.Hurt, 1);
            LimbStore.Save(s, set);
            LimbHit hit;
            bool triggered = LimbRuntime.TrySelfHarm(s, new ListRng(1, 0), out hit);
            Assert.IsTrue(triggered, "확률에는 걸려 HP 는 깎이되");
            Assert.IsTrue(hit.Cancelled, "올릴 부위가 없으면 단계 변화 없음");
            LimbSet after = LimbStore.Load(s);
            Assert.AreEqual(LimbState.Hurt, after.Get(LimbPart.ArmR));
            Assert.AreEqual(LimbState.Sound, after.Get(LimbPart.HandR));
        }

        [Test]
        public void SelfHarm_MissesChance_NoChange()
        {
            GameState s = On(LimbMode.Standard);
            LimbHit hit;
            Assert.IsFalse(LimbRuntime.TrySelfHarm(s, new ListRng(100, 0), out hit));
            Assert.IsTrue(hit.Cancelled);
            Assert.AreEqual(LimbState.Sound, LimbStore.Load(s).Get(LimbPart.ArmR));
        }

        [Test]
        public void SelfHarm_Off_ConsumesNoRandom()
        {
            GameState s = On(LimbMode.Off);
            ListRng rng = new ListRng(1, 0);
            LimbHit hit;
            Assert.IsFalse(LimbRuntime.TrySelfHarm(s, rng, out hit));
            Assert.AreEqual(0, rng.Consumed);
        }

        // ---- 동료 ----

        private static readonly int[] PlayerFumble = { 9, 9, 0, 0, 0, 0 };
        private static readonly int[] EnemyHit30 = { 0, 3 };
        private static readonly int[] Dmg30 = { 3, 3 };
        private static readonly int[] RollCrit = { 1, 0, 0, 0, 0, 0 };
        private static readonly int[] PlainFumble = { 9, 9 };

        private static int[] Cat(params int[][] parts)
        {
            List<int> all = new List<int>();
            for (int i = 0; i < parts.Length; i++)
            {
                all.AddRange(parts[i]);
            }
            return all.ToArray();
        }

        private static EnemyUnit Enemy(EnemyDef def, int hp, string id = "e1")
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

        private static PartyMember Fabian()
        {
            Dictionary<string, int> skills = new Dictionary<string, int>();
            for (int i = 0; i < CompanionDefs.SkillKeys.Length; i++)
            {
                skills[CompanionDefs.SkillKeys[i]] = 20;
            }
            skills[CounterKeys.martialArtsPoint] = 50;
            skills[CounterKeys.evasionPoint] = 30;
            return PartyMember.CreateLeader("fabian", 52, 52, 50, 50, 52, 52, skills, new string[0]);
        }

        // 메이브(최대 HP 55, 중상 임계 28)가 2번째 칸. 심해인 반격 30 은 중상, 혼혈 15 는 아님.
        private static BattleField Duo(LimbBattle lb, EnemyUnit e, out PartyMember maeve)
        {
            maeve = PartyMember.FromCompanion(CompanionDefs.Maeve);
            BattleField f = new BattleField(new[] { Fabian(), maeve }, new[] { e });
            f.Limb = lb;
            return f;
        }

        private static LimbBattle WithMaeve(LimbMode mode, params (LimbPart part, LimbState state)[] parts)
        {
            LimbBattle lb = new LimbBattle(mode, new LimbSet(), 10);
            LimbSet set = new LimbSet();
            set.IsParty = true;
            for (int i = 0; i < parts.Length; i++)
            {
                set.Set(parts[i].part, parts[i].state, 1);
            }
            lb.Companions[CompanionDefs.MaeveId] = set;
            return lb;
        }

        private static List<BattleEvent> Attack(BattleField f, EnemyUnit e, int rank, IRng rng)
        {
            List<BattleEvent> ev = new List<BattleEvent>();
            f.Resolve(new BattleCommand(e, ActionKind.Melee, rank), rng, ev);
            return ev;
        }

        [Test]
        public void CompanionMajorHit_RaisesOnePart_EyesAndTongueNeverRolled_NoShock()
        {
            LimbBattle lb = WithMaeve(LimbMode.Standard);
            EnemyUnit e = Enemy(EnemyDefs.DeepOne1, 100);
            PartyMember maeve;
            BattleField f = Duo(lb, e, out maeve);
            List<BattleEvent> ev = Attack(f, e, 1, new ListRng(Cat(PlayerFumble, EnemyHit30, Dmg30, new[] { 99 })));
            Assert.AreEqual(1, ev.Count(x => x.Kind == BattleEventKind.Limb));
            BattleEvent limb = ev.First(x => x.Kind == BattleEventKind.Limb);
            Assert.AreEqual(LimbState.Hurt, limb.LimbAfter);
            Assert.Less((int)limb.LimbPartOf, (int)LimbPart.EyeR, "눈·혀는 굴리지 않는다");
            Assert.AreEqual(0, ev.Count(x => x.Kind == BattleEventKind.SanLoss || x.Kind == BattleEventKind.SanResist));
        }

        [Test]
        public void CompanionCannotBeCutOff_CrippledIsCeiling()
        {
            LimbBattle lb = WithMaeve(LimbMode.Standard,
                (LimbPart.HandR, LimbState.Crippled), (LimbPart.HandL, LimbState.Crippled),
                (LimbPart.ArmR, LimbState.Crippled), (LimbPart.ArmL, LimbState.Crippled),
                (LimbPart.LegR, LimbState.Crippled), (LimbPart.LegL, LimbState.Crippled));
            EnemyUnit e = Enemy(EnemyDefs.DeepOne1, 100);
            PartyMember maeve;
            BattleField f = Duo(lb, e, out maeve);
            List<BattleEvent> ev = Attack(f, e, 1, new ListRng(Cat(PlayerFumble, EnemyHit30, Dmg30, new[] { 0, 0, 0, 0 })));
            Assert.AreEqual(0, ev.Count(x => x.Kind == BattleEventKind.Limb), "올릴 곳이 없으면 굴림 취소");
            LimbSet set = lb.Companions[CompanionDefs.MaeveId];
            for (int i = 0; i < LimbDefs.PartCount; i++)
            {
                Assert.AreNotEqual(LimbState.Lost, set.Get((LimbPart)i));
            }
        }

        [Test]
        public void CompanionCrippledAfterWin_BecomesRecovering()
        {
            LimbBattle lb = WithMaeve(LimbMode.Standard, (LimbPart.LegR, LimbState.Crippled));
            EnemyUnit e = Enemy(EnemyDefs.DeepOne1, 5);
            PartyMember maeve;
            BattleField f = Duo(lb, e, out maeve);
            PartyMember fabian = f.Leader;
            List<BattleEvent> ev = new List<BattleEvent>();
            f.Resolve(new BattleCommand(fabian, ActionKind.Melee, 0), new ListRng(Cat(RollCrit, PlainFumble, new[] { 3 })), ev);
            BattleOutcome o;
            Assert.IsTrue(f.IsOver(out o));
            Assert.AreEqual(BattleOutcome.Win, o);
            List<BattleEvent> settle = new List<BattleEvent>();
            f.Settle(settle);
            Assert.AreEqual(UnitStatus.Recovering, maeve.Status);
            Assert.AreEqual(1, settle.Count(x => x.Kind == BattleEventKind.Recovering));
            Assert.IsFalse(maeve.Dead);
        }

        [Test]
        public void CompanionHurtOnly_AfterWin_StaysReady()
        {
            LimbBattle lb = WithMaeve(LimbMode.Standard, (LimbPart.LegR, LimbState.Hurt));
            EnemyUnit e = Enemy(EnemyDefs.DeepOne1, 5);
            PartyMember maeve;
            BattleField f = Duo(lb, e, out maeve);
            f.Resolve(new BattleCommand(f.Leader, ActionKind.Melee, 0), new ListRng(Cat(RollCrit, PlainFumble, new[] { 3 })), new List<BattleEvent>());
            f.Settle(new List<BattleEvent>());
            Assert.AreEqual(UnitStatus.Ready, maeve.Status);
        }

        [Test]
        public void CompanionHit_NoLimbAttached_BehavesLikeRelease_SameRandomUse()
        {
            EnemyUnit e1 = Enemy(EnemyDefs.DeepOne1, 100);
            PartyMember m1;
            ListRng withNull = new ListRng(Cat(PlayerFumble, EnemyHit30, Dmg30));
            Attack(Duo(null, e1, out m1), e1, 1, withNull);
            EnemyUnit e2 = Enemy(EnemyDefs.DeepOne1, 100);
            PartyMember m2;
            ListRng withOff = new ListRng(Cat(PlayerFumble, EnemyHit30, Dmg30));
            Attack(Duo(new LimbBattle(LimbMode.Off, new LimbSet(), 0), e2, out m2), e2, 1, withOff);
            Assert.AreEqual(withNull.Consumed, withOff.Consumed);
            Assert.AreEqual(m1.Hp, m2.Hp);
        }

        // ---- 어댑터: 동료 저장·복귀 ----

        [Test]
        public void EndBattle_SavesCompanionLimbs_AndRecoverLowersCrippledToHurt()
        {
            GameState s = On(LimbMode.Standard);
            LimbBattle lb = LimbRuntime.BeginBattle(s);
            LimbRuntime.AttachCompanions(s, lb, new[] { CompanionDefs.MaeveId });
            lb.Companions[CompanionDefs.MaeveId].Set(LimbPart.LegL, LimbState.Crippled, 10);
            lb.Companions[CompanionDefs.MaeveId].Set(LimbPart.ArmR, LimbState.Hurt, 10);
            LimbRuntime.EndBattle(s, lb);
            Assert.AreEqual(LimbState.Crippled, LimbStore.LoadParty(s, CompanionDefs.MaeveId).Get(LimbPart.LegL));
            LimbRuntime.RecoverCompanion(s, CompanionDefs.MaeveId);
            LimbSet after = LimbStore.LoadParty(s, CompanionDefs.MaeveId);
            Assert.AreEqual(LimbState.Hurt, after.Get(LimbPart.LegL));
            Assert.AreEqual(LimbState.Hurt, after.Get(LimbPart.ArmR));
        }

        [Test]
        public void Off_BeginBattleIsNull_AttachAndRecoverAreNoOps()
        {
            GameState s = On(LimbMode.Off);
            LimbBattle lb = LimbRuntime.BeginBattle(s);
            Assert.IsNull(lb);
            LimbRuntime.AttachCompanions(s, lb, new[] { CompanionDefs.MaeveId });
            LimbRuntime.RecoverCompanion(s, CompanionDefs.MaeveId);
            Assert.AreEqual(0, s.GetCounter(LimbKeys.Party(CompanionDefs.MaeveId, LimbPart.LegL)));
        }
    }
}
