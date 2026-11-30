namespace SCoW.Core.Rules
{
    /// <summary>
    /// 한 인물의 9부위 상태. 값이 바뀔 때마다 정규화한다(팔 Lost => 같은 쪽 손 Lost, 혀 Crippled => Hurt,
    /// 동료는 Lost 불가, 둘째 눈 Lost 불가). 순수 C#, 저장은 GameState 키로 재구성한다(L1).
    /// </summary>
    public sealed class LimbSet
    {
        private readonly LimbState[] _state = new LimbState[LimbDefs.PartCount];
        private readonly int[] _since = new int[LimbDefs.PartCount];
        private readonly bool[] _perm = new bool[LimbDefs.PartCount];
        private readonly bool[] _untreated = new bool[LimbDefs.PartCount];
        private readonly bool[] _aided = new bool[LimbDefs.PartCount];
        private readonly LimbAid[] _aid = new LimbAid[LimbDefs.PartCount];

        /// <summary>true 면 Lost 불가(Crippled 상한), 눈·혀 굴림 제외.</summary>
        public bool IsParty;
        /// <summary>limb.item.crutch</summary>
        public bool HasCrutch { get; set; }
        /// <summary>limb.item.wheelchair</summary>
        public bool HasWheelchair { get; set; }

        public LimbState Get(LimbPart p)
        {
            return _state[(int)p];
        }

        /// <summary>9부위 단계가 모두 같은가(토스트 증분 비교용, 할당 없음). null 은 다른 것으로 본다.</summary>
        public bool SameStates(LimbSet other)
        {
            if (other == null)
            {
                return false;
            }
            for (int i = 0; i < LimbDefs.PartCount; i++)
            {
                if (_state[i] != other._state[i])
                {
                    return false;
                }
            }
            return true;
        }

        public bool IsPerm(LimbPart p)
        {
            return _perm[(int)p];
        }

        public bool IsUntreated(LimbPart p)
        {
            return _untreated[(int)p];
        }

        /// <summary>이 부위에 응급처치로 Hurt 회복 시간을 이미 줄였는가(저장하지 않는 보조 표시, 단계가 바뀌면 지워진다).</summary>
        public bool IsAided(LimbPart p)
        {
            return _aided[(int)p];
        }

        /// <summary>마지막 악화 timeCount.</summary>
        public int SinceTime(LimbPart p)
        {
            return _since[(int)p];
        }

        public LimbAid AidOf(LimbPart p)
        {
            return _aid[(int)p];
        }

        /// <summary>
        /// 테스트·로드·Apply 용. 정규화 뒤 저장되며, since = timeCount, Untreated = (Crippled), Perm = false 로 시작한다.
        /// 로드 코드는 이 호출 뒤에 SetPerm/SetUntreated 로 덮어쓴다.
        /// </summary>
        public void Set(LimbPart p, LimbState s, int timeCount)
        {
            int i = (int)p;
            s = Clamp(p, s);
            _state[i] = s;
            _since[i] = timeCount;
            _perm[i] = false;
            _untreated[i] = s == LimbState.Crippled;
            _aided[i] = false;
            NormalizeCascade();
        }

        public void SetSince(LimbPart p, int timeCount)
        {
            _since[(int)p] = timeCount;
        }

        public void SetPerm(LimbPart p, bool perm)
        {
            _perm[(int)p] = perm;
        }

        public void SetUntreated(LimbPart p, bool untreated)
        {
            _untreated[(int)p] = untreated;
        }

        public void SetAided(LimbPart p, bool aided)
        {
            _aided[(int)p] = aided;
        }

        public void SetAid(LimbPart p, LimbAid aid)
        {
            _aid[(int)p] = aid;
        }

        /// <summary>손·팔 모두 Crippled 미만인 쪽 수(0~2).</summary>
        public int UsableHands
        {
            get
            {
                int n = 0;
                if (SideUsable(LimbPart.HandR, LimbPart.ArmR))
                {
                    n++;
                }
                if (SideUsable(LimbPart.HandL, LimbPart.ArmL))
                {
                    n++;
                }
                return n;
            }
        }

        public bool SideUsable(LimbPart hand, LimbPart arm)
        {
            return Get(hand) < LimbState.Crippled && Get(arm) < LimbState.Crippled;
        }

        public LimbSet Clone()
        {
            LimbSet c = new LimbSet();
            c.IsParty = IsParty;
            c.HasCrutch = HasCrutch;
            c.HasWheelchair = HasWheelchair;
            for (int i = 0; i < LimbDefs.PartCount; i++)
            {
                c._state[i] = _state[i];
                c._since[i] = _since[i];
                c._perm[i] = _perm[i];
                c._untreated[i] = _untreated[i];
                c._aided[i] = _aided[i];
                c._aid[i] = _aid[i];
            }
            return c;
        }

        /// <summary>
        /// 저장값 일괄 로드. 배열은 LimbPart 순서(길이 PartCount), null 이면 기본값(Sound·0·false·None).
        /// 부위 순서대로 Clamp(혀 Crippled, 동료 Lost, 둘째 눈 Lost 보정)한 뒤 팔 Lost => 손 Lost 를 적용하고,
        /// 그 다음에 Perm/Untreated 를 얹는다(Sound 는 두 표시를 무시, 연쇄로 Lost 가 된 손은 표시 없음). 배열 입력 순서와 무관.
        /// </summary>
        public void LoadAll(LimbState[] states, int[] since, bool[] perm, bool[] untreated, LimbAid[] aid)
        {
            for (int i = 0; i < LimbDefs.PartCount; i++)
            {
                _state[i] = LimbState.Sound;
                _since[i] = 0;
                _perm[i] = false;
                _untreated[i] = false;
                _aided[i] = false;
                _aid[i] = LimbAid.None;
            }
            for (int i = 0; i < LimbDefs.PartCount; i++)
            {
                LimbState s = states != null && i < states.Length ? states[i] : LimbState.Sound;
                if (s < LimbState.Sound || s > LimbState.Lost)
                {
                    s = LimbState.Sound;
                }
                _state[i] = Clamp((LimbPart)i, s);
                _since[i] = since != null && i < since.Length ? since[i] : 0;
                _aid[i] = aid != null && i < aid.Length ? aid[i] : LimbAid.None;
            }
            bool cascadedR = _state[(int)LimbPart.ArmR] == LimbState.Lost && _state[(int)LimbPart.HandR] != LimbState.Lost;
            bool cascadedL = _state[(int)LimbPart.ArmL] == LimbState.Lost && _state[(int)LimbPart.HandL] != LimbState.Lost;
            NormalizeCascade();
            for (int i = 0; i < LimbDefs.PartCount; i++)
            {
                bool cascaded = (i == (int)LimbPart.HandR && cascadedR) || (i == (int)LimbPart.HandL && cascadedL);
                if (_state[i] == LimbState.Sound || cascaded)
                {
                    continue;
                }
                _perm[i] = perm != null && i < perm.Length && perm[i];
                _untreated[i] = untreated != null && i < untreated.Length && untreated[i];
            }
        }

        /// <summary>로드 직후 호출하는 정규화(팔 Lost => 같은 쪽 손 Lost).</summary>
        public void Normalize()
        {
            NormalizeCascade();
        }

        public static LimbPart OtherEye(LimbPart eye)
        {
            return eye == LimbPart.EyeR ? LimbPart.EyeL : LimbPart.EyeR;
        }

        private LimbState Clamp(LimbPart p, LimbState s)
        {
            if (p == LimbPart.Tongue && s == LimbState.Crippled)
            {
                return LimbState.Hurt;
            }
            if (s == LimbState.Lost)
            {
                if (IsParty)
                {
                    return LimbState.Crippled;
                }
                if ((p == LimbPart.EyeR || p == LimbPart.EyeL) && Get(OtherEye(p)) == LimbState.Lost)
                {
                    return LimbState.Crippled;
                }
            }
            return s;
        }

        private void NormalizeCascade()
        {
            CascadeSide(LimbPart.ArmR, LimbPart.HandR);
            CascadeSide(LimbPart.ArmL, LimbPart.HandL);
        }

        private void CascadeSide(LimbPart arm, LimbPart hand)
        {
            if (_state[(int)arm] == LimbState.Lost && _state[(int)hand] != LimbState.Lost)
            {
                int h = (int)hand;
                _state[h] = LimbState.Lost;
                _since[h] = _since[(int)arm];
                _perm[h] = false;
                _untreated[h] = false;
                _aided[h] = false;
            }
        }
    }
}
