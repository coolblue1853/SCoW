using NUnit.Framework;
using SCoW.Core.Rules;
using SCoW.Core.Save;

namespace SCoW.Tests
{
    /// <summary>GP-8: 난이도 프리셋 수치·적용 함수, 구설정 기본값 '표준'.</summary>
    public sealed class DifficultyProfileTests
    {
        [TearDown]
        public void Reset()
        {
            DifficultyProfile.Active = null;
        }

        [Test]
        public void Standard_IsIdentity()
        {
            DifficultyProfile p = DifficultyProfile.For(DifficultyProfile.StandardIndex);
            Assert.AreEqual(0, p.RollBonus);
            Assert.AreEqual(SkillCheck.MaxLuckSpend, p.LuckCap);
            Assert.AreEqual(100, p.EnemyHpPercent);
            Assert.AreEqual(100, p.SanLossPercent);
            Assert.AreEqual(137, p.ScaleEnemyHp(137));
            Assert.AreEqual(5, p.ScaleSanLoss(5));
            Assert.AreEqual(10, p.ScaleSanLoss(10));
        }

        [Test]
        public void Presets_MatchTable()
        {
            DifficultyProfile story = DifficultyProfile.For(0);
            Assert.AreEqual(5, story.RollBonus);
            Assert.AreEqual(30, story.LuckCap);
            Assert.AreEqual(70, story.EnemyHpPercent);
            Assert.AreEqual(75, story.SanLossPercent);
            DifficultyProfile hard = DifficultyProfile.For(2);
            Assert.AreEqual(0, hard.RollBonus);
            Assert.AreEqual(15, hard.LuckCap);
            Assert.AreEqual(120, hard.EnemyHpPercent);
            Assert.AreEqual(125, hard.SanLossPercent);
        }

        [Test]
        public void InvalidIndex_FallsBackToStandard()
        {
            Assert.AreEqual(DifficultyProfile.StandardIndex, DifficultyProfile.For(-1).Index);
            Assert.AreEqual(DifficultyProfile.StandardIndex, DifficultyProfile.For(99).Index);
        }

        [Test]
        public void Scale_RoundsAndKeepsMinimum()
        {
            DifficultyProfile story = DifficultyProfile.For(0);
            Assert.AreEqual(4, story.ScaleSanLoss(5)); // 3.75 -> 4
            Assert.AreEqual(8, story.ScaleSanLoss(10)); // 7.5 -> 8
            Assert.AreEqual(0, story.ScaleSanLoss(0));
            Assert.AreEqual(1, story.ScaleEnemyHp(1));
            Assert.AreEqual(70, story.ScaleEnemyHp(100));
            DifficultyProfile hard = DifficultyProfile.For(2);
            Assert.AreEqual(6, hard.ScaleSanLoss(5)); // 6.25 -> 6
            Assert.AreEqual(13, hard.ScaleSanLoss(10)); // 12.5 -> 13
            Assert.AreEqual(120, hard.ScaleEnemyHp(100));
        }

        [Test]
        public void Active_DefaultsToStandard_AndNullResets()
        {
            Assert.AreEqual(DifficultyProfile.StandardIndex, DifficultyProfile.Active.Index);
            DifficultyProfile.Active = DifficultyProfile.For(2);
            Assert.AreEqual(2, DifficultyProfile.Active.Index);
            DifficultyProfile.Active = null;
            Assert.AreEqual(DifficultyProfile.StandardIndex, DifficultyProfile.Active.Index);
        }

        [Test]
        public void LuckNeeded_UsesActiveCap()
        {
            RollResult r = new RollResult(60, 30, SkillCheck.Evaluate(60, 30)); // 30 필요
            Assert.AreEqual(30, SkillCheck.LuckNeeded(r, 50, RollKind.Skill, false));
            DifficultyProfile.Active = DifficultyProfile.For(2); // 상한 15
            Assert.AreEqual(-1, SkillCheck.LuckNeeded(r, 50, RollKind.Skill, false));
            RollResult r2 = new RollResult(44, 30, SkillCheck.Evaluate(44, 30)); // 14 필요
            Assert.AreEqual(14, SkillCheck.LuckNeeded(r2, 50, RollKind.Skill, false));
        }

        [Test]
        public void OldSettings_DefaultToStandard_AndSanitize()
        {
            SettingsData d = new SettingsData();
            Assert.AreEqual(DifficultyProfile.StandardIndex, d.DifficultyIndex);
            Assert.IsFalse(d.ReduceFlash);
            d.DifficultyIndex = 7;
            d.Sanitize();
            Assert.AreEqual(DifficultyProfile.StandardIndex, d.DifficultyIndex);
            d.DifficultyIndex = 0;
            d.Sanitize();
            Assert.AreEqual(0, d.DifficultyIndex);
        }

        [Test]
        public void SanDecline_Standard_IsIdentity_ForSeeds_AndOthersScaleOnly()
        {
            // 솔로 Rollet 탐험·시선 SAN 감소: 난수는 SanCheck.RollLoss 한 번, 표준은 항등(Q-GP-13)
            for (int seed = 1; seed <= 30; seed++)
            {
                int baseLoss = SanCheck.RollLoss(new SeededRng(seed));
                Assert.AreEqual(baseLoss, DifficultyProfile.For(DifficultyProfile.StandardIndex).ScaleSanLoss(baseLoss));
                Assert.AreEqual(baseLoss == 10 ? 8 : 4, DifficultyProfile.For(0).ScaleSanLoss(baseLoss));
                Assert.AreEqual(baseLoss == 10 ? 13 : 6, DifficultyProfile.For(2).ScaleSanLoss(baseLoss));
            }
        }

        [Test]
        public void EnemyUnit_HpScaledByActiveProfile_RngUnchanged()
        {
            EnemyDef def = EnemyDefs.Get("DeepOne1");
            SeededRng a = new SeededRng(7);
            EnemyState std = new EnemyState(def);
            std.Roll(a);
            DifficultyProfile.Active = DifficultyProfile.For(2);
            SeededRng b = new SeededRng(7);
            EnemyState hard = new EnemyState(def);
            hard.Roll(b);
            Assert.AreEqual(DifficultyProfile.For(2).ScaleEnemyHp(std.FullHp), hard.FullHp);
            Assert.AreEqual(hard.FullHp, hard.NowHp);
            Assert.AreEqual(std.Str, hard.Str);
            Assert.AreEqual(std.San, hard.San);
            Assert.AreEqual(a.Next(0, 1000), b.Next(0, 1000));
        }
    }
}
