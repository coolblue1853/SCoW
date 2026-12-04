using System.Collections.Generic;
using SCoW.Core.State;

namespace SCoW.Core.Rules
{
    /// <summary>동료 특수기(Party.md 5-7·5-8, GP-6b). Cover 는 보류(Q-GP-12).</summary>
    public enum SpecialKind { StiffDrink = 0, DirtyTrick = 1, Warning = 2 }

    /// <summary>
    /// 특수기 규칙(순수). 고유 이름·효과로 만든 것(DD 스킬 복제 아님).
    /// StiffDrink(메이브): 판정 없이 아군 한 명 SAN +5, 전투당 1회. DirtyTrick(메이브): 손재주 vs 적 회피, 성공 시 적 1턴 스킵, 심해인 면역, 전투당 2회.
    /// Warning(알버트): 화술 vs 적 INT, 성공 시 심해인 하이브리드만 1턴 스킵, 전투당 2회.
    /// </summary>
    public static class BattleSpecials
    {
        public const int StiffDrinkSan = 5;

        public static readonly SpecialKind[] All = { SpecialKind.StiffDrink, SpecialKind.DirtyTrick, SpecialKind.Warning };

        public static bool Has(string companionId, SpecialKind kind)
        {
            switch (kind)
            {
                case SpecialKind.Warning: return companionId == CompanionDefs.AlbertId;
                default: return companionId == CompanionDefs.MaeveId;
            }
        }

        public static int MaxUses(SpecialKind kind)
        {
            return kind == SpecialKind.StiffDrink ? 1 : 2;
        }

        public static string Label(SpecialKind kind)
        {
            switch (kind)
            {
                case SpecialKind.StiffDrink: return "Drink";
                case SpecialKind.DirtyTrick: return "Trick";
                default: return "Warning";
            }
        }

        public static string Tip(SpecialKind kind)
        {
            switch (kind)
            {
                case SpecialKind.StiffDrink: return "Stiff drink. No roll, an ally recovers 5 SAN.";
                case SpecialKind.DirtyTrick: return "Dirty trick. Deftness vs evasion, a hybrid loses its next turn.";
                default: return "Warning. Rhetoric vs INT, a hybrid loses its next turn.";
            }
        }

        public static bool TargetsEnemy(SpecialKind kind)
        {
            return kind != SpecialKind.StiffDrink;
        }

        /// <summary>적이 이 특수기에 걸릴 수 있는가(DirtyTrick 은 심해인 면역, Warning 은 하이브리드만).</summary>
        public static bool Affects(SpecialKind kind, EnemyDef def)
        {
            if (kind == SpecialKind.StiffDrink)
            {
                return false;
            }
            return def.Kind == EnemyKind.DeepOneHybrid;
        }

        public static string SkillKey(SpecialKind kind)
        {
            return kind == SpecialKind.DirtyTrick ? CounterKeys.deftnessPoint : CounterKeys.rhetoricPoint;
        }

        /// <summary>이름 문자열 -> 종류. 숫자 문자열("7")이나 없는 이름은 거부한다.</summary>
        public static bool TryParse(string id, out SpecialKind kind)
        {
            return System.Enum.TryParse(id, out kind) && System.Enum.IsDefined(typeof(SpecialKind), kind);
        }
    }
}
