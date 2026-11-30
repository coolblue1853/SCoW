using System.Text;

namespace SCoW.Core.Rules
{
    /// <summary>신체 손상 규칙(LimbLoss.md 1~2절). 순수 함수, UnityEngine 참조 없음.</summary>
    public static partial class LimbRules
    {
        /// <summary>중상 임계 = ceil(MaxHp / 2)(7판 Major Wound).</summary>
        public static int MajorThreshold(int maxHp)
        {
            return (maxHp + 1) / 2;
        }

        /// <summary>
        /// 피해 확정 뒤 부위를 굴릴지. 끔은 항상 false. 피해가 0 이하면 굴리지 않는다.
        /// 중상(피해 >= 임계) 또는 적 대성공 피격이면 true(대성공은 호출 쪽이 cap = Hurt 로 제한한다).
        /// </summary>
        public static bool ShouldRoll(LimbMode mode, int damage, int maxHp, bool enemyCritical)
        {
            if (mode == LimbMode.Off || damage <= 0)
            {
                return false;
            }
            return damage >= MajorThreshold(maxHp) || enemyCritical;
        }

        /// <summary>한 단계 위. 혀는 Hurt 다음이 곧바로 Lost.</summary>
        public static LimbState NextState(LimbPart part, LimbState cur)
        {
            if (cur == LimbState.Lost)
            {
                return LimbState.Lost;
            }
            if (part == LimbPart.Tongue)
            {
                return cur == LimbState.Sound ? LimbState.Hurt : LimbState.Lost;
            }
            return cur + 1;
        }

        /// <summary>이 부위가 한 단계 더 올라갈 수 있는가(재굴림 판정 기준). cap 은 올라갈 수 있는 최대 단계.</summary>
        public static bool CanRaise(LimbSet set, LimbPart part, LimbMode mode, LimbState cap = LimbState.Lost)
        {
            if (mode == LimbMode.Off)
            {
                return false;
            }
            LimbState cur = set.Get(part);
            if (cur == LimbState.Lost)
            {
                return false;
            }
            LimbState next = NextState(part, cur);
            if (next > cap)
            {
                return false;
            }
            if (next != LimbState.Lost)
            {
                return true;
            }
            if (mode == LimbMode.Mild || set.IsParty)
            {
                return false;
            }
            bool eye = part == LimbPart.EyeR || part == LimbPart.EyeL;
            return !eye || set.Get(LimbSet.OtherEye(part)) != LimbState.Lost;
        }

        /// <summary>
        /// 가중치 9개(합 100)로 부위를 고른다. 동료는 눈·혀 가중치를 0 으로 본다. 올릴 수 없는 부위가 나오면
        /// 최대 3회 다시 굴리고, 그래도 안 되면 false(굴림 취소, part 는 마지막으로 굴린 부위).
        /// 난수는 시도마다 한 번(Next(0, 유효 가중치 합)). rerolls = 다시 굴린 횟수.
        /// </summary>
        public static bool TryPickPart(LimbSet set, int[] weights9, LimbMode mode, IRng rng, out LimbPart part, out int rerolls, LimbState cap = LimbState.Lost)
        {
            return TryPickPartEx(set, weights9, mode, rng, false, out part, out rerolls, cap) == PickResult.Picked;
        }

        /// <summary>
        /// TryPickPart 의 확장판. mildStagger 가 켜져 있으면(순화 모드 전투 판정, 2-1) Lost 단계로 올라갈 Crippled 부위가 나온 순간
        /// 다시 굴리지 않고 Stagger 로 끝낸다(부위는 Crippled 유지, 호출 쪽이 1턴 행동 불가를 건다). 난수는 시도마다 한 번(TryPickPart 와 같다).
        /// </summary>
        public static PickResult TryPickPartEx(LimbSet set, int[] weights9, LimbMode mode, IRng rng, bool mildStagger, out LimbPart part, out int rerolls, LimbState cap = LimbState.Lost)
        {
            part = LimbPart.HandR;
            rerolls = 0;
            if (weights9 == null || weights9.Length != LimbDefs.PartCount)
            {
                return PickResult.Cancelled;
            }
            int total = EffectiveTotal(set, weights9);
            if (total <= 0)
            {
                return PickResult.Cancelled;
            }
            for (int attempt = 0; attempt <= LimbDefs.MaxRerolls; attempt++)
            {
                rerolls = attempt;
                part = Draw(set, weights9, rng.Next(0, total));
                if (CanRaise(set, part, mode, cap))
                {
                    return PickResult.Picked;
                }
                if (mildStagger && mode == LimbMode.Mild && cap == LimbState.Lost && set.Get(part) == LimbState.Crippled)
                {
                    return PickResult.Stagger;
                }
            }
            return PickResult.Cancelled;
        }

        /// <summary>재굴림 실패로 취소된 굴림의 결과 값(변화 없음).</summary>
        public static LimbHit CancelledHit(LimbSet set, LimbPart part, int rerolls)
        {
            LimbState cur = set.Get(part);
            return new LimbHit(part, cur, cur, false, false, true, rerolls);
        }

        /// <summary>
        /// 부위를 steps 단계 올린다(막히는 단계에서 멈춤). 하나도 못 올리면 Cancelled.
        /// Lost 가 되면 Bleeding(1회), 팔이 Lost 이면 같은 쪽 손이 따라가며 CascadedHand.
        /// cap 은 대성공 피격(Hurt)·함정 등에서 단계 상한을 줄이는 값.
        /// </summary>
        public static LimbHit Apply(LimbSet set, LimbPart part, int steps, LimbMode mode, int timeCount, LimbState cap = LimbState.Lost)
        {
            LimbState before = set.Get(part);
            LimbPart hand = part == LimbPart.ArmR ? LimbPart.HandR : LimbPart.HandL;
            bool armPart = part == LimbPart.ArmR || part == LimbPart.ArmL;
            LimbState handBefore = armPart ? set.Get(hand) : LimbState.Sound;
            int done = 0;
            for (int i = 0; i < steps; i++)
            {
                if (!CanRaise(set, part, mode, cap))
                {
                    break;
                }
                set.Set(part, NextState(part, set.Get(part)), timeCount);
                done++;
            }
            if (done == 0)
            {
                return CancelledHit(set, part, 0);
            }
            LimbState after = set.Get(part);
            bool cascaded = armPart && after == LimbState.Lost && handBefore != LimbState.Lost;
            return new LimbHit(part, before, after, after == LimbState.Lost, cascaded, false, 0);
        }

        /// <summary>SAN 충격(2-5): (성공 시 손실, 실패 시 손실). 새 부위만 판정하는 것은 호출 쪽(limb.seen). 연쇄 손은 별도 판정 없음.</summary>
        public static (int onSuccess, int onFail) ShockLoss(LimbHit hit)
        {
            if (hit.Cancelled || hit.After == hit.Before)
            {
                return (0, 0);
            }
            if (hit.After == LimbState.Lost)
            {
                return (LimbDefs.LostShockSuccess, LimbDefs.LostShockFail);
            }
            if (hit.After == LimbState.Crippled)
            {
                return (LimbDefs.CrippledShockSuccess, LimbDefs.CrippledShockFail);
            }
            return (0, 0);
        }

        /// <summary>시간 경과 때 1회: Hurt 4 타임 뒤 Sound, 방치된 Crippled 8 타임 뒤 영구 고착(동료는 고착 없음).</summary>
        public static void Tick(LimbSet set, int timeCount)
        {
            for (int i = 0; i < LimbDefs.PartCount; i++)
            {
                LimbPart p = (LimbPart)i;
                LimbState s = set.Get(p);
                int elapsed = timeCount - set.SinceTime(p);
                if (s == LimbState.Hurt && elapsed >= LimbDefs.HurtRecoverTime)
                {
                    set.Set(p, LimbState.Sound, timeCount);
                }
                else if (s == LimbState.Crippled && !set.IsParty && set.IsUntreated(p) && elapsed >= LimbDefs.PermTime)
                {
                    set.SetPerm(p, true);
                    set.SetUntreated(p, false);
                }
            }
        }

        /// <summary>
        /// 응급처치(의술 판정 결과 반영). 성공 시: Hurt 는 회복 시간 절반(since 를 2 앞당김, 부위당 1회),
        /// Crippled 는 Untreated 해제, Lost 는 지혈. 효과가 있었으면 true. hasGauze 는 판정 -20 보정용으로 호출 쪽이 쓰며 엔진 효과는 같다.
        /// </summary>
        public static bool FirstAid(LimbSet set, LimbPart p, bool success, bool hasGauze)
        {
            if (!success)
            {
                return false;
            }
            switch (set.Get(p))
            {
                case LimbState.Hurt:
                    if (set.IsAided(p))
                    {
                        return false;
                    }
                    set.SetSince(p, set.SinceTime(p) - LimbDefs.FirstAidHurtShift);
                    set.SetAided(p, true);
                    return true;
                case LimbState.Crippled:
                    if (!set.IsUntreated(p))
                    {
                        return false;
                    }
                    set.SetUntreated(p, false);
                    return true;
                case LimbState.Lost:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>병원 치료: Crippled(영구 고착 아님) -> Hurt, 1회 한 부위.</summary>
        public static bool HospitalTreat(LimbSet set, LimbPart p, int timeCount)
        {
            if (set.Get(p) != LimbState.Crippled || set.IsPerm(p))
            {
                return false;
            }
            set.Set(p, LimbState.Hurt, timeCount);
            return true;
        }

        /// <summary>목발 선택지: 다리 중 하나라도 Hurt 이상이고 아직 받지 않았다.</summary>
        public static bool HospitalGivesCrutch(LimbSet set)
        {
            return !set.HasCrutch && (set.Get(LimbPart.LegR) >= LimbState.Hurt || set.Get(LimbPart.LegL) >= LimbState.Hurt);
        }

        /// <summary>휠체어: 양다리 Lost 이고 아직 받지 않았다.</summary>
        public static bool HospitalGivesWheelchair(LimbSet set)
        {
            return !set.HasWheelchair && set.Get(LimbPart.LegR) == LimbState.Lost && set.Get(LimbPart.LegL) == LimbState.Lost;
        }

        /// <summary>디버그·로그용 한 줄 요약. 멀쩡하면 "Sound", 아니면 "HandR:Hurt LegL:Lost" 식.</summary>
        public static string LegacySummary(LimbSet set)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < LimbDefs.PartCount; i++)
            {
                LimbState s = set.Get((LimbPart)i);
                if (s == LimbState.Sound)
                {
                    continue;
                }
                if (sb.Length > 0)
                {
                    sb.Append(' ');
                }
                sb.Append((LimbPart)i).Append(':').Append(s);
            }
            return sb.Length == 0 ? "Sound" : sb.ToString();
        }

        private static int EffectiveWeight(LimbSet set, int[] weights, int i)
        {
            if (set.IsParty && i >= (int)LimbPart.EyeR)
            {
                return 0;
            }
            return weights[i] > 0 ? weights[i] : 0;
        }

        private static int EffectiveTotal(LimbSet set, int[] weights)
        {
            int total = 0;
            for (int i = 0; i < LimbDefs.PartCount; i++)
            {
                total += EffectiveWeight(set, weights, i);
            }
            return total;
        }

        private static LimbPart Draw(LimbSet set, int[] weights, int roll)
        {
            int acc = 0;
            for (int i = 0; i < LimbDefs.PartCount; i++)
            {
                acc += EffectiveWeight(set, weights, i);
                if (roll < acc)
                {
                    return (LimbPart)i;
                }
            }
            return LimbPart.HandR;
        }
    }
}
