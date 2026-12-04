namespace SCoW.Core.Rules
{
    /// <summary>
    /// 룰렛 정보 패널용 확률 표(GP-1 G1). 보통(기능치 이하)·어려움(기능치/2 이하)·극단(기능치/5 이하) 성공 %와 보너스/페널티 눈 개수.
    /// 난수 없이 주사위 눈 전부를 세므로 SkillCheck.SuccessChance 와 어긋나지 않는다. 엔진에 의존하지 않는다.
    /// </summary>
    public readonly struct RollOdds
    {
        public const int HardDivisor = 2;
        public const int ExtremeDivisor = 5;

        public readonly int Target;
        public readonly int HardTarget;
        public readonly int ExtremeTarget;
        public readonly int RegularPercent;
        public readonly int HardPercent;
        public readonly int ExtremePercent;
        public readonly int BonusDice;
        public readonly int PenaltyDice;

        public RollOdds(int target, int regular, int hard, int extreme, int bonus, int penalty)
        {
            Target = target;
            HardTarget = target / HardDivisor;
            ExtremeTarget = target / ExtremeDivisor;
            RegularPercent = regular;
            HardPercent = hard;
            ExtremePercent = extreme;
            BonusDice = bonus;
            PenaltyDice = penalty;
        }

        /// <param name="assistBonusDice">동료 도움 보너스 다이스(0~2)</param>
        public static RollOdds Compute(Condition condition, int target, bool perfectionism = false, int assistBonusDice = 0)
        {
            int clamped = SkillCheck.ClampTarget(target);
            int assist = assistBonusDice < 0 ? 0 : (assistBonusDice > SkillCheck.MaxAssistDice ? SkillCheck.MaxAssistDice : assistBonusDice);
            int combos = assist >= 2 ? 100 : (assist == 1 ? 10 : 1);
            int hardLimit = clamped / HardDivisor;
            int extremeLimit = clamped / ExtremeDivisor;
            int[] extra = new int[2];
            long regular = 0;
            long hard = 0;
            long extreme = 0;
            for (int u = 0; u < 10; u++)
            {
                for (int t = 0; t < 10; t++)
                {
                    for (int xu = 0; xu < 10; xu++)
                    {
                        for (int xt = 0; xt < 10; xt++)
                        {
                            DiceFaces f = new DiceFaces(u, t * 10, xu, xt * 10, xu, xt * 10);
                            for (int c = 0; c < combos; c++)
                            {
                                extra[0] = (c % 10) * 10;
                                extra[1] = (c / 10) * 10;
                                int v = SkillCheck.ResolveValueWithBonus(condition, f, assist, extra);
                                SuccessLevel level = SkillCheck.Evaluate(v, clamped, perfectionism);
                                if (level != SuccessLevel.Success && level != SuccessLevel.CriticalSuccess)
                                {
                                    continue;
                                }
                                regular++;
                                if (v <= hardLimit)
                                {
                                    hard++;
                                }
                                if (v <= extremeLimit)
                                {
                                    extreme++;
                                }
                            }
                        }
                    }
                }
            }
            double total = 10000.0 * combos;
            int bonus = assist + (condition == Condition.Good || condition == Condition.Best ? 1 : 0);
            int penalty = condition == Condition.Bad || condition == Condition.Worst ? 1 : 0;
            if (bonus > SkillCheck.MaxAssistDice)
            {
                bonus = SkillCheck.MaxAssistDice;
            }
            return new RollOdds(clamped, SkillCheck.PercentOf(regular / total), SkillCheck.PercentOf(hard / total), SkillCheck.PercentOf(extreme / total), bonus, penalty);
        }
    }
}
