using System.Collections.Generic;

namespace SCoW.Core.Rules
{
    /// <summary>부위 한 곳의 단계 변화(토스트용).</summary>
    public readonly struct LimbChange
    {
        public readonly LimbPart Part;
        public readonly LimbState Before;
        public readonly LimbState After;

        public LimbChange(LimbPart part, LimbState before, LimbState after)
        {
            Part = part;
            Before = before;
            After = after;
        }

        public bool IsWorse
        {
            get { return After > Before; }
        }

        /// <summary>두 시점의 9부위를 비교해 바뀐 부위를 부위 순서대로 모은다. 팔이 Lost 가 되며 딸려 간 같은 쪽 손 Lost 는 알리지 않는다(팔 하나로 충분).</summary>
        public static List<LimbChange> Diff(LimbSet before, LimbSet after)
        {
            List<LimbChange> list = new List<LimbChange>(2);
            if (before == null || after == null)
            {
                return list;
            }
            for (int i = 0; i < LimbDefs.PartCount; i++)
            {
                LimbPart p = (LimbPart)i;
                LimbState b = before.Get(p);
                LimbState a = after.Get(p);
                if (a == b || IsCascadedHand(p, before, after))
                {
                    continue;
                }
                list.Add(new LimbChange(p, b, a));
            }
            return list;
        }

        private static bool IsCascadedHand(LimbPart p, LimbSet before, LimbSet after)
        {
            LimbPart arm;
            if (p == LimbPart.HandR)
            {
                arm = LimbPart.ArmR;
            }
            else if (p == LimbPart.HandL)
            {
                arm = LimbPart.ArmL;
            }
            else
            {
                return false;
            }
            return after.Get(p) == LimbState.Lost && after.Get(arm) == LimbState.Lost && before.Get(arm) != LimbState.Lost;
        }
    }
}
