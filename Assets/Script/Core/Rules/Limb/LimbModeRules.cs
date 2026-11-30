namespace SCoW.Core.Rules
{
    /// <summary>
    /// 신체 손상 난이도 선택 규칙(LimbLoss.md 4절, 순수 C#). 화면 순서는 표준 -> 순화 -> 끔(쉬운 쪽이 뒤).
    /// 진행 중 슬롯은 더 쉬운 쪽으로만 바꿀 수 있고, 끔에서는 어느 쪽으로든 켤 수 있다. 새 게임 생성 화면은 자유롭게 고른다(free).
    /// </summary>
    public static class LimbModeRules
    {
        public const int ModeCount = 3;

        private static readonly LimbMode[] Order = { LimbMode.Standard, LimbMode.Mild, LimbMode.Off };

        /// <summary>화면 순서 번호(0 표준, 1 순화, 2 끔).</summary>
        public static int IndexOf(LimbMode mode)
        {
            for (int i = 0; i < Order.Length; i++)
            {
                if (Order[i] == mode)
                {
                    return i;
                }
            }
            return Order.Length - 1;
        }

        public static LimbMode At(int index)
        {
            return Order[((index % ModeCount) + ModeCount) % ModeCount];
        }

        /// <summary>from 에서 화면 순서로 dir(+1/-1) 칸 돌린 모드(양 끝은 순환).</summary>
        public static LimbMode Cycle(LimbMode from, int dir)
        {
            return At(IndexOf(from) + (dir < 0 ? -1 : 1));
        }

        /// <summary>to 로 바꿀 수 있나. 같은 값은 false(바꿀 일 없음). free 면 어느 쪽이든, 아니면 더 쉬운 쪽이거나 끔에서 켜는 경우만.</summary>
        public static bool CanChange(LimbMode from, LimbMode to, bool free)
        {
            if (from == to)
            {
                return false;
            }
            return free || from == LimbMode.Off || IndexOf(to) > IndexOf(from);
        }
    }
}
