namespace SCoW.Core.Rules
{
    /// <summary>
    /// 함정·이벤트·광기 자해(LimbLoss.md 1-2 원인 표, L7). 순수 함수. 끔이면 난수를 쓰지 않고 아무것도 바꾸지 않는다.
    /// </summary>
    public static partial class LimbRules
    {
        /// <summary>광기 단계 3 발현 때 자해가 일어날 확률(%). 임시 값(Q-LIMB-25).</summary>
        public const int SelfHarmChancePercent = 20;

        /// <summary>광기 자해로 깎는 HP(암시 톤의 작은 피해).</summary>
        public const int SelfHarmHp = 5;

        private static readonly LimbPart[] SelfHarmParts =
        {
            LimbPart.ArmR, LimbPart.ArmL, LimbPart.LegR, LimbPart.LegL,
        };

        /// <summary>
        /// 함정: 회피에 실패하면 지정 부위를 Steps 단계 올린다(막히는 단계에서 멈춤, set.IsParty 면 Crippled 상한).
        /// 회피했거나 끔이면 바꾸지 않는다(Cancelled 한 건을 돌려준다). 난수 없음(회피 판정은 호출 쪽 몫).
        /// </summary>
        public static LimbHit ApplyTrap(LimbSet set, LimbTrap trap, bool avoided, LimbMode mode, int timeCount)
        {
            if (avoided || mode == LimbMode.Off || trap.Steps <= 0)
            {
                return CancelledHit(set, trap.Part, 0);
            }
            return Apply(set, trap.Part, trap.Steps, mode, timeCount);
        }

        /// <summary>이벤트 효과 limb.step: 지정 부위를 steps 단계 올린다. 끔이면 바꾸지 않는다.</summary>
        public static LimbHit ApplyStep(LimbSet set, LimbPart part, int steps, LimbMode mode, int timeCount)
        {
            if (mode == LimbMode.Off || steps <= 0)
            {
                return CancelledHit(set, part, 0);
            }
            return Apply(set, part, steps, mode, timeCount);
        }

        /// <summary>
        /// 광기 자해로 Hurt 가 될 수 있는 부위(팔·다리 4곳 중 아직 Sound 인 곳) 하나를 균등하게 고른다. 난수 한 번.
        /// 없으면 false(난수도 쓰지 않는다). 끔이면 false.
        /// </summary>
        public static bool TryPickSelfHarmPart(LimbSet set, LimbMode mode, IRng rng, out LimbPart part)
        {
            part = LimbPart.ArmR;
            if (mode == LimbMode.Off)
            {
                return false;
            }
            int count = 0;
            for (int i = 0; i < SelfHarmParts.Length; i++)
            {
                if (CanRaise(set, SelfHarmParts[i], mode, LimbState.Hurt))
                {
                    count++;
                }
            }
            if (count == 0)
            {
                return false;
            }
            int pick = rng.Next(0, count);
            for (int i = 0; i < SelfHarmParts.Length; i++)
            {
                if (CanRaise(set, SelfHarmParts[i], mode, LimbState.Hurt))
                {
                    if (pick == 0)
                    {
                        part = SelfHarmParts[i];
                        return true;
                    }
                    pick--;
                }
            }
            return false;
        }

        /// <summary>
        /// 광기 자해 한 번(확률 굴림 포함): 끔이면 난수 없이 Cancelled. 확률에 안 걸리거나 고를 부위가 없으면 Cancelled.
        /// 걸리면 팔·다리 하나를 Hurt 로(절단·불구 없음). HP -5 는 호출 쪽이 깎는다(hit.Cancelled 가 아닐 때만 부위, HP 는 selfHarm 이 true 일 때).
        /// </summary>
        public static LimbHit SelfHarm(LimbSet set, LimbMode mode, int timeCount, IRng rng, out bool triggered)
        {
            triggered = false;
            if (mode == LimbMode.Off)
            {
                return CancelledHit(set, LimbPart.ArmR, 0);
            }
            if (rng.Next(1, 101) > SelfHarmChancePercent)
            {
                return CancelledHit(set, LimbPart.ArmR, 0);
            }
            triggered = true;
            if (!TryPickSelfHarmPart(set, mode, rng, out LimbPart part))
            {
                return CancelledHit(set, LimbPart.ArmR, 0);
            }
            return Apply(set, part, 1, mode, timeCount, LimbState.Hurt);
        }
    }
}
