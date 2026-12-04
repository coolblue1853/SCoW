using System.Collections.Generic;
using NUnit.Framework;
using SCoW.Core.Sewer;

namespace SCoW.Tests
{
    /// <summary>GP-10: 조사 지점 위험·보상 표. 기존 지점 데이터와 어긋나지 않는지, 태그 판정.</summary>
    public sealed class RiskRewardTests
    {
        [Test]
        public void Every_sewer_point_has_a_row_and_skill_matches_check()
        {
            foreach (SewerRoomDef r in SewerGraph.Create(3).Rooms)
            {
                foreach (SewerPoint p in r.Points)
                {
                    RiskRewardDef d = RiskRewards.ForPoint(p.Id);
                    Assert.IsNotNull(d, p.Id);
                    string expected = p.Check == SewerCheck.None ? string.Empty : p.Check.ToString();
                    Assert.AreEqual(expected, d.Skill, p.Id);
                    Assert.AreEqual(p.Check != SewerCheck.None, d.HasCheck, p.Id);
                    Assert.AreSame(d, p.Risk, p.Id);
                }
            }
        }

        [Test]
        public void Rows_have_unique_ids_and_consistent_costs()
        {
            HashSet<string> ids = new HashSet<string>();
            foreach (RiskRewardDef d in RiskRewards.All)
            {
                Assert.IsTrue(ids.Add(d.PointId), d.PointId);
                Assert.AreEqual(d.Cost != CostKind.None, d.CostAmount > 0, d.PointId);
                Assert.AreEqual(d.HasRisk, d.Cost != CostKind.None);
                if (!d.HasCheck)
                {
                    Assert.IsFalse(d.HasRisk, "판정 없는 지점은 실패 대가 없음: " + d.PointId);
                }
            }
        }

        [Test]
        public void Unknown_point_has_no_row_and_tag_rules()
        {
            Assert.IsNull(RiskRewards.ForPoint("nope"));
            Assert.IsNull(RiskRewards.ForPoint(null));
            Assert.IsTrue(RiskRewards.TagMatches(null, BackgroundTag.None));
            RiskRewardDef police = RiskRewards.ForPoint("footprints");
            Assert.IsTrue(RiskRewards.TagMatches(police, BackgroundTag.Police));
            Assert.IsFalse(RiskRewards.TagMatches(police, BackgroundTag.Doctor));
            Assert.IsTrue(RiskRewards.TagMatches(RiskRewards.ForPoint("graffiti"), BackgroundTag.Reporter));
        }
    }
}
