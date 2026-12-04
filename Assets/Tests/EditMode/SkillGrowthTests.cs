using System.Collections.Generic;
using NUnit.Framework;
using SCoW.Core.Rules;
using SCoW.Core.State;
using SCoW.Core.Save;

namespace SCoW.Tests
{
    /// <summary>GP-3: 성장 판정(SkillGrowth)·체크 기록·일차 끝 훅(DayEndKeeper)·구세이브 호환.</summary>
    public sealed class SkillGrowthTests
    {
        private sealed class ListRng : IRng
        {
            private readonly Queue<int> _q;
            public int Calls;

            public ListRng(params int[] values)
            {
                _q = new Queue<int>(values);
            }

            public int Next(int minInclusive, int maxExclusive)
            {
                Calls++;
                return _q.Count > 0 ? _q.Dequeue() : minInclusive;
            }
        }

        private static List<GrowthEntry> Run(IRng rng, string skill, int value)
        {
            return SkillGrowth.Resolve(rng, new List<string> { skill }, new Dictionary<string, int> { { skill, value } });
        }

        [Test]
        public void Resolve_RollAboveSkill_GainsD10()
        {
            ListRng rng = new ListRng(80, 7);
            GrowthEntry e = Run(rng, "Observation", 50)[0];
            Assert.AreEqual(7, e.Gain);
            Assert.AreEqual(57, e.After);
            Assert.AreEqual(80, e.Roll);
            Assert.IsTrue(e.Grew);
        }

        [Test]
        public void Resolve_RollAtOrBelowSkill_NoGrowthAndNoGainRoll()
        {
            ListRng rng = new ListRng(50, 9);
            GrowthEntry e = Run(rng, "Observation", 50)[0];
            Assert.AreEqual(0, e.Gain);
            Assert.AreEqual(50, e.After);
            Assert.AreEqual(1, rng.Calls);
        }

        [Test]
        public void Resolve_NinetySixPlusAlwaysGrows()
        {
            // 상한 미만 기능치에서는 96 이상이 기능치보다 항상 크지만, 규칙 자체(roll < 96 조건)를 경계로 고정한다.
            Assert.IsTrue(Run(new ListRng(96, 3), "A", 89)[0].Grew);
            Assert.IsFalse(Run(new ListRng(89, 3), "A", 89)[0].Grew);
        }

        [Test]
        public void Resolve_ClampsAtCap()
        {
            GrowthEntry e = Run(new ListRng(99, 10), "A", 88)[0];
            Assert.AreEqual(SkillCheck.MaxTarget, e.After);
            Assert.AreEqual(SkillCheck.MaxTarget - 88, e.Gain);
        }

        [Test]
        public void Resolve_AtCap_NoRollNoRng()
        {
            ListRng rng = new ListRng(99, 10);
            GrowthEntry e = Run(rng, "A", SkillCheck.MaxTarget)[0];
            Assert.IsTrue(e.Capped);
            Assert.AreEqual(0, rng.Calls);
        }

        [Test]
        public void Resolve_UnknownSkillSkipped_NullSafe()
        {
            Assert.AreEqual(0, SkillGrowth.Resolve(new ListRng(), new List<string> { "X" }, new Dictionary<string, int>()).Count);
            Assert.AreEqual(0, SkillGrowth.Resolve(new ListRng(), null, null).Count);
        }

        [Test]
        public void Resolve_Distribution_MatchesOneMinusSkill()
        {
            SeededRng rng = new SeededRng(7);
            int trials = 20000;
            int grew = 0;
            for (int i = 0; i < trials; i++)
            {
                if (Run(rng, "A", 40)[0].Grew)
                {
                    grew++;
                }
            }
            double p = grew / (double)trials;
            Assert.AreEqual(0.60, p, 0.02);
        }

        [Test]
        public void Luck_NoSpend_NoRng()
        {
            ListRng rng = new ListRng(99);
            LuckRecovery r = SkillGrowth.RecoverLuck(rng, 40, 0);
            Assert.AreEqual(0, rng.Calls);
            Assert.AreEqual(40, r.After);
        }

        [Test]
        public void Luck_RollAboveLuck_Recovers2d10CappedBySpent()
        {
            LuckRecovery r = SkillGrowth.RecoverLuck(new ListRng(80, 9, 8), 30, 10);
            Assert.AreEqual(10, r.Recovered);
            Assert.AreEqual(40, r.After);
            r = SkillGrowth.RecoverLuck(new ListRng(80, 3, 4), 30, 10);
            Assert.AreEqual(7, r.Recovered);
        }

        [Test]
        public void Luck_RollAtOrBelowLuck_NoRecovery()
        {
            LuckRecovery r = SkillGrowth.RecoverLuck(new ListRng(30, 9, 9), 30, 10);
            Assert.AreEqual(0, r.Recovered);
            Assert.AreEqual(30, r.After);
        }

        [Test]
        public void Luck_CapAt99()
        {
            LuckRecovery r = SkillGrowth.RecoverLuck(new ListRng(100, 10, 10), 95, 30);
            Assert.AreEqual(99, r.After);
            Assert.AreEqual(4, r.Recovered);
        }

        [Test]
        public void Record_KeepsFirstAndIgnoresIneligible()
        {
            GameState s = GameState.New();
            GrowthRuntime.RecordCheck(s, "Observation", 45);
            GrowthRuntime.RecordCheck(s, "Observation", 60);
            GrowthRuntime.RecordCheck(s, "Sanity", 50);
            GrowthRuntime.RecordCheck(s, "Luck", 50);
            GrowthRuntime.RecordCheck(s, "???", 50);
            GrowthRuntime.RecordCheck(s, null, 50);
            Assert.AreEqual(45, s.GetCounter(GrowthKeys.Check("Observation")));
            Assert.AreEqual(1, GrowthRuntime.CheckedSkills(s).Count);
        }

        [Test]
        public void DayEnd_GrowsClearsSuccessKeepsFailureAndAddsBonus()
        {
            GameState s = GameState.New();
            GrowthRuntime.RecordCheck(s, "Analysis", 40);
            GrowthRuntime.RecordCheck(s, "Medicine", 40);
            // 정렬 순서: Analysis(성공 80, +5), Medicine(실패 10)
            DayEndReport r = GrowthRuntime.ApplyDayEnd(s, new ListRng(80, 5, 10), 1);
            Assert.AreEqual(2, r.Growth.Count);
            Assert.AreEqual(5, GrowthRuntime.Bonus(s, "Analysis"));
            Assert.IsFalse(GrowthRuntime.IsChecked(s, "Analysis"));
            Assert.IsTrue(GrowthRuntime.IsChecked(s, "Medicine"));
            Assert.AreEqual(0, GrowthRuntime.Bonus(s, "Medicine"));
        }

        [Test]
        public void DayEnd_LuckRecoversAndSpentResets()
        {
            GameState s = GameState.New();
            s.SetCounter(CounterKeys.luk, 30);
            s.SetCounter(LuckKeys.Spent, 12);
            DayEndReport r = GrowthRuntime.ApplyDayEnd(s, new ListRng(90, 4, 5), 2);
            Assert.AreEqual(9, r.Luck.Recovered);
            Assert.AreEqual(39, s.GetCounter(CounterKeys.luk));
            Assert.AreEqual(0, s.GetCounter(LuckKeys.Spent));
            Assert.IsTrue(r.HasContent);
        }

        [Test]
        public void OldSave_NoKeys_NothingHappens()
        {
            GameState s = GameState.New();
            s.SetCounter(CounterKeys.luk, 50);
            DayEndReport r = GrowthRuntime.ApplyDayEnd(s, new ListRng(), 1);
            Assert.IsFalse(r.HasContent);
            Assert.AreEqual(0, GrowthRuntime.Bonus(s, "Observation"));
            Assert.AreEqual(50, s.GetCounter(CounterKeys.luk));
        }

        [Test]
        public void SaveRoundTrip_KeepsCheckAndBonus()
        {
            GameState s = GameState.New();
            GrowthRuntime.RecordCheck(s, "Occult", 33);
            s.SetCounter(GrowthKeys.Bonus("Occult"), 8);
            GameState back;
            Assert.AreEqual(SaveError.None, SaveCodec.TryDecodeState(SaveCodec.EncodeState(s), out back));
            Assert.AreEqual(33, back.GetCounter(GrowthKeys.Check("Occult")));
            Assert.AreEqual(8, GrowthRuntime.Bonus(back, "Occult"));
        }

        [Test]
        public void Keeper_RunsOnceWhenDayChanges()
        {
            GameState s = GameState.New();
            s.SetCounter(CounterKeys.timeCount, 3);
            GrowthRuntime.RecordCheck(s, "Analysis", 40);
            DayEndKeeper k = new DayEndKeeper();
            k.Reseed(s);
            s.SetCounter(CounterKeys.timeCount, 4);
            Assert.IsNull(k.OnKey(s, CounterKeys.timeCount, new ListRng(80, 5)));
            s.SetCounter(CounterKeys.timeCount, 5);
            DayEndReport r = k.OnKey(s, CounterKeys.timeCount, new ListRng(80, 5));
            Assert.IsNotNull(r);
            Assert.AreEqual(1, r.Day);
            Assert.AreEqual(5, GrowthRuntime.Bonus(s, "Analysis"));
            Assert.IsNull(k.OnKey(s, CounterKeys.timeCount, new ListRng(80, 5)));
        }

        [Test]
        public void Keeper_IgnoresBackwardOtherKeysAndReload()
        {
            GameState s = GameState.New();
            s.SetCounter(CounterKeys.timeCount, 5);
            DayEndKeeper k = new DayEndKeeper();
            k.Reseed(s);
            s.SetCounter(CounterKeys.timeCount, 2);
            Assert.IsNull(k.OnKey(s, CounterKeys.timeCount, new ListRng()));
            Assert.IsNull(k.OnKey(s, "luk", new ListRng()));
            s.SetCounter(CounterKeys.timeCount, 9);
            Assert.IsNull(k.OnKey(s, null, new ListRng())); // 불러오기: 기준만 다시 잡음
            s.SetCounter(CounterKeys.timeCount, 10);
            Assert.IsNull(k.OnKey(s, CounterKeys.timeCount, new ListRng())); // 9→10 같은 일차(3일차)
        }
    }
}
