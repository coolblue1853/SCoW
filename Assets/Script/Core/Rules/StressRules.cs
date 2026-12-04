namespace SCoW.Core.Rules
{
    /// <summary>SAN 비율 4구간(GameplayGap.md 3-5). 스트레스 게이지 대신 이미 있는 SAN 을 쓴다.</summary>
    public enum StressTier { Stable = 0, Uneasy = 1, Shaken = 2, Crisis = 3 }

    public enum PanicOutcome { None, Panic, Resolve }

    /// <summary>
    /// 전투 스트레스 규칙(GP-6, 순수 C#, 상태 없음). 구간: 75%~ 안정 / 50~74 불안 / 25~49 동요 / 0~24 위기.
    /// 불안 이하: 시선 대상 가중 +1. 동요 이하: 판정 대성공이 일반 성공이 된다. 동요: 차례 시작 d100 초과 SAN 이면 공황(발작 1턴),
    /// 성공해도 10% 로 결의(다음 행동 보너스 다이스 +1). 위기: d100 초과 SAN/2 면 공황, 결의 없음, 사격 불가(진정·방어는 가능).
    /// </summary>
    public static class StressRules
    {
        public const int ResolvePercent = 10;
        public const int PanicBoutTurns = 1;
        public const int BreatheSanGain = 5;
        public const int BreatheMaxUses = 2;
        public const int GazeWeightBonus = 1;

        public static StressTier TierOf(int san, int maxSan)
        {
            if (maxSan <= 0)
            {
                return StressTier.Stable;
            }
            int percent = san * 100 / maxSan;
            if (percent >= 75)
            {
                return StressTier.Stable;
            }
            if (percent >= 50)
            {
                return StressTier.Uneasy;
            }
            return percent >= 25 ? StressTier.Shaken : StressTier.Crisis;
        }

        /// <summary>공황 판정 목표치(d100 이 이보다 크면 공황). 판정이 없는 구간은 -1.</summary>
        public static int PanicTarget(StressTier tier, int san)
        {
            if (tier == StressTier.Shaken)
            {
                return san;
            }
            return tier == StressTier.Crisis ? san / 2 : -1;
        }

        /// <summary>
        /// 공황 판정. 안정·불안은 난수 없이 None. 동요·위기는 d100 하나(실패 = Panic), 동요에서 성공하면 결의 굴림 하나.
        /// 발작 종류·턴은 호출 측이 정한다(종류 1d4, 턴 PanicBoutTurns).
        /// </summary>
        public static PanicOutcome RollPanic(IRng rng, int san, StressTier tier)
        {
            int target = PanicTarget(tier, san);
            if (target < 0)
            {
                return PanicOutcome.None;
            }
            if (rng.Next(1, 101) > target)
            {
                return PanicOutcome.Panic;
            }
            if (tier == StressTier.Shaken && rng.Next(0, 100) < ResolvePercent)
            {
                return PanicOutcome.Resolve;
            }
            return PanicOutcome.None;
        }

        /// <summary>동요 이하에서는 대성공이 나오지 않는다(일반 성공으로 낮춤).</summary>
        public static SuccessLevel CapLevel(StressTier tier, SuccessLevel level)
        {
            return tier >= StressTier.Shaken && level == SuccessLevel.CriticalSuccess ? SuccessLevel.Success : level;
        }

        /// <summary>위기에서 손이 떨려 사격을 못 한다(진정·방어·돕기·후퇴는 가능). Q-GP-11 임시 가정.</summary>
        public static bool BlocksAction(StressTier tier, ActionKind kind)
        {
            return tier == StressTier.Crisis && kind == ActionKind.Ranged;
        }

        /// <summary>시선(이성 공격) 대상 가중치 가산. 불안 이하 구간이면 +1.</summary>
        public static int GazeWeightBonusOf(StressTier tier)
        {
            return tier >= StressTier.Uneasy ? GazeWeightBonus : 0;
        }

        public static string Label(StressTier tier)
        {
            switch (tier)
            {
                case StressTier.Uneasy: return "Uneasy";
                case StressTier.Shaken: return "Shaken";
                case StressTier.Crisis: return "Crisis";
                default: return "Stable";
            }
        }

        public static string Tip(StressTier tier)
        {
            switch (tier)
            {
                case StressTier.Uneasy: return "Gaze attacks find you easier.";
                case StressTier.Shaken: return "No critical successes. May panic each turn (10% resolve).";
                case StressTier.Crisis: return "Panics often. Cannot shoot. Breathe or be calmed.";
                default: return "Steady.";
            }
        }
    }
}
