using System.Collections.Generic;
using NUnit.Framework;
using SCoW.Core.Rules;
using SCoW.Core.State;

namespace SCoW.Tests
{
    /// <summary>LIMB-1 L2: 엔진 결과를 게임에 잇는 어댑터(LimbRuntime)와 전투 훅(BattleField.ActionGate/GaugeFactorOf, StepGauge 배율). 끔이면 출시판과 같은 값이다.</summary>
    public sealed class LimbConnectTests
    {
        private static GameState With(LimbMode mode, params (LimbPart part, LimbState state)[] parts)
        {
            GameState s = GameState.New();
            LimbStore.SetMode(s, mode);
            LimbSet set = new LimbSet();
            for (int i = 0; i < parts.Length; i++)
            {
                set.Set(parts[i].part, parts[i].state, 1);
            }
            LimbStore.Save(s, set);
            return s;
        }

        private static LimbSet CrutchSet()
        {
            LimbSet set = new LimbSet();
            set.Set(LimbPart.LegR, LimbState.Lost, 1);
            set.HasCrutch = true;
            return set;
        }

        [Test]
        public void ModeOff_EverythingPassesThrough_EvenWithStoredInjuries()
        {
            GameState s = With(LimbMode.Off, (LimbPart.LegR, LimbState.Lost), (LimbPart.ArmL, LimbState.Lost), (LimbPart.HandR, LimbState.Lost));
            Assert.AreEqual(0, LimbRuntime.SkillMod(s, "gunShotPoint", true));
            Assert.AreEqual(0, LimbRuntime.SkillMod(s, "evasionPoint", false));
            Assert.IsTrue(LimbRuntime.CanUse(s, ActionKind.Melee, 2));
            Assert.IsTrue(LimbRuntime.CanUse(s, ActionKind.Run, 0));
            Assert.IsTrue(LimbRuntime.CanUse(s, ActionKind.Swap, 0));
            Assert.AreEqual(1f, LimbRuntime.SpeedFactor(s));
            Assert.AreEqual(1f, LimbRuntime.GaugeFactor(s));
            Assert.AreEqual(37, LimbRuntime.FleeTarget(s, 37));
        }

        [Test]
        public void OldState_NoKeys_IsOffAndNeutral()
        {
            GameState s = GameState.New();
            Assert.IsFalse(LimbRuntime.IsOn(s));
            Assert.AreEqual(0, LimbRuntime.SkillMod(s, "Str", false));
            Assert.AreEqual(1f, LimbRuntime.SpeedFactor(s));
            Assert.IsFalse(LimbRuntime.IsOn(null));
        }

        [Test]
        public void ModeOn_SkillModMatchesEngine_AndAliasesCounterKeys()
        {
            GameState s = With(LimbMode.Standard, (LimbPart.ArmR, LimbState.Crippled), (LimbPart.ArmL, LimbState.Crippled));
            LimbSet set = LimbStore.Load(s);
            Assert.AreEqual(LimbRules.SkillMod(set, "MarkmenshipPoint", false), LimbRuntime.SkillMod(s, "MarkmenshipPoint", false));
            Assert.AreEqual(LimbRules.SkillMod(set, "MarkmenshipPoint", false), LimbRuntime.SkillMod(s, "gunShotPoint", false));
            Assert.Less(LimbRuntime.SkillMod(s, "gunShotPoint", true), 0);
            Assert.AreEqual(-30, LimbRuntime.SkillMod(s, "Str", false));
            Assert.AreEqual(LimbRules.SkillMod(set, "Stealth", false), LimbRuntime.SkillMod(s, "stealthPoint", false));
            Assert.AreEqual(0, LimbRuntime.SkillMod(s, "Sanity", false));
        }

        [Test]
        public void ModeOn_LegLost_NoFleeNoSwap_CrutchAllowsFlee()
        {
            GameState b = With(LimbMode.Standard, (LimbPart.LegR, LimbState.Lost));
            Assert.IsFalse(LimbRuntime.CanUse(b, ActionKind.Run, 0));
            Assert.IsFalse(LimbRuntime.CanUse(b, ActionKind.Swap, 0));
            Assert.AreEqual(LimbDefs.SpeedB, LimbRuntime.SpeedFactor(b), 1e-5f);
            LimbStore.Save(b, CrutchSet());
            Assert.IsTrue(LimbRuntime.CanUse(b, ActionKind.Run, 0));
            Assert.AreEqual(LimbDefs.SpeedA, LimbRuntime.SpeedFactor(b), 1e-5f);
            Assert.AreEqual(25, LimbRuntime.FleeTarget(b, 30));
        }

        [Test]
        public void ModeOn_TwoHandedWeaponGrayWhenOneHandCrippled_OneHandedStillOk()
        {
            GameState s = With(LimbMode.Standard, (LimbPart.HandL, LimbState.Crippled));
            Assert.IsTrue(LimbRuntime.CanUse(s, ActionKind.Ranged, LimbDefs.WeaponHands("Rifle"))); // 한손 대체
            Assert.AreEqual(WeaponUse.OneHandSub, LimbRuntime.WeaponUseOf(s, LimbDefs.WeaponHands("Bat")));
            Assert.IsTrue(LimbRuntime.CanUse(s, ActionKind.Ranged, LimbDefs.WeaponHands("Revolver")));
            Assert.IsTrue(LimbRuntime.CanUse(s, ActionKind.Melee, 0));
        }

        [Test]
        public void ModeOn_NoUsableHand_NoWeaponsButGuardAndRun()
        {
            GameState s = With(LimbMode.Standard, (LimbPart.ArmR, LimbState.Crippled), (LimbPart.ArmL, LimbState.Crippled));
            Assert.IsTrue(LimbRuntime.CanUse(s, ActionKind.Melee, 0)); // 맨몸 공격
            Assert.IsTrue(LimbRuntime.NeedsBodyStrike(s));
            Assert.IsFalse(LimbRuntime.CanUse(s, ActionKind.Throw, 1));
            Assert.IsFalse(LimbRuntime.CanUse(s, ActionKind.Ranged, LimbDefs.WeaponHands("Revolver")));
            Assert.IsTrue(LimbRuntime.CanUse(s, ActionKind.Guard, 0));
            Assert.IsTrue(LimbRuntime.CanUse(s, ActionKind.Run, 0));
        }

        [Test]
        public void WeaponHands_Table()
        {
            string[] one = { "Dagger", "SmallPistol", "Revolver", "Rock", "Molotov" };
            string[] two = { "Rifle", "Shotgun", "Axe", "Bat" };
            for (int i = 0; i < one.Length; i++)
            {
                Assert.AreEqual(1, LimbDefs.WeaponHands(one[i]), one[i]);
            }
            for (int i = 0; i < two.Length; i++)
            {
                Assert.AreEqual(2, LimbDefs.WeaponHands(two[i]), two[i]);
            }
            Assert.AreEqual(0, LimbDefs.WeaponHands(""));
            Assert.AreEqual(0, LimbDefs.WeaponHands(null));
        }

        [Test]
        public void StepGauge_FactorOne_IsBitIdentical_AndFactorScalesStep()
        {
            for (float dex = 20f; dex <= 90f; dex += 7f)
            {
                Assert.AreEqual(BattleEngine.StepGauge(-130f, dex, true), BattleEngine.StepGauge(-130f, dex, true, 1f));
                Assert.AreEqual(BattleEngine.StepGauge(5f, dex, false), BattleEngine.StepGauge(5f, dex, false, 1f));
            }
            float full = BattleEngine.StepGauge(0f, 50f, true);
            float half = BattleEngine.StepGauge(0f, 50f, true, 0.5f);
            Assert.AreEqual(full * 0.5f, half, 1e-4f);
        }

        private static PartyMember Fabian()
        {
            Dictionary<string, int> skills = new Dictionary<string, int>();
            for (int i = 0; i < CompanionDefs.SkillKeys.Length; i++)
            {
                skills[CompanionDefs.SkillKeys[i]] = 20;
            }
            return PartyMember.CreateLeader("fabian", 52, 52, 50, 50, 52, 52, skills, new string[0]);
        }

        private static EnemyUnit Foe(string id)
        {
            EnemyState e = new EnemyState(EnemyDefs.DeepOneHybrid1);
            e.Dex = 50;
            e.FullHp = 100;
            e.NowHp = 100;
            return new EnemyUnit(e, id);
        }

        [Test]
        public void BattleField_ActionGate_BlocksTargets_NullGateChangesNothing()
        {
            PartyMember f = Fabian();
            BattleField field = new BattleField(new[] { f }, new[] { Foe("a") });
            field.NextActor();
            Assert.IsNotEmpty(field.ValidTargets(f, ActionKind.Melee));
            field.ActionGate = (u, k) => k != ActionKind.Melee;
            Assert.IsEmpty(field.ValidTargets(f, ActionKind.Melee));
            Assert.IsNotEmpty(field.ValidTargets(f, ActionKind.Guard));
            field.ActionGate = null;
            Assert.IsNotEmpty(field.ValidTargets(f, ActionKind.Melee));
        }

        [Test]
        public void BattleField_GaugeFactor_SlowsOnlyThatUnit()
        {
            PartyMember f = Fabian();
            BattleField slow = new BattleField(new[] { f }, new[] { Foe("a") });
            slow.GaugeFactorOf = u => u == f ? 0.5f : 1f;
            BattleField plain = new BattleField(new[] { Fabian() }, new[] { Foe("a") });
            int slowAlly = 0;
            int plainAlly = 0;
            for (int i = 0; i < 40; i++)
            {
                IBattleUnit a = slow.NextActor();
                IBattleUnit b = plain.NextActor();
                if (a != null && a.Side == Side.Ally)
                {
                    slowAlly++;
                }
                if (b != null && b.Side == Side.Ally)
                {
                    plainAlly++;
                }
            }
            Assert.Less(slowAlly, plainAlly, "느려진 파비안은 40번 중 차례가 덜 온다");
        }
    }
}
