using System;

namespace SCoW.Core.Rules
{
    /// <summary>적 부위(LIMB-1 L8, LimbLoss.md 3절). 플레이어 LimbPart 와 별개다. 적 그래픽 변형은 없다(효과는 수치뿐).</summary>
    public enum EnemyPart { Head, Arm, Leg }

    /// <summary>
    /// 조준(Aimed) 행동의 순수 규칙. 판정은 기능 목표치의 절반, 성공하면 부위 효과가 전투 끝까지 걸린다(중첩 없음).
    /// 효과 상태는 EnemyState(HeadHit·ArmHit·LegHit·SanBlock)가 들고, 새 전투로 Roll 하면 지워진다.
    /// 끔 모드에서는 메뉴에 나오지 않으므로(호출 측 게이트) 이 규칙의 어떤 값도 바뀌지 않는다: 효과가 없는 적은 항상 원래 값을 돌려준다.
    /// </summary>
    public static class EnemyPartRules
    {
        /// <summary>머리: 적 시선 공격(SanAttack)이 불발되는 횟수.</summary>
        public const int SanBlockTurns = 2;
        /// <summary>머리: 적 명중 기능 감소.</summary>
        public const int HeadAttackPenalty = 10;
        /// <summary>팔: 적 일반 공격 피해 배율의 분자(x0.7, 반올림은 정수식).</summary>
        public const int ArmDamagePercent = 70;
        /// <summary>다리: 적 게이지 속도 배율.</summary>
        public const float LegGaugeFactor = 0.8f;
        /// <summary>다리: 파비안 도주 목표치 보너스(보너스 다이스 대신 임시 가정, OpenQuestions).</summary>
        public const int LegRunBonus = 20;

        /// <summary>읽기 전용 참조용(순회만). 적 정의에 넣을 때는 NewAllParts 로 복사본을 쓴다.</summary>
        public static readonly EnemyPart[] AllParts = { EnemyPart.Head, EnemyPart.Arm, EnemyPart.Leg };

        /// <summary>조준 가능 부위 전체의 새 배열(EnemyDef.Parts 기본값: 인스턴스 간 공유·수정 방지).</summary>
        public static EnemyPart[] NewAllParts()
        {
            return new[] { EnemyPart.Head, EnemyPart.Arm, EnemyPart.Leg };
        }

        /// <summary>조준 판정의 목표치: 기능의 절반(내림).</summary>
        public static int AimTarget(int skill)
        {
            return skill / 2;
        }

        /// <summary>이 적에게 부위를 노릴 수 있는가(Parts 가 비면 보스·면역으로 보고 메뉴에서 숨긴다).</summary>
        public static bool CanAim(EnemyDef def)
        {
            return def != null && def.Parts != null && def.Parts.Length > 0;
        }

        public static bool Has(EnemyDef def, EnemyPart part)
        {
            if (def == null || def.Parts == null)
            {
                return false;
            }
            for (int i = 0; i < def.Parts.Length; i++)
            {
                if (def.Parts[i] == part)
                {
                    return true;
                }
            }
            return false;
        }

        public static bool IsHit(EnemyState s, EnemyPart part)
        {
            switch (part)
            {
                case EnemyPart.Head: return s.HeadHit;
                case EnemyPart.Arm: return s.ArmHit;
                default: return s.LegHit;
            }
        }

        /// <summary>부위 효과를 건다. 이미 걸려 있으면 false(중첩 없음). 머리는 시선 공격 불발 횟수도 채운다.</summary>
        public static bool Apply(EnemyState s, EnemyPart part)
        {
            if (s == null || !Has(s.Def, part) || IsHit(s, part))
            {
                return false;
            }
            switch (part)
            {
                case EnemyPart.Head:
                    s.HeadHit = true;
                    s.SanBlock = SanBlockTurns;
                    break;
                case EnemyPart.Arm:
                    s.ArmHit = true;
                    break;
                default:
                    s.LegHit = true;
                    break;
            }
            return true;
        }

        /// <summary>적 명중 기능(머리 효과 -10, 0 미만 없음). 효과가 없으면 base 그대로.</summary>
        public static int AttackSkill(EnemyState s, int baseSkill)
        {
            return s != null && s.HeadHit ? Math.Max(0, baseSkill - HeadAttackPenalty) : baseSkill;
        }

        /// <summary>적 일반 공격 피해(팔 효과 x0.7 반올림, 맞으면 최소 1). 효과가 없으면 damage 그대로.</summary>
        public static int AdjustDamage(EnemyState s, int damage)
        {
            if (s == null || !s.ArmHit || damage <= 0)
            {
                return damage;
            }
            return Math.Max(1, (damage * ArmDamagePercent + 50) / 100);
        }

        /// <summary>적 게이지 속도 배율(다리 효과 0.8). 효과가 없으면 정확히 1f.</summary>
        public static float GaugeFactor(EnemyState s)
        {
            return s != null && s.LegHit ? LegGaugeFactor : 1f;
        }

        /// <summary>도주 목표치 보너스(살아 있는 적 중 하나라도 다리 효과면 +20, 한 번만).</summary>
        public static int RunBonus(EnemyState s)
        {
            return s != null && !s.IsDead && s.LegHit ? LegRunBonus : 0;
        }

        /// <summary>머리 효과로 이 시선 공격이 불발되는가. true 면 횟수를 하나 쓴다(주사위 없음).</summary>
        public static bool ConsumeSanBlock(EnemyState s)
        {
            if (s == null || s.SanBlock <= 0)
            {
                return false;
            }
            s.SanBlock--;
            return true;
        }
    }
}
