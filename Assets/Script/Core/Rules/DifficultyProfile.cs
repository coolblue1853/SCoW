namespace SCoW.Core.Rules
{
    /// <summary>
    /// 난이도 프리셋 수치 표(GP-8, GameplayGap 4-4·5-3, Q-GP-13 임시 가정). 0 이야기 / 1 표준(= 출시판 수치 그대로) / 2 도전.
    /// 표준은 항등이라 시드 골든이 변하지 않는다. 현재 값은 설정 로드·저장 때 SettingsService 가 Active 로 꽂는다(정적, 게임 전체 한 값).
    /// </summary>
    public sealed class DifficultyProfile
    {
        public const int Count = 3;
        public const int StandardIndex = 1;

        public readonly int Index;
        /// <summary>기능 판정(Skill) 목표치에 더하는 값. Rollet 이 성장 보너스와 함께 더한다.</summary>
        public readonly int RollBonus;
        /// <summary>행운 소모 상한(판정당).</summary>
        public readonly int LuckCap;
        /// <summary>적 HP 비율(%). EnemyState.Roll 에서 난수를 쓴 뒤 곱해 난수열은 그대로.</summary>
        public readonly int EnemyHpPercent;
        /// <summary>SAN 손실 비율(%). 시선 공격·동료 SAN 판정 손실에 곱한다.</summary>
        public readonly int SanLossPercent;

        private DifficultyProfile(int index, int rollBonus, int luckCap, int enemyHpPercent, int sanLossPercent)
        {
            Index = index;
            RollBonus = rollBonus;
            LuckCap = luckCap;
            EnemyHpPercent = enemyHpPercent;
            SanLossPercent = sanLossPercent;
        }

        private static readonly DifficultyProfile[] Table =
        {
            new DifficultyProfile(0, 5, SkillCheck.MaxLuckSpend, 70, 75),
            new DifficultyProfile(StandardIndex, 0, SkillCheck.MaxLuckSpend, 100, 100),
            new DifficultyProfile(2, 0, 15, 120, 125),
        };

        private static DifficultyProfile _active;

        /// <summary>현재 적용 중인 프로필. 지정하지 않았거나 null 을 넣으면 표준.</summary>
        public static DifficultyProfile Active
        {
            get { return _active ?? Table[StandardIndex]; }
            set { _active = value; }
        }

        /// <summary>범위를 벗어난 번호는 표준.</summary>
        public static DifficultyProfile For(int index)
        {
            return index < 0 || index >= Count ? Table[StandardIndex] : Table[index];
        }

        public int ScaleEnemyHp(int hp)
        {
            return EnemyHpPercent == 100 ? hp : Percent(hp, EnemyHpPercent, 1);
        }

        public int ScaleSanLoss(int loss)
        {
            return SanLossPercent == 100 || loss <= 0 ? loss : Percent(loss, SanLossPercent, 1);
        }

        private static int Percent(int v, int pct, int min)
        {
            if (v <= 0)
            {
                return v;
            }
            int r = (v * pct + 50) / 100;
            return r < min ? min : r;
        }
    }
}
