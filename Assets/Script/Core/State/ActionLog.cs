using System.Collections.Generic;
using System.Text;
using SCoW.Core.Rules;
using SCoW.Core.Story;
using SCoW.Core.World;

namespace SCoW.Core.State
{
    public enum LogKind
    {
        /// <summary>판정(룰렛) 결과.</summary>
        Check = 0,

        /// <summary>주요 선택·사건(동료 합류·쓰러짐 등). Label 은 사건 키, Note 는 대상.</summary>
        Choice = 1,
    }

    public enum DeathCause
    {
        Hp = 0,
        Sanity = 1,
    }

    /// <summary>기록 한 줄. Level 은 <see cref="SuccessLevel"/> 정수(판정일 때만 의미).</summary>
    public sealed class LogEntry
    {
        public int Day = 1;
        public int Slot = 1;
        public LogKind Kind;
        public string Label = string.Empty;
        public string Skill = string.Empty;
        public int Roll;
        public int Target;
        public int Level;
        public bool Pushed;
        public int LuckSpent;
        public bool FailForward;
        public string Note = string.Empty;
    }

    /// <summary>
    /// 판정·선택 기록(GP-4). 상태 텍스트 키 하나(<see cref="Key"/>)에 줄 단위로 얹는다(세이브 코덱 변경 없음, 구세이브는 키 없음 = 빈 기록).
    /// 한 줄 = 필드 12개를 '|' 로 이은 것(Label·Skill·Note 는 이스케이프). 상한 <see cref="MaxEntries"/> 개, 넘치면 가장 오래된 것부터 버린다. 순수 C#.
    /// </summary>
    public static class ActionLog
    {
        public const string Key = "log.entries";
        public const int MaxEntries = 60;

        private const int FieldCount = 12;
        private const int MaxTextLength = 80;

        public static List<LogEntry> Load(GameState s)
        {
            return s == null ? new List<LogEntry>() : Parse(s.GetText(Key));
        }

        public static void Add(GameState s, LogEntry e)
        {
            if (s != null)
            {
                GameStateAccess a = new GameStateAccess(s);
                Add(a, a, e);
            }
        }

        /// <summary>일차·칸은 현재 시간(timeCount)으로 찍는다. e 는 호출자 소유 객체를 고치지 않는다(복사해서 쓴다).</summary>
        public static void Add(IStateReader r, IStateWriter w, LogEntry e)
        {
            if (r == null || w == null || e == null)
            {
                return;
            }
            int time = r.GetCounter(ConditionParser.TimeCounter);
            List<LogEntry> all = Parse(r.GetText(Key));
            LogEntry c = Clone(e);
            c.Label = Trim(c.Label);
            c.Note = Trim(c.Note);
            c.Day = WorldClock.Day(time);
            c.Slot = WorldClock.SlotInDay(time);
            all.Add(c);
            while (all.Count > MaxEntries)
            {
                all.RemoveAt(0);
            }
            w.SetText(Key, Serialize(all));
            if (c.Kind == LogKind.Check)
            {
                ClueMarkers.NoteCheck(w, c.Label); // 60줄 상한으로 기록이 잘려도 핵심 판정 완료는 남긴다
            }
        }

        public static void AddChoice(GameState s, string label, string note)
        {
            if (s != null)
            {
                GameStateAccess a = new GameStateAccess(s);
                AddChoice(a, a, label, note);
            }
        }

        public static void AddChoice(IStateReader r, IStateWriter w, string label, string note)
        {
            LogEntry e = new LogEntry();
            e.Kind = LogKind.Choice;
            e.Label = label ?? string.Empty;
            e.Note = note ?? string.Empty;
            Add(r, w, e);
        }

        /// <summary>가장 최근 판정 기록 중 label 이 같은 것에 "실패해도 단서 전진" 표지를 단다. 짝이 없으면 아무 일 없음.</summary>
        public static void MarkLastFailForward(GameState s, string label)
        {
            if (s == null)
            {
                return;
            }
            List<LogEntry> all = Parse(s.GetText(Key));
            for (int i = all.Count - 1; i >= 0; i--)
            {
                if (all[i].Kind == LogKind.Check && all[i].Label == label)
                {
                    all[i].FailForward = true;
                    s.SetText(Key, Serialize(all));
                    return;
                }
            }
        }

        public static List<LogEntry> ForDay(List<LogEntry> all, int day)
        {
            List<LogEntry> r = new List<LogEntry>();
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].Day == day)
                {
                    r.Add(all[i]);
                }
            }
            return r;
        }

        /// <summary>가장 최근 판정(선택 제외). 없으면 null.</summary>
        public static LogEntry LastCheck(GameState s)
        {
            List<LogEntry> all = Load(s);
            for (int i = all.Count - 1; i >= 0; i--)
            {
                if (all[i].Kind == LogKind.Check)
                {
                    return all[i];
                }
            }
            return null;
        }

        public static string LevelName(int level, bool korean)
        {
            switch ((SuccessLevel)level)
            {
                case SuccessLevel.CriticalSuccess: return korean ? "대성공" : "Critical";
                case SuccessLevel.Success: return korean ? "성공" : "Success";
                case SuccessLevel.Failure: return korean ? "실패" : "Failure";
                default: return korean ? "대실패" : "Fumble";
            }
        }

        /// <summary>목록에 한 줄로 보일 글(일차 머리글은 UI 가 따로). 그림 없이 글자만.</summary>
        public static string Line(LogEntry e, bool korean)
        {
            if (e == null)
            {
                return string.Empty;
            }
            if (e.Kind == LogKind.Choice)
            {
                return ChoiceLine(e, korean);
            }
            StringBuilder sb = new StringBuilder();
            sb.Append(e.Label);
            if (!string.IsNullOrEmpty(e.Skill))
            {
                sb.Append(" (").Append(SCoW.Core.Ui.SkillLabel.Of(e.Skill, korean)).Append(' ').Append(e.Target).Append(')');
            }
            sb.Append(korean ? " 굴림 " : " rolled ").Append(e.Roll).Append(" -> ").Append(LevelName(e.Level, korean));
            if (e.Pushed)
            {
                sb.Append(korean ? " · 밀어붙임" : " · Pushed");
            }
            if (e.LuckSpent > 0)
            {
                sb.Append(korean ? " · 행운 -" : " · Luck -").Append(e.LuckSpent);
            }
            if (e.FailForward)
            {
                sb.Append(korean ? " · 실패해도 단서 전진" : " · Clue kept despite failure");
            }
            return sb.ToString();
        }

        private static string ChoiceLine(LogEntry e, bool korean)
        {
            CompanionDef def = CompanionDefs.Get(e.Note);
            string who = def != null ? def.DisplayName : e.Note;
            switch (e.Label)
            {
                case "party.join": return korean ? who + " 합류" : who + " joined";
                case "party.dead": return korean ? who + " 쓰러짐(영구 이탈)" : who + " fell (gone for good)";
                default: return string.IsNullOrEmpty(e.Note) ? e.Label : e.Label + ": " + e.Note;
            }
        }

        /// <summary>사망 화면 한두 줄: 원인과 마지막 판정. 마지막 판정이 없으면 원인만.</summary>
        public static string DeathSummary(GameState s, DeathCause cause, bool korean)
        {
            string head = cause == DeathCause.Hp
                ? (korean ? "원인: HP 가 바닥났다" : "Cause: HP ran out")
                : (korean ? "원인: 정신(SAN)이 무너졌다" : "Cause: SAN broke down");
            LogEntry last = LastCheck(s);
            if (last == null)
            {
                return head;
            }
            return head + "\n" + (korean ? "마지막 판정: " : "Last check: ") + Line(last, korean);
        }

        // ---- 직렬화 ----

        private static LogEntry Clone(LogEntry e)
        {
            LogEntry c = new LogEntry();
            c.Day = e.Day;
            c.Slot = e.Slot;
            c.Kind = e.Kind;
            c.Label = e.Label ?? string.Empty;
            c.Skill = e.Skill ?? string.Empty;
            c.Roll = e.Roll;
            c.Target = e.Target;
            c.Level = e.Level;
            c.Pushed = e.Pushed;
            c.LuckSpent = e.LuckSpent;
            c.FailForward = e.FailForward;
            c.Note = e.Note ?? string.Empty;
            return c;
        }

        private static string Serialize(List<LogEntry> all)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < all.Count; i++)
            {
                LogEntry e = all[i];
                sb.Append(e.Day).Append('|').Append(e.Slot).Append('|').Append((int)e.Kind).Append('|')
                    .Append(Esc(e.Label)).Append('|').Append(Esc(e.Skill)).Append('|')
                    .Append(e.Roll).Append('|').Append(e.Target).Append('|').Append(e.Level).Append('|')
                    .Append(e.Pushed ? 1 : 0).Append('|').Append(e.LuckSpent).Append('|')
                    .Append(e.FailForward ? 1 : 0).Append('|').Append(Esc(e.Note)).Append('\n');
            }
            return sb.ToString();
        }

        private static List<LogEntry> Parse(string text)
        {
            List<LogEntry> r = new List<LogEntry>();
            if (string.IsNullOrEmpty(text))
            {
                return r;
            }
            string[] lines = text.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                LogEntry e = ParseLine(lines[i]);
                if (e != null)
                {
                    r.Add(e);
                }
            }
            return r;
        }

        private static LogEntry ParseLine(string line)
        {
            List<string> f = SplitFields(line);
            if (f.Count != FieldCount)
            {
                return null;
            }
            LogEntry e = new LogEntry();
            int kind;
            if (!int.TryParse(f[0], out e.Day) || !int.TryParse(f[1], out e.Slot) || !int.TryParse(f[2], out kind)
                || !int.TryParse(f[5], out e.Roll) || !int.TryParse(f[6], out e.Target) || !int.TryParse(f[7], out e.Level)
                || !int.TryParse(f[9], out e.LuckSpent))
            {
                return null;
            }
            e.Kind = kind == (int)LogKind.Choice ? LogKind.Choice : LogKind.Check;
            e.Label = f[3];
            e.Skill = f[4];
            e.Pushed = f[8] == "1";
            e.FailForward = f[10] == "1";
            e.Note = f[11];
            return e;
        }

        private static List<string> SplitFields(string line)
        {
            List<string> f = new List<string>();
            StringBuilder cur = new StringBuilder();
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (c == '\\' && i + 1 < line.Length)
                {
                    char n = line[++i];
                    cur.Append(n == 'n' ? '\n' : n);
                }
                else if (c == '|')
                {
                    f.Add(cur.ToString());
                    cur.Length = 0;
                }
                else
                {
                    cur.Append(c);
                }
            }
            f.Add(cur.ToString());
            return f;
        }

        private static string Trim(string s)
        {
            return s.Length > MaxTextLength ? s.Substring(0, MaxTextLength) : s;
        }

        private static string Esc(string s)
        {
            if (string.IsNullOrEmpty(s))
            {
                return string.Empty;
            }
            return s.Replace("\\", "\\\\").Replace("|", "\\|").Replace("\n", "\\n").Replace("\r", string.Empty);
        }
    }
}
