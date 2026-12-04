using System.Collections.Generic;

namespace SCoW.Core.Rules
{
    /// <summary>전투 상태이상 3종(GameplayGap.md 3-7). 쓰러짐은 상태이상이 아니라 UnitStatus. 저장하지 않는다(전투 중만).</summary>
    public enum StatusKind { Poison = 0, Panic = 1, Weakened = 2 }

    /// <summary>상태이상 한 칸의 읽기용 보기(표시·툴팁). 원본은 PartyMember 의 필드(Poison, Bout, Weakened).</summary>
    public readonly struct StatusEffect
    {
        public readonly StatusKind Kind;
        public readonly int Turns;

        public StatusEffect(StatusKind kind, int turns)
        {
            Kind = kind;
            Turns = turns;
        }
    }

    /// <summary>
    /// 상태이상 규칙. 중첩: 같은 종류는 지속만 갱신하고 누적하지 않는다. 동시에 최대 3종(종류가 3개뿐).
    /// 중독 = 차례 시작 1d2x5 피해 3틱(자연 소진). 공황 = 발작 BoutTurns 턴(진정으로 해소). 약화 = 보너스 다이스 -1, 2턴, 버티기로 해소.
    /// 약화 턴은 자기 행동을 끝낼 때(또는 발작으로 차례를 넘길 때) 1 줄어든다.
    /// </summary>
    public static class StatusRules
    {
        public const int WeakenedTurns = 2;
        public const int MaxEffects = 3;

        public static List<StatusEffect> Of(PartyMember m)
        {
            List<StatusEffect> list = new List<StatusEffect>(MaxEffects);
            if (m == null)
            {
                return list;
            }
            if (m.Poison > 0)
            {
                list.Add(new StatusEffect(StatusKind.Poison, m.Poison));
            }
            if (m.Bout != BoutKind.None)
            {
                list.Add(new StatusEffect(StatusKind.Panic, m.BoutTurns));
            }
            if (m.Weakened > 0)
            {
                list.Add(new StatusEffect(StatusKind.Weakened, m.Weakened));
            }
            return list;
        }

        /// <summary>약화를 건다(중첩 없음, 지속만 갱신). 이미 최대 지속이면 false.</summary>
        public static bool ApplyWeakened(PartyMember m)
        {
            if (m.Weakened >= WeakenedTurns)
            {
                return false;
            }
            m.Weakened = WeakenedTurns;
            return true;
        }

        /// <summary>자기 행동을 마칠 때 약화 한 턴 소진. 풀리면 true.</summary>
        public static bool TickWeakened(PartyMember m)
        {
            if (m.Weakened <= 0)
            {
                return false;
            }
            m.Weakened--;
            return m.Weakened == 0;
        }

        /// <summary>보너스 다이스 순합 보정: 약화 -1, 결의 +1.</summary>
        public static int NetBonus(PartyMember m)
        {
            return (m.ResolveCharge ? 1 : 0) - (m.Weakened > 0 ? 1 : 0);
        }

        public static string Label(StatusKind kind)
        {
            switch (kind)
            {
                case StatusKind.Poison: return "Poison";
                case StatusKind.Panic: return "Panic";
                default: return "Weak";
            }
        }

        public static string Tip(StatusKind kind)
        {
            switch (kind)
            {
                case StatusKind.Poison: return "Lose HP at the start of each turn. Wears off.";
                case StatusKind.Panic: return "Acts on its own. Calm them to end it.";
                default: return "Bonus die -1 on checks. Guard to shake it off.";
            }
        }
    }
}
