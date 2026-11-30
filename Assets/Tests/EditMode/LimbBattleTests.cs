using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SCoW.Core.Rules;
using SCoW.Core.State;

namespace SCoW.Tests
{
    /// <summary>LIMB-1 L3: 적 피격 -> 부위 굴림·Limb 이벤트·SAN 충격·출혈·순화 행동 불가. 끔이면 난수를 쓰지 않는다.</summary>
    public sealed class LimbBattleTests
    {
        /// <summary>정해 둔 값을 순서대로 돌려주는 난수(범위로 맞춤). 소비 횟수를 센다.</summary>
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

        // 파비안 회피 판정 6개(대실패) + 적 단순 판정 2개(대성공 5 / 성공 30)
        private static readonly int[] PlayerFumble = { 9, 9, 0, 0, 0, 0 };
        private static readonly int[] EnemyCrit = { 5, 0 };
        private static readonly int[] EnemyHit30 = { 0, 3 };
        // 피해 주사위: 심해인 2d3 x 5 -> 30, 혼혈 1d3 x 5 -> 15
        private static readonly int[] Dmg30 = { 3, 3 };
        private static readonly int[] DmgHybrid15 = { 3 };
        // SAN 판정 6개: 실패 / 성공
        private static readonly int[] SanFail = { 9, 9, 0, 0, 0, 0 };
        private static readonly int[] SanOk = { 3, 0, 0, 0, 0, 0 };

        private static int[] Cat(params int[][] parts)
        {
            List<int> all = new List<int>();
            for (int i = 0; i < parts.Length; i++)
            {
                all.AddRange(parts[i]);
            }
            return all.ToArray();
        }

        private static PartyMember Fabian(int hp = 50, int san = 52)
        {
            Dictionary<string, int> skills = new Dictionary<string, int>();
            for (int i = 0; i < CompanionDefs.SkillKeys.Length; i++)
            {
                skills[CompanionDefs.SkillKeys[i]] = 20;
            }
            skills[CounterKeys.martialArtsPoint] = 50;
            skills[CounterKeys.evasionPoint] = 30;
            return PartyMember.CreateLeader("fabian", 52, 52, 50, hp, 52, san, skills, new string[0]);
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

        private static BattleField Field(PartyMember leader, EnemyUnit enemy, LimbBattle limb)
        {
            BattleField f = new BattleField(new[] { leader }, new[] { enemy });
            f.Limb = limb;
            return f;
        }

        private static List<BattleEvent> EnemyAttack(BattleField f, EnemyUnit e, IRng rng)
        {
            List<BattleEvent> ev = new List<BattleEvent>();
            f.Resolve(new BattleCommand(e, ActionKind.Melee, 0), rng, ev);
            return ev;
        }

        private static int Count(List<BattleEvent> ev, BattleEventKind kind)
        {
            return ev.Count(x => x.Kind == kind);
        }

        private static int SanChecks(List<BattleEvent> ev)
        {
            return Count(ev, BattleEventKind.SanLoss) + Count(ev, BattleEventKind.SanResist);
        }

        private static LimbBattle Battle(LimbMode mode, params (LimbPart part, LimbState state)[] parts)
        {
            LimbSet set = new LimbSet();
            for (int i = 0; i < parts.Length; i++)
            {
                set.Set(parts[i].part, parts[i].state, 1);
            }
            return new LimbBattle(mode, set, 10);
        }

        [Test]
        public void DeepOneCounter30_Standard_AdvancesOnePart_OneLimbEvent_OneSanCheck()
        {
            LimbBattle lb = Battle(LimbMode.Standard, (LimbPart.HandR, LimbState.Hurt));
            EnemyUnit e = Enemy(EnemyDefs.DeepOne1);
            BattleField f = Field(Fabian(), e, lb);
            ListRng rng = new ListRng(Cat(PlayerFumble, EnemyHit30, Dmg30, new[] { 0 }, SanFail));
            List<BattleEvent> ev = EnemyAttack(f, e, rng);
            Assert.AreEqual(1, Count(ev, BattleEventKind.Hit));
            Assert.AreEqual(30, ev.First(x => x.Kind == BattleEventKind.Hit).Value);
            Assert.AreEqual(1, Count(ev, BattleEventKind.Limb));
            BattleEvent limb = ev.First(x => x.Kind == BattleEventKind.Limb);
            Assert.AreEqual(LimbPart.HandR, limb.LimbPartOf);
            Assert.AreEqual(LimbState.Hurt, limb.LimbBefore);
            Assert.AreEqual(LimbState.Crippled, limb.LimbAfter);
            Assert.AreEqual(LimbState.Crippled, lb.Set.Get(LimbPart.HandR));
            Assert.AreEqual(1, SanChecks(ev));
            Assert.AreEqual(1, Count(ev, BattleEventKind.SanLoss));
            Assert.AreEqual(47, f.Leader.San);
            Assert.IsTrue(lb.Seen[(int)LimbPart.HandR]);
            // 순서: 피해 -> 부위 -> SAN
            Assert.Less(ev.FindIndex(x => x.Kind == BattleEventKind.Hit), ev.FindIndex(x => x.Kind == BattleEventKind.Limb));
            Assert.Less(ev.FindIndex(x => x.Kind == BattleEventKind.Limb), ev.FindIndex(x => x.Kind == BattleEventKind.SanLoss));
        }

        [Test]
        public void CrippledShock_SanSuccess_IsResistWithNoLoss()
        {
            LimbBattle lb = Battle(LimbMode.Standard, (LimbPart.HandR, LimbState.Hurt));
            EnemyUnit e = Enemy(EnemyDefs.DeepOne1);
            BattleField f = Field(Fabian(), e, lb);
            List<BattleEvent> ev = EnemyAttack(f, e, new ListRng(Cat(PlayerFumble, EnemyHit30, Dmg30, new[] { 0 }, SanOk)));
            Assert.AreEqual(1, Count(ev, BattleEventKind.Limb));
            Assert.AreEqual(1, Count(ev, BattleEventKind.SanResist));
            Assert.AreEqual(0, Count(ev, BattleEventKind.SanLoss));
            Assert.AreEqual(52, f.Leader.San);
        }

        [Test]
        public void SecondShockOnSamePart_HasNoSanCheck()
        {
            LimbBattle lb = Battle(LimbMode.Standard, (LimbPart.HandR, LimbState.Crippled));
            lb.Seen[(int)LimbPart.HandR] = true;
            EnemyUnit e = Enemy(EnemyDefs.DeepOne1);
            BattleField f = Field(Fabian(), e, lb);
            List<BattleEvent> ev = EnemyAttack(f, e, new ListRng(Cat(PlayerFumble, EnemyHit30, Dmg30, new[] { 0 })));
            Assert.AreEqual(1, Count(ev, BattleEventKind.Limb));
            Assert.AreEqual(LimbState.Lost, lb.Set.Get(LimbPart.HandR));
            Assert.AreEqual(0, SanChecks(ev));
            Assert.IsTrue(lb.Bleeding);
        }

        [Test]
        public void HybridHit15_BelowThreshold_NoRollNoRandomNoEvent()
        {
            LimbBattle lb = Battle(LimbMode.Standard);
            EnemyUnit e = Enemy(EnemyDefs.DeepOneHybrid1);
            ListRng withLimb = new ListRng(Cat(PlayerFumble, EnemyHit30, DmgHybrid15));
            List<BattleEvent> ev = EnemyAttack(Field(Fabian(), e, lb), e, withLimb);
            EnemyUnit e2 = Enemy(EnemyDefs.DeepOneHybrid1);
            ListRng without = new ListRng(Cat(PlayerFumble, EnemyHit30, DmgHybrid15));
            EnemyAttack(Field(Fabian(), e2, null), e2, without);
            Assert.AreEqual(15, ev.First(x => x.Kind == BattleEventKind.Hit).Value);
            Assert.AreEqual(0, Count(ev, BattleEventKind.Limb));
            Assert.AreEqual(without.Consumed, withLimb.Consumed, "중상 아님이면 난수를 쓰지 않는다");
        }

        [Test]
        public void EnemyCriticalHit_RollsButCapsAtHurt_NoShock()
        {
            LimbBattle lb = Battle(LimbMode.Standard);
            EnemyUnit e = Enemy(EnemyDefs.DeepOneHybrid1);
            BattleField f = Field(Fabian(), e, lb);
            List<BattleEvent> ev = EnemyAttack(f, e, new ListRng(Cat(PlayerFumble, EnemyCrit, DmgHybrid15, new[] { 0 })));
            Assert.AreEqual(1, Count(ev, BattleEventKind.Limb));
            Assert.AreEqual(LimbState.Hurt, ev.First(x => x.Kind == BattleEventKind.Limb).LimbAfter);
            Assert.AreEqual(0, SanChecks(ev));
            // 이미 Hurt 인 부위에 대성공이 또 오면 Hurt 상한이라 올릴 수 없다 -> 재굴림 끝에 취소
            LimbBattle lb2 = Battle(LimbMode.Standard, (LimbPart.HandR, LimbState.Hurt));
            EnemyUnit e2 = Enemy(EnemyDefs.DeepOneHybrid1);
            List<BattleEvent> ev2 = EnemyAttack(Field(Fabian(), e2, lb2), e2, new ListRng(Cat(PlayerFumble, EnemyCrit, DmgHybrid15, new[] { 0, 0, 0, 0 })));
            Assert.AreEqual(0, Count(ev2, BattleEventKind.Limb));
            Assert.AreEqual(LimbState.Hurt, lb2.Set.Get(LimbPart.HandR));
        }

        [Test]
        public void AllPartsBlocked_CancelsRoll_NoEventNoSan()
        {
            LimbBattle lb = Battle(LimbMode.Standard,
                (LimbPart.HandR, LimbState.Lost), (LimbPart.HandL, LimbState.Lost), (LimbPart.ArmR, LimbState.Lost), (LimbPart.ArmL, LimbState.Lost),
                (LimbPart.LegR, LimbState.Lost), (LimbPart.LegL, LimbState.Lost), (LimbPart.EyeR, LimbState.Lost), (LimbPart.EyeL, LimbState.Crippled),
                (LimbPart.Tongue, LimbState.Lost));
            EnemyUnit e = Enemy(EnemyDefs.DeepOne1);
            BattleField f = Field(Fabian(), e, lb);
            List<BattleEvent> ev = EnemyAttack(f, e, new ListRng(Cat(PlayerFumble, EnemyHit30, Dmg30)));
            Assert.AreEqual(1, Count(ev, BattleEventKind.Hit));
            Assert.AreEqual(0, Count(ev, BattleEventKind.Limb));
            Assert.AreEqual(0, SanChecks(ev));
            Assert.AreEqual(52, f.Leader.San);
        }

        [Test]
        public void ModeOff_UsesNoRandomAndMakesNoEvents()
        {
            EnemyUnit e = Enemy(EnemyDefs.DeepOne1);
            ListRng off = new ListRng(Cat(PlayerFumble, EnemyHit30, Dmg30));
            List<BattleEvent> evOff = EnemyAttack(Field(Fabian(), e, new LimbBattle(LimbMode.Off, new LimbSet(), 1)), e, off);
            EnemyUnit e2 = Enemy(EnemyDefs.DeepOne1);
            ListRng none = new ListRng(Cat(PlayerFumble, EnemyHit30, Dmg30));
            List<BattleEvent> evNone = EnemyAttack(Field(Fabian(), e2, null), e2, none);
            Assert.AreEqual(none.Consumed, off.Consumed);
            Assert.AreEqual(string.Join("|", evNone), string.Join("|", evOff));
            Assert.AreEqual(0, Count(evOff, BattleEventKind.Limb));
        }

        [Test]
        public void Mild_CrippledPartHitAgain_StaysCrippledAndLosesNextTurn()
        {
            LimbBattle lb = Battle(LimbMode.Mild, (LimbPart.HandR, LimbState.Crippled));
            EnemyUnit e = Enemy(EnemyDefs.DeepOne1);
            BattleField f = Field(Fabian(), e, lb);
            List<BattleEvent> ev = EnemyAttack(f, e, new ListRng(Cat(PlayerFumble, EnemyHit30, Dmg30, new[] { 0 })));
            Assert.AreEqual(0, Count(ev, BattleEventKind.Limb));
            Assert.AreEqual(0, SanChecks(ev));
            Assert.AreEqual(LimbState.Crippled, lb.Set.Get(LimbPart.HandR));
            Assert.IsTrue(lb.StaggerPending);
            List<BattleEvent> turn = new List<BattleEvent>();
            bool acts = f.BeginTurn(f.Leader, new ListRng(), turn);
            Assert.IsFalse(acts);
            Assert.AreEqual(1, Count(turn, BattleEventKind.Skip));
            Assert.AreEqual(BattleDetail.Limb, turn.First(x => x.Kind == BattleEventKind.Skip).Detail);
            Assert.IsFalse(lb.StaggerPending);
            Assert.IsTrue(f.BeginTurn(f.Leader, new ListRng(), new List<BattleEvent>()), "다음 차례는 정상");
        }

        [Test]
        public void Mild_SoundPart_StillProgressesToHurt_AndNeverBleeds()
        {
            LimbBattle lb = Battle(LimbMode.Mild);
            EnemyUnit e = Enemy(EnemyDefs.DeepOne1);
            BattleField f = Field(Fabian(), e, lb);
            List<BattleEvent> ev = EnemyAttack(f, e, new ListRng(Cat(PlayerFumble, EnemyHit30, Dmg30, new[] { 0 })));
            Assert.AreEqual(LimbState.Hurt, ev.First(x => x.Kind == BattleEventKind.Limb).LimbAfter);
            Assert.IsFalse(lb.Bleeding);
        }

        [Test]
        public void Lost_StartsBleeding_TicksEachLeaderTurn_StopsAtBattleEnd()
        {
            LimbBattle lb = Battle(LimbMode.Standard, (LimbPart.HandR, LimbState.Crippled));
            EnemyUnit e = Enemy(EnemyDefs.DeepOne1);
            BattleField f = Field(Fabian(50), e, lb);
            EnemyAttack(f, e, new ListRng(Cat(PlayerFumble, EnemyHit30, Dmg30, new[] { 0 }, SanFail)));
            Assert.IsTrue(lb.Bleeding);
            int hp = f.Leader.Hp;
            List<BattleEvent> turn = new List<BattleEvent>();
            Assert.IsTrue(f.BeginTurn(f.Leader, new ListRng(), turn));
            Assert.AreEqual(1, Count(turn, BattleEventKind.Bleed));
            Assert.AreEqual(LimbBattle.BleedDamage, turn.First(x => x.Kind == BattleEventKind.Bleed).Value);
            Assert.AreEqual(hp - LimbBattle.BleedDamage, f.Leader.Hp);
            lb.EndBattle();
            List<BattleEvent> after = new List<BattleEvent>();
            f.BeginTurn(f.Leader, new ListRng(), after);
            Assert.AreEqual(0, Count(after, BattleEventKind.Bleed));
        }

        [Test]
        public void ArmLost_CascadesHand_SingleShockSingleBleed()
        {
            LimbBattle lb = Battle(LimbMode.Standard, (LimbPart.ArmR, LimbState.Crippled));
            EnemyUnit e = Enemy(EnemyDefs.DeepOne1);
            BattleField f = Field(Fabian(), e, lb);
            // 가중치 12,12 뒤 ArmR(24..37): 값 30
            List<BattleEvent> ev = EnemyAttack(f, e, new ListRng(Cat(PlayerFumble, EnemyHit30, Dmg30, new[] { 30 }, SanFail)));
            Assert.AreEqual(1, Count(ev, BattleEventKind.Limb));
            Assert.AreEqual(LimbState.Lost, lb.Set.Get(LimbPart.ArmR));
            Assert.AreEqual(LimbState.Lost, lb.Set.Get(LimbPart.HandR));
            Assert.AreEqual(1, SanChecks(ev));
            Assert.AreEqual(42, f.Leader.San, "Lost 실패 손실 10");
        }

        [Test]
        public void AttackKindOverrides_PickDifferentParts()
        {
            Assert.AreSame(LimbDefs.ClawWeights, LimbDefs.WeightsFor(LimbAttackKind.Claw, LimbDefs.DefaultWeights));
            Assert.AreSame(LimbDefs.ThrownWeights, LimbDefs.WeightsFor(LimbAttackKind.Thrown, LimbDefs.DefaultWeights));
            Assert.AreSame(LimbDefs.DefaultWeights, LimbDefs.WeightsFor(LimbAttackKind.Normal, null));
            LimbPart a;
            LimbPart b;
            Assert.IsTrue(LimbRules.TryPickPart(new LimbSet(), LimbDefs.DefaultWeights, LimbMode.Standard, new ListRng(90), out a, out _));
            Assert.IsTrue(LimbRules.TryPickPart(new LimbSet(), LimbDefs.ThrownWeights, LimbMode.Standard, new ListRng(90), out b, out _));
            Assert.AreEqual(LimbPart.EyeR, a);
            Assert.AreEqual(LimbPart.Tongue, b);
        }

        [Test]
        public void EnemyDefLimbAttack_IsWiredIntoThePartPick()
        {
            EnemyDef thrown = new EnemyDef
            {
                Id = "Thrower",
                Kind = EnemyKind.DeepOne,
                MartialArts = 45,
                Swordsmanship = 50,
                Evasion = 25,
                AttackDamage = BattleDamage.Hit2D3,
                LimbAttack = LimbAttackKind.Thrown,
            };
            LimbBattle lb = Battle(LimbMode.Standard);
            EnemyUnit e = Enemy(thrown);
            BattleField f = Field(Fabian(), e, lb);
            List<BattleEvent> ev = EnemyAttack(f, e, new ListRng(Cat(PlayerFumble, EnemyHit30, Dmg30, new[] { 90 })));
            Assert.AreEqual(LimbPart.Tongue, ev.First(x => x.Kind == BattleEventKind.Limb).LimbPartOf);
        }

        [Test]
        public void EnemyLimbWeights_ShareTheDefaultArray()
        {
            for (int i = 0; i < EnemyDefs.All.Length; i++)
            {
                Assert.AreSame(LimbDefs.DefaultWeights, EnemyDefs.All[i].LimbWeights, EnemyDefs.All[i].Id);
                Assert.AreEqual(LimbAttackKind.Normal, EnemyDefs.All[i].LimbAttack);
            }
        }

        [Test]
        public void DownedLeaderAndCompanion_AreNotRolled()
        {
            PartyMember leader = Fabian();
            PartyMember albert = PartyMember.FromCompanion(CompanionDefs.Albert, 75, 55);
            EnemyUnit e = Enemy(EnemyDefs.DeepOne1);
            BattleField f = new BattleField(new[] { leader, albert }, new[] { e });
            f.Limb = Battle(LimbMode.Standard, (LimbPart.HandR, LimbState.Hurt));
            leader.Status = UnitStatus.Downed;
            List<BattleEvent> ev = new List<BattleEvent>();
            f.Resolve(new BattleCommand(e, ActionKind.Melee, leader.Rank), new ListRng(Cat(EnemyHit30, Dmg30, new[] { 0 })), ev);
            Assert.AreEqual(0, Count(ev, BattleEventKind.Limb));
            PartyMember leader2 = Fabian();
            PartyMember albert2 = PartyMember.FromCompanion(CompanionDefs.Albert, 75, 55);
            EnemyUnit e2 = Enemy(EnemyDefs.DeepOne1);
            BattleField f2 = new BattleField(new[] { leader2, albert2 }, new[] { e2 });
            f2.Limb = Battle(LimbMode.Standard);
            List<BattleEvent> ev2 = new List<BattleEvent>();
            f2.Resolve(new BattleCommand(e2, ActionKind.Melee, albert2.Rank), new ListRng(Cat(PlayerFumble, EnemyHit30, Dmg30, new[] { 0 })), ev2);
            Assert.AreEqual(0, Count(ev2, BattleEventKind.Limb));
        }

        [Test]
        public void SeededBattles_AreDeterministic_AndEveryLimbEventHasAtMostOneSanCheck()
        {
            int limbEvents = 0;
            for (int seed = 1; seed <= 30; seed++)
            {
                List<string> a = Sim(seed, LimbMode.Standard, ref limbEvents);
                int dummy = 0;
                List<string> b = Sim(seed, LimbMode.Standard, ref dummy);
                CollectionAssert.AreEqual(a, b, "seed " + seed);
            }
            Assert.Greater(limbEvents, 0, "시뮬이 부위 손상을 한 번도 거치지 않는다. 시드·적을 바꿔야 한다");
        }

        [Test]
        public void SeededBattles_ModeOffAttached_EqualsNoLimbAttached()
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                int d1 = 0;
                int d2 = 0;
                List<string> off = Sim(seed, LimbMode.Off, ref d1);
                List<string> none = Sim(seed, null, ref d2);
                CollectionAssert.AreEqual(none, off, "seed " + seed);
            }
        }

        private static List<string> Sim(int seed, LimbMode? mode, ref int limbEvents)
        {
            SeededRng rng = new SeededRng(seed);
            List<string> log = new List<string>();
            EnemyUnit[] enemies = new EnemyUnit[3];
            for (int i = 0; i < 3; i++)
            {
                EnemyState s = new EnemyState(EnemyDefs.DeepOne1);
                s.Roll(rng);
                enemies[i] = new EnemyUnit(s, "DeepOne1#" + i);
            }
            PartyMember leader = Fabian(60, 60);
            BattleField f = new BattleField(new[] { leader }, enemies);
            if (mode.HasValue)
            {
                f.Limb = new LimbBattle(mode.Value, new LimbSet(), 5);
            }
            BattleOutcome outcome = BattleOutcome.None;
            for (int turn = 0; turn < 200 && !f.IsOver(out outcome); turn++)
            {
                IBattleUnit actor = f.NextActor();
                if (actor == null)
                {
                    break;
                }
                List<BattleEvent> ev = new List<BattleEvent>();
                if (f.BeginTurn(actor, rng, ev) && !f.IsOver(out outcome))
                {
                    BattleCommand cmd;
                    if (actor.Side == Side.Enemy)
                    {
                        cmd = f.DecideEnemy((EnemyUnit)actor, rng);
                    }
                    else
                    {
                        List<int> melee = f.ValidTargets(actor, ActionKind.Melee);
                        cmd = melee.Count > 0 ? new BattleCommand(actor, ActionKind.Melee, melee[0]) : new BattleCommand(actor, ActionKind.Guard, actor.Rank);
                    }
                    f.Resolve(cmd, rng, ev);
                }
                for (int i = 0; i < ev.Count; i++)
                {
                    log.Add(turn + " " + ev[i]);
                    if (ev[i].Kind == BattleEventKind.Limb)
                    {
                        limbEvents++;
                        int checks = 0;
                        for (int j = i + 1; j < ev.Count && ev[j].Kind != BattleEventKind.Hit; j++)
                        {
                            checks += ev[j].Kind == BattleEventKind.SanLoss || ev[j].Kind == BattleEventKind.SanResist ? 1 : 0;
                        }
                        Assert.LessOrEqual(checks, 1);
                    }
                }
            }
            log.Add("RESULT " + outcome + " hp" + leader.Hp + " san" + leader.San);
            return log;
        }

        [Test]
        public void Adapter_BeginBattle_NullWhenOff_AndEndBattleWritesPartsAndSeen()
        {
            GameState s = GameState.New();
            Assert.IsNull(LimbRuntime.BeginBattle(s));
            LimbStore.SetMode(s, LimbMode.Standard);
            s.SetCounter(CounterKeys.timeCount, 7);
            LimbBattle lb = LimbRuntime.BeginBattle(s);
            Assert.IsNotNull(lb);
            Assert.AreEqual(7, lb.TimeCount);
            lb.Set.Set(LimbPart.LegL, LimbState.Crippled, 7);
            lb.Seen[(int)LimbPart.LegL] = true;
            lb.Bleeding = true;
            LimbRuntime.EndBattle(s, lb);
            Assert.IsFalse(lb.Bleeding);
            Assert.AreEqual(LimbState.Crippled, LimbStore.Load(s).Get(LimbPart.LegL));
            Assert.IsTrue(s.GetFlag(LimbKeys.Seen(LimbPart.LegL)));
            LimbBattle again = LimbRuntime.BeginBattle(s);
            Assert.IsTrue(again.Seen[(int)LimbPart.LegL]);
            Assert.AreEqual(LimbState.Crippled, again.Set.Get(LimbPart.LegL));
        }
    }
}
