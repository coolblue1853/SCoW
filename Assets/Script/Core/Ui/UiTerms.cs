using System;
using System.Collections.Generic;

namespace SCoW.Core.Ui
{
    /// <summary>UI 용어 한 항목. Key 는 I2 용어 키와 같다. En/Ko 에 {0} {1} 자리표시자를 쓸 수 있다.</summary>
    public readonly struct UiTerm
    {
        public readonly string Key;
        public readonly string En;
        public readonly string Ko;

        public UiTerm(string key, string en, string ko)
        {
            Key = key;
            En = en;
            Ko = ko;
        }
    }

    /// <summary>
    /// UI 문구 조회(I2 정리). Core 는 I2 를 모른다: 표(UiTermTable)는 key/en/ko 를 들고 있고, 실제 언어 선택·I2 조회는
    /// 바깥(UI 어셈블리)이 Resolver 훅으로 꽂는다. 훅이 없거나 null 을 돌려주면 영문 값으로 폴백한다(시험·서버에서 동치).
    /// </summary>
    public static class UiTerms
    {
        /// <summary>(항목, 옛 Text 화면 여부) 를 받아 화면 언어 문자열(자리표시자 치환 전)을 돌려준다. null 이면 영문 폴백.</summary>
        public static Func<UiTerm, bool, string> Resolver { get; set; }

        private static Dictionary<string, UiTerm> _byKey;

        private static Dictionary<string, UiTerm> ByKey
        {
            get
            {
                if (_byKey == null)
                {
                    Dictionary<string, UiTerm> d = new Dictionary<string, UiTerm>();
                    UiTerm[] all = UiTermTable.All;
                    for (int i = 0; i < all.Length; i++)
                    {
                        d[all[i].Key] = all[i];
                    }
                    _byKey = d;
                }
                return _byKey;
            }
        }

        /// <summary>키로 항목을 찾는다. 없으면 false.</summary>
        public static bool TryFind(string key, out UiTerm term)
        {
            return ByKey.TryGetValue(key, out term);
        }

        /// <summary>키의 화면 문구. legacy 는 옛 Text(Font) 화면용(한글 글리프 판정 기준이 다르다). 표에 없는 키는 키 그대로.</summary>
        public static string Get(string key, bool legacy = false)
        {
            UiTerm t;
            if (!ByKey.TryGetValue(key, out t))
            {
                return key;
            }
            return Resolve(t, legacy);
        }

        /// <summary>자리표시자 {0}.. 를 채운다.</summary>
        public static string Format(string key, bool legacy, params object[] args)
        {
            string s = Get(key, legacy);
            for (int i = 0; i < args.Length; i++)
            {
                s = s.Replace("{" + i + "}", args[i] == null ? string.Empty : args[i].ToString());
            }
            return s;
        }

        public static string Format(string key, params object[] args)
        {
            return Format(key, false, args);
        }

        private static string Resolve(UiTerm t, bool legacy)
        {
            Func<UiTerm, bool, string> r = Resolver;
            string s = r == null ? null : r(t, legacy);
            return string.IsNullOrEmpty(s) ? t.En : s;
        }
    }
}
