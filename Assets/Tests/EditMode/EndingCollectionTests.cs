using NUnit.Framework;
using SCoW.Core.Save;
using SCoW.Core.State;
using UnityEngine;

namespace SCoW.Tests
{
    /// <summary>GP-9: 엔딩 수집 목록·힌트·회차·이어달리기 보너스·구세이브 호환.</summary>
    public class EndingCollectionTests
    {
        [Test]
        public void Empty_record_has_zero_seen_and_hints_for_all()
        {
            EndingCollection c = EndingCollection.Build(new EndingRecord());
            Assert.AreEqual(0, c.SeenCount);
            Assert.AreEqual(EndingCatalog.All.Length, c.Total);
            Assert.IsFalse(c.Completed);
            for (int i = 0; i < c.Entries.Count; i++)
            {
                EndingEntry e = c.Entries[i];
                Assert.IsFalse(e.Seen);
                Assert.AreEqual("???", e.Title(true));
                Assert.AreEqual("???", e.Title(false));
                Assert.IsNotEmpty(e.Hint(true));
                Assert.IsNotEmpty(e.Hint(false));
            }
        }

        [Test]
        public void Seen_entry_shows_title_and_hides_hint()
        {
            EndingRecord r = new EndingRecord();
            r.Mark(EndingCatalog.Blood);
            EndingCollection c = EndingCollection.Build(r);
            Assert.AreEqual(1, c.SeenCount);
            EndingEntry e = c.Entries[EndingCatalog.IndexOf(EndingCatalog.Blood)];
            Assert.IsTrue(e.Seen);
            Assert.AreEqual(EndingCatalog.All[EndingCatalog.IndexOf(EndingCatalog.Blood)].TitleEn, e.Title(false));
            Assert.AreEqual(string.Empty, e.Hint(false));
        }

        [Test]
        public void Null_record_is_treated_as_empty_and_all_seen_completes()
        {
            Assert.AreEqual(0, EndingCollection.Build(null).SeenCount);
            EndingRecord r = new EndingRecord();
            for (int i = 0; i < EndingCatalog.All.Length; i++)
            {
                r.Mark(EndingCatalog.All[i].Id);
            }
            Assert.IsTrue(EndingCollection.Build(r).Completed);
        }

        [Test]
        public void Runs_count_every_ending_except_arrest_variation()
        {
            EndingRecord r = new EndingRecord();
            Assert.IsTrue(r.CountRun(EndingCatalog.Symbol));
            Assert.IsFalse(r.CountRun(EndingCatalog.Arrest));
            Assert.IsTrue(r.CountRun(EndingCatalog.Symbol));
            Assert.IsFalse(r.CountRun("unknown"));
            Assert.AreEqual(2, r.Runs);
        }

        [Test]
        public void Old_save_without_new_fields_loads_as_zero()
        {
            EndingRecord back = JsonUtility.FromJson<EndingRecord>("{\"Seen\":[\"end_symbol\"]}");
            back.Sanitize();
            Assert.AreEqual(0, back.Runs);
            Assert.AreEqual(CarryOver.None, back.CarryChoice);
            Assert.AreEqual(1, EndingCollection.Build(back).SeenCount);
            Assert.IsFalse(CarryOver.IsAvailable(back));
        }

        [Test]
        public void Roundtrip_keeps_runs_and_choice_and_sanitize_clamps_choice()
        {
            EndingRecord r = new EndingRecord();
            r.CountRun(EndingCatalog.Blood);
            r.CarryChoice = CarryOver.Luck;
            EndingRecord back = JsonUtility.FromJson<EndingRecord>(JsonUtility.ToJson(r));
            Assert.AreEqual(1, back.Runs);
            Assert.AreEqual(CarryOver.Luck, back.CarryChoice);
            back.Runs = -3;
            back.CarryChoice = 99;
            back.Sanitize();
            Assert.AreEqual(0, back.Runs);
            Assert.AreEqual(CarryOver.None, back.CarryChoice);
        }

        [Test]
        public void Carry_choice_cycles_only_when_available()
        {
            EndingRecord r = new EndingRecord();
            Assert.IsFalse(CarryOver.Cycle(r));
            r.CountRun(EndingCatalog.Symbol);
            Assert.IsTrue(CarryOver.Cycle(r));
            Assert.AreEqual(CarryOver.Skill, r.CarryChoice);
            CarryOver.Cycle(r);
            Assert.AreEqual(CarryOver.Luck, r.CarryChoice);
            CarryOver.Cycle(r);
            Assert.AreEqual(CarryOver.None, r.CarryChoice);
        }

        [Test]
        public void Apply_skill_adds_bonus_to_every_eligible_skill_only()
        {
            EndingRecord r = new EndingRecord();
            r.CountRun(EndingCatalog.Symbol);
            r.CarryChoice = CarryOver.Skill;
            GameState s = GameState.New();
            Assert.AreEqual(0, GrowthRuntime.Bonus(s, "Spot Hidden"));
            Assert.IsTrue(CarryOver.Apply(r, s));
            Assert.AreEqual(CarryOver.SkillBonus, GrowthRuntime.Bonus(s, "Spot Hidden"));
            Assert.AreEqual(0, GrowthRuntime.Bonus(s, "Luck"));
        }

        [Test]
        public void LuckAfterRoll_keeps_luck_bonus_over_reroll()
        {
            EndingRecord r = new EndingRecord();
            r.CarryChoice = CarryOver.Luck;
            Assert.AreEqual(50, CarryOver.LuckAfterRoll(r, 50));
            r.CountRun(EndingCatalog.Symbol);
            Assert.AreEqual(60, CarryOver.LuckAfterRoll(r, 50));
            Assert.AreEqual(99, CarryOver.LuckAfterRoll(r, 95));
            r.CarryChoice = CarryOver.Skill;
            Assert.AreEqual(50, CarryOver.LuckAfterRoll(r, 50));
        }

        [Test]
        public void Apply_luck_adds_ten_capped_at_99_and_unavailable_does_nothing()
        {
            EndingRecord r = new EndingRecord();
            r.CarryChoice = CarryOver.Luck;
            GameState s = GameState.New();
            s.SetCounter(CounterKeys.luk, 50);
            Assert.IsFalse(CarryOver.Apply(r, s));
            Assert.AreEqual(50, s.GetCounter(CounterKeys.luk));
            r.CountRun(EndingCatalog.Symbol);
            Assert.IsTrue(CarryOver.Apply(r, s));
            Assert.AreEqual(60, s.GetCounter(CounterKeys.luk));
            s.SetCounter(CounterKeys.luk, 95);
            CarryOver.Apply(r, s);
            Assert.AreEqual(99, s.GetCounter(CounterKeys.luk));
        }
    }
}
