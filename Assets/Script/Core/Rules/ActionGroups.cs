namespace SCoW.Core.Rules
{
    /// <summary>행동 메뉴 4묶음(GameplayGap.md 3-2). 십자키 위 = 공격, 오른쪽 = 돕기, 아래 = 버티기, 왼쪽 = 물러서기.</summary>
    public enum ActionGroup { Attack = 0, Assist = 1, Hold = 2, Withdraw = 3, None = -1 }

    /// <summary>ActionKind -> 묶음 매핑(순수). 적 전용 행동은 None. 메뉴 깊이는 최대 2(묶음 -> 세부).</summary>
    public static class ActionGroups
    {
        public const int Count = 4;

        /// <summary>묶음 줄 순서(위에서 아래, 키보드 1~4): 십자키 위·오른쪽·아래·왼쪽과 같은 순서.</summary>
        public static readonly ActionGroup[] MenuOrder = { ActionGroup.Attack, ActionGroup.Assist, ActionGroup.Hold, ActionGroup.Withdraw };

        /// <summary>아군이 쓸 수 있는 모든 행동 종류(전부 묶음에 들어가야 한다).</summary>
        public static readonly ActionKind[] AllyKinds =
        {
            ActionKind.Melee, ActionKind.Ranged, ActionKind.Guard, ActionKind.FirstAid, ActionKind.Calm, ActionKind.Swap, ActionKind.Run,
            ActionKind.Throw, ActionKind.Special, ActionKind.Reload, ActionKind.Item, ActionKind.Breathe
        };

        public static ActionGroup GroupOf(ActionKind kind)
        {
            switch (kind)
            {
                case ActionKind.Melee:
                case ActionKind.Ranged:
                case ActionKind.Throw:
                case ActionKind.Reload:
                    return ActionGroup.Attack;
                case ActionKind.Guard:
                case ActionKind.Breathe:
                    return ActionGroup.Hold;
                case ActionKind.FirstAid:
                case ActionKind.Calm:
                case ActionKind.Swap:
                case ActionKind.Item:
                case ActionKind.Special:
                    return ActionGroup.Assist;
                case ActionKind.Run:
                    return ActionGroup.Withdraw;
                default:
                    return ActionGroup.None;
            }
        }

        /// <summary>십자키 방향(0 위, 1 오른쪽, 2 아래, 3 왼쪽) -> 묶음.</summary>
        public static ActionGroup FromDpad(int direction)
        {
            return direction >= 0 && direction < Count ? MenuOrder[direction] : ActionGroup.None;
        }

        public static string Label(ActionGroup g)
        {
            switch (g)
            {
                case ActionGroup.Attack: return "Attack";
                case ActionGroup.Assist: return "Assist";
                case ActionGroup.Hold: return "Hold";
                case ActionGroup.Withdraw: return "Withdraw";
                default: return string.Empty;
            }
        }

        public static string Tip(ActionGroup g)
        {
            switch (g)
            {
                case ActionGroup.Attack: return "Strike, shoot, or aim at a part.";
                case ActionGroup.Assist: return "First aid, items, special moves, calm an ally, or swap places.";
                case ActionGroup.Hold: return "Guard, or catch your breath (SAN).";
                case ActionGroup.Withdraw: return "Retreat one rank, or flee the fight.";
                default: return string.Empty;
            }
        }
    }
}
