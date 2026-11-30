using SCoW.Core.Rules;

namespace SCoW.Core.State
{
    /// <summary>신체 손상 세이브 키(LimbLoss.md 6절). 전부 GameState 의 Flags/Counters/Texts 에 얹는다(SaveCodec 변경 없음). 추가만 하고 바꾸지 않는다.</summary>
    public static class LimbKeys
    {
        public const string Mode = "limb.mode";
        public const string ItemCrutch = "limb.item.crutch";
        public const string ItemWheelchair = "limb.item.wheelchair";

        private static readonly string[] PartNames = { "handr", "handl", "armr", "arml", "legr", "legl", "eyer", "eyel", "tongue" };

        /// <summary>키에 쓰는 부위 이름(LimbPart 순서 고정).</summary>
        public static string PartName(LimbPart p) { return PartNames[(int)p]; }

        /// <summary>키에 쓰는 부위 이름(대소문자 무시)을 LimbPart 로. 모르는 이름은 false(이벤트 효과 파서가 쓴다).</summary>
        public static bool TryParsePart(string name, out LimbPart part)
        {
            part = LimbPart.HandR;
            if (string.IsNullOrEmpty(name))
            {
                return false;
            }
            for (int i = 0; i < PartNames.Length; i++)
            {
                if (string.Equals(PartNames[i], name, System.StringComparison.OrdinalIgnoreCase))
                {
                    part = (LimbPart)i;
                    return true;
                }
            }
            return false;
        }

        public static string Part(LimbPart p) { return "limb." + PartNames[(int)p]; }
        public static string Since(LimbPart p) { return "limb." + PartNames[(int)p] + ".since"; }
        public static string Perm(LimbPart p) { return "limb." + PartNames[(int)p] + ".perm"; }
        public static string Untreated(LimbPart p) { return "limb." + PartNames[(int)p] + ".untreated"; }
        /// <summary>응급처치로 Hurt 회복 시간을 이미 줄였다(L5 추가 키, Hurt 일 때만 기록).</summary>
        public static string Aided(LimbPart p) { return "limb." + PartNames[(int)p] + ".aided"; }
        public static string Aid(LimbPart p) { return "limb.aid." + PartNames[(int)p]; }
        public static string Seen(LimbPart p) { return "limb.seen." + PartNames[(int)p]; }

        /// <summary>동료 부위(손·팔·다리만, 값은 LimbState 정수).</summary>
        public static string Party(string id, LimbPart p) { return PartyKeys.Prefix + id + ".limb." + PartNames[(int)p]; }

        /// <summary>소품 ID 문자열(저장용). None 은 빈 문자열.</summary>
        public static string AidId(LimbAid a)
        {
            switch (a)
            {
                case LimbAid.Hook: return "hook";
                case LimbAid.WoodHand: return "woodhand";
                case LimbAid.Peg: return "peg";
                case LimbAid.Patch: return "patch";
                default: return string.Empty;
            }
        }

        /// <summary>소품 ID 해석. 모르는 값은 None.</summary>
        public static LimbAid ParseAid(string id)
        {
            switch (id)
            {
                case "hook": return LimbAid.Hook;
                case "woodhand": return LimbAid.WoodHand;
                case "peg": return LimbAid.Peg;
                case "patch": return LimbAid.Patch;
                default: return LimbAid.None;
            }
        }
    }

    /// <summary>GameState 위의 신체 손상 읽기·쓰기. 키가 없는 구세이브는 끔 모드·전부 Sound·소품 없음으로 읽힌다.
    /// LimbSet 은 저장 사본이 아니라 로드 때마다 키에서 재구성한다(정규화는 LimbSet.LoadAll).</summary>
    public static class LimbStore
    {
        /// <summary>동료가 저장하는 부위(손·팔·다리, Party.md/LimbLoss.md 2-7).</summary>
        private static readonly LimbPart[] PartyParts =
        {
            LimbPart.HandR, LimbPart.HandL, LimbPart.ArmR, LimbPart.ArmL, LimbPart.LegR, LimbPart.LegL,
        };

        /// <summary>모드. 없거나 범위 밖 값은 끔.</summary>
        public static LimbMode GetMode(GameState s)
        {
            int v = s.GetCounter(LimbKeys.Mode);
            return v == (int)LimbMode.Standard || v == (int)LimbMode.Mild ? (LimbMode)v : LimbMode.Off;
        }

        public static void SetMode(GameState s, LimbMode mode)
        {
            s.SetCounter(LimbKeys.Mode, (int)mode);
        }

        /// <summary>파비안(주인공)의 LimbSet 재구성 + 정규화.</summary>
        public static LimbSet Load(GameState s)
        {
            int n = LimbDefs.PartCount;
            LimbState[] st = new LimbState[n];
            int[] since = new int[n];
            bool[] perm = new bool[n];
            bool[] untreated = new bool[n];
            LimbAid[] aid = new LimbAid[n];
            for (int i = 0; i < n; i++)
            {
                LimbPart p = (LimbPart)i;
                st[i] = (LimbState)s.GetCounter(LimbKeys.Part(p));
                since[i] = s.GetCounter(LimbKeys.Since(p));
                perm[i] = s.GetFlag(LimbKeys.Perm(p));
                untreated[i] = s.GetFlag(LimbKeys.Untreated(p));
                aid[i] = LimbKeys.ParseAid(s.GetText(LimbKeys.Aid(p)));
            }
            LimbSet set = new LimbSet();
            set.LoadAll(st, since, perm, untreated, aid);
            for (int i = 0; i < n; i++)
            {
                LimbPart p = (LimbPart)i;
                set.SetAided(p, set.Get(p) == LimbState.Hurt && s.GetFlag(LimbKeys.Aided(p)));
            }
            set.HasCrutch = s.GetFlag(LimbKeys.ItemCrutch);
            set.HasWheelchair = s.GetFlag(LimbKeys.ItemWheelchair);
            return set;
        }

        /// <summary>파비안 LimbSet 을 키로 기록. 기본값은 키를 지운다. since 는 Sound 면 저장하지 않고, perm·untreated 는 Sound 면 지운다.</summary>
        public static void Save(GameState s, LimbSet set)
        {
            for (int i = 0; i < LimbDefs.PartCount; i++)
            {
                LimbPart p = (LimbPart)i;
                LimbState st = set.Get(p);
                bool sound = st == LimbState.Sound;
                s.SetCounter(LimbKeys.Part(p), (int)st);
                s.SetCounter(LimbKeys.Since(p), sound ? 0 : set.SinceTime(p));
                s.SetFlag(LimbKeys.Perm(p), !sound && set.IsPerm(p));
                s.SetFlag(LimbKeys.Untreated(p), !sound && set.IsUntreated(p));
                s.SetFlag(LimbKeys.Aided(p), st == LimbState.Hurt && set.IsAided(p));
                s.SetText(LimbKeys.Aid(p), LimbKeys.AidId(set.AidOf(p)));
            }
            s.SetFlag(LimbKeys.ItemCrutch, set.HasCrutch);
            s.SetFlag(LimbKeys.ItemWheelchair, set.HasWheelchair);
        }

        /// <summary>충격 판정을 마친 부위(limb.seen.*)를 seen 배열(인덱스 = LimbPart)로 읽는다.</summary>
        public static void LoadSeen(GameState s, bool[] seen)
        {
            for (int i = 0; i < LimbDefs.PartCount && i < seen.Length; i++)
            {
                seen[i] = s.GetFlag(LimbKeys.Seen((LimbPart)i));
            }
        }

        /// <summary>충격 판정을 마친 부위를 기록한다. 켜진 것만 쓰고 이미 켜진 키는 끄지 않는다(끄는 것은 ReplaceSeen, 회복 규칙은 LimbCare.ClearSeenOnRecovery).</summary>
        public static void SaveSeen(GameState s, bool[] seen)
        {
            for (int i = 0; i < LimbDefs.PartCount && i < seen.Length; i++)
            {
                if (seen[i])
                {
                    s.SetFlag(LimbKeys.Seen((LimbPart)i), true);
                }
            }
        }

        /// <summary>seen 배열 그대로 limb.seen.* 를 덮어쓴다(꺼진 것은 키를 지운다). 회복 규칙(L5)이 쓴다.</summary>
        public static void ReplaceSeen(GameState s, bool[] seen)
        {
            for (int i = 0; i < LimbDefs.PartCount && i < seen.Length; i++)
            {
                s.SetFlag(LimbKeys.Seen((LimbPart)i), seen[i]);
            }
        }

        /// <summary>동료의 LimbSet(손·팔·다리 단계만, 눈·혀 Sound). Lost 값은 Crippled 로 보정된다.</summary>
        public static LimbSet LoadParty(GameState s, string id)
        {
            LimbState[] st = new LimbState[LimbDefs.PartCount];
            for (int i = 0; i < PartyParts.Length; i++)
            {
                st[(int)PartyParts[i]] = (LimbState)s.GetCounter(LimbKeys.Party(id, PartyParts[i]));
            }
            LimbSet set = new LimbSet();
            set.IsParty = true;
            set.LoadAll(st, null, null, null, null);
            return set;
        }

        public static void SaveParty(GameState s, string id, LimbSet set)
        {
            for (int i = 0; i < PartyParts.Length; i++)
            {
                s.SetCounter(LimbKeys.Party(id, PartyParts[i]), (int)set.Get(PartyParts[i]));
            }
        }
    }
}
