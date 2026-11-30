namespace SCoW.Core.Rules
{
    /// <summary>부위. 정수 0~8, 이 순서 고정(저장·가중치 배열 인덱스, LimbLoss.md 1-1).</summary>
    public enum LimbPart
    {
        HandR,
        HandL,
        ArmR,
        ArmL,
        LegR,
        LegL,
        EyeR,
        EyeL,
        Tongue,
    }

    /// <summary>부위 단계. 혀는 Sound·Hurt·Lost 만(Crippled 없음).</summary>
    public enum LimbState
    {
        Sound = 0,
        Hurt = 1,
        Crippled = 2,
        Lost = 3,
    }

    /// <summary>난이도. 끔 = 부위 기록 없음, 표준 = Lost 가능, 순화 = Lost 불가.</summary>
    public enum LimbMode
    {
        Off = 0,
        Standard = 1,
        Mild = 2,
    }

    public enum LimbCause
    {
        EnemyMajor,
        EnemyCritical,
        Trap,
        SelfHarm,
        Event,
    }

    /// <summary>손·다리·눈 한 칸당 하나의 보조 소품.</summary>
    public enum LimbAid
    {
        None,
        Hook,
        WoodHand,
        Peg,
        Patch,
    }

    /// <summary>이동 모드(LimbLoss.md 2-3).</summary>
    public enum LegMode
    {
        Normal,
        B,
        A,
        C,
        W,
    }

    /// <summary>걸음. C·W 의 기기·굴리기는 Walk 슬롯.</summary>
    public enum Gait
    {
        Idle,
        Walk,
        Fast,
        Run,
    }

    /// <summary>부위 굴림 한 번의 결과. Cancelled 면 재굴림 실패로 변화 없음(Before == After).</summary>
    public readonly struct LimbHit
    {
        public readonly LimbPart Part;
        public readonly LimbState Before;
        public readonly LimbState After;
        public readonly bool Bleeding;
        public readonly bool CascadedHand;
        public readonly bool Cancelled;
        public readonly int Rerolls;

        public LimbHit(LimbPart part, LimbState before, LimbState after, bool bleeding, bool cascadedHand, bool cancelled, int rerolls)
        {
            Part = part;
            Before = before;
            After = after;
            Bleeding = bleeding;
            CascadedHand = cascadedHand;
            Cancelled = cancelled;
            Rerolls = rerolls;
        }
    }

    /// <summary>함정 데이터(L7). 판정 실패 시 지정 부위 +Steps 단계.</summary>
    public readonly struct LimbTrap
    {
        public readonly LimbPart Part;
        public readonly int Steps;
        public readonly int AvoidTarget;

        public LimbTrap(LimbPart part, int steps, int avoidTarget)
        {
            Part = part;
            Steps = steps;
            AvoidTarget = avoidTarget;
        }
    }
}
