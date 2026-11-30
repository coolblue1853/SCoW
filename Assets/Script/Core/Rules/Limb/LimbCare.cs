using System.Collections.Generic;

namespace SCoW.Core.Rules
{
    /// <summary>병원 한 번 진료의 결과(LimbLoss.md 2-6). Any 가 false 면 아무 일도 없었다(시간·비용을 쓰지 않는다).</summary>
    public readonly struct ClinicVisit
    {
        public readonly bool Treated;
        public readonly LimbPart TreatedPart;
        public readonly bool GotCrutch;
        public readonly bool GotWheelchair;

        public ClinicVisit(bool treated, LimbPart part, bool crutch, bool wheelchair)
        {
            Treated = treated;
            TreatedPart = part;
            GotCrutch = crutch;
            GotWheelchair = wheelchair;
        }

        public bool Any
        {
            get { return Treated || GotCrutch || GotWheelchair; }
        }
    }

    /// <summary>응급처치·병원 진료 규칙(LIMB-1 L5, 순수 함수). 시간·돈·붕대 같은 게임 상태 변경은 LimbRuntime 이 한다.</summary>
    public static class LimbCare
    {
        /// <summary>붕대 없이 응급처치하면 목표치에 더하는 값(2-6).</summary>
        public const int NoGauzeMod = -20;

        /// <summary>진료 1회가 쓰는 시간(타임카운트).</summary>
        public const int ClinicTimeCost = 1;

        /// <summary>진료(부위 치료) 비용, 재산(weal) 단위. 목발·휠체어 수령은 무료. 임시 값(Q-LIMB-24).</summary>
        public const int ClinicFee = 4;

        /// <summary>병원이 열린 시간대(낮).</summary>
        public const int ClinicPhase = 2;

        /// <summary>응급처치 판정 목표치. 붕대가 없으면 -20.</summary>
        public static int FirstAidTarget(int medicine, bool hasGauze)
        {
            return hasGauze ? medicine : medicine + NoGauzeMod;
        }

        /// <summary>이 부위에 응급처치가 효과가 있는가: 아직 줄이지 않은 Hurt, 또는 방치 중인(영구 아닌) Crippled. Lost 지혈은 전투 종료에 자동이라 대상이 아니다.</summary>
        public static bool CanFirstAid(LimbSet set, LimbPart p)
        {
            switch (set.Get(p))
            {
                case LimbState.Hurt:
                    return !set.IsAided(p);
                case LimbState.Crippled:
                    return set.IsUntreated(p) && !set.IsPerm(p);
                default:
                    return false;
            }
        }

        /// <summary>병원이 고칠 수 있는 부위: 영구 고착이 아닌 Crippled.</summary>
        public static List<LimbPart> Treatable(LimbSet set)
        {
            List<LimbPart> list = new List<LimbPart>();
            for (int i = 0; i < LimbDefs.PartCount; i++)
            {
                LimbPart p = (LimbPart)i;
                if (set.Get(p) == LimbState.Crippled && !set.IsPerm(p))
                {
                    list.Add(p);
                }
            }
            return list;
        }

        /// <summary>양다리 Lost 이고 아직 휠체어가 없다.</summary>
        public static bool OffersWheelchair(LimbSet set)
        {
            return LimbRules.HospitalGivesWheelchair(set);
        }

        /// <summary>다리 중 하나라도 Hurt 이상이고 목발이 없다. 양다리 Lost 는 휠체어를 주므로 목발은 안 준다(2-6-2).</summary>
        public static bool OffersCrutch(LimbSet set)
        {
            return !LimbRules.HospitalGivesWheelchair(set) && LimbRules.HospitalGivesCrutch(set);
        }

        /// <summary>병원에서 받을 것이 있다(치료 가능 부위, 목발, 휠체어 중 하나).</summary>
        public static bool ClinicHasOffer(LimbSet set)
        {
            return Treatable(set).Count > 0 || OffersCrutch(set) || OffersWheelchair(set);
        }

        /// <summary>
        /// 병원 진료 1회: treat 가 있으면 그 부위를 Crippled -> Hurt(한 부위만), 이어서 목발(다리 중 하나라도 Hurt 이상) 또는
        /// 양다리 Lost 면 휠체어를 준다. 치료 뒤 다리 상태로 판단하므로 같은 진료에서 다리를 고치고 목발을 받을 수 있다.
        /// 아무것도 일어나지 않으면 Any=false(호출 쪽이 시간·비용을 받지 않는다).
        /// </summary>
        public static ClinicVisit Visit(LimbSet set, LimbPart? treat, int timeCount)
        {
            bool treated = false;
            LimbPart part = LimbPart.HandR;
            if (treat.HasValue && LimbRules.HospitalTreat(set, treat.Value, timeCount))
            {
                treated = true;
                part = treat.Value;
            }
            bool wheelchair = false;
            bool crutch = false;
            if (OffersWheelchair(set))
            {
                set.HasWheelchair = true;
                wheelchair = true;
            }
            else if (OffersCrutch(set))
            {
                set.HasCrutch = true;
                crutch = true;
            }
            return new ClinicVisit(treated, part, crutch, wheelchair);
        }

        /// <summary>
        /// 충격 판정 기록(limb.seen) 해제 규칙(Q-LIMB-24): 부위가 Sound 로 돌아오면(자연 회복) 그 부위의 기록을 지워
        /// 다음에 다시 Crippled·Lost 가 될 때 충격 판정을 새로 한다. 병원 Crippled -> Hurt 는 아직 부상이라 지우지 않는다. 지운 부위 수를 돌려준다.
        /// </summary>
        public static int ClearSeenOnRecovery(LimbSet before, LimbSet after, bool[] seen)
        {
            int cleared = 0;
            for (int i = 0; i < LimbDefs.PartCount && i < seen.Length; i++)
            {
                LimbPart p = (LimbPart)i;
                if (seen[i] && after.Get(p) == LimbState.Sound && before.Get(p) != LimbState.Sound)
                {
                    seen[i] = false;
                    cleared++;
                }
            }
            return cleared;
        }
    }
}
