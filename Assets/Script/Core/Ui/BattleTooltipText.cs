using System.Collections.Generic;
using System.Text;
using SCoW.Core.Rules;

namespace SCoW.Core.Ui
{
    /// <summary>
    /// 전투 툴팁 글(UX-11, 임시 영문). 순수 C#. TODO(I2): 문구를 I2 키로 옮긴다.
    /// 적에게 포커스하면 선택한 공격의 예상 성공률(룰렛과 같은 SkillCheck.SuccessPercent)을 한 줄 덧붙인다.
    /// </summary>
    public static class BattleTooltipText
    {
        public static string UnitName(IBattleUnit u)
        {
            PartyMember m = u as PartyMember;
            if (m != null)
            {
                return m.IsLeader ? "Fabian" : m.DisplayName;
            }
            EnemyUnit e = u as EnemyUnit;
            if (e != null)
            {
                return e.State.Def.Kind == EnemyKind.DeepOne ? "Deep One" : "Hybrid";
            }
            return u == null ? string.Empty : u.Id;
        }

        public static string StatusLabel(IBattleUnit u)
        {
            PartyMember m = u as PartyMember;
            if (m == null)
            {
                return string.Empty;
            }
            switch (m.Status)
            {
                case UnitStatus.Downed: return "Down (" + m.DownedCountdown + ")";
                case UnitStatus.Stable: return "Stable";
                case UnitStatus.Fallen: return "Fallen";
                case UnitStatus.Broken: return "Broken";
                case UnitStatus.Recovering: return "Recovering";
            }
            // 상태이상(중독·공황·약화)은 패널의 칩과 툴팁이 따로 보인다(GP-6). 여기는 방어 태세만.
            return m.Guarding ? "Guard" : string.Empty;
        }

        /// <summary>상태이상 칩 글자(3자). 지속 턴을 뒤에 붙인다.</summary>
        public static string EffectChip(StatusEffect fx)
        {
            string tag = fx.Kind == StatusKind.Poison ? "PSN" : (fx.Kind == StatusKind.Panic ? "PNC" : "WEK");
            return tag + " " + fx.Turns;
        }

        /// <summary>툴팁에 덧붙일 아군 상태 줄들(스트레스 구간 + 상태이상 이름·설명). 안정이고 상태이상이 없으면 빈 문자열.</summary>
        public static string EffectLines(IBattleUnit u)
        {
            PartyMember m = u as PartyMember;
            if (m == null)
            {
                return string.Empty;
            }
            StringBuilder sb = new StringBuilder();
            StressTier tier = StressRules.TierOf(m.San, m.MaxSan);
            if (tier != StressTier.Stable)
            {
                sb.Append("Stress: ").Append(StressRules.Label(tier)).Append(" - ").Append(StressRules.Tip(tier));
            }
            List<StatusEffect> list = StatusRules.Of(m);
            for (int i = 0; i < list.Count; i++)
            {
                if (sb.Length > 0)
                {
                    sb.Append('\n');
                }
                string name = list[i].Kind == StatusKind.Panic ? "Panic (" + m.Bout + ")" : StatusRules.Label(list[i].Kind);
                sb.Append(name).Append(' ').Append(list[i].Turns).Append(": ").Append(StatusRules.Tip(list[i].Kind));
            }
            if (m.ResolveCharge)
            {
                sb.Append(sb.Length > 0 ? "\n" : string.Empty).Append("Resolve: next action has a bonus die.");
            }
            return sb.ToString();
        }

        public static string Vitals(IBattleUnit u)
        {
            PartyMember m = u as PartyMember;
            if (m != null)
            {
                return "HP " + m.Hp + "/" + m.MaxHp + "\nSAN " + m.San + "/" + m.MaxSan;
            }
            EnemyUnit e = u as EnemyUnit;
            return e == null ? string.Empty : "HP " + e.State.NowHp + "/" + e.State.FullHp;
        }

        /// <summary>유닛 툴팁. preview 가 Valid 면 마지막 줄에 예상 성공률·피해 범위를 적는다.</summary>
        public static string ForUnit(IBattleUnit u, AttackPreview preview = default, string extraLine = null)
        {
            if (u == null)
            {
                return string.Empty;
            }
            StringBuilder sb = new StringBuilder();
            sb.Append(UnitName(u));
            string status = StatusLabel(u);
            if (status.Length > 0)
            {
                sb.Append("  [").Append(status).Append(']');
            }
            sb.Append('\n').Append(Vitals(u));
            string effects = EffectLines(u);
            if (effects.Length > 0)
            {
                sb.Append('\n').Append(effects);
            }
            if (!string.IsNullOrEmpty(extraLine))
            {
                sb.Append('\n').Append(extraLine);
            }
            if (preview.Valid)
            {
                sb.Append("\nHit chance: ").Append(preview.Percent).Append('%');
                if (preview.Condition == SCoW.Core.Rules.Condition.Worst)
                {
                    sb.Append(" (penalty)");
                }
                else if (preview.Condition == SCoW.Core.Rules.Condition.Best)
                {
                    sb.Append(" (bonus)");
                }
                sb.Append("\nDamage: ").Append(preview.MinDamage).Append('-').Append(preview.MaxDamage);
            }
            return sb.ToString();
        }

        /// <summary>
        /// 앵커 오른쪽 옆에 툴팁을 둔다(BATTLE-UI-1: 세로 메뉴에서 아래 항목을 가리지 않게). 오른쪽이 모자라면 왼쪽, 세로는 앵커 위끝에 맞추고 화면 안으로 넣는다.
        /// </summary>
        public static void PlaceBeside(float anchorLeft, float anchorRight, float anchorTop, float width, float height, float screenW, float screenH,
            out float x, out float y)
        {
            const float gap = 12f;
            x = anchorRight + gap;
            if (x + width > screenW)
            {
                x = anchorLeft - gap - width;
            }
            if (x < 0f)
            {
                x = 0f;
            }
            y = anchorTop - height;
            if (y + height > screenH)
            {
                y = screenH - height;
            }
            if (y < 0f)
            {
                y = 0f;
            }
        }

        /// <summary>툴팁 상자를 화면 안으로 넣는다(좌하단 기준 좌표, 앵커 아래쪽 우선, 넘치면 위쪽).</summary>
        public static void Place(float anchorX, float anchorTop, float anchorBottom, float width, float height, float screenW, float screenH,
            out float x, out float y)
        {
            x = anchorX - width * 0.5f;
            if (x + width > screenW)
            {
                x = screenW - width;
            }
            if (x < 0f)
            {
                x = 0f;
            }
            y = anchorBottom - height;
            if (y < 0f)
            {
                y = anchorTop;
            }
            if (y + height > screenH)
            {
                y = screenH - height;
            }
        }
    }
}
