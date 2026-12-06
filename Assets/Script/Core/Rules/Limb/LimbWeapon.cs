namespace SCoW.Core.Rules
{
    /// <summary>무기를 쥐는 방식. Normal 정상, OneHandSub 두손 무기를 한손으로 대신 씀(명중 보정 감점), Blocked 쥘 손이 없음.</summary>
    public enum WeaponUse { Normal, OneHandSub, Blocked }

    /// <summary>양팔(양손)을 못 쓸 때 대신 쓰는 맨몸 공격. 피해는 맨손과 같은 1D3(BattleDamage.Hit1D3).</summary>
    public enum BodyStrike { Kick, Headbutt, Bite }

    /// <summary>
    /// 사용자 지시 12-05 "양팔이 없으면 무기 사용 불가, 피어 앤 헝거처럼"(LimbLoss.md 2-3a).
    /// 플레이어·동료·적 공용 순수 규칙. 모드 끔 처리는 호출 어댑터(LimbRuntime) 몫.
    /// </summary>
    public static partial class LimbRules
    {
        /// <summary>두손 무기를 한손으로 쓸 때 목표치 감점. 임시 가정: 페널티 다이스 1개 상당(OpenQuestions Q-LIMB-20).</summary>
        public const int OneHandSubMod = -15;

        /// <summary>무기 손 수(1·2)에 대한 사용 방식. weaponHands 가 0 이하면 무기가 아니므로 Normal.</summary>
        public static WeaponUse WeaponUseOf(LimbSet set, int weaponHands)
        {
            if (weaponHands <= 0)
            {
                return WeaponUse.Normal;
            }
            if (set.UsableHands == 0)
            {
                return WeaponUse.Blocked;
            }
            if (weaponHands == 1 || TwoHandedOk(set))
            {
                return WeaponUse.Normal;
            }
            return WeaponUse.OneHandSub;
        }

        /// <summary>쓸 수 있는 손이 하나도 없어 맨몸 공격만 가능한가.</summary>
        public static bool NeedsBodyStrike(LimbSet set)
        {
            return set.UsableHands == 0;
        }

        /// <summary>맨몸 공격 종류. 다리가 하나라도 남으면 발차기, 둘 다 없으면 물어뜯기(혀도 없으면 박치기).</summary>
        public static BodyStrike BodyStrikeOf(LimbSet set)
        {
            bool legR = set.Get(LimbPart.LegR) != LimbState.Lost;
            bool legL = set.Get(LimbPart.LegL) != LimbState.Lost;
            if (legR || legL)
            {
                return BodyStrike.Kick;
            }
            return set.Get(LimbPart.Tongue) != LimbState.Lost ? BodyStrike.Bite : BodyStrike.Headbutt;
        }

        /// <summary>
        /// 무기 공격 목표치 보정. 맨몸 공격(손 0개, 무기 없음, 손 기능)은 손 보정 대신 발차기면 다리 보정, 그 외 0.
        /// 두손 무기를 한손으로 쓰면 한 손 기준 보정에 OneHandSubMod 를 더한다. 그 밖엔 SkillMod 그대로.
        /// </summary>
        public static int WeaponSkillMod(LimbSet set, string skillId, int weaponHands)
        {
            if (weaponHands <= 0 && NeedsBodyStrike(set) && (Classify(skillId) & SkillGroup.Hand) != 0)
            {
                return BodyStrikeOf(set) == BodyStrike.Kick ? LegSkillMod(set) : 0;
            }
            if (weaponHands == 2 && WeaponUseOf(set, weaponHands) == WeaponUse.OneHandSub)
            {
                return SkillMod(set, skillId, false) + OneHandSubMod;
            }
            return SkillMod(set, skillId, weaponHands == 2);
        }

        private static bool TwoHandedOk(LimbSet set)
        {
            LegMode mode = Move(set).Mode;
            if (mode == LegMode.A || mode == LegMode.W)
            {
                return false;
            }
            if (set.UsableHands == 2)
            {
                return true;
            }
            return HookSupports(set, LimbPart.HandR, LimbPart.ArmR) || HookSupports(set, LimbPart.HandL, LimbPart.ArmL);
        }
    }
}
