using System.Globalization;

namespace SCoW.Core.Rules
{
    /// <summary>판정 종류. 행운 소모·밀어붙이기는 Skill(기능 판정)에만 허용한다(7판 규칙, GameplayGap 2-2·2-3).</summary>
    public enum RollKind { Skill, Luck, Sanity, Combat }

    /// <summary>행운 소모 기록 키(GP-2). 새 카운터라 구세이브에는 없고(0), 있으면 오늘 소모량.</summary>
    public static class LuckKeys
    {
        public const string Spent = "luck.spent";
    }

    public enum PushCostKind { None, San, Hp, Time }

    /// <summary>
    /// 밀어붙이기 대가(노드 pushCost). "none"(밀어붙이기 불가) / "san:1d3*5" / "hp:1d6" / "time:1". 안 적으면 Default(SAN 1d3*5, Q-C5).
    /// 대가는 밀어붙인 재굴림도 실패했을 때만 치르며, SAN 은 판정 없이 직접 깎는다.
    /// </summary>
    public readonly struct PushCost
    {
        public readonly PushCostKind Kind;
        public readonly DiceExpr Dice;
        public readonly int Slots;

        public PushCost(PushCostKind kind, DiceExpr dice, int slots)
        {
            Kind = kind;
            Dice = dice;
            Slots = slots;
        }

        public static PushCost Default
        {
            get { return new PushCost(PushCostKind.San, new DiceExpr(1, 3, 0, 5), 0); }
        }

        public static PushCost None
        {
            get { return new PushCost(PushCostKind.None, default(DiceExpr), 0); }
        }

        public int Min
        {
            get { return Kind == PushCostKind.Time ? Slots : (Kind == PushCostKind.None ? 0 : Dice.Min); }
        }

        public int Max
        {
            get { return Kind == PushCostKind.Time ? Slots : (Kind == PushCostKind.None ? 0 : Dice.Max); }
        }

        /// <summary>대가를 실제로 정한 양(SAN·HP 는 주사위, 시간은 칸 수). None 이면 0.</summary>
        public int Roll(IRng rng)
        {
            return Kind == PushCostKind.Time ? Slots : (Kind == PushCostKind.None ? 0 : Dice.Roll(rng));
        }

        /// <summary>선택 전에 보이는 대가 문구(룰렛 UI 가 영문 픽셀 글꼴이라 영문). 예: "SAN -5~15", "HP -1~6", "Time +1".</summary>
        public string Preview
        {
            get
            {
                string range = Min == Max ? Min.ToString(CultureInfo.InvariantCulture) : Min.ToString(CultureInfo.InvariantCulture) + "~" + Max.ToString(CultureInfo.InvariantCulture);
                switch (Kind)
                {
                    case PushCostKind.San: return "SAN -" + range;
                    case PushCostKind.Hp: return "HP -" + range;
                    case PushCostKind.Time: return "Time +" + range;
                    default: return string.Empty;
                }
            }
        }

        public static bool TryParse(string text, out PushCost cost)
        {
            cost = Default;
            if (string.IsNullOrEmpty(text))
            {
                return false;
            }
            string s = text.Trim();
            if (s == "none")
            {
                cost = None;
                return true;
            }
            int colon = s.IndexOf(':');
            if (colon <= 0)
            {
                return false;
            }
            string verb = s.Substring(0, colon);
            string arg = s.Substring(colon + 1);
            if (verb == "time")
            {
                int n;
                if (!int.TryParse(arg, NumberStyles.Integer, CultureInfo.InvariantCulture, out n) || n < 1)
                {
                    return false;
                }
                cost = new PushCost(PushCostKind.Time, default(DiceExpr), n);
                return true;
            }
            DiceExpr dice;
            if ((verb != "san" && verb != "hp") || !DiceExpr.TryParse(arg, out dice))
            {
                return false;
            }
            cost = new PushCost(verb == "san" ? PushCostKind.San : PushCostKind.Hp, dice, 0);
            return true;
        }
    }

    /// <summary>
    /// 밀어붙이기 규칙(GP-2). 순서: 굴림 → (행운 소모) → 실패면 (밀어붙이기 1회) → 재굴림 뒤 행운 불가.
    /// 밀어붙인 재굴림도 실패하면 더 나쁜 결과(대실패)로 친다.
    /// </summary>
    public static class PushPolicy
    {
        /// <summary>Rollet 의 subject·기능 이름으로 판정 종류를 가른다. 모르는 subject 는 전투(불가)로 보수적으로 본다.</summary>
        public static RollKind Classify(string subject, string pointName)
        {
            if (pointName == "Sanity")
            {
                return RollKind.Sanity;
            }
            if (pointName == "Luck")
            {
                return RollKind.Luck;
            }
            switch (subject)
            {
                case "dialog":
                case "Item":
                case "LimbAid":
                case "Case2IntCheck":
                    return RollKind.Skill;
                default:
                    return RollKind.Combat;
            }
        }

        /// <summary>
        /// 밀어붙일 수 있나. 기능 판정의 실패(대실패 포함)이고, 아직 밀어붙이지 않았고, 대가가 none 이 아니고,
        /// 핵심 단서가 아닐 때(핵심 단서는 실패 시 전진이 이미 보상한다, Q-GP-8).
        /// </summary>
        public static bool CanPush(RollKind kind, SuccessLevel level, bool alreadyPushed, bool coreClue, PushCost cost)
        {
            bool failed = level == SuccessLevel.Failure || level == SuccessLevel.Fumble;
            return kind == RollKind.Skill && failed && !alreadyPushed && !coreClue && cost.Kind != PushCostKind.None;
        }

        /// <summary>재굴림 결과 확정: 성공은 그대로, 실패는 대실패로 격상(값은 유지).</summary>
        public static RollResult ResolvePushed(RollResult second)
        {
            if (second.IsSuccess)
            {
                return second;
            }
            return new RollResult(second.Value, second.Target, SuccessLevel.Fumble);
        }
    }
}
