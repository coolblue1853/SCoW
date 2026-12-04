namespace SCoW.Core.Rules
{
    /// <summary>적 의도 종류(GP-5, 표시용). 행동(ActionKind)을 아이콘 단위로 묶은 것.</summary>
    public enum IntentKind { Attack, Poison, Gaze, Guard, Special }

    /// <summary>적 의도 한 건(표시 전 원본). 난이도 가림은 EnemyIntentRules.Mask 가 한다.</summary>
    public readonly struct EnemyIntentView
    {
        public readonly IntentKind Kind;
        /// <summary>대상 아군 칸(0~2).</summary>
        public readonly int TargetRank;
        public readonly int MinDmg;
        public readonly int MaxDmg;
        /// <summary>조준(머리)으로 취소할 수 있는 준비 행동인가(시선 공격 + 머리 부위 있음).</summary>
        public readonly bool Cancelable;

        public EnemyIntentView(IntentKind kind, int targetRank, int minDmg, int maxDmg, bool cancelable)
        {
            Kind = kind;
            TargetRank = targetRank;
            MinDmg = minDmg;
            MaxDmg = maxDmg;
            Cancelable = cancelable;
        }
    }

    /// <summary>의도 공개 수준(설정 battle.intentLevel = SettingsData.BattleIntentLevel, Q-GP-3 임시 가정).</summary>
    public static class IntentLevel
    {
        /// <summary>끔: 현행처럼 숨김.</summary>
        public const int Off = 0;
        /// <summary>어려움: 종류만.</summary>
        public const int KindOnly = 1;
        /// <summary>보통: 종류 + 대상 칸.</summary>
        public const int KindTarget = 2;
        /// <summary>쉬움: 종류 + 대상 + 피해 구간.</summary>
        public const int Full = 3;
        public const int Default = KindTarget;
        public const int Count = 4;

        public static int Clamp(int level)
        {
            return level < Off || level >= Count ? Default : level;
        }

        public static bool ShowsKind(int level) { return Clamp(level) >= KindOnly; }
        public static bool ShowsTarget(int level) { return Clamp(level) >= KindTarget; }
        public static bool ShowsDamage(int level) { return Clamp(level) >= Full; }
    }

    /// <summary>적 의도 변환 규칙(순수, 난수 없음).</summary>
    public static class EnemyIntentRules
    {
        /// <summary>시선 공격 SAN 손실 구간(SanCheck.RollLoss: 5 또는 10).</summary>
        public const int GazeMin = 5;
        public const int GazeMax = 10;

        public static IntentKind KindOf(ActionKind kind)
        {
            switch (kind)
            {
                case ActionKind.SanAttack: return IntentKind.Gaze;
                case ActionKind.PoisonAttack: return IntentKind.Poison;
                case ActionKind.Guard: return IntentKind.Guard;
                case ActionKind.Special: return IntentKind.Special;
                default: return IntentKind.Attack;
            }
        }

        /// <summary>계획된 지시를 표시용으로 바꾼다. 일반 공격은 EnemyDef.AttackDamage 구간, 시선은 SAN 손실 구간, 독은 0.</summary>
        public static EnemyIntentView ViewOf(EnemyUnit enemy, BattleCommand cmd)
        {
            IntentKind kind = KindOf(cmd.Kind);
            int min = 0;
            int max = 0;
            if (kind == IntentKind.Attack)
            {
                min = enemy.State.Def.AttackDamage.Min;
                max = enemy.State.Def.AttackDamage.Max;
            }
            else if (kind == IntentKind.Gaze)
            {
                min = GazeMin;
                max = GazeMax;
            }
            bool cancelable = kind == IntentKind.Gaze && enemy.State.Def.Parts != null && System.Array.IndexOf(enemy.State.Def.Parts, EnemyPart.Head) >= 0;
            return new EnemyIntentView(kind, cmd.TargetRank, min, max, cancelable);
        }

        /// <summary>설정 수준에 맞는 한 줄 설명(툴팁, 임시 영문. TODO(I2): GP_Intent_*). 숨김이면 빈 문자열.</summary>
        public static string Describe(EnemyIntentView v, int level)
        {
            if (!IntentLevel.ShowsKind(level))
            {
                return string.Empty;
            }
            string text;
            switch (v.Kind)
            {
                case IntentKind.Gaze: text = "Intent: Gaze (SAN)"; break;
                case IntentKind.Poison: text = "Intent: Poison"; break;
                case IntentKind.Guard: text = "Intent: Guard"; break;
                case IntentKind.Special: text = "Intent: Special"; break;
                default: text = "Intent: Attack"; break;
            }
            if (IntentLevel.ShowsTarget(level))
            {
                text += " -> " + RankName(v.TargetRank);
            }
            if (IntentLevel.ShowsDamage(level) && v.MaxDmg > 0)
            {
                text += v.Kind == IntentKind.Gaze ? " SAN " : " dmg ";
                text += v.MinDmg == v.MaxDmg ? v.MinDmg.ToString() : v.MinDmg + "-" + v.MaxDmg;
            }
            if (v.Cancelable)
            {
                text += "\n(Aim at the head to stop it)";
            }
            return text;
        }

        /// <summary>아이콘 대용 짧은 글자(머리 위 표시).</summary>
        public static string Badge(EnemyIntentView v, int level)
        {
            if (!IntentLevel.ShowsKind(level))
            {
                return string.Empty;
            }
            string k;
            switch (v.Kind)
            {
                case IntentKind.Gaze: k = "EYE"; break;
                case IntentKind.Poison: k = "PSN"; break;
                case IntentKind.Guard: k = "DEF"; break;
                case IntentKind.Special: k = "SPC"; break;
                default: k = "ATK"; break;
            }
            return IntentLevel.ShowsTarget(level) ? k + " >" + (v.TargetRank + 1) : k;
        }

        private static string RankName(int rank)
        {
            return rank == 0 ? "front" : (rank == 1 ? "middle" : "back");
        }
    }
}
