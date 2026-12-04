using SCoW.Core.Rules;

namespace SCoW.Core.Ui
{
    /// <summary>ItemUse 이벤트 Value(아이템 = BattleItemKind, 특수기 = 100 + SpecialKind)를 이름으로 바꾼다.</summary>
    public static class BattleChoiceText
    {
        public const int SpecialBase = 100;

        public static string UseLabel(int value)
        {
            if (value >= SpecialBase)
            {
                return BattleSpecials.Label((SpecialKind)(value - SpecialBase));
            }
            return BattleItems.Label((BattleItemKind)value);
        }
    }
}
