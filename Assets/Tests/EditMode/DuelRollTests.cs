using System.Collections.Generic;
using NUnit.Framework;
using SCoW.Core.Rules;
using SCoW.Core.State;
using SCoW.Core.Ui;

namespace SCoW.Tests
{
    /// <summary>DX-6: BattleEvent 가 d100 굴림 값을 싣고, 큐 빌더가 값 있는 대결 앞에만 Dice 큐를 넣는다(규칙·난수 순서 불변).</summary>
    public sealed class DuelRollTests
    {
        private sealed class SeqRng : IRng
        {
            private readonly int[] _values;
            private int _i;
            public int Calls;
            public SeqRng(params int[] values) { _values = values; }
            public int Next(int minInclusive, int maxExclusive)
            {
                Calls++;
                int v = _values[_i++ % _values.Length];
                return v < minInclusive ? minInclusive : (v >= maxExclusive ? maxExclusive - 1 : v);
            }
        }

        private static PartyMember Fabian()
        {
            Dictionary<string, int> skills = new Dictionary<string, int>();
            for (int i = 0; i < CompanionDefs.SkillKeys.Length; i++)
            {
                skills[CompanionDefs.SkillKeys[i]] = 20;
            }
            skills[CounterKeys.martialArtsPoint] = 50;
            return PartyMember.CreateLeader("fabian", 52, 52, 50, 50, 52, 52, skills, new string[0]);
        }

        private static EnemyUnit Enemy()
        {
            EnemyState s = new EnemyState(EnemyDefs.DeepOneHybrid1);
            s.Dex = 50;
            s.FullHp = 100;
            s.NowHp = 100;
            s.San = 40;
            s.MartialArts = 50;
            s.Evasion = 25;
            return new EnemyUnit(s, "e1");
        }

        [Test]
        public void AllyAttack_EventsCarryBothRolls_AndDiceCuePrecedesLunge()
        {
            PartyMember fabian = Fabian();
            BattleField f = new BattleField(new[] { fabian }, new[] { Enemy() });
            List<BattleEvent> events = new List<BattleEvent>();
            f.Resolve(new BattleCommand(fabian, ActionKind.Melee, 0), new SeqRng(3, 1, 9, 9, 5, 5, 5, 5), events);
            BattleEvent contest = events.Find(e => e.Kind == BattleEventKind.Hit || e.Kind == BattleEventKind.Miss);
            Assert.GreaterOrEqual(contest.ActorRoll, 1);
            Assert.GreaterOrEqual(contest.TargetRoll, 1);
            List<BattleCue> cues = BattleCueBuilder.Build(events);
            int dice = cues.FindIndex(c => c.Kind == BattleCueKind.Dice);
            Assert.GreaterOrEqual(dice, 0);
            Assert.Less(dice, cues.FindIndex(c => c.Kind == BattleCueKind.Lunge));
            Assert.AreEqual(contest.ActorRoll, cues[dice].RollA);
            Assert.AreEqual(contest.TargetRoll, cues[dice].RollB);
        }

        [Test]
        public void Rolls_DoNotChangeRngConsumption()
        {
            PartyMember fabian = Fabian();
            BattleField f = new BattleField(new[] { fabian }, new[] { Enemy() });
            SeqRng rng = new SeqRng(1, 2, 3);
            List<BattleEvent> events = new List<BattleEvent>();
            f.Resolve(new BattleCommand(fabian, ActionKind.Melee, 0), rng, events);
            PartyMember fabian2 = Fabian();
            BattleField f2 = new BattleField(new[] { fabian2 }, new[] { Enemy() });
            SeqRng rng2 = new SeqRng(1, 2, 3);
            List<BattleEvent> events2 = new List<BattleEvent>();
            f2.Resolve(new BattleCommand(fabian2, ActionKind.Melee, 0), rng2, events2);
            Assert.AreEqual(rng.Calls, rng2.Calls);
            Assert.AreEqual(events.Count, events2.Count);
        }

        [Test]
        public void PreRolled_UsesGivenValueForDisplay()
        {
            PartyMember fabian = Fabian();
            BattleField f = new BattleField(new[] { fabian }, new[] { Enemy() });
            f.PreRolledValue = 17;
            List<BattleEvent> events = new List<BattleEvent>();
            f.Resolve(new BattleCommand(fabian, ActionKind.Melee, 0, SuccessLevel.Success), new SeqRng(4, 4, 4, 4), events);
            BattleEvent contest = events.Find(e => e.Kind == BattleEventKind.Hit || e.Kind == BattleEventKind.Miss);
            Assert.AreEqual(17, contest.ActorRoll);
            Assert.AreEqual(-1, f.PreRolledValue);
        }

        [Test]
        public void EventsWithoutRolls_ProduceNoDiceCue()
        {
            BattleEvent[] events = { new BattleEvent(BattleEventKind.Hit, "e1", "fabian", 4, BattleDetail.None, 2, 1, 1, 46, 50) };
            Assert.AreEqual(0, BattleCueBuilder.Build(events).FindAll(c => c.Kind == BattleCueKind.Dice).Count);
        }

        [Test]
        public void EvadeDice_AttackerIsTheEnemy_DefenderWins()
        {
            BattleEvent[] events = { new BattleEvent(BattleEventKind.Evade, "fabian", "e1", 0, BattleDetail.None, 1, 3, 0, 52, 50, 20, 88) };
            BattleCue dice = BattleCueBuilder.Build(events).Find(c => c.Kind == BattleCueKind.Dice);
            Assert.AreEqual("e1", dice.UnitId);
            Assert.AreEqual("fabian", dice.OtherId);
            Assert.AreEqual(88, dice.RollA);
            Assert.AreEqual(20, dice.RollB);
            Assert.AreEqual(0, dice.Value);
        }
    }
}
