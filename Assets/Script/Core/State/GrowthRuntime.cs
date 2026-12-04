using System;
using System.Collections.Generic;
using SCoW.Core.Rules;
using SCoW.Core.World;

namespace SCoW.Core.State
{
    /// <summary>성장 세이브 키(GP-3). GameState.Counters 에 얹는다. 추가만 하고 바꾸지 않는다(구세이브에는 없음 = 0).</summary>
    public static class GrowthKeys
    {
        /// <summary>체크한 기능. 값 = 체크 때의 기능치(보너스 포함, 1 이상), 0/없음 = 체크 안 함.</summary>
        public const string CheckPrefix = "grow.chk.";

        /// <summary>성장으로 오른 양 누계. 판정 목표치에 더한다.</summary>
        public const string BonusPrefix = "skill.bonus.";

        public static string Check(string skill) { return CheckPrefix + skill; }
        public static string Bonus(string skill) { return BonusPrefix + skill; }
    }

    /// <summary>일차 끝 보고(요약 화면 입력).</summary>
    public sealed class DayEndReport
    {
        public int Day;
        public List<GrowthEntry> Growth = new List<GrowthEntry>();
        public LuckRecovery Luck;

        public bool HasContent
        {
            get { return Growth.Count > 0 || Luck.Spent > 0; }
        }
    }

    /// <summary>성장 상태 조작(체크 기록·보너스 조회·일차 끝 판정). 순수 C#.</summary>
    public static class GrowthRuntime
    {
        /// <summary>성장 대상 기능인가. 빈 이름·SAN·행운·가려진 판정("???")은 대상이 아니다.</summary>
        public static bool Eligible(string skill)
        {
            return !string.IsNullOrEmpty(skill) && skill != "Sanity" && skill != "Luck"
                && !skill.StartsWith("???", StringComparison.Ordinal);
        }

        public static int Bonus(GameState s, string skill)
        {
            return s == null || !Eligible(skill) ? 0 : s.GetCounter(GrowthKeys.Bonus(skill)) + s.GetCounter(SCoW.Core.Save.CarryOver.SkillKey);
        }

        public static bool IsChecked(GameState s, string skill)
        {
            return s != null && s.GetCounter(GrowthKeys.Check(skill)) > 0;
        }

        /// <summary>성공한 기능에 체크. 이미 체크돼 있으면 그대로 둔다(하루 1회). target 이 1 미만이면 1.</summary>
        public static void RecordCheck(GameState s, string skill, int target)
        {
            if (s == null || !Eligible(skill) || IsChecked(s, skill))
            {
                return;
            }
            s.SetCounter(GrowthKeys.Check(skill), target < 1 ? 1 : target);
        }

        /// <summary>체크된 기능 이름(정렬, 결정적).</summary>
        public static List<string> CheckedSkills(GameState s)
        {
            List<string> list = new List<string>();
            foreach (KeyValuePair<string, int> kv in s.Counters)
            {
                if (kv.Value > 0 && kv.Key.StartsWith(GrowthKeys.CheckPrefix, StringComparison.Ordinal))
                {
                    list.Add(kv.Key.Substring(GrowthKeys.CheckPrefix.Length));
                }
            }
            list.Sort(StringComparer.Ordinal);
            return list;
        }

        /// <summary>
        /// 일차 끝 판정: 성장 → 성공·상한이면 체크 해제(실패는 체크 유지) → 행운 회복 → 오늘 소모 초기화.
        /// 성장분은 보너스 카운터에 더하고, 행운은 CounterKeys.luk 에 반영한다.
        /// </summary>
        public static DayEndReport ApplyDayEnd(GameState s, IRng rng, int endedDay)
        {
            DayEndReport report = new DayEndReport();
            report.Day = endedDay;
            List<string> checks = CheckedSkills(s);
            Dictionary<string, int> skills = new Dictionary<string, int>();
            foreach (string name in checks)
            {
                skills[name] = s.GetCounter(GrowthKeys.Check(name));
            }
            report.Growth = SkillGrowth.Resolve(rng, checks, skills);
            foreach (GrowthEntry e in report.Growth)
            {
                if (e.Capped || e.Grew)
                {
                    s.SetCounter(GrowthKeys.Check(e.Skill), 0);
                }
                if (e.Grew)
                {
                    s.SetCounter(GrowthKeys.Bonus(e.Skill), s.GetCounter(GrowthKeys.Bonus(e.Skill)) + e.Gain);
                }
            }
            report.Luck = SkillGrowth.RecoverLuck(rng, s.GetCounter(CounterKeys.luk), s.GetCounter(LuckKeys.Spent));
            if (report.Luck.Recovered > 0)
            {
                s.SetCounter(CounterKeys.luk, report.Luck.After);
            }
            s.SetCounter(LuckKeys.Spent, 0);
            return report;
        }
    }

    /// <summary>
    /// timeCount 가 앞으로 가서 일차가 바뀔 때 일차 끝 판정을 1회 돌린다(LimbTimeKeeper 와 같은 방식).
    /// 새 게임·불러오기(키 null)는 기준만 다시 잡는다. 여러 일차를 한 번에 건너뛰어도 한 번만 돌린다.
    /// </summary>
    public sealed class DayEndKeeper
    {
        private int _last;
        private bool _seeded;

        public void Reseed(GameState s)
        {
            _last = s != null ? s.GetCounter(CounterKeys.timeCount) : 0;
            _seeded = s != null;
        }

        /// <summary>GameRoot.StateChanged 의 키를 그대로 넘긴다. 일차가 끝났으면 보고, 아니면 null.</summary>
        public DayEndReport OnKey(GameState s, string key, IRng rng)
        {
            if (s == null)
            {
                return null;
            }
            if (key == null || !_seeded)
            {
                Reseed(s);
                return null;
            }
            if (key != CounterKeys.timeCount)
            {
                return null;
            }
            int now = s.GetCounter(CounterKeys.timeCount);
            int last = _last;
            _last = now;
            if (now <= last || WorldClock.Day(now) <= WorldClock.Day(last))
            {
                return null;
            }
            return GrowthRuntime.ApplyDayEnd(s, rng, WorldClock.Day(last));
        }
    }
}
