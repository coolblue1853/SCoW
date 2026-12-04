namespace SCoW.Core.Rules
{
    /// <summary>컨디션(전역 문자열 DataBaseManager.condition 과 1:1).</summary>
    public enum Condition { Nomal, Good, Best, Bad, Worst }

    public enum SuccessLevel { Fumble, Failure, Success, CriticalSuccess }

    /// <summary>룰렛 눈 6개. 1의 자리 0~9, 10의 자리 0~90. 굴리는 순서는 UI 의 ChangeRollet 과 같다.</summary>
    public readonly struct DiceFaces
    {
        public readonly int Units;
        public readonly int Tens;
        public readonly int BadUnits;
        public readonly int BadTens;
        public readonly int GoodUnits;
        public readonly int GoodTens;

        public DiceFaces(int units, int tens, int badUnits, int badTens, int goodUnits, int goodTens)
        {
            Units = units;
            Tens = tens;
            BadUnits = badUnits;
            BadTens = badTens;
            GoodUnits = goodUnits;
            GoodTens = goodTens;
        }
    }

    public readonly struct RollResult
    {
        public readonly int Value;
        public readonly int Target;
        public readonly SuccessLevel Level;

        public RollResult(int value, int target, SuccessLevel level)
        {
            Value = value;
            Target = target;
            Level = level;
        }

        public bool IsSuccess => Level == SuccessLevel.Success || Level == SuccessLevel.CriticalSuccess;
        public string LegacyString => SkillCheck.ToLegacyString(Level);
    }

    /// <summary>
    /// 현 판정 규칙 그대로의 포팅(7판 정정 금지). 대실패 95+ 고정, 대성공 = 기능치/3,
    /// 컨디션은 1의/10의 자리 보너스·페널티 눈. 00+0 = 100.
    /// </summary>
    public static class SkillCheck
    {
        public const int MaxTarget = 90;
        public const int FumbleFrom = 95;

        public static int ClampTarget(int target)
        {
            return target > MaxTarget ? MaxTarget : (target < 0 ? 0 : target);
        }

        public static Condition ParseCondition(string text)
        {
            switch (text)
            {
                case "Good": return Condition.Good;
                case "Best": return Condition.Best;
                case "Bad": return Condition.Bad;
                case "Worst": return Condition.Worst;
                default: return Condition.Nomal;
            }
        }

        public static DiceFaces RollFaces(IRng rng)
        {
            int u = rng.Next(0, 10);
            int t = rng.Next(0, 10) * 10;
            int bu = rng.Next(0, 10);
            int bt = rng.Next(0, 10) * 10;
            int gu = rng.Next(0, 10);
            int gt = rng.Next(0, 10) * 10;
            return new DiceFaces(u, t, bu, bt, gu, gt);
        }

        /// <summary>컨디션을 반영한 최종 d100 값(1~100).</summary>
        public static int ResolveValue(Condition condition, DiceFaces f)
        {
            int units = f.Units;
            int tens = f.Tens;
            switch (condition)
            {
                case Condition.Good:
                    if (f.Units > f.GoodUnits) { units = f.GoodUnits; }
                    break;
                case Condition.Best:
                    if (f.Tens > f.GoodTens) { tens = f.GoodTens; }
                    break;
                case Condition.Bad:
                    if (f.Units <= f.BadUnits) { units = f.BadUnits; }
                    break;
                case Condition.Worst:
                    if (f.Tens <= f.BadTens) { tens = f.BadTens; }
                    break;
            }
            int v = tens + units;
            return v == 0 ? 100 : v;
        }

        /// <param name="perfectionism">완벽주의 디버프: 일반 Success 를 Failure 로 강등(Critical 은 유지)</param>
        public static SuccessLevel Evaluate(int value, int target, bool perfectionism = false)
        {
            if (value >= FumbleFrom)
            {
                return SuccessLevel.Fumble;
            }
            if (value <= target / 3f)
            {
                return SuccessLevel.CriticalSuccess;
            }
            if (value <= target)
            {
                return perfectionism ? SuccessLevel.Failure : SuccessLevel.Success;
            }
            return SuccessLevel.Failure;
        }

        public static RollResult Resolve(Condition condition, DiceFaces faces, int target, bool perfectionism = false)
        {
            int v = ResolveValue(condition, faces);
            return new RollResult(v, target, Evaluate(v, target, perfectionism));
        }

        public static RollResult Roll(IRng rng, int target, Condition condition, bool perfectionism = false)
        {
            return Resolve(condition, RollFaces(rng), target, perfectionism);
        }

        /// <summary>도움(보너스 다이스)으로 추가할 수 있는 최대 개수. 컨디션 포함 합계는 -2~+2 로 클램프한다(Party.md 3-1).</summary>
        public const int MaxAssistDice = 2;

        /// <summary>
        /// 도움 보너스 다이스(10의 자리 추가 굴림, 낮은 쪽 채택)를 더한 최종 d100 값(1~100). assistBonusDice 가 0 이하면 ResolveValue 와 같다.
        /// 컨디션 Best 는 이미 보너스 다이스 1개(GoodTens)이고 Worst 는 불리 다이스 1개라 도움이 이를 상쇄한다. Good/Bad 의 1의 자리 변종은 그대로 둔다.
        /// </summary>
        /// <param name="extraTens">추가로 굴린 10의 자리(0~90) 최소 assistBonusDice 개</param>
        public static int ResolveValueWithBonus(Condition condition, DiceFaces f, int assistBonusDice, int[] extraTens)
        {
            int assist = assistBonusDice > MaxAssistDice ? MaxAssistDice : assistBonusDice;
            if (assist <= 0)
            {
                return ResolveValue(condition, f);
            }
            int units = f.Units;
            if (condition == Condition.Good && f.Units > f.GoodUnits)
            {
                units = f.GoodUnits;
            }
            else if (condition == Condition.Bad && f.Units <= f.BadUnits)
            {
                units = f.BadUnits;
            }
            int tens = f.Tens;
            int pool = assist + (condition == Condition.Best ? 1 : 0);
            int net = pool - (condition == Condition.Worst ? 1 : 0);
            if (net > MaxAssistDice)
            {
                net = MaxAssistDice;
            }
            int used = 0;
            if (condition == Condition.Best && net > 0)
            {
                tens = f.GoodTens < tens ? f.GoodTens : tens;
                used = 1;
            }
            for (int i = 0; used < net; i++, used++)
            {
                int e = extraTens != null && i < extraTens.Length ? extraTens[i] : f.Tens;
                tens = e < tens ? e : tens;
            }
            int v = tens + units;
            return v == 0 ? 100 : v;
        }

        /// <summary>
        /// 도움 보너스 다이스를 반영한 판정. 난수는 RollFaces(6개) 뒤에 도움 개수만큼(각 Next(0,10)*10) 더 쓴다.
        /// 도움 0개면 난수 소비·결과 모두 Roll 과 같다(회귀 불변).
        /// </summary>
        public static RollResult RollWithAssist(IRng rng, int target, Condition condition, int assistBonusDice, bool perfectionism = false)
        {
            DiceFaces faces = RollFaces(rng);
            int assist = assistBonusDice < 0 ? 0 : (assistBonusDice > MaxAssistDice ? MaxAssistDice : assistBonusDice);
            int[] extra = assist > 0 ? new int[assist] : null;
            for (int i = 0; i < assist; i++)
            {
                extra[i] = rng.Next(0, 10) * 10;
            }
            int v = ResolveValueWithBonus(condition, faces, assist, extra);
            return new RollResult(v, target, Evaluate(v, target, perfectionism));
        }

        /// <summary>
        /// 성공(일반+대성공) 확률 0~1. Evaluate 를 컨디션별 주사위 눈 10^4 가지(1·10의 자리 + 보너스/페널티 눈 한 쌍)에 전부 돌려 센다.
        /// 룰렛 표시는 이 값을 쓴다(손으로 쓴 식과 어긋나지 않게). 난수는 쓰지 않는다.
        /// </summary>
        public static double SuccessChance(Condition condition, int target, bool perfectionism = false, int assistBonusDice = 0)
        {
            if (assistBonusDice > 0)
            {
                return SuccessChanceWithAssist(condition, target, perfectionism, assistBonusDice);
            }
            int clamped = ClampTarget(target);
            int hits = 0;
            for (int u = 0; u < 10; u++)
            {
                for (int t = 0; t < 10; t++)
                {
                    for (int xu = 0; xu < 10; xu++)
                    {
                        for (int xt = 0; xt < 10; xt++)
                        {
                            DiceFaces f = new DiceFaces(u, t * 10, xu, xt * 10, xu, xt * 10);
                            SuccessLevel level = Evaluate(ResolveValue(condition, f), clamped, perfectionism);
                            if (level == SuccessLevel.Success || level == SuccessLevel.CriticalSuccess)
                            {
                                hits++;
                            }
                        }
                    }
                }
            }
            return hits / 10000.0;
        }

        /// <summary>
        /// 도움 보너스 다이스가 있을 때의 성공 확률. 1·10의 자리 + 컨디션 눈 한 쌍 + 추가 10의 자리(최대 2개) 전부를 센다.
        /// ResolveValueWithBonus 를 그대로 쓰므로 RollWithAssist 의 분포와 어긋나지 않는다.
        /// </summary>
        private static double SuccessChanceWithAssist(Condition condition, int target, bool perfectionism, int assistBonusDice)
        {
            int clamped = ClampTarget(target);
            int assist = assistBonusDice > MaxAssistDice ? MaxAssistDice : assistBonusDice;
            int extraCombos = assist >= 2 ? 100 : 10;
            int[] extra = new int[2];
            long hits = 0;
            for (int u = 0; u < 10; u++)
            {
                for (int t = 0; t < 10; t++)
                {
                    for (int xu = 0; xu < 10; xu++)
                    {
                        for (int xt = 0; xt < 10; xt++)
                        {
                            DiceFaces f = new DiceFaces(u, t * 10, xu, xt * 10, xu, xt * 10);
                            for (int c = 0; c < extraCombos; c++)
                            {
                                extra[0] = (c % 10) * 10;
                                extra[1] = (c / 10) * 10;
                                SuccessLevel level = Evaluate(ResolveValueWithBonus(condition, f, assist, extra), clamped, perfectionism);
                                if (level == SuccessLevel.Success || level == SuccessLevel.CriticalSuccess)
                                {
                                    hits++;
                                }
                            }
                        }
                    }
                }
            }
            return hits / (10000.0 * extraCombos);
        }

        /// <summary>룰렛에 표시하는 성공 확률 정수 %. SuccessChance 를 반올림한다.</summary>
        public static int SuccessPercent(Condition condition, int target, bool perfectionism = false, int assistBonusDice = 0)
        {
            return PercentOf(SuccessChance(condition, target, perfectionism, assistBonusDice));
        }

        /// <summary>SuccessChance 값(0~1)을 표시용 정수 %로. 표시 경로는 모두 이 한 곳을 지난다.</summary>
        public static int PercentOf(double chance)
        {
            return (int)System.Math.Round(chance * 100.0);
        }

        /// <summary>기존 InteractionController 등이 비교하는 문자열 4종.</summary>
        public static string ToLegacyString(SuccessLevel level)
        {
            switch (level)
            {
                case SuccessLevel.Fumble: return "Result : Fumble";
                case SuccessLevel.CriticalSuccess: return "Result : Critical Success";
                case SuccessLevel.Success: return "Result : Success";
                default: return "Result : Failure";
            }
        }

        /// <summary>행운 소모 상한(판정당, Q-GP-2 임시 가정). 실제 상한은 min(행운, 이 값).</summary>
        public const int MaxLuckSpend = 30;

        /// <summary>
        /// 실패를 성공으로 바꾸는 데 필요한 행운(굴림값을 1점당 1씩 낮춤, 7판 소모). 이미 성공이면 0, 불가면 -1.
        /// 불가: 기능 판정이 아님(SAN·행운·전투), 밀어붙인 뒤, 대실패, 상한(min(luck, MaxLuckSpend)) 초과, 굴림값이 1 아래로 내려가야 할 때.
        /// 완벽주의 디버프에서는 일반 성공이 실패로 강등되므로 대성공 구간까지 낮춰야 한다.
        /// </summary>
        public static int LuckNeeded(RollResult r, int luck, RollKind kind, bool afterPush, bool perfectionism = false)
        {
            if (r.IsSuccess)
            {
                return 0;
            }
            if (kind != RollKind.Skill || afterPush || r.Level == SuccessLevel.Fumble)
            {
                return -1;
            }
            int limit = DifficultyProfile.Active.LuckCap;
            int cap = luck < limit ? luck : limit;
            for (int n = 1; n <= cap && r.Value - n >= 1; n++)
            {
                if (IsSuccessLevel(Evaluate(r.Value - n, r.Target, perfectionism)))
                {
                    return n;
                }
            }
            return -1;
        }

        private static bool IsSuccessLevel(SuccessLevel l)
        {
            return l == SuccessLevel.Success || l == SuccessLevel.CriticalSuccess;
        }

        /// <summary>
        /// 행운을 써서 성공으로 만든다. 쓴 양(0 이면 소모 없음)을 돌려주고 luck 을 그만큼 줄인다.
        /// 불가(LuckNeeded 가 -1)면 luck·결과 모두 그대로. 이미 성공이어도 소모하지 않는다.
        /// </summary>
        public static int SpendLuck(RollResult r, ref int luck, RollKind kind, bool afterPush, bool perfectionism, out RollResult result)
        {
            result = r;
            int need = LuckNeeded(r, luck, kind, afterPush, perfectionism);
            if (need <= 0)
            {
                return 0;
            }
            int v = r.Value - need;
            result = new RollResult(v, r.Target, Evaluate(v, r.Target, perfectionism));
            luck -= need;
            return need;
        }
    }
}
