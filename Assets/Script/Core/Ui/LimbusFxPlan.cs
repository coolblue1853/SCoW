using SCoW.Core.Rules;

namespace SCoW.Core.Ui
{
    /// <summary>
    /// 림버스식 강화 연출(DX-S5)의 켜짐 조건과 세기 표. 순수 C#, 난수·규칙 불변.
    /// 설정 battle.limbusFx 가 꺼지면 모두 옛 연출(BattleDuelPlan)로 돌아가고, ReduceFlash 는 번쩍임·흔들림·정지 계열을 전부 끈다(어두움 눌림만 남김).
    /// 한 행동 박자(기본 1.5초)를 넘기지 않도록 히트스톱 최대는 0.10초.
    /// </summary>
    public static class LimbusFxPlan
    {
        public const float DimTint = 0.5f;
        public const float DimSeconds = 0.15f;
        public const float DimBackdropAlpha = 0.35f;
        public const float SpeedLineSeconds = 0.2f;
        public const float BurstSeconds = 0.08f;
        public const float AfterimageAlpha = 0.5f;
        public const float AfterimageSeconds = 0.15f;
        public const float CutInSeconds = 0.3f;
        public const int SpeedLineCount = 6;
        public const int BurstRaysNormal = 8;
        public const int BurstRaysCritical = 12;
        public const float HitStopNormal = 0.05f;
        public const float HitStopCounter = 0.07f;
        public const float HitStopCritical = 0.09f;
        public const float HitStopCounterCritical = 0.10f;

        /// <summary>눌림(비참가자 어둡게·배경 어둡게)은 번쩍임이 아니므로 ReduceFlash 에도 켜 둔다.</summary>
        public static bool DimOn(bool limbusFx)
        {
            return limbusFx;
        }

        /// <summary>속도선·방사선·잔상·컷인·판 깨짐 등 움직이는 번쩍 요소. ReduceFlash 가 우선해 끈다.</summary>
        public static bool FlashOn(bool limbusFx, bool reduceFlash)
        {
            return limbusFx && !reduceFlash;
        }

        public static bool IsHit(DuelOutcome o)
        {
            return o == DuelOutcome.Strike || o == DuelOutcome.Counter;
        }

        /// <summary>히트스톱 실시간 길이. 강화가 꺼지면 옛 BattleDuelPlan 값. 켜지면 성공 단계·반격에 따라 4단계, 빠른 판정은 절반.</summary>
        public static float HitStop(DuelOutcome o, int level, bool fast, bool limbusFx, bool reduceFlash)
        {
            if (!limbusFx)
            {
                return BattleDuelPlan.HitStop(o, BattleDuelPlan.IsCritical(level), fast, reduceFlash);
            }
            if (reduceFlash || !IsHit(o))
            {
                return 0f;
            }
            bool crit = BattleDuelPlan.IsCritical(level);
            float s = o == DuelOutcome.Counter ? (crit ? HitStopCounterCritical : HitStopCounter) : (crit ? HitStopCritical : HitStopNormal);
            return fast ? s * 0.5f : s;
        }

        /// <summary>방사선 가닥 수(타격·반격만, 대성공은 더 촘촘). 그 밖은 0.</summary>
        public static int BurstRays(DuelOutcome o, int level, bool flashOn)
        {
            if (!flashOn || !IsHit(o))
            {
                return 0;
            }
            return BattleDuelPlan.IsCritical(level) ? BurstRaysCritical : BurstRaysNormal;
        }

        /// <summary>공격 접근 속도선 개수(공격 몸짓 전부, 회피 승은 공격이 빗나가도 돌진은 했으므로 포함). 꺼지면 0.</summary>
        public static int SpeedLines(DuelOutcome o, bool flashOn)
        {
            return flashOn && o != DuelOutcome.None ? SpeedLineCount : 0;
        }

        /// <summary>타격 잔상(키 포즈 흐림 1장): 타격·반격에만.</summary>
        public static bool Afterimage(DuelOutcome o, bool flashOn)
        {
            return flashOn && IsHit(o);
        }

        /// <summary>대성공 타격에만 행위자 컷인.</summary>
        public static bool CutIn(DuelOutcome o, int level, bool flashOn)
        {
            return flashOn && IsHit(o) && BattleDuelPlan.IsCritical(level);
        }

        /// <summary>대결에서 진 쪽 주사위 판 깨짐(금 + 조각). 움직임 조각은 ReduceFlash 에서 끈다.</summary>
        public static bool PlateBreak(bool limbusFx)
        {
            return limbusFx;
        }
    }
}
