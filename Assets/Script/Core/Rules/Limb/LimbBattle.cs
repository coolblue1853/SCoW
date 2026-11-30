using System.Collections.Generic;

namespace SCoW.Core.Rules
{
    /// <summary>적 공격의 종류별 부위 가중치 덮어쓰기(LimbLoss.md 1-2). Normal 은 EnemyDef.LimbWeights.</summary>
    public enum LimbAttackKind { Normal, Claw, Thrown }

    /// <summary>부위 선택 결과. Stagger 는 순화 모드에서 Crippled 부위가 또 중상을 입은 경우(단계 유지, 1턴 행동 불가).</summary>
    public enum PickResult { Picked, Cancelled, Stagger }

    /// <summary>LimbBattle.Resolve 의 결과. Kind 가 Hit 일 때만 Hit 이 유효하다. ShockOnSuccess/ShockOnFail 이 둘 다 0 이면 SAN 판정 없음.</summary>
    public readonly struct LimbOutcome
    {
        public enum Result { None, Hit, Stagger }

        public readonly Result Kind;
        public readonly LimbHit Hit;
        public readonly int ShockOnSuccess;
        public readonly int ShockOnFail;

        public LimbOutcome(Result kind, LimbHit hit, int shockOnSuccess, int shockOnFail)
        {
            Kind = kind;
            Hit = hit;
            ShockOnSuccess = shockOnSuccess;
            ShockOnFail = shockOnFail;
        }

        public bool NeedsShock => Kind == Result.Hit && (ShockOnSuccess > 0 || ShockOnFail > 0);
    }

    /// <summary>
    /// 한 번의 전투 동안 파비안의 부위 손상 상태(LimbLoss.md 1-2, 2-1, 2-5). 솔로(BattleManager)·파티(BattleField) 전투가 함께 쓴다.
    /// 모드가 끔이면 만들지 않는 것이 원칙이고(어댑터가 null), 만들어도 Active 가 false 라 난수를 쓰지 않는다.
    /// Bleeding·StaggerPending 은 전투 안에서만 산다(저장하지 않는다, 전투 종료로 자동 지혈).
    /// </summary>
    public sealed class LimbBattle
    {
        /// <summary>Lost 직후 출혈: 자기 차례 시작마다 HP -5(2-1).</summary>
        public const int BleedDamage = 5;

        public readonly LimbMode Mode;
        public readonly LimbSet Set;
        public readonly int TimeCount;
        /// <summary>limb.seen.* 와 같은 뜻(충격 판정을 이미 한 부위, 인덱스 = LimbPart). 어댑터가 읽고 쓴다.</summary>
        public readonly bool[] Seen = new bool[LimbDefs.PartCount];

        public bool Bleeding;
        public bool StaggerPending;

        /// <summary>동료(손·팔·다리만, 절단 없음) 부위 상태. 키 = 동료 id. 전투 종료 때 어댑터가 저장한다.</summary>
        public readonly Dictionary<string, LimbSet> Companions = new Dictionary<string, LimbSet>();

        public LimbBattle(LimbMode mode, LimbSet set, int timeCount)
        {
            Mode = mode;
            Set = set;
            TimeCount = timeCount;
        }

        public bool Active => Mode != LimbMode.Off && Set != null;

        /// <summary>
        /// 적 피해 한 건에 대한 부위 굴림. 끔·피해 0·중상 아님(대성공도 아님)이면 난수를 쓰지 않고 None.
        /// 중상이면 +1 단계(상한 Lost), 대성공 피격만이면 Hurt 상한. 재굴림이 모두 막히면 None(HP 피해만).
        /// 충격은 새 부위(Seen 아님)에서만 요구하고, 요구하는 순간 Seen 을 켠다.
        /// </summary>
        public LimbOutcome Resolve(int damage, int maxHp, bool enemyCritical, int[] weights, IRng rng)
        {
            if (!Active || !LimbRules.ShouldRoll(Mode, damage, maxHp, enemyCritical))
            {
                return default;
            }
            bool major = damage >= LimbRules.MajorThreshold(maxHp);
            LimbState cap = major ? LimbState.Lost : LimbState.Hurt;
            PickResult pick = LimbRules.TryPickPartEx(Set, weights, Mode, rng, cap == LimbState.Lost, out LimbPart part, out _, cap);
            if (pick == PickResult.Stagger)
            {
                StaggerPending = true;
                return new LimbOutcome(LimbOutcome.Result.Stagger, default, 0, 0);
            }
            if (pick != PickResult.Picked)
            {
                return default;
            }
            LimbHit hit = LimbRules.Apply(Set, part, 1, Mode, TimeCount, cap);
            if (hit.Cancelled)
            {
                return default;
            }
            if (hit.Bleeding)
            {
                Bleeding = true;
            }
            (int onSuccess, int onFail) = LimbRules.ShockLoss(hit);
            if ((onSuccess == 0 && onFail == 0) || Seen[(int)part])
            {
                return new LimbOutcome(LimbOutcome.Result.Hit, hit, 0, 0);
            }
            Seen[(int)part] = true;
            return new LimbOutcome(LimbOutcome.Result.Hit, hit, onSuccess, onFail);
        }

        /// <summary>
        /// 동료 피격 부위 굴림(LimbLoss.md 2-7). 파비안과 달리 눈·혀 가중치 0, Lost 불가(Crippled 상한), SAN 충격·출혈·순화 행동 불가 없음.
        /// 끔·동료 아님·피해 0·중상 아님(대성공도 아님)이면 난수를 쓰지 않고 None. 재굴림이 모두 막히면 None.
        /// </summary>
        public LimbOutcome ResolveCompanion(string id, int damage, int maxHp, bool enemyCritical, int[] weights, IRng rng)
        {
            LimbSet set;
            if (Mode == LimbMode.Off || !Companions.TryGetValue(id, out set) || !LimbRules.ShouldRoll(Mode, damage, maxHp, enemyCritical))
            {
                return default;
            }
            bool major = damage >= LimbRules.MajorThreshold(maxHp);
            LimbState cap = major ? LimbState.Crippled : LimbState.Hurt;
            if (!LimbRules.TryPickPart(set, weights, Mode, rng, out LimbPart part, out _, cap))
            {
                return default;
            }
            LimbHit hit = LimbRules.Apply(set, part, 1, Mode, TimeCount, cap);
            return hit.Cancelled ? default : new LimbOutcome(LimbOutcome.Result.Hit, hit, 0, 0);
        }

        /// <summary>팔·다리가 Crippled 인 동료인가(전투 후 Recovering 조건, LimbLoss.md 2-7).</summary>
        public bool CompanionNeedsRecovery(string id)
        {
            LimbSet set;
            if (!Companions.TryGetValue(id, out set))
            {
                return false;
            }
            return set.Get(LimbPart.ArmR) >= LimbState.Crippled || set.Get(LimbPart.ArmL) >= LimbState.Crippled
                || set.Get(LimbPart.LegR) >= LimbState.Crippled || set.Get(LimbPart.LegL) >= LimbState.Crippled;
        }

        /// <summary>순화 모드 1턴 행동 불가를 소비한다(자기 차례 시작). 걸려 있었으면 true.</summary>
        public bool ConsumeStagger()
        {
            bool was = StaggerPending;
            StaggerPending = false;
            return was;
        }

        /// <summary>전투 종료: 자동 지혈, 남은 행동 불가 해제.</summary>
        public void EndBattle()
        {
            Bleeding = false;
            StaggerPending = false;
        }
    }
}
