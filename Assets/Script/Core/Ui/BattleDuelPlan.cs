using System;
using SCoW.Core.Rules;

namespace SCoW.Core.Ui
{
    /// <summary>d100 대결의 결과 종류(연출이 몸짓을 고른다). Strike 공격 승, Counter 반격 승, Evade 방어(회피) 승, Miss 공격 빗나감.</summary>
    public enum DuelOutcome { None, Strike, Counter, Evade, Miss }

    /// <summary>
    /// 대결 한 행동의 박자·세기 표(DX-S4). 순수 C#: 기본 약 1.5초, 빠른 판정은 3배속 약 0.5초(DiceUX 3A-5).
    /// 난수와 규칙은 건드리지 않는다. 설정 ReduceFlash 면 히트스톱·기울기를 모두 끈다.
    /// </summary>
    public static class BattleDuelPlan
    {
        public const float BannerSeconds = 0.2f;
        public const float DiceSeconds = 0.6f;
        public const float LungeInSeconds = 0.15f;
        public const float LungeHoldSeconds = 0.05f;
        public const float LungeOutSeconds = 0.1f;
        public const float ResultSeconds = 0.35f;
        public const float NormalHitStop = 0.05f;
        public const float CritHitStop = 0.1f;
        public const float FastScale = 3f;
        public const int CriticalLevel = (int)SuccessLevel.CriticalSuccess;

        /// <summary>대결 한 행동이 걸리는 시간(초, 배속 적용 전). 히트스톱은 결과 칸 안에서 쓴다.</summary>
        public static float NominalSeconds(bool withBanner)
        {
            return (withBanner ? BannerSeconds : 0f) + DiceSeconds + LungeInSeconds + LungeHoldSeconds + LungeOutSeconds + ResultSeconds;
        }

        /// <summary>빠른 판정이면 3배속, 아니면 1.</summary>
        public static float Scale(bool fast)
        {
            return fast ? FastScale : 1f;
        }

        /// <summary>큐에 실린 이벤트 종류·세부로 결과 종류를 정한다. 대결 이벤트(Hit·Evade·Miss)가 아니면 None.</summary>
        public static DuelOutcome OutcomeOf(BattleEventKind kind, int detail)
        {
            switch (kind)
            {
                case BattleEventKind.Hit:
                    return detail == (int)BattleDetail.Counter ? DuelOutcome.Counter : DuelOutcome.Strike;
                case BattleEventKind.Evade:
                    return DuelOutcome.Evade;
                case BattleEventKind.Miss:
                    return DuelOutcome.Miss;
            }
            return DuelOutcome.None;
        }

        public static bool IsCritical(int level)
        {
            return level == CriticalLevel;
        }

        /// <summary>히트스톱 실시간 길이(초). 타격 결과만. 빠른 판정은 절반. ReduceFlash 면 0.</summary>
        public static float HitStop(DuelOutcome o, bool critical, bool fast, bool reduceFlash)
        {
            if (reduceFlash || (o != DuelOutcome.Strike && o != DuelOutcome.Counter))
            {
                return 0f;
            }
            float s = critical || o == DuelOutcome.Counter ? CritHitStop : NormalHitStop;
            return fast ? s * 0.5f : s;
        }

        /// <summary>
        /// 카메라 기울기(도, z 회전). 프로필 RotateDeg 의 0.6배, 최소 2. 타격·반격 승만, 공격 쪽이 아군이면 음수(시계 방향).
        /// 반격은 반대 방향으로 뒤집어 "맞받아침"을 보인다. ReduceFlash 면 0.
        /// </summary>
        public static float CameraTilt(DuelOutcome o, int profileDeg, bool attackerIsAlly, bool reduceFlash)
        {
            if (reduceFlash || (o != DuelOutcome.Strike && o != DuelOutcome.Counter))
            {
                return 0f;
            }
            float mag = Math.Max(2f, profileDeg * 0.6f);
            float sign = attackerIsAlly ? -1f : 1f;
            return o == DuelOutcome.Counter ? -sign * mag : sign * mag;
        }

        /// <summary>승자 몸 기울기(도). 승자가 공격 쪽이면 앞으로, 방어 쪽이면 뒤로 젖힌다. ReduceFlash 면 0.</summary>
        public static float WinnerTilt(DuelOutcome o, bool winnerIsAlly, bool reduceFlash)
        {
            if (reduceFlash || o == DuelOutcome.None)
            {
                return 0f;
            }
            float mag = o == DuelOutcome.Evade ? 8f : o == DuelOutcome.Miss ? 0f : 6f;
            return winnerIsAlly ? -mag : mag;
        }
    }
}
