using NUnit.Framework;
using SCoW.Core.Rules;
using SCoW.Core.State;

namespace SCoW.Tests
{
    /// <summary>LIMB-1 L4: 난이도 선택 규칙·부위 변화 비교(토스트 근거). 슬롯 파일은 쓰지 않는다.</summary>
    public sealed class LimbUiTests
    {
        [Test]
        public void ModeOrder_StandardMildOff_AndCycleWraps()
        {
            Assert.AreEqual(0, LimbModeRules.IndexOf(LimbMode.Standard));
            Assert.AreEqual(1, LimbModeRules.IndexOf(LimbMode.Mild));
            Assert.AreEqual(2, LimbModeRules.IndexOf(LimbMode.Off));
            Assert.AreEqual(LimbMode.Mild, LimbModeRules.Cycle(LimbMode.Standard, 1));
            Assert.AreEqual(LimbMode.Off, LimbModeRules.Cycle(LimbMode.Standard, -1));
            Assert.AreEqual(LimbMode.Standard, LimbModeRules.Cycle(LimbMode.Off, 1));
            Assert.AreEqual(LimbMode.Mild, LimbModeRules.Cycle(LimbMode.Off, -1));
        }

        [Test]
        public void CanChange_InGameOnlyEasierOrTurnOn()
        {
            Assert.IsTrue(LimbModeRules.CanChange(LimbMode.Standard, LimbMode.Mild, false));
            Assert.IsTrue(LimbModeRules.CanChange(LimbMode.Standard, LimbMode.Off, false));
            Assert.IsTrue(LimbModeRules.CanChange(LimbMode.Mild, LimbMode.Off, false));
            Assert.IsFalse(LimbModeRules.CanChange(LimbMode.Mild, LimbMode.Standard, false));
            Assert.IsFalse(LimbModeRules.CanChange(LimbMode.Mild, LimbMode.Mild, false));
            Assert.IsTrue(LimbModeRules.CanChange(LimbMode.Off, LimbMode.Standard, false));
            Assert.IsTrue(LimbModeRules.CanChange(LimbMode.Off, LimbMode.Mild, false));
        }

        [Test]
        public void CanChange_FreeOnCreateScreen()
        {
            Assert.IsTrue(LimbModeRules.CanChange(LimbMode.Mild, LimbMode.Standard, true));
            Assert.IsTrue(LimbModeRules.CanChange(LimbMode.Off, LimbMode.Standard, true));
            Assert.IsFalse(LimbModeRules.CanChange(LimbMode.Standard, LimbMode.Standard, true));
        }

        [Test]
        public void TrySetMode_WritesStateOnly_AndOldSaveOpensOff()
        {
            GameState s = GameState.New();
            Assert.AreEqual(LimbMode.Off, LimbStore.GetMode(s)); // 키 없음 = 끔
            Assert.AreEqual(LimbRuntime.ModeChange.Changed, LimbRuntime.TrySetMode(s, LimbMode.Standard, false)); // 끔에서 켜기
            Assert.AreEqual(LimbMode.Standard, LimbStore.GetMode(s));
            Assert.AreEqual(LimbRuntime.ModeChange.Same, LimbRuntime.TrySetMode(s, LimbMode.Standard, false));
            Assert.AreEqual(LimbRuntime.ModeChange.Changed, LimbRuntime.TrySetMode(s, LimbMode.Mild, false));
            Assert.AreEqual(LimbRuntime.ModeChange.Blocked, LimbRuntime.TrySetMode(s, LimbMode.Standard, false));
            Assert.AreEqual(LimbMode.Mild, LimbStore.GetMode(s));
            Assert.AreEqual(LimbRuntime.ModeChange.Changed, LimbRuntime.TrySetMode(s, LimbMode.Standard, true));
            Assert.AreEqual(LimbRuntime.ModeChange.Blocked, LimbRuntime.TrySetMode(null, LimbMode.Standard, true));
        }

        [Test]
        public void TurnOn_KeepsStoredPartsAndTurnOffHidesRuntime()
        {
            GameState s = GameState.New();
            LimbRuntime.TrySetMode(s, LimbMode.Standard, true);
            LimbSet set = LimbStore.Load(s);
            set.Set(LimbPart.LegL, LimbState.Hurt, 5);
            LimbStore.Save(s, set);
            LimbRuntime.TrySetMode(s, LimbMode.Off, false);
            Assert.IsFalse(LimbRuntime.IsOn(s));
            LimbRuntime.TrySetMode(s, LimbMode.Standard, false);
            Assert.AreEqual(LimbState.Hurt, LimbStore.Load(s).Get(LimbPart.LegL));
        }

        [Test]
        public void Diff_ListsChangedPartsInOrder()
        {
            LimbSet a = new LimbSet();
            LimbSet b = new LimbSet();
            b.Set(LimbPart.LegR, LimbState.Hurt, 1);
            b.Set(LimbPart.HandL, LimbState.Crippled, 1);
            var list = LimbChange.Diff(a, b);
            Assert.AreEqual(2, list.Count);
            Assert.AreEqual(LimbPart.HandL, list[0].Part);
            Assert.AreEqual(LimbState.Crippled, list[0].After);
            Assert.IsTrue(list[0].IsWorse);
            Assert.AreEqual(LimbPart.LegR, list[1].Part);
        }

        [Test]
        public void Diff_SamePartsOrNull_Empty()
        {
            LimbSet a = new LimbSet();
            Assert.AreEqual(0, LimbChange.Diff(a, new LimbSet()).Count);
            Assert.AreEqual(0, LimbChange.Diff(null, a).Count);
            Assert.AreEqual(0, LimbChange.Diff(a, null).Count);
        }

        [Test]
        public void Diff_ArmLostDoesNotAlsoListCascadedHand()
        {
            LimbSet a = new LimbSet();
            LimbSet b = new LimbSet();
            b.Set(LimbPart.ArmR, LimbState.Lost, 1); // 정규화로 같은 쪽 손도 Lost
            var list = LimbChange.Diff(a, b);
            Assert.AreEqual(1, list.Count);
            Assert.AreEqual(LimbPart.ArmR, list[0].Part);
        }

        [Test]
        public void Diff_HandLostAloneIsListed_AndRecoveryIsNotWorse()
        {
            LimbSet a = new LimbSet();
            LimbSet b = new LimbSet();
            b.Set(LimbPart.HandL, LimbState.Lost, 1);
            var list = LimbChange.Diff(a, b);
            Assert.AreEqual(1, list.Count);
            Assert.AreEqual(LimbPart.HandL, list[0].Part);
            var back = LimbChange.Diff(b, a);
            Assert.AreEqual(1, back.Count);
            Assert.IsFalse(back[0].IsWorse);
        }
    }
}
