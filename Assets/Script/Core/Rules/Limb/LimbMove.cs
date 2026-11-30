namespace SCoW.Core.Rules
{
    /// <summary>이동 모드 한 벌(2-3 표). 월드 속도·달리기·교환·도주의 단일 출처.</summary>
    public readonly struct MoveProfile
    {
        public readonly LegMode Mode;
        public readonly float SpeedFactor;
        public readonly bool CanRun;
        public readonly bool HasFastWalk;
        public readonly bool CanSwap;
        public readonly bool CanFlee;
        /// <summary>A: 0.8, 그 외 1.0.</summary>
        public readonly float WalkSlowMul;

        public MoveProfile(LegMode mode, float speedFactor, bool canRun, bool hasFastWalk, bool canSwap, bool canFlee, float walkSlowMul)
        {
            Mode = mode;
            SpeedFactor = speedFactor;
            CanRun = canRun;
            HasFastWalk = hasFastWalk;
            CanSwap = canSwap;
            CanFlee = canFlee;
            WalkSlowMul = walkSlowMul;
        }
    }

    public static partial class LimbRules
    {
        /// <summary>이동 모드·속도 계수. 다리 Lost 수와 목발·휠체어·의족으로 정한다.</summary>
        public static MoveProfile Move(LimbSet set)
        {
            bool lostR = set.Get(LimbPart.LegR) == LimbState.Lost;
            bool lostL = set.Get(LimbPart.LegL) == LimbState.Lost;
            if (lostR && lostL)
            {
                return set.HasWheelchair
                    ? new MoveProfile(LegMode.W, LimbDefs.SpeedW, false, false, true, true, 1f)
                    : new MoveProfile(LegMode.C, LimbDefs.SpeedC, false, false, false, false, 1f);
            }
            if (lostR || lostL)
            {
                return MoveOneLeg(set, lostR ? LimbPart.LegL : LimbPart.LegR, lostR ? LimbPart.LegR : LimbPart.LegL);
            }
            float f = LegCoef(set, LimbPart.LegR) * LegCoef(set, LimbPart.LegL);
            if (set.HasCrutch)
            {
                f = 1f - (1f - f) * 0.5f;
            }
            return new MoveProfile(LegMode.Normal, ClampFloor(f), true, false, true, true, 1f);
        }

        /// <summary>Move(set).SpeedFactor 의 편의 래퍼.</summary>
        public static float SpeedFactor(LimbSet set)
        {
            return Move(set).SpeedFactor;
        }

        /// <summary>전투 게이지 속도는 감소분의 절반만: 1 - (1 - SpeedFactor) / 2.</summary>
        public static float GaugeFactor(LimbSet set)
        {
            return 1f - (1f - SpeedFactor(set)) * 0.5f;
        }

        /// <summary>
        /// 행동 가능 여부. 손 규칙(UsableHands, 양손 무기, 목발·휠체어 중 양손 불가, 갈고리 받침)과 교환·도주(Move).
        /// weaponHands: 0 맨손/무기 없음, 1 한 손, 2 양손. 손이 하나도 없으면 Guard·Swap·Run·Calm 만 가능.
        /// </summary>
        public static bool CanUse(LimbSet set, ActionKind kind, int weaponHands)
        {
            switch (kind)
            {
                case ActionKind.Guard:
                case ActionKind.Calm:
                case ActionKind.SanAttack:
                case ActionKind.PoisonAttack:
                    return true;
                case ActionKind.Swap:
                    return Move(set).CanSwap;
                case ActionKind.Run:
                    return Move(set).CanFlee;
                default:
                    return HandsOk(set, weaponHands);
            }
        }

        private static bool HandsOk(LimbSet set, int weaponHands)
        {
            int usable = set.UsableHands;
            if (usable == 0)
            {
                return false;
            }
            if (weaponHands < 2)
            {
                return true;
            }
            LegMode mode = Move(set).Mode;
            if (mode == LegMode.A || mode == LegMode.W)
            {
                return false;
            }
            if (usable == 2)
            {
                return true;
            }
            return HookSupports(set, LimbPart.HandR, LimbPart.ArmR) || HookSupports(set, LimbPart.HandL, LimbPart.ArmL);
        }

        private static MoveProfile MoveOneLeg(LimbSet set, LimbPart other, LimbPart lost)
        {
            float c = LegCoef(set, other);
            if (set.HasCrutch)
            {
                c = 1f - (1f - c) * 0.5f;
                return new MoveProfile(LegMode.A, ClampFloor(LimbDefs.SpeedA * c), false, true, true, true, LimbDefs.WalkSlowMulA);
            }
            float baseSpeed = set.AidOf(lost) == LimbAid.Peg ? LimbDefs.SpeedPeg : LimbDefs.SpeedB;
            return new MoveProfile(LegMode.B, ClampFloor(baseSpeed * c), false, false, false, false, 1f);
        }

        private static float LegCoef(LimbSet set, LimbPart leg)
        {
            return LimbDefs.LegCoef[(int)set.Get(leg)];
        }

        private static float ClampFloor(float f)
        {
            return f < LimbDefs.SpeedFloor ? LimbDefs.SpeedFloor : f;
        }
    }
}
