using System.Collections.Generic;

namespace SCoW.Core.Sewer
{
    /// <summary>성공 보상 종류(GAMEPLAY-1 4-3).</summary>
    public enum RewardKind
    {
        None,
        Knowledge,
        Bandage,
        SanRecover,
        SkillTrain,
        Gear,
        Story,
    }

    /// <summary>실패 대가 종류. None 이면 대가 없음(기존 동작).</summary>
    public enum CostKind
    {
        None,
        Time,
        San,
        Hp,
        Ambush,
    }

    /// <summary>직업·배경 태그(GP-10, 경량안). 지금은 데이터 필드만이고 선택지를 여는 곳은 아직 없다(Q-GP-16).</summary>
    public enum BackgroundTag
    {
        None,
        Police,
        Reporter,
        Doctor,
    }

    /// <summary>
    /// 조사 지점 하나의 위험·보상 한 줄(순수 C#). 판정 기능·성공 보상·실패 대가·배경 태그.
    /// 값은 데이터이며 아직 런타임이 적용하지 않는다(기존 지점 동작 유지). 적용은 후속(Q-GP-15).
    /// </summary>
    public sealed class RiskRewardDef
    {
        public readonly string PointId;
        /// <summary>판정 기능 이름(Judge.json 제목과 같다). 판정 없음이면 빈 문자열.</summary>
        public readonly string Skill;
        public readonly RewardKind Reward;
        public readonly int RewardAmount;
        public readonly CostKind Cost;
        public readonly int CostAmount;
        public readonly BackgroundTag Tag;

        public RiskRewardDef(string pointId, string skill, RewardKind reward, int rewardAmount, CostKind cost, int costAmount, BackgroundTag tag)
        {
            PointId = pointId;
            Skill = skill ?? string.Empty;
            Reward = reward;
            RewardAmount = rewardAmount;
            Cost = cost;
            CostAmount = costAmount;
            Tag = tag;
        }

        /// <summary>판정이 있는 지점인가.</summary>
        public bool HasCheck
        {
            get { return Skill.Length > 0; }
        }

        /// <summary>실패하면 치르는 대가가 있나.</summary>
        public bool HasRisk
        {
            get { return Cost != CostKind.None && CostAmount > 0; }
        }
    }

    /// <summary>조사 지점별 위험·보상 표(GP-10). 원본은 이 표 하나.</summary>
    public static class RiskRewards
    {
        private static readonly RiskRewardDef[] Table =
        {
            new RiskRewardDef("graffiti", "Observation", RewardKind.Knowledge, 1, CostKind.Time, 1, BackgroundTag.None),
            new RiskRewardDef("workwear", "Luck", RewardKind.Gear, 1, CostKind.None, 0, BackgroundTag.None),
            new RiskRewardDef("log", string.Empty, RewardKind.Story, 1, CostKind.None, 0, BackgroundTag.Reporter),
            new RiskRewardDef("footprints", "Observation", RewardKind.Knowledge, 1, CostKind.Ambush, 1, BackgroundTag.Police),
            new RiskRewardDef("signboard", "Intelligence", RewardKind.Knowledge, 1, CostKind.San, 1, BackgroundTag.Doctor),
        };

        private static readonly Dictionary<string, RiskRewardDef> ById = Build();

        private static Dictionary<string, RiskRewardDef> Build()
        {
            Dictionary<string, RiskRewardDef> d = new Dictionary<string, RiskRewardDef>();
            for (int i = 0; i < Table.Length; i++)
            {
                d[Table[i].PointId] = Table[i];
            }
            return d;
        }

        /// <summary>지점 번호로 찾는다. 없으면 null(위험·보상 없음으로 본다).</summary>
        public static RiskRewardDef ForPoint(string pointId)
        {
            RiskRewardDef def;
            return pointId != null && ById.TryGetValue(pointId, out def) ? def : null;
        }

        public static IReadOnlyList<RiskRewardDef> All
        {
            get { return Table; }
        }

        /// <summary>플레이어 배경이 지점 태그를 만족하나. 태그가 없는 지점은 항상 true.</summary>
        public static bool TagMatches(RiskRewardDef def, BackgroundTag player)
        {
            return def == null || def.Tag == BackgroundTag.None || def.Tag == player;
        }
    }
}
