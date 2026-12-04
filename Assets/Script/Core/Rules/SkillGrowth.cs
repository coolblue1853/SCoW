using System.Collections.Generic;

namespace SCoW.Core.Rules
{
    /// <summary>기능 하나의 일차 끝 성장 판정 결과(GP-3).</summary>
    public readonly struct GrowthEntry
    {
        public readonly string Skill;
        public readonly int Before;
        /// <summary>d100 굴림. 상한이라 굴리지 않았으면 0.</summary>
        public readonly int Roll;
        public readonly int Gain;
        public readonly int After;

        public GrowthEntry(string skill, int before, int roll, int gain, int after)
        {
            Skill = skill;
            Before = before;
            Roll = roll;
            Gain = gain;
            After = after;
        }

        public bool Grew { get { return Gain > 0; } }

        /// <summary>이미 상한이라 판정하지 않은 기능.</summary>
        public bool Capped { get { return Roll == 0; } }
    }

    /// <summary>일차 끝 행운 회복 결과. Roll 0 이면 오늘 소모가 없어 판정하지 않았다.</summary>
    public readonly struct LuckRecovery
    {
        public readonly int Before;
        public readonly int Spent;
        public readonly int Roll;
        public readonly int Recovered;
        public readonly int After;

        public LuckRecovery(int before, int spent, int roll, int recovered, int after)
        {
            Before = before;
            Spent = spent;
            Roll = roll;
            Recovered = recovered;
            After = after;
        }
    }

    /// <summary>
    /// 성장(GP-3, 7판 개선 판정을 하루 단위로 압축, GameplayGap 4-1). 순수 C#.
    /// 체크한 기능마다 d100 이 현재 기능치보다 크거나 96 이상이면 +1d10. 상한은 SkillCheck.MaxTarget(Q-GP-9).
    /// 행운 회복: 오늘 소모가 있을 때 d100 이 행운보다 크면 2d10 회복, 오늘 소모량과 상한(99)을 넘지 않는다(보수적, Q-GP-8).
    /// </summary>
    public static class SkillGrowth
    {
        public const int AutoSuccessFrom = 96;
        public const int GainSides = 10;
        public const int MaxLuck = 99;

        /// <summary>
        /// checks: 체크된 기능 이름, skills: 기능 이름 → 현재 기능치. 값을 모르는 기능은 건너뛴다.
        /// 난수 순서: 기능마다 d100, 성공이면 이어서 d10 하나(순서는 checks 순서).
        /// </summary>
        public static List<GrowthEntry> Resolve(IRng rng, IList<string> checks, IDictionary<string, int> skills)
        {
            List<GrowthEntry> result = new List<GrowthEntry>();
            if (checks == null || skills == null)
            {
                return result;
            }
            for (int i = 0; i < checks.Count; i++)
            {
                string name = checks[i];
                int before;
                if (!skills.TryGetValue(name, out before))
                {
                    continue;
                }
                if (before >= SkillCheck.MaxTarget)
                {
                    result.Add(new GrowthEntry(name, before, 0, 0, before));
                    continue;
                }
                int roll = rng.Next(1, 101);
                if (roll <= before && roll < AutoSuccessFrom)
                {
                    result.Add(new GrowthEntry(name, before, roll, 0, before));
                    continue;
                }
                int after = before + rng.Next(1, GainSides + 1);
                if (after > SkillCheck.MaxTarget)
                {
                    after = SkillCheck.MaxTarget;
                }
                result.Add(new GrowthEntry(name, before, roll, after - before, after));
            }
            return result;
        }

        /// <summary>spentToday 가 0 이하면 난수를 쓰지 않는다.</summary>
        public static LuckRecovery RecoverLuck(IRng rng, int luck, int spentToday)
        {
            if (spentToday <= 0)
            {
                return new LuckRecovery(luck, 0, 0, 0, luck);
            }
            int roll = rng.Next(1, 101);
            int recovered = 0;
            if (roll > luck)
            {
                recovered = rng.Next(1, 11) + rng.Next(1, 11);
                if (recovered > spentToday)
                {
                    recovered = spentToday;
                }
                if (luck + recovered > MaxLuck)
                {
                    recovered = MaxLuck - luck;
                }
                if (recovered < 0)
                {
                    recovered = 0;
                }
            }
            return new LuckRecovery(luck, spentToday, roll, recovered, luck + recovered);
        }
    }
}
