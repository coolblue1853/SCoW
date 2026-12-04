using NUnit.Framework;
using SCoW.Core.Rules;
using SCoW.Core.Save;
using SCoW.Core.Ui;

namespace SCoW.Tests
{
    /// <summary>DX-0·DX-1: 표시 전용 단계·DiceShow 계산이 규칙(ResolveValueWithBonus)과 어긋나지 않는지, 설정 새 필드 기본값.</summary>
    public class DiceShowTests
    {
        [Test]
        public void TierOf_Boundaries_Target55()
        {
            Assert.AreEqual(RollTier.Regular, RollTierRules.TierOf(55, 55, SuccessLevel.Success));
            Assert.AreEqual(RollTier.Regular, RollTierRules.TierOf(28, 55, SuccessLevel.Success));
            Assert.AreEqual(RollTier.Hard, RollTierRules.TierOf(27, 55, SuccessLevel.Success));
            Assert.AreEqual(RollTier.Hard, RollTierRules.TierOf(12, 55, SuccessLevel.Success));
            Assert.AreEqual(RollTier.Extreme, RollTierRules.TierOf(11, 55, SuccessLevel.Success));
        }

        [Test]
        public void TierOf_LevelWinsOverValue()
        {
            Assert.AreEqual(RollTier.Critical, RollTierRules.TierOf(1, 55, SuccessLevel.CriticalSuccess));
            Assert.AreEqual(RollTier.Fumble, RollTierRules.TierOf(100, 55, SuccessLevel.Fumble));
            Assert.AreEqual(RollTier.Failure, RollTierRules.TierOf(56, 55, SuccessLevel.Failure));
            Assert.AreEqual(RollTier.Failure, RollTierRules.TierOf(10, 55, SuccessLevel.Failure)); // 완벽주의로 강등된 성공
        }

        [Test]
        public void TierOf_MatchesEvaluate_AllValues()
        {
            for (int target = 1; target <= SkillCheck.MaxTarget; target += 7)
            {
                for (int v = 1; v <= 100; v++)
                {
                    SuccessLevel lv = SkillCheck.Evaluate(v, target);
                    RollTier t = RollTierRules.TierOf(v, target, lv);
                    Assert.AreEqual(lv == SuccessLevel.Fumble, t == RollTier.Fumble);
                    Assert.AreEqual(lv == SuccessLevel.CriticalSuccess, t == RollTier.Critical);
                    Assert.AreEqual(lv == SuccessLevel.Failure, t == RollTier.Failure);
                }
            }
        }

        [Test]
        public void Build_ChosenDiceMatchesResolveValue_AllFaces_AllConditions()
        {
            Condition[] conds = { Condition.Nomal, Condition.Good, Condition.Best, Condition.Bad, Condition.Worst };
            int checkedCount = 0;
            foreach (Condition c in conds)
            {
                for (int assist = 0; assist <= 2; assist++)
                {
                    // 10^4 가지 눈(1의 자리·10의 자리 x 보정 한 쌍)을 전부, 도움 다이스 눈은 고정 두 벌로.
                    for (int u = 0; u < 10; u++)
                    {
                        for (int t = 0; t < 10; t++)
                        {
                            for (int xu = 0; xu < 10; xu++)
                            {
                                for (int xt = 0; xt < 10; xt++)
                                {
                                    DiceFaces f = new DiceFaces(u, t * 10, xu, xt * 10, (xu + u + 4) % 10, (xt + t + 5) % 10 * 10);
                                    int[] extra = { (t + xt + 3) % 10 * 10, (u + xu + 7) % 10 * 10 };
                                    int expected = SkillCheck.ResolveValueWithBonus(c, f, assist, extra);
                                    DiceShow s = DiceShowBuilder.From(f, c, 55, assist, extra);
                                    int shown = s.Tens[s.ChosenTensIndex] + s.Unit;
                                    Assert.AreEqual(expected, s.Value);
                                    Assert.AreEqual(expected, shown == 0 ? 100 : shown, c + " a" + assist + " " + u + t + xu + xt);
                                    checkedCount++;
                                }
                            }
                        }
                    }
                }
            }
            Assert.AreEqual(5 * 3 * 10000, checkedCount);
        }

        [Test]
        public void Build_BonusPenaltyCounts()
        {
            DiceFaces f = new DiceFaces(3, 40, 2, 60, 1, 10);
            Assert.AreEqual(1, DiceShowBuilder.From(f, Condition.Best, 55, 0, null).Bonus);
            Assert.AreEqual(1, DiceShowBuilder.From(f, Condition.Worst, 55, 0, null).Penalty);
            DiceShow nomal = DiceShowBuilder.From(f, Condition.Nomal, 55, 0, null);
            Assert.AreEqual(1, nomal.Tens.Length);
            Assert.AreEqual(0, nomal.Bonus + nomal.Penalty);
            DiceShow assisted = DiceShowBuilder.From(f, Condition.Nomal, 55, 1, new[] { 20 });
            Assert.AreEqual(2, assisted.Tens.Length);
            Assert.AreEqual(1, assisted.ChosenTensIndex);
            Assert.AreEqual(1, assisted.Bonus);
        }

        [Test]
        public void SameSeed_ShowValueEqualsRollResult()
        {
            // 연출은 난수를 쓰지 않는다: 같은 시드로 RollWithAssist 가 굴린 값과, 같은 난수열에서 만든 DiceShow 값이 같다.
            for (int seed = 1; seed <= 200; seed++)
            {
                foreach (Condition c in new[] { Condition.Nomal, Condition.Best, Condition.Worst })
                {
                    for (int assist = 0; assist <= 2; assist++)
                    {
                        RollResult r = SkillCheck.RollWithAssist(new SeededRng(seed), 50, c, assist);
                        SeededRng rng = new SeededRng(seed);
                        DiceFaces f = SkillCheck.RollFaces(rng);
                        int[] extra = new int[assist];
                        for (int i = 0; i < assist; i++)
                        {
                            extra[i] = rng.Next(0, 10) * 10;
                        }
                        DiceShow s = DiceShowBuilder.From(f, c, 50, assist, extra);
                        Assert.AreEqual(r.Value, s.Value);
                        Assert.AreEqual(r.Level, s.Level);
                    }
                }
            }
        }

        [Test]
        public void FromValue_SplitsAndHundredIsDoubleZero()
        {
            DiceShow s = DiceShowBuilder.FromValue(100, 55, SuccessLevel.Fumble);
            Assert.AreEqual(0, s.Tens[0]);
            Assert.AreEqual(0, s.Unit);
            DiceShow t = DiceShowBuilder.FromValue(47, 55, SuccessLevel.Success).WithLevel(SuccessLevel.Failure);
            Assert.AreEqual(40, t.Tens[0]);
            Assert.AreEqual(7, t.Unit);
            Assert.AreEqual(RollTier.Failure, t.Tier);
            Assert.AreEqual(47, t.Value);
        }

        [Test]
        public void Build_DistanceIsValueMinusTarget()
        {
            DiceShow s = DiceShowBuilder.From(new DiceFaces(8, 40, 0, 0, 0, 0), Condition.Nomal, 40, 0, null);
            Assert.AreEqual(48, s.Value);
            Assert.AreEqual(8, s.Distance);
            Assert.AreEqual(RollTier.Failure, s.Tier);
            Assert.IsFalse(s.IsSuccess);
        }

        [Test]
        public void Settings_OldFile_DefaultsOverheadNoHold()
        {
            SettingsData d = new SettingsData();
            Assert.AreEqual(SettingsData.DiceStyleOverhead, d.DiceStyle);
            Assert.IsFalse(d.DiceHold);
            d.DiceStyle = 9;
            d.Sanitize();
            Assert.AreEqual(SettingsData.DiceStyleOverhead, d.DiceStyle);
            d.DiceStyle = SettingsData.DiceStyleClassic;
            d.Sanitize();
            Assert.AreEqual(SettingsData.DiceStyleClassic, d.DiceStyle);
        }
    }
}
