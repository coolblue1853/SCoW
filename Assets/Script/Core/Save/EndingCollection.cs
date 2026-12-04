using System.Collections.Generic;
using SCoW.Core.State;

namespace SCoW.Core.Save
{
    /// <summary>수집 화면 한 칸. 미획득이면 제목은 ???, 힌트만 보인다.</summary>
    public sealed class EndingEntry
    {
        public readonly string Id;
        public readonly bool Seen;
        private readonly EndingInfo _info;
        private readonly string _hintKo;
        private readonly string _hintEn;

        public EndingEntry(EndingInfo info, bool seen, string hintKo, string hintEn)
        {
            Id = info.Id;
            Seen = seen;
            _info = info;
            _hintKo = hintKo;
            _hintEn = hintEn;
        }

        public string Title(bool ko)
        {
            return Seen ? (ko ? _info.TitleKo : _info.TitleEn) : "???";
        }

        /// <summary>미획득일 때만 힌트(스포일러 최소). 획득이면 빈 문자열.</summary>
        public string Hint(bool ko)
        {
            return Seen ? string.Empty : (ko ? _hintKo : _hintEn);
        }
    }

    /// <summary>엔딩 수집 목록(GP-9). 기록(EndingRecord)에서 표시용 목록을 만든다. 순수 C#.</summary>
    public sealed class EndingCollection
    {
        public readonly List<EndingEntry> Entries = new List<EndingEntry>();
        public int SeenCount;

        public int Total
        {
            get { return Entries.Count; }
        }

        public bool Completed
        {
            get { return Total > 0 && SeenCount >= Total; }
        }

        public static EndingCollection Build(EndingRecord record)
        {
            EndingCollection c = new EndingCollection();
            for (int i = 0; i < EndingCatalog.All.Length; i++)
            {
                EndingInfo info = EndingCatalog.All[i];
                bool seen = record != null && record.IsSeen(info.Id);
                string ko;
                string en;
                HintOf(info.Id, out ko, out en);
                c.Entries.Add(new EndingEntry(info, seen, ko, en));
                if (seen)
                {
                    c.SeenCount++;
                }
            }
            return c;
        }

        private static void HintOf(string id, out string ko, out string en)
        {
            switch (id)
            {
                case EndingCatalog.Symbol:
                    ko = "하수도 깊은 곳의 문양을 끝까지 마주 본다.";
                    en = "Face the symbol deep in the sewer.";
                    break;
                case EndingCatalog.Blood:
                    ko = "문양 앞에서 마음이 흔들리면 손이 먼저 움직인다.";
                    en = "Before the symbol, the hand moves before the mind.";
                    break;
                case EndingCatalog.Ladder:
                    ko = "문양을 두고 사다리로 달아난다.";
                    en = "Flee up the ladder and leave the symbol be.";
                    break;
                case EndingCatalog.Nightmare:
                    ko = "나흘째 밤까지 하수도에 닿지 못한다.";
                    en = "Fail to reach the sewer by the fourth night.";
                    break;
                case EndingCatalog.Arrest:
                    ko = "하수도에서 사람을 해치고 새벽을 맞는다.";
                    en = "Hurt someone below and wait for dawn.";
                    break;
                default:
                    ko = "아직 모르는 결말.";
                    en = "An ending not yet known.";
                    break;
            }
        }
    }

    /// <summary>이어달리기 보너스(GP-9). 엔딩을 한 번이라도 본 뒤 새 게임에 기능 +5 또는 행운 +10 중 하나.</summary>
    public static class CarryOver
    {
        public const int None = 0;
        public const int Skill = 1;
        public const int Luck = 2;
        public const int SkillBonus = 5;
        public const int LuckBonus = 10;
        public const int MaxLuck = 99;

        /// <summary>게임 상태 카운터 키. 모든 기능(성장 대상)의 목표치에 더한다. 추가만.</summary>
        public const string SkillKey = "carry.skill";

        public static bool IsAvailable(EndingRecord r)
        {
            return r != null && r.Runs > 0;
        }

        /// <summary>없음 → 기능 → 행운 → 없음. 보너스를 쓸 수 없으면 false(바뀌지 않음).</summary>
        public static bool Cycle(EndingRecord r)
        {
            if (!IsAvailable(r))
            {
                return false;
            }
            r.CarryChoice = (r.CarryChoice + 1) % 3;
            return true;
        }

        /// <summary>캐릭터 생성에서 행운을 (재)굴린 직후 부른다. 행운 보너스를 골랐다면 굴림값에 얹는다(굴림이 NewGame 때 얹은 보너스를 덮어쓰므로).</summary>
        public static int LuckAfterRoll(EndingRecord r, int rolled)
        {
            if (!IsAvailable(r) || r.CarryChoice != Luck)
            {
                return rolled;
            }
            int luck = rolled + LuckBonus;
            return luck > MaxLuck ? (rolled > MaxLuck ? rolled : MaxLuck) : luck;
        }

        /// <summary>새 게임 상태에 선택한 보너스를 얹는다. 적용했으면 true.</summary>
        public static bool Apply(EndingRecord r, GameState s)
        {
            if (s == null || !IsAvailable(r))
            {
                return false;
            }
            if (r.CarryChoice == Skill)
            {
                s.SetCounter(SkillKey, SkillBonus);
                return true;
            }
            if (r.CarryChoice == Luck)
            {
                int cur = s.GetCounter(CounterKeys.luk);
                int luck = cur + LuckBonus;
                s.SetCounter(CounterKeys.luk, luck > MaxLuck ? (cur > MaxLuck ? cur : MaxLuck) : luck);
                return true;
            }
            return false;
        }
    }
}
