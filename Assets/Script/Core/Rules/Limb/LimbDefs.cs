namespace SCoW.Core.Rules
{
    /// <summary>LimbLoss.md 의 수치 표(전부 초안, 플레이테스트 조정 대상). 규칙 코드에 숫자를 흩뿌리지 않고 여기 둔다.</summary>
    public static class LimbDefs
    {
        public const int PartCount = 9;

        /// <summary>가중치 굴림 재굴림 최대 횟수(1-2절).</summary>
        public const int MaxRerolls = 3;

        /// <summary>Hurt 는 이 타임카운트가 지나면 Sound(2-6).</summary>
        public const int HurtRecoverTime = 4;

        /// <summary>Crippled 가 Untreated 로 이 타임카운트가 지나면 영구 고착(2-6).</summary>
        public const int PermTime = 8;

        /// <summary>응급처치 성공 시 Hurt 회복 시간 절반(4 -> 2): since 를 이만큼 앞당긴다.</summary>
        public const int FirstAidHurtShift = 2;

        // 피격 부위 가중치(1-2, 순서 = LimbPart, 합 100)
        public static readonly int[] DefaultWeights = { 12, 12, 14, 14, 17, 17, 5, 5, 4 };
        public static readonly int[] ClawWeights = { 16, 16, 16, 16, 10, 10, 6, 6, 4 };
        public static readonly int[] ThrownWeights = { 8, 8, 8, 8, 10, 10, 18, 18, 12 };

        /// <summary>공격 종류별 가중치 덮어쓰기(1-2). 일반 공격은 적 데이터(EnemyDef.LimbWeights)를 쓴다.</summary>
        public static int[] WeightsFor(LimbAttackKind kind, int[] enemyWeights)
        {
            switch (kind)
            {
                case LimbAttackKind.Claw: return ClawWeights;
                case LimbAttackKind.Thrown: return ThrownWeights;
                default: return enemyWeights != null && enemyWeights.Length == PartCount ? enemyWeights : DefaultWeights;
            }
        }

        // 단계별 능력 보정(2-2). 인덱스 = LimbState. 혀 Crippled 는 없는 단계라 0.
        public static readonly int[] HandMod = { 0, -5, -10, -25 };
        public static readonly int[] ArmMod = { 0, -5, -15, -15 };
        public static readonly int[] LegMod = { 0, -5, -15, -30 };
        public static readonly int[] EyeMod = { 0, -5, -10, -20 };
        public static readonly int[] TongueMod = { 0, -10, 0, -30 };

        public const int HookHandLostMod = -15;
        public const int WoodHandLostMod = -22;
        public const int HookTwoHandedSupportMod = -10;
        public const int PegLegLostMod = -15;
        public const int LegSumFloor = -50;
        public const int EyeSumFloor = -30;
        /// <summary>한 손 행동에서 양쪽 모두 Crippled 이상일 때 추가.</summary>
        public const int BothSidesCrippledExtra = -10;

        // 이동(2-3)
        public const float SpeedB = 0.70f;
        public const float SpeedA = 0.85f;
        public const float SpeedPeg = 0.85f;
        public const float SpeedC = 0.40f;
        public const float SpeedW = 0.75f;
        public const float SpeedFloor = 0.50f;
        public const float WalkSlowMulA = 0.8f;

        /// <summary>다리 계수. 인덱스 = LimbState(Lost 는 쓰지 않음).</summary>
        public static readonly float[] LegCoef = { 1.0f, 0.95f, 0.85f, 0f };

        /// <summary>무기 손 수(2-3): 0 맨손/무기 없음, 1 한 손(단검·권총·리볼버·던지기), 2 양손(소총·산탄·도끼·배트).</summary>
        public static int WeaponHands(string weapon)
        {
            switch (weapon)
            {
                case "Dagger":
                case "SmallPistol":
                case "Revolver":
                case "Rock":
                case "Molotov":
                    return 1;
                case "Rifle":
                case "Shotgun":
                case "Axe":
                case "Bat":
                    return 2;
                default:
                    return 0;
            }
        }

        // SAN 충격(2-5): (성공, 실패)
        public const int CrippledShockSuccess = 0;
        public const int CrippledShockFail = 5;
        public const int LostShockSuccess = 5;
        public const int LostShockFail = 10;
    }
}
