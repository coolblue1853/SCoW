using NUnit.Framework;
using SCoW.Core.Rules;

namespace SCoW.Tests
{
    /// <summary>LimbLoss.md 2-3a: 양팔 결손이면 무기 불가·맨몸 공격, 두손 무기는 한손 대체.</summary>
    public class LimbWeaponTests
    {
        private static LimbSet Make(params (LimbPart, LimbState)[] parts)
        {
            LimbSet set = new LimbSet();
            foreach ((LimbPart p, LimbState s) in parts)
            {
                set.Set(p, s, 0);
            }
            return set;
        }

        private static LimbSet BothArmsLost()
        {
            return Make((LimbPart.ArmR, LimbState.Lost), (LimbPart.ArmL, LimbState.Lost));
        }

        [Test]
        public void BothArmsLost_AllWeaponsBlocked()
        {
            LimbSet s = BothArmsLost();
            Assert.AreEqual(WeaponUse.Blocked, LimbRules.WeaponUseOf(s, 1));
            Assert.AreEqual(WeaponUse.Blocked, LimbRules.WeaponUseOf(s, 2));
            Assert.IsFalse(LimbRules.CanUse(s, ActionKind.Melee, 1));
            Assert.IsFalse(LimbRules.CanUse(s, ActionKind.Ranged, 2));
            Assert.IsFalse(LimbRules.CanUse(s, ActionKind.Throw, 1));
            Assert.IsFalse(LimbRules.CanUse(s, ActionKind.Reload, 0));
        }

        [Test]
        public void BothHandsLostOrCrippled_SameAsBothArms()
        {
            LimbSet s = Make((LimbPart.HandR, LimbState.Lost), (LimbPart.HandL, LimbState.Crippled));
            Assert.AreEqual(WeaponUse.Blocked, LimbRules.WeaponUseOf(s, 1));
            Assert.IsTrue(LimbRules.NeedsBodyStrike(s));
        }

        [Test]
        public void BothArmsLost_MeleeBecomesBodyStrike()
        {
            LimbSet s = BothArmsLost();
            Assert.IsTrue(LimbRules.NeedsBodyStrike(s));
            Assert.IsTrue(LimbRules.CanUse(s, ActionKind.Melee, 0));
            Assert.AreEqual(BodyStrike.Kick, LimbRules.BodyStrikeOf(s));
        }

        [Test]
        public void NoArmsNoLegs_BiteOrHeadbutt()
        {
            LimbSet s = Make((LimbPart.ArmR, LimbState.Lost), (LimbPart.ArmL, LimbState.Lost),
                (LimbPart.LegR, LimbState.Lost), (LimbPart.LegL, LimbState.Lost));
            Assert.AreEqual(BodyStrike.Bite, LimbRules.BodyStrikeOf(s));
            s.Set(LimbPart.Tongue, LimbState.Lost, 0);
            Assert.AreEqual(BodyStrike.Headbutt, LimbRules.BodyStrikeOf(s));
            Assert.IsTrue(LimbRules.CanUse(s, ActionKind.Melee, 0));
        }

        [Test]
        public void OneLegLeft_StillKicks()
        {
            LimbSet s = Make((LimbPart.ArmR, LimbState.Lost), (LimbPart.ArmL, LimbState.Lost), (LimbPart.LegR, LimbState.Lost));
            Assert.AreEqual(BodyStrike.Kick, LimbRules.BodyStrikeOf(s));
        }

        [Test]
        public void OneArmLost_TwoHandedBecomesOneHandSubWithPenalty()
        {
            LimbSet s = Make((LimbPart.ArmR, LimbState.Lost));
            Assert.IsFalse(LimbRules.NeedsBodyStrike(s));
            Assert.AreEqual(WeaponUse.Normal, LimbRules.WeaponUseOf(s, 1));
            Assert.AreEqual(WeaponUse.OneHandSub, LimbRules.WeaponUseOf(s, 2));
            Assert.IsTrue(LimbRules.CanUse(s, ActionKind.Ranged, 2));
            int oneHand = LimbRules.SkillMod(s, "MarkmenshipPoint", false);
            Assert.AreEqual(oneHand + LimbRules.OneHandSubMod, LimbRules.WeaponSkillMod(s, "MarkmenshipPoint", 2));
            Assert.AreEqual(oneHand, LimbRules.WeaponSkillMod(s, "MarkmenshipPoint", 1)); // 한손 무기는 감점 없음
        }

        [Test]
        public void SoundBody_Unchanged()
        {
            LimbSet s = new LimbSet();
            Assert.AreEqual(WeaponUse.Normal, LimbRules.WeaponUseOf(s, 2));
            Assert.AreEqual(0, LimbRules.WeaponSkillMod(s, "MarkmenshipPoint", 2));
            Assert.AreEqual(LimbRules.SkillMod(s, "martialArtsPoint", false), LimbRules.WeaponSkillMod(s, "martialArtsPoint", 0));
        }

        [Test]
        public void BodyStrike_IgnoresLostHandPenalty_KickUsesLegMod()
        {
            LimbSet kick = BothArmsLost();
            Assert.AreEqual(LimbRules.SkillMod(kick, "evasion", false), LimbRules.WeaponSkillMod(kick, "martialArtsPoint", 0)); // 다리 보정만(둘 다 멀쩡 = 0)
            LimbSet bite = Make((LimbPart.ArmR, LimbState.Lost), (LimbPart.ArmL, LimbState.Lost),
                (LimbPart.LegR, LimbState.Lost), (LimbPart.LegL, LimbState.Lost));
            Assert.AreEqual(0, LimbRules.WeaponSkillMod(bite, "martialArtsPoint", 0));
        }

        [Test]
        public void BodyStrike_DamageIsBareHand1D3()
        {
            Assert.AreEqual(BattleDamage.Martial, BattleDamage.Hit1D3);
        }

        [Test]
        public void EnemyLimbSet_FollowsSameRule()
        {
            LimbSet enemy = BothArmsLost();
            enemy.IsParty = false;
            Assert.AreEqual(WeaponUse.Blocked, LimbRules.WeaponUseOf(enemy, 2));
        }
    }
}
