using System;
using System.Collections.Generic;
using NUnit.Framework;
using SCoW.Core.Rules;
using SCoW.Core.State;
using SCoW.Core.Ui;

namespace SCoW.Tests
{
    /// <summary>GP-6b: 전투 아이템(키트·붕대·진통제)과 동료 특수기(Stiff Drink·Dirty Trick·Warning)의 Core 규칙.</summary>
    public sealed class BattleItemTests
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

        private static PartyMember Fabian(int hp = 50, int san = 52)
        {
            Dictionary<string, int> skills = new Dictionary<string, int>();
            for (int i = 0; i < CompanionDefs.SkillKeys.Length; i++)
            {
                skills[CompanionDefs.SkillKeys[i]] = 20;
            }
            skills[CounterKeys.medicinePoint] = 10;
            return PartyMember.CreateLeader("fabian", 52, 52, 50, hp, 52, san, skills, new string[0]);
        }

        private static PartyMember Albert(int hp = 75, int san = 55)
        {
            return PartyMember.FromCompanion(CompanionDefs.Albert, hp, san);
        }

        private static PartyMember Maeve(int hp = 55, int san = 65)
        {
            return PartyMember.FromCompanion(CompanionDefs.Maeve, hp, san);
        }

        private static EnemyUnit Enemy(EnemyDef def, string id)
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

        private static BattleItemStock Stock(int kit, int bandage, int pills)
        {
            BattleItemStock st = new BattleItemStock();
            st.Set(BattleItemKind.FirstAidKit, kit);
            st.Set(BattleItemKind.Bandages, bandage);
            st.Set(BattleItemKind.Painkillers, pills);
            return st;
        }

        private static BattleField Field(BattleItemStock stock, PartyMember[] allies, params EnemyUnit[] enemies)
        {
            BattleField f = new BattleField(allies, enemies, new BattleOptions { StressEnabled = true });
            f.Items = stock;
            return f;
        }

        private static List<BattleEvent> Use(BattleField f, PartyMember actor, ActionKind kind, string special, int rank, IRng rng, SuccessLevel? pre = null)
        {
            List<BattleEvent> ev = new List<BattleEvent>();
            f.Resolve(new BattleCommand(actor, kind, rank, pre, special), rng, ev);
            return ev;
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

        // ---------- 아이템 ----------

        [Test]
        public void Kit_Success_HealsOneD6x5_ConsumesOne()
        {
            PartyMember fabian = Fabian(hp: 20);
            BattleItemStock stock = Stock(2, 0, 0);
            BattleField f = Field(stock, new[] { fabian }, Enemy(EnemyDefs.DeepOneHybrid1, "e1"));
            ListRng rng = new ListRng(3);
            List<BattleEvent> ev = Use(f, fabian, ActionKind.Item, "FirstAidKit", fabian.Rank, rng, SuccessLevel.Success);
            Assert.IsTrue(Has(ev, BattleEventKind.ItemUse));
            Assert.IsTrue(Has(ev, BattleEventKind.Heal));
            Assert.AreEqual(35, fabian.Hp, "1d6=3 -> 15");
            Assert.AreEqual(1, stock.Get(BattleItemKind.FirstAidKit));
        }

        [Test]
        public void Bandages_Success_HealsOneD3x5()
        {
            PartyMember fabian = Fabian(hp: 20);
            BattleField f = Field(Stock(0, 1, 0), new[] { fabian }, Enemy(EnemyDefs.DeepOneHybrid1, "e1"));
            Use(f, fabian, ActionKind.Item, "Bandages", fabian.Rank, new ListRng(2), SuccessLevel.Success);
            Assert.AreEqual(30, fabian.Hp, "1d3=2 -> 10");
        }

        [Test]
        public void Kit_Failure_StillConsumed_NoHeal_NoRandom()
        {
            PartyMember fabian = Fabian(hp: 20);
            BattleItemStock stock = Stock(1, 0, 0);
            BattleField f = Field(stock, new[] { fabian }, Enemy(EnemyDefs.DeepOneHybrid1, "e1"));
            ListRng rng = new ListRng(3);
            List<BattleEvent> ev = Use(f, fabian, ActionKind.Item, "FirstAidKit", fabian.Rank, rng, SuccessLevel.Failure);
            Assert.IsTrue(Has(ev, BattleEventKind.ItemFail));
            Assert.AreEqual(20, fabian.Hp);
            Assert.AreEqual(0, stock.Get(BattleItemKind.FirstAidKit), "옛 규칙: 실패해도 소모");
            Assert.AreEqual(0, rng.Consumed);
        }

        [Test]
        public void Painkillers_NoRoll_RecoversSan_ClampedToMax()
        {
            PartyMember fabian = Fabian(san: 50);
            BattleField f = Field(Stock(0, 0, 1), new[] { fabian }, Enemy(EnemyDefs.DeepOneHybrid1, "e1"));
            ListRng rng = new ListRng(3);
            List<BattleEvent> ev = Use(f, fabian, ActionKind.Item, "Painkillers", fabian.Rank, rng);
            Assert.IsTrue(Has(ev, BattleEventKind.SanRecover));
            Assert.AreEqual(52, fabian.San, "15 이지만 최대 52 까지");
            Assert.AreEqual(1, rng.Consumed, "회복량 굴림 1회만(판정 없음)");
        }

        [Test]
        public void Kit_OnDowned_Stabilizes()
        {
            PartyMember fabian = Fabian();
            PartyMember albert = Albert(hp: 0);
            albert.Status = UnitStatus.Downed;
            albert.DownedCountdown = 2;
            BattleField f = Field(Stock(1, 0, 0), new[] { fabian, albert }, Enemy(EnemyDefs.DeepOneHybrid1, "e1"));
            List<BattleEvent> ev = Use(f, fabian, ActionKind.Item, "FirstAidKit", albert.Rank, new ListRng(), SuccessLevel.Success);
            Assert.IsTrue(Has(ev, BattleEventKind.Stable));
            Assert.AreEqual(UnitStatus.Stable, albert.Status);
        }

        [Test]
        public void Kit_Success_StopsLeaderBleeding_EvenAtFullHp()
        {
            PartyMember fabian = Fabian(hp: 50);
            BattleField f = Field(Stock(1, 0, 0), new[] { fabian }, Enemy(EnemyDefs.DeepOneHybrid1, "e1"));
            f.Limb = new LimbBattle(LimbMode.Standard, new LimbSet(), 10);
            Assert.AreEqual(0, f.ItemTargets(fabian, BattleItemKind.FirstAidKit).Count, "멀쩡하고 출혈도 없으면 대상 없음");
            f.Limb.Bleeding = true;
            Assert.AreEqual(1, f.ItemTargets(fabian, BattleItemKind.FirstAidKit).Count);
            List<BattleEvent> ev = Use(f, fabian, ActionKind.Item, "FirstAidKit", fabian.Rank, new ListRng(), SuccessLevel.Success);
            Assert.IsTrue(Has(ev, BattleEventKind.BleedStop));
            Assert.IsFalse(f.Limb.Bleeding);
            Assert.IsFalse(Has(ev, BattleEventKind.Heal), "HP 가 가득이면 회복 이벤트 없음");
        }

        [Test]
        public void Items_NoStock_OrNullStock_NoTargets_AndResolveInvalid()
        {
            PartyMember fabian = Fabian(hp: 20);
            BattleField none = Field(null, new[] { fabian }, Enemy(EnemyDefs.DeepOneHybrid1, "e1"));
            Assert.AreEqual(0, none.ValidTargets(fabian, ActionKind.Item).Count);
            Assert.IsTrue(Has(Use(none, fabian, ActionKind.Item, "FirstAidKit", 0, new ListRng(), SuccessLevel.Success), BattleEventKind.Invalid));
            BattleField empty = Field(Stock(0, 0, 0), new[] { fabian }, Enemy(EnemyDefs.DeepOneHybrid1, "e1"));
            Assert.AreEqual(0, empty.ValidTargets(fabian, ActionKind.Item).Count);
            Assert.AreEqual(20, fabian.Hp);
        }

        [Test]
        public void ValidTargets_Item_ExistsWhenAnyItemHelps()
        {
            PartyMember fabian = Fabian(hp: 20);
            BattleField f = Field(Stock(0, 0, 1), new[] { fabian }, Enemy(EnemyDefs.DeepOneHybrid1, "e1"));
            Assert.AreEqual(0, f.ValidTargets(fabian, ActionKind.Item).Count, "진통제는 있는데 SAN 이 가득");
            fabian.San = 10;
            Assert.AreEqual(1, f.ValidTargets(fabian, ActionKind.Item).Count);
        }

        [Test]
        public void Stock_RoundTripsThroughGameStateCounters()
        {
            GameState s = new GameState();
            s.SetCounter(CounterKeys.firstaidkit, 2);
            s.SetCounter(CounterKeys.bandages, 1);
            s.SetCounter(CounterKeys.painkillers, 0);
            BattleItemStock st = BattleItemStock.FromState(s);
            Assert.AreEqual(2, st.Get(BattleItemKind.FirstAidKit));
            st.Take(BattleItemKind.FirstAidKit);
            st.Take(BattleItemKind.Bandages);
            Assert.IsFalse(st.Take(BattleItemKind.Painkillers));
            st.WriteBack(s);
            Assert.AreEqual(1, s.GetCounter(CounterKeys.firstaidkit));
            Assert.AreEqual(0, s.GetCounter(CounterKeys.bandages));
            Assert.AreEqual(0, s.GetCounter(CounterKeys.painkillers));
        }

        [Test]
        public void Companion_UsesItemWithOwnMedicineRoll()
        {
            PartyMember fabian = Fabian(hp: 20);
            PartyMember maeve = Maeve();
            BattleItemStock stock = Stock(1, 0, 0);
            BattleField f = Field(stock, new[] { fabian, maeve }, Enemy(EnemyDefs.DeepOneHybrid1, "e1"));
            // 메이브 의술 40+20 = 60. 굴림 0,0 -> 1 이라 대성공 이하 성공.
            List<BattleEvent> ev = Use(f, maeve, ActionKind.Item, "FirstAidKit", fabian.Rank, new ListRng(0, 0, 0, 0, 0, 0, 4));
            Assert.IsTrue(Has(ev, BattleEventKind.ItemUse));
            Assert.AreEqual(0, stock.Get(BattleItemKind.FirstAidKit));
        }

        // ---------- 특수기 ----------

        [Test]
        public void StiffDrink_Maeve_RecoversFiveSan_OncePerBattle()
        {
            PartyMember fabian = Fabian(san: 30);
            PartyMember maeve = Maeve();
            BattleField f = Field(null, new[] { fabian, maeve }, Enemy(EnemyDefs.DeepOneHybrid1, "e1"));
            CollectionAssertTargets(f.SpecialTargets(maeve, SpecialKind.StiffDrink), fabian.Rank);
            List<BattleEvent> ev = Use(f, maeve, ActionKind.Special, "StiffDrink", fabian.Rank, new ListRng());
            Assert.AreEqual(35, fabian.San);
            Assert.IsTrue(Has(ev, BattleEventKind.SanRecover));
            Assert.AreEqual(0, f.SpecialTargets(maeve, SpecialKind.StiffDrink).Count, "전투당 1회");
            Assert.IsTrue(Has(Use(f, maeve, ActionKind.Special, "StiffDrink", fabian.Rank, new ListRng()), BattleEventKind.Invalid));
        }

        private static void CollectionAssertTargets(List<int> targets, params int[] expected)
        {
            CollectionAssert.AreEquivalent(expected, targets);
        }

        [Test]
        public void SpecialOwnership_AlbertWarning_MaeveTricks_FabianNone()
        {
            PartyMember fabian = Fabian();
            PartyMember albert = Albert();
            PartyMember maeve = Maeve();
            BattleField f = Field(null, new[] { fabian, albert, maeve }, Enemy(EnemyDefs.DeepOneHybrid1, "e1"));
            Assert.AreEqual(0, f.ValidTargets(fabian, ActionKind.Special).Count);
            Assert.AreEqual(1, f.SpecialTargets(albert, SpecialKind.Warning).Count);
            Assert.AreEqual(0, f.SpecialTargets(albert, SpecialKind.DirtyTrick).Count);
            Assert.AreEqual(1, f.SpecialTargets(maeve, SpecialKind.DirtyTrick).Count);
            Assert.AreEqual(0, f.SpecialTargets(maeve, SpecialKind.Warning).Count);
        }

        [Test]
        public void DirtyTrick_Success_StunsEnemy_ItSkipsNextTurnOnce()
        {
            PartyMember fabian = Fabian();
            PartyMember maeve = Maeve();
            EnemyUnit e = Enemy(EnemyDefs.DeepOneHybrid1, "e1");
            BattleField f = Field(null, new[] { fabian, maeve }, e);
            // 메이브 손재주 굴림은 pre 로 대성공 고정, 적 회피 굴림은 99 라 실패.
            List<BattleEvent> ev = Use(f, maeve, ActionKind.Special, "DirtyTrick", e.Rank, new ListRng(9, 9, 0, 0), SuccessLevel.CriticalSuccess);
            Assert.IsTrue(e.Stunned);
            Assert.IsTrue(Has(ev, BattleEventKind.Stunned));
            List<BattleEvent> turn = new List<BattleEvent>();
            Assert.IsFalse(f.BeginTurn(e, new ListRng(), turn), "스턴 걸린 적은 차례를 잃는다");
            Assert.IsTrue(Has(turn, BattleEventKind.Skip));
            Assert.IsFalse(e.Stunned);
            Assert.IsTrue(f.BeginTurn(e, new ListRng(), new List<BattleEvent>()), "다음 차례는 정상");
        }

        [Test]
        public void DirtyTrick_Failure_NoStun_CountsUse()
        {
            PartyMember fabian = Fabian();
            PartyMember maeve = Maeve();
            EnemyUnit e = Enemy(EnemyDefs.DeepOneHybrid1, "e1");
            BattleField f = Field(null, new[] { fabian, maeve }, e);
            List<BattleEvent> ev = Use(f, maeve, ActionKind.Special, "DirtyTrick", e.Rank, new ListRng(1, 0), SuccessLevel.Failure);
            Assert.IsFalse(e.Stunned);
            Assert.IsTrue(Has(ev, BattleEventKind.ItemFail));
            Assert.AreEqual(1, maeve.SpecialUses[(int)SpecialKind.DirtyTrick]);
        }

        [Test]
        public void DeepOne_ImmuneToTricks_NoTargets()
        {
            PartyMember fabian = Fabian();
            PartyMember albert = Albert();
            PartyMember maeve = Maeve();
            BattleField f = Field(null, new[] { fabian, albert, maeve }, Enemy(EnemyDefs.DeepOne1, "deep"));
            Assert.AreEqual(0, f.SpecialTargets(albert, SpecialKind.Warning).Count);
            Assert.AreEqual(0, f.SpecialTargets(maeve, SpecialKind.DirtyTrick).Count);
        }

        [Test]
        public void NumericOrUnknownKind_IsInvalid_NoException()
        {
            PartyMember fabian = Fabian(hp: 20);
            BattleField f = Field(Stock(1, 1, 1), new[] { fabian }, Enemy(EnemyDefs.DeepOneHybrid1, "e1"));
            Assert.IsTrue(Has(Use(f, fabian, ActionKind.Item, "7", 0, new ListRng(), SuccessLevel.Success), BattleEventKind.Invalid));
            Assert.IsTrue(Has(Use(f, fabian, ActionKind.Special, "9", 0, new ListRng()), BattleEventKind.Invalid));
            Assert.IsTrue(Has(Use(f, fabian, ActionKind.Item, null, 0, new ListRng()), BattleEventKind.Invalid));
        }

        [Test]
        public void GroupMapping_AndLabels()
        {
            Assert.AreEqual(ActionGroup.Assist, ActionGroups.GroupOf(ActionKind.Item));
            Assert.AreEqual(ActionGroup.Assist, ActionGroups.GroupOf(ActionKind.Special));
            Assert.AreEqual("Drink", BattleChoiceText.UseLabel(BattleChoiceText.SpecialBase));
            Assert.AreEqual("Bandages", BattleChoiceText.UseLabel((int)BattleItemKind.Bandages));
        }
    }
}
