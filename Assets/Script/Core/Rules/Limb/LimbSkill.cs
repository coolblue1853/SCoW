using System;

namespace SCoW.Core.Rules
{
    /// <summary>기능 보정(LimbLoss.md 2-2). 목표치에 더하는 정수. 하한 5·상한 90 클램프는 호출 쪽(합산 뒤).</summary>
    public static partial class LimbRules
    {
        [Flags]
        private enum SkillGroup
        {
            None = 0,
            Hand = 1,
            Str = 2,
            Leg = 4,
            Eye = 8,
            Tongue = 16,
        }

        /// <summary>
        /// 기능 이름(SetRollet 의 point 문자열, 대소문자 무시)별 보정. 모르는 이름은 0.
        /// 손: 손재주·맨손·근접·사격·던지기·응급처치(의술) / 완력: 두 팔 합 / 다리: 회피·수영·은신·도주 /
        /// 눈: 관찰·사격 / 혀: 화술. twoHanded 는 양손 행동(더 다친 쪽 기준).
        /// </summary>
        public static int SkillMod(LimbSet set, string skillId, bool twoHanded)
        {
            SkillGroup g = Classify(skillId);
            int mod = 0;
            if ((g & SkillGroup.Hand) != 0)
            {
                mod += HandSkillMod(set, twoHanded);
            }
            if ((g & SkillGroup.Str) != 0)
            {
                mod += ArmVal(set, LimbPart.ArmR) + ArmVal(set, LimbPart.ArmL);
            }
            if ((g & SkillGroup.Leg) != 0)
            {
                mod += LegSkillMod(set);
            }
            if ((g & SkillGroup.Eye) != 0)
            {
                int eyes = LimbDefs.EyeMod[(int)set.Get(LimbPart.EyeR)] + LimbDefs.EyeMod[(int)set.Get(LimbPart.EyeL)];
                mod += eyes < LimbDefs.EyeSumFloor ? LimbDefs.EyeSumFloor : eyes;
            }
            if ((g & SkillGroup.Tongue) != 0)
            {
                mod += LimbDefs.TongueMod[(int)set.Get(LimbPart.Tongue)];
            }
            return mod;
        }

        /// <summary>한 쪽 손이 Lost 이고 갈고리 의수가 있으며 그쪽 팔이 쓸 만한가(양손 무기 받침).</summary>
        public static bool HookSupports(LimbSet set, LimbPart hand, LimbPart arm)
        {
            return set.Get(hand) == LimbState.Lost && set.AidOf(hand) == LimbAid.Hook && set.Get(arm) < LimbState.Crippled;
        }

        private static SkillGroup Classify(string skillId)
        {
            if (string.IsNullOrEmpty(skillId))
            {
                return SkillGroup.None;
            }
            switch (skillId.ToLowerInvariant())
            {
                case "str":
                    return SkillGroup.Str;
                case "deftness":
                case "deftnesspoint":
                case "martialart":
                case "martialarts":
                case "martialartspoint":
                case "martial arts":
                case "sword":
                case "swordsmanship":
                case "swordpoint":
                case "medicine":
                case "medicinepoint":
                    return SkillGroup.Hand;
                case "markmenshippoint":
                case "marksmanship":
                case "gunshot":
                case "gunshotpoint":
                    return SkillGroup.Hand | SkillGroup.Eye;
                case "observation":
                case "observationpoint":
                    return SkillGroup.Eye;
                case "evasion":
                case "evasionpoint":
                case "dodge":
                case "swin":
                case "swim":
                case "swiming":
                case "swimingpoint":
                case "stealth":
                case "stealthpoint":
                case "runaway":
                    return SkillGroup.Leg;
                case "rhetoric":
                case "rhetoricpoint":
                    return SkillGroup.Tongue;
                default:
                    return SkillGroup.None;
            }
        }

        private static int HandVal(LimbSet set, LimbPart hand)
        {
            LimbState s = set.Get(hand);
            if (s == LimbState.Lost)
            {
                LimbAid aid = set.AidOf(hand);
                if (aid == LimbAid.Hook)
                {
                    return LimbDefs.HookHandLostMod;
                }
                if (aid == LimbAid.WoodHand)
                {
                    return LimbDefs.WoodHandLostMod;
                }
            }
            return LimbDefs.HandMod[(int)s];
        }

        private static int ArmVal(LimbSet set, LimbPart arm)
        {
            return LimbDefs.ArmMod[(int)set.Get(arm)];
        }

        private static int HandSkillMod(LimbSet set, bool twoHanded)
        {
            int r = HandVal(set, LimbPart.HandR) + ArmVal(set, LimbPart.ArmR);
            int l = HandVal(set, LimbPart.HandL) + ArmVal(set, LimbPart.ArmL);
            if (twoHanded)
            {
                int worse = r < l ? r : l;
                bool hook = HookSupports(set, LimbPart.HandR, LimbPart.ArmR) || HookSupports(set, LimbPart.HandL, LimbPart.ArmL);
                return hook ? worse + LimbDefs.HookTwoHandedSupportMod : worse;
            }
            int best = r > l ? r : l;
            bool bothCrippled = SideWorst(set, LimbPart.HandR, LimbPart.ArmR) >= LimbState.Crippled
                && SideWorst(set, LimbPart.HandL, LimbPart.ArmL) >= LimbState.Crippled;
            return bothCrippled ? best + LimbDefs.BothSidesCrippledExtra : best;
        }

        private static LimbState SideWorst(LimbSet set, LimbPart hand, LimbPart arm)
        {
            LimbState h = set.Get(hand);
            LimbState a = set.Get(arm);
            return h > a ? h : a;
        }

        private static int LegVal(LimbSet set, LimbPart leg)
        {
            LimbState s = set.Get(leg);
            if (s == LimbState.Lost && set.AidOf(leg) == LimbAid.Peg)
            {
                return LimbDefs.PegLegLostMod;
            }
            return LimbDefs.LegMod[(int)s];
        }

        private static int LegSkillMod(LimbSet set)
        {
            int sum = LegVal(set, LimbPart.LegR) + LegVal(set, LimbPart.LegL);
            if (sum < LimbDefs.LegSumFloor)
            {
                sum = LimbDefs.LegSumFloor;
            }
            if (set.HasCrutch || set.HasWheelchair)
            {
                sum /= 2;
            }
            return sum;
        }
    }
}
