using NUnit.Framework;
using SCoW.Core.Rules;
using SCoW.Core.State;

namespace SCoW.Tests
{
    /// <summary>LIMB-1 L5: 응급처치·병원·자연 회복·고착·Tick 1회. 메모리 GameState 만 쓴다(슬롯 파일 미사용).</summary>
    public sealed class LimbCareTests
    {
        private static GameState NewState(int time)
        {
            GameState s = GameState.New();
            LimbStore.SetMode(s, LimbMode.Standard);
            s.SetCounter(CounterKeys.timeCount, time);
            return s;
        }

        private static void Put(GameState s, LimbPart p, LimbState st, int time)
        {
            LimbSet set = LimbStore.Load(s);
            set.Set(p, st, time);
            LimbStore.Save(s, set);
        }

        [Test]
        public void FirstAidTarget_NoGauzeMinus20()
        {
            Assert.AreEqual(40, LimbCare.FirstAidTarget(40, true));
            Assert.AreEqual(20, LimbCare.FirstAidTarget(40, false));
        }

        [Test]
        public void FirstAid_ConsumesGauze_AndClearsUntreated()
        {
            GameState s = NewState(2);
            Put(s, LimbPart.ArmR, LimbState.Crippled, 2);
            s.SetCounter(CounterKeys.bandages, 2);
            Assert.IsTrue(LimbRuntime.CanFirstAid(s, LimbPart.ArmR));
            Assert.IsTrue(LimbRuntime.FinishFirstAid(s, LimbPart.ArmR, true, true));
            Assert.AreEqual(1, s.GetCounter(CounterKeys.bandages));
            Assert.IsFalse(LimbStore.Load(s).IsUntreated(LimbPart.ArmR));
            Assert.IsFalse(LimbRuntime.CanFirstAid(s, LimbPart.ArmR));
        }

        [Test]
        public void FirstAid_FailStillUsesGauze_KeepsUntreated()
        {
            GameState s = NewState(2);
            Put(s, LimbPart.ArmR, LimbState.Crippled, 2);
            s.SetCounter(CounterKeys.bandages, 1);
            Assert.IsFalse(LimbRuntime.FinishFirstAid(s, LimbPart.ArmR, false, true));
            Assert.AreEqual(0, s.GetCounter(CounterKeys.bandages));
            Assert.IsTrue(LimbStore.Load(s).IsUntreated(LimbPart.ArmR));
        }

        [Test]
        public void FirstAid_HurtOncePerPart_PersistsAcrossLoad()
        {
            GameState s = NewState(4);
            Put(s, LimbPart.HandR, LimbState.Hurt, 4);
            Assert.IsTrue(LimbRuntime.FinishFirstAid(s, LimbPart.HandR, true, false));
            Assert.AreEqual(2, LimbStore.Load(s).SinceTime(LimbPart.HandR));
            Assert.IsFalse(LimbRuntime.CanFirstAid(s, LimbPart.HandR));
        }

        [Test]
        public void Tick_HurtRecoversAt4_AndClearsSeen()
        {
            GameState s = NewState(1);
            Put(s, LimbPart.LegR, LimbState.Hurt, 1);
            s.SetFlag(LimbKeys.Seen(LimbPart.LegR), true);
            s.SetCounter(CounterKeys.timeCount, 4);
            LimbRuntime.OnTimeAdvanced(s);
            Assert.AreEqual(LimbState.Hurt, LimbStore.Load(s).Get(LimbPart.LegR));
            s.SetCounter(CounterKeys.timeCount, 5);
            LimbRuntime.OnTimeAdvanced(s);
            Assert.AreEqual(LimbState.Sound, LimbStore.Load(s).Get(LimbPart.LegR));
            Assert.IsFalse(s.GetFlag(LimbKeys.Seen(LimbPart.LegR)));
        }

        [Test]
        public void Tick_UntreatedCrippledBecomesPermAt8_TreatedDoesNot()
        {
            GameState s = NewState(1);
            Put(s, LimbPart.ArmR, LimbState.Crippled, 1);
            Put(s, LimbPart.ArmL, LimbState.Crippled, 1);
            LimbRuntime.FinishFirstAid(s, LimbPart.ArmL, true, false);
            s.SetCounter(CounterKeys.timeCount, 8);
            LimbRuntime.OnTimeAdvanced(s);
            Assert.IsFalse(LimbStore.Load(s).IsPerm(LimbPart.ArmR));
            s.SetCounter(CounterKeys.timeCount, 9);
            LimbRuntime.OnTimeAdvanced(s);
            LimbSet set = LimbStore.Load(s);
            Assert.IsTrue(set.IsPerm(LimbPart.ArmR));
            Assert.IsFalse(set.IsPerm(LimbPart.ArmL));
            Assert.AreEqual(LimbState.Crippled, set.Get(LimbPart.ArmR));
        }

        [Test]
        public void Keeper_TicksOncePerTimeChange_NotOnOtherKeysOrReload()
        {
            GameState s = NewState(1);
            LimbTimeKeeper k = new LimbTimeKeeper();
            k.Reseed(s);
            s.SetCounter(CounterKeys.bandages, 3);
            k.OnKey(s, CounterKeys.bandages);
            Assert.AreEqual(0, k.TickCount);
            s.SetCounter(CounterKeys.timeCount, 2);
            k.OnKey(s, CounterKeys.timeCount);
            k.OnKey(s, CounterKeys.timeCount); // 같은 값 재통지
            Assert.AreEqual(1, k.TickCount);
            s.SetCounter(CounterKeys.timeCount, 9);
            k.OnKey(s, null); // 불러오기: 기준만 다시 잡음
            Assert.AreEqual(1, k.TickCount);
            s.SetCounter(CounterKeys.timeCount, 3);
            k.OnKey(s, CounterKeys.timeCount); // 뒤로 감
            Assert.AreEqual(1, k.TickCount);
            s.SetCounter(CounterKeys.timeCount, 4);
            k.OnKey(s, CounterKeys.timeCount);
            Assert.AreEqual(2, k.TickCount);
        }

        [Test]
        public void Keeper_WithModeOff_ChangesNothing()
        {
            GameState s = NewState(1);
            Put(s, LimbPart.LegR, LimbState.Hurt, 1);
            LimbStore.SetMode(s, LimbMode.Off);
            s.SetCounter(CounterKeys.timeCount, 9);
            Assert.IsFalse(LimbRuntime.OnTimeAdvanced(s));
            Assert.AreEqual(LimbState.Hurt, LimbStore.Load(s).Get(LimbPart.LegR));
        }

        [Test]
        public void Clinic_TreatsOnePart_CostsTimeAndFee()
        {
            GameState s = NewState(2);
            Put(s, LimbPart.ArmR, LimbState.Crippled, 1);
            Put(s, LimbPart.ArmL, LimbState.Crippled, 1);
            s.SetCounter(CounterKeys.weal, 10);
            ClinicVisit v;
            Assert.AreEqual(LimbRuntime.ClinicStatus.Done, LimbRuntime.TryClinicVisit(s, LimbPart.ArmR, out v));
            LimbSet set = LimbStore.Load(s);
            Assert.AreEqual(LimbState.Hurt, set.Get(LimbPart.ArmR));
            Assert.AreEqual(LimbState.Crippled, set.Get(LimbPart.ArmL));
            Assert.AreEqual(3, s.GetCounter(CounterKeys.timeCount));
            Assert.AreEqual(10 - LimbCare.ClinicFee, s.GetCounter(CounterKeys.weal));
        }

        [Test]
        public void Clinic_NoWealth_NoChange_AndOnlyDaytime()
        {
            GameState s = NewState(2);
            Put(s, LimbPart.ArmR, LimbState.Crippled, 1);
            ClinicVisit v;
            Assert.AreEqual(LimbRuntime.ClinicStatus.NoWealth, LimbRuntime.TryClinicVisit(s, LimbPart.ArmR, out v));
            Assert.AreEqual(LimbState.Crippled, LimbStore.Load(s).Get(LimbPart.ArmR));
            Assert.AreEqual(2, s.GetCounter(CounterKeys.timeCount));
            s.SetCounter(CounterKeys.weal, 10);
            s.SetCounter(CounterKeys.timeCount, 3);
            Assert.AreEqual(LimbRuntime.ClinicStatus.Unavailable, LimbRuntime.TryClinicVisit(s, LimbPart.ArmR, out v));
        }

        [Test]
        public void Clinic_PermCrippledNotTreatable()
        {
            LimbSet set = new LimbSet();
            set.Set(LimbPart.ArmR, LimbState.Crippled, 1);
            set.SetPerm(LimbPart.ArmR, true);
            Assert.AreEqual(0, LimbCare.Treatable(set).Count);
        }

        [Test]
        public void Clinic_CrutchOnlyWhenLegHurtOrWorse_AndFreeNoTreat()
        {
            GameState s = NewState(2);
            ClinicVisit v;
            Assert.AreEqual(LimbRuntime.ClinicStatus.Nothing, LimbRuntime.TryClinicVisit(s, null, out v));
            Assert.AreEqual(2, s.GetCounter(CounterKeys.timeCount));
            Put(s, LimbPart.LegL, LimbState.Hurt, 2);
            Assert.AreEqual(LimbRuntime.ClinicStatus.Done, LimbRuntime.TryClinicVisit(s, null, out v));
            Assert.IsTrue(v.GotCrutch);
            Assert.IsTrue(s.GetFlag(LimbKeys.ItemCrutch));
            Assert.AreEqual(3, s.GetCounter(CounterKeys.timeCount));
        }

        [Test]
        public void Clinic_BothLegsLostGivesWheelchairNotCrutch()
        {
            GameState s = NewState(2);
            Put(s, LimbPart.LegR, LimbState.Lost, 1);
            Put(s, LimbPart.LegL, LimbState.Lost, 1);
            ClinicVisit v;
            Assert.AreEqual(LimbRuntime.ClinicStatus.Done, LimbRuntime.TryClinicVisit(s, null, out v));
            Assert.IsTrue(v.GotWheelchair);
            Assert.IsFalse(v.GotCrutch);
            Assert.IsTrue(s.GetFlag(LimbKeys.ItemWheelchair));
            Assert.IsFalse(s.GetFlag(LimbKeys.ItemCrutch));
        }

        [Test]
        public void Clinic_ModeOff_Unavailable_AndCrutchRaisesSpeed()
        {
            GameState s = NewState(2);
            Put(s, LimbPart.LegR, LimbState.Lost, 1);
            float b = LimbRuntime.SpeedFactor(s);
            ClinicVisit v;
            LimbRuntime.TryClinicVisit(s, null, out v);
            Assert.Greater(LimbRuntime.SpeedFactor(s), b); // B 0.70 -> A 0.85
            LimbStore.SetMode(s, LimbMode.Off);
            Assert.AreEqual(LimbRuntime.ClinicStatus.Unavailable, LimbRuntime.TryClinicVisit(s, null, out v));
        }

        [Test]
        public void BuyBandage_PriceAndWealth()
        {
            GameState s = NewState(2);
            Assert.IsFalse(LimbRuntime.BuyBandage(s));
            s.SetCounter(CounterKeys.weal, 5);
            Assert.IsTrue(LimbRuntime.BuyBandage(s));
            Assert.AreEqual(1, s.GetCounter(CounterKeys.bandages));
            Assert.AreEqual(3, s.GetCounter(CounterKeys.weal));
        }

        [Test]
        public void AidedFlag_RoundTripsOnlyForHurt()
        {
            GameState s = NewState(4);
            Put(s, LimbPart.HandR, LimbState.Hurt, 4);
            LimbRuntime.FinishFirstAid(s, LimbPart.HandR, true, false);
            Assert.IsTrue(s.GetFlag(LimbKeys.Aided(LimbPart.HandR)));
            s.SetCounter(CounterKeys.timeCount, 9);
            LimbRuntime.OnTimeAdvanced(s);
            Assert.IsFalse(s.GetFlag(LimbKeys.Aided(LimbPart.HandR)));
        }
    }
}
