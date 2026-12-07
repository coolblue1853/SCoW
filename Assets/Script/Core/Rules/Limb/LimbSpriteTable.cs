namespace SCoW.Core.Rules
{
    /// <summary>스프라이트 세트 선택 결과(LimbLoss.md 5-3). Uncovered = 가려지지 않은(다시 보이는) 결손 수.</summary>
    public readonly struct LimbVisual
    {
        public readonly string SetKey;
        public readonly Gait Gait;
        public readonly bool Exact;
        public readonly int Uncovered;

        public LimbVisual(string setKey, Gait gait, bool exact, int uncovered)
        {
            SetKey = setKey;
            Gait = gait;
            Exact = exact;
            Uncovered = uncovered;
        }
    }

    /// <summary>
    /// 결손 상태 -> 통짜 스프라이트 세트 키(5-2 표는 데이터, 못 찾으면 5-3 대체 규칙).
    /// near/far(화면 가까운 쪽/먼 쪽) 와 R/L 의 대응은 이 클래스의 Near*/Far* 상수 한 곳에서만 정한다(Q-LIMB-16, 임시: near = 오른쪽).
    /// 끔 모드 처리는 View(호출자가 Off 면 호출하지 않는다).
    /// </summary>
    public static class LimbSpriteTable
    {
        // 스프라이트가 오른쪽을 볼 때의 near(화면 가까운 쪽) = 오른쪽. 왼쪽을 보면(flip) near 가 왼쪽이 된다(mirror).
        private const LimbPart NearArm = LimbPart.ArmR;
        private const LimbPart FarArm = LimbPart.ArmL;
        private const LimbPart NearHand = LimbPart.HandR;
        private const LimbPart FarHand = LimbPart.HandL;
        private const LimbPart NearLeg = LimbPart.LegR;
        private const LimbPart FarLeg = LimbPart.LegL;

        // 비트: 팔(근·원), 손(근·원), 다리(근·원)
        private const int ArmN = 1;
        private const int ArmF = 2;
        private const int HandN = 4;
        private const int HandF = 8;
        private const int LegN = 16;
        private const int LegF = 32;

        private const int GaitIdle = 1 << (int)Gait.Idle;
        private const int GaitWalk = 1 << (int)Gait.Walk;
        private const int GaitFast = 1 << (int)Gait.Fast;
        private const int GaitRun = 1 << (int)Gait.Run;

        private readonly struct Row
        {
            public readonly string Key;
            /// <summary>가린 부위 비트(팔을 가리면 같은 쪽 손도 가린 것으로 본다).</summary>
            public readonly int Covered;
            public readonly LegMode LegMode;
            public readonly int Gaits;

            public Row(string key, int covered, LegMode legMode, int gaits)
            {
                Key = key;
                LegMode = legMode;
                Gaits = gaits;
                int c = covered;
                if ((c & ArmN) != 0)
                {
                    c |= HandN;
                }
                if ((c & ArmF) != 0)
                {
                    c |= HandF;
                }
                Covered = c;
            }
        }

        /// <summary>5-2 표 순서(동점 처리 순서).</summary>
        private static readonly Row[] Rows =
        {
            new Row("Sound", 0, LegMode.Normal, GaitIdle | GaitWalk | GaitRun),
            new Row("ArmsOut", ArmN | ArmF, LegMode.Normal, GaitIdle | GaitWalk | GaitRun),
            new Row("ArmN", ArmN, LegMode.Normal, GaitIdle | GaitWalk | GaitRun),
            new Row("LegB_N", LegN, LegMode.B, GaitIdle | GaitWalk),
            new Row("LegB_F", LegF, LegMode.B, GaitIdle | GaitWalk),
            new Row("LegA_N", LegN, LegMode.A, GaitIdle | GaitWalk | GaitFast),
            new Row("LegA_F", LegF, LegMode.A, GaitIdle | GaitWalk | GaitFast),
            new Row("LegC", LegN | LegF, LegMode.C, GaitIdle | GaitWalk),
            new Row("LegW", LegN | LegF, LegMode.W, GaitIdle | GaitWalk),
            new Row("ArmLeg_B", ArmN | LegN, LegMode.B, GaitIdle | GaitWalk),
            new Row("HandLeg_B", HandN | LegN, LegMode.B, GaitIdle | GaitWalk),
            // 12-07 추가(기존 키·순서 불변, 뒤에만 덧붙임): 손 앞/뒤, 뒤팔, 뒤팔+뒤다리+목발
            new Row("HandN", HandN, LegMode.Normal, GaitIdle | GaitWalk | GaitRun),
            new Row("HandF", HandF, LegMode.Normal, GaitIdle | GaitWalk | GaitRun),
            new Row("ArmF", ArmF, LegMode.Normal, GaitIdle | GaitWalk | GaitRun),
            new Row("ArmLeg_A_F", ArmF | LegF, LegMode.A, GaitIdle | GaitWalk),
        };

        public static int SetCount
        {
            get { return Rows.Length; }
        }

        public static string SetKeyAt(int index)
        {
            return Rows[index].Key;
        }

        public static bool HasSet(string setKey)
        {
            for (int i = 0; i < Rows.Length; i++)
            {
                if (Rows[i].Key == setKey)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>요청 걸음 requested 에 맞는 세트와 걸음을 고른다. 5-3 규칙 1~5.</summary>
        public static LimbVisual ResolveVisual(LimbSet set, Gait requested)
        {
            return ResolveVisual(set, requested, false);
        }

        /// <summary>facingLeft(스프라이트를 flip 해 왼쪽을 봄)면 near 는 캐릭터의 왼쪽이다(Q-LIMB-16).</summary>
        public static LimbVisual ResolveVisual(LimbSet set, Gait requested, bool facingLeft)
        {
            int lostMask = LostMask(set, facingLeft);
            int unitMask = UnitMask(set, facingLeft);
            LegMode reqMode = (lostMask & (LegN | LegF)) == 0 ? LegMode.Normal : LimbRules.Move(set).Mode;
            int best = -1;
            int bestUncovered = 0;
            int bestLeg = 0;
            int bestArm = 0;
            int bestHand = 0;
            for (int i = 0; i < Rows.Length; i++)
            {
                Row row = Rows[i];
                int uncovered = PopCount(unitMask & ~row.Covered);
                int leg = LegPenalty(lostMask & (LegN | LegF), reqMode, row.Covered & (LegN | LegF), row.LegMode);
                int arm = PopCount(row.Covered & (ArmN | ArmF) & ~lostMask);
                int hand = PopCount(row.Covered & (HandN | HandF) & ~lostMask);
                if (best < 0 || IsBetter(uncovered, leg, arm, hand, bestUncovered, bestLeg, bestArm, bestHand))
                {
                    best = i;
                    bestUncovered = uncovered;
                    bestLeg = leg;
                    bestArm = arm;
                    bestHand = hand;
                }
            }
            bool exact = bestUncovered == 0 && bestLeg == 0 && bestArm == 0 && bestHand == 0;
            return new LimbVisual(Rows[best].Key, FitGait(Rows[best].Gaits, requested), exact, bestUncovered);
        }

        private static bool IsBetter(int u, int l, int a, int h, int bu, int bl, int ba, int bh)
        {
            if (u != bu)
            {
                return u < bu;
            }
            if (l != bl)
            {
                return l < bl;
            }
            if (a != ba)
            {
                return a < ba;
            }
            return h < bh;
        }

        /// <summary>결손으로 실제 사라진 부위 비트(팔 Lost 이면 손 Lost 도 포함).</summary>
        private static int LostMask(LimbSet set, bool mirror)
        {
            int m = 0;
            m |= Lost(set, mirror ? FarArm : NearArm) ? ArmN : 0;
            m |= Lost(set, mirror ? NearArm : FarArm) ? ArmF : 0;
            m |= Lost(set, mirror ? FarHand : NearHand) ? HandN : 0;
            m |= Lost(set, mirror ? NearHand : FarHand) ? HandF : 0;
            m |= Lost(set, mirror ? FarLeg : NearLeg) ? LegN : 0;
            m |= Lost(set, mirror ? NearLeg : FarLeg) ? LegF : 0;
            return m;
        }

        /// <summary>가려야 할 결손 단위: 팔 Lost 는 팔 하나(손 연쇄는 따로 세지 않음), 손만 Lost 면 손, 다리는 각각.</summary>
        private static int UnitMask(LimbSet set, bool mirror)
        {
            int m = LostMask(set, mirror);
            if ((m & ArmN) != 0)
            {
                m &= ~HandN;
            }
            if ((m & ArmF) != 0)
            {
                m &= ~HandF;
            }
            return m;
        }

        private static bool Lost(LimbSet set, LimbPart p)
        {
            return set.Get(p) == LimbState.Lost;
        }

        /// <summary>
        /// 0 = 같은 다리 그림, 1 = A->B·W->C 로 내려간 것(가장 가벼움), 그 외 = 무겁다(다리 수·모드 불일치).
        /// </summary>
        private static int LegPenalty(int reqLegs, LegMode reqMode, int candLegs, LegMode candMode)
        {
            if (reqLegs == candLegs)
            {
                if (reqMode == candMode)
                {
                    return 0;
                }
                if ((reqMode == LegMode.A && candMode == LegMode.B) || (reqMode == LegMode.W && candMode == LegMode.C))
                {
                    return 1;
                }
            }
            int penalty = 10 + 3 * PopCount(reqLegs ^ candLegs);
            return reqMode == candMode ? penalty : penalty + 1;
        }

        /// <summary>요청 걸음에서 달리기 -> 빠른 걷기 -> 걷기 -> 대기 순으로 내려가며 세트에 있는 걸음을 찾는다.</summary>
        private static Gait FitGait(int gaits, Gait requested)
        {
            for (int g = (int)requested; g > (int)Gait.Idle; g--)
            {
                if ((gaits & (1 << g)) != 0)
                {
                    return (Gait)g;
                }
            }
            return Gait.Idle;
        }

        public static int PopCount(int value)
        {
            uint v = unchecked((uint)value); // 음수도 32비트 패턴 그대로 센다(산술 시프트 무한 루프 방지)
            int n = 0;
            while (v != 0)
            {
                n += (int)(v & 1u);
                v >>= 1;
            }
            return n;
        }
    }
}
