using SCoW.Core.Rules;

namespace SCoW.Core.Ui
{
    /// <summary>표시 전용 성공 단계(DiceUX.md 2-5). 규칙 enum(SuccessLevel)은 건드리지 않는다.</summary>
    public enum RollTier { Fumble, Failure, Regular, Hard, Extreme, Critical }

    public static class RollTierRules
    {
        /// <summary>대성공·대실패·실패는 규칙 단계가 우선이고, 일반 성공만 목표의 1/2(어려움)·1/5(극단)로 가른다. 나눗셈은 RollOdds 와 같은 정수 나눗셈.</summary>
        public static RollTier TierOf(int value, int target, SuccessLevel level)
        {
            switch (level)
            {
                case SuccessLevel.Fumble: return RollTier.Fumble;
                case SuccessLevel.Failure: return RollTier.Failure;
                case SuccessLevel.CriticalSuccess: return RollTier.Critical;
            }
            if (value <= target / RollOdds.ExtremeDivisor)
            {
                return RollTier.Extreme;
            }
            return value <= target / RollOdds.HardDivisor ? RollTier.Hard : RollTier.Regular;
        }
    }

    /// <summary>머리 위 d100 이 보여 줄 한 번의 굴림. Tens 는 십의 자리 주사위 전부(0~90), ChosenTensIndex 가 채택된 것.</summary>
    public readonly struct DiceShow
    {
        public readonly int[] Tens;
        public readonly int Unit;
        public readonly int ChosenTensIndex;
        public readonly int Value;
        public readonly int Target;
        public readonly SuccessLevel Level;
        public readonly RollTier Tier;
        /// <summary>Value - Target. 양수면 목표를 넘긴 만큼(실패 거리), 0 이하는 여유.</summary>
        public readonly int Distance;
        /// <summary>낮은 쪽을 채택하는 십의 자리 추가 주사위 수(보너스).</summary>
        public readonly int Bonus;
        /// <summary>높은 쪽을 채택하는 추가 주사위 수(페널티).</summary>
        public readonly int Penalty;

        public DiceShow(int[] tens, int unit, int chosen, int value, int target, SuccessLevel level, int bonus, int penalty)
        {
            Tens = tens;
            Unit = unit;
            ChosenTensIndex = chosen;
            Value = value;
            Target = target;
            Level = level;
            Tier = RollTierRules.TierOf(value, target, level);
            Distance = value - target;
            Bonus = bonus;
            Penalty = penalty;
        }

        public bool IsSuccess => Level == SuccessLevel.Success || Level == SuccessLevel.CriticalSuccess;

        /// <summary>같은 눈에 다른 규칙 단계를 입힌다(밀어붙인 재굴림 실패의 대실패 격상 등). 값·눈은 그대로.</summary>
        public DiceShow WithLevel(SuccessLevel level)
        {
            return new DiceShow(Tens, Unit, ChosenTensIndex, Value, Target, level, Bonus, Penalty);
        }
    }

    public static class DiceShowBuilder
    {
        /// <summary>
        /// 눈 6개와 도움 다이스로 표시용 DiceShow 를 만든다. 값·채택 규칙은 SkillCheck.ResolveValueWithBonus 와 같다(난수는 쓰지 않는다).
        /// </summary>
        public static DiceShow From(DiceFaces f, Condition c, int target, int assist, int[] assistTens, bool perfectionism = false)
        {
            int value = SkillCheck.ResolveValueWithBonus(c, f, assist, assistTens);
            SuccessLevel level = SkillCheck.Evaluate(value, target, perfectionism);
            int a = assist > SkillCheck.MaxAssistDice ? SkillCheck.MaxAssistDice : assist;
            if (a <= 0)
            {
                return Plain(f, c, value, target, level);
            }
            return Assisted(f, c, a, assistTens, value, target, level);
        }

        /// <summary>눈 없이 값만 알 때(행운 소모 뒤 새 값). 십의 자리 하나+일의 자리로 나눠 보인다(100 은 00+0).</summary>
        public static DiceShow FromValue(int value, int target, SuccessLevel level)
        {
            int v = value >= 100 ? 0 : value;
            return new DiceShow(new[] { v / 10 * 10 }, v % 10, 0, value, target, level, 0, 0);
        }

        private static int UnitsOf(Condition c, DiceFaces f)
        {
            if (c == Condition.Good && f.Units > f.GoodUnits)
            {
                return f.GoodUnits;
            }
            if (c == Condition.Bad && f.Units <= f.BadUnits)
            {
                return f.BadUnits;
            }
            return f.Units;
        }

        private static DiceShow Plain(DiceFaces f, Condition c, int value, int target, SuccessLevel level)
        {
            int unit = UnitsOf(c, f);
            if (c == Condition.Best)
            {
                return new DiceShow(new[] { f.Tens, f.GoodTens }, unit, f.Tens > f.GoodTens ? 1 : 0, value, target, level, 1, 0);
            }
            if (c == Condition.Worst)
            {
                return new DiceShow(new[] { f.Tens, f.BadTens }, unit, f.Tens <= f.BadTens ? 1 : 0, value, target, level, 0, 1);
            }
            return new DiceShow(new[] { f.Tens }, unit, 0, value, target, level, 0, 0);
        }

        private static DiceShow Assisted(DiceFaces f, Condition c, int assist, int[] extra, int value, int target, SuccessLevel level)
        {
            int pool = assist + (c == Condition.Best ? 1 : 0);
            int net = pool - (c == Condition.Worst ? 1 : 0);
            if (net > SkillCheck.MaxAssistDice)
            {
                net = SkillCheck.MaxAssistDice;
            }
            int[] tens = new int[net > 0 ? net + 1 : 1];
            tens[0] = f.Tens;
            int chosen = 0;
            int used = 0;
            int count = 1;
            if (c == Condition.Best && net > 0)
            {
                tens[count++] = f.GoodTens;
                if (f.GoodTens < tens[chosen])
                {
                    chosen = count - 1;
                }
                used = 1;
            }
            for (int i = 0; used < net; i++, used++)
            {
                int e = extra != null && i < extra.Length ? extra[i] : f.Tens;
                tens[count++] = e;
                if (e < tens[chosen])
                {
                    chosen = count - 1;
                }
            }
            return new DiceShow(tens, UnitsOf(c, f), chosen, value, target, level, count - 1, 0);
        }
    }
}
