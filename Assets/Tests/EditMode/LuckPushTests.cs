using System.Collections.Generic;
using NUnit.Framework;
using SCoW.Core.Rules;
using SCoW.Core.State;
using SCoW.Core.Story;

namespace SCoW.Tests
{
    /// <summary>GP-2: 행운 소모(SkillCheck.SpendLuck)와 밀어붙이기(PushPolicy·PushCost, 노드 pushCost).</summary>
    public sealed class LuckPushTests
    {
        private static RollResult Fail(int value, int target)
        {
            return new RollResult(value, target, SkillCheck.Evaluate(value, target));
        }

        [Test]
        public void Spend_LowersValueToTargetAndTakesLuck()
        {
            RollResult r = Fail(63, 55);
            int luck = 20;
            RollResult after;
            int spent = SkillCheck.SpendLuck(r, ref luck, RollKind.Skill, false, false, out after);
            Assert.AreEqual(8, spent);
            Assert.AreEqual(12, luck);
            Assert.AreEqual(55, after.Value);
            Assert.AreEqual(SuccessLevel.Success, after.Level);
        }

        [Test]
        public void Spend_RefusedWhenLuckShort()
        {
            RollResult r = Fail(63, 55);
            int luck = 5;
            RollResult after;
            Assert.AreEqual(-1, SkillCheck.LuckNeeded(r, luck, RollKind.Skill, false));
            Assert.AreEqual(0, SkillCheck.SpendLuck(r, ref luck, RollKind.Skill, false, false, out after));
            Assert.AreEqual(5, luck);
            Assert.AreEqual(SuccessLevel.Failure, after.Level);
        }

        [Test]
        public void Spend_CapIsThirtyPerCheck()
        {
            Assert.AreEqual(30, SkillCheck.LuckNeeded(Fail(85, 55), 90, RollKind.Skill, false));
            Assert.AreEqual(-1, SkillCheck.LuckNeeded(Fail(86, 55), 90, RollKind.Skill, false));
        }

        [TestCase(RollKind.Luck)]
        [TestCase(RollKind.Sanity)]
        [TestCase(RollKind.Combat)]
        public void Spend_ForbiddenForNonSkillRolls(RollKind kind)
        {
            Assert.AreEqual(-1, SkillCheck.LuckNeeded(Fail(60, 55), 50, kind, false));
        }

        [Test]
        public void Spend_ForbiddenAfterPushAndOnFumble()
        {
            Assert.AreEqual(-1, SkillCheck.LuckNeeded(Fail(60, 55), 50, RollKind.Skill, true));
            Assert.AreEqual(SuccessLevel.Fumble, Fail(97, 90).Level);
            Assert.AreEqual(-1, SkillCheck.LuckNeeded(Fail(97, 90), 50, RollKind.Skill, false));
        }

        [Test]
        public void Spend_AlreadySuccessCostsNothing()
        {
            RollResult r = new RollResult(40, 55, SuccessLevel.Success);
            int luck = 30;
            RollResult after;
            Assert.AreEqual(0, SkillCheck.SpendLuck(r, ref luck, RollKind.Skill, false, false, out after));
            Assert.AreEqual(30, luck);
        }

        [Test]
        public void Spend_PerfectionismNeedsCriticalRange()
        {
            // 완벽주의: 일반 성공은 실패. 대성공(기능치/3 이하)까지 낮춰야 성공으로 친다.
            RollResult r = new RollResult(31, 30, SkillCheck.Evaluate(31, 30, true));
            int luck = 50;
            RollResult after;
            int spent = SkillCheck.SpendLuck(r, ref luck, RollKind.Skill, false, true, out after);
            Assert.AreEqual(21, spent);
            Assert.AreEqual(10, after.Value);
            Assert.AreEqual(SuccessLevel.CriticalSuccess, after.Level);
            Assert.AreEqual(29, luck);
        }

        [Test]
        public void Spend_NeverBelowOne()
        {
            RollResult r = new RollResult(3, 0, SuccessLevel.Failure);
            Assert.AreEqual(-1, SkillCheck.LuckNeeded(r, 90, RollKind.Skill, false));
        }

        [Test]
        public void Classify_ByPointAndSubject()
        {
            Assert.AreEqual(RollKind.Skill, PushPolicy.Classify("dialog", "Rhetoric"));
            Assert.AreEqual(RollKind.Skill, PushPolicy.Classify("Item", "Medicine"));
            Assert.AreEqual(RollKind.Sanity, PushPolicy.Classify("dialog", "Sanity"));
            Assert.AreEqual(RollKind.Luck, PushPolicy.Classify("dialog", "Luck"));
            Assert.AreEqual(RollKind.Combat, PushPolicy.Classify("MS_attack", "MarkmenshipPoint"));
            Assert.AreEqual(RollKind.Combat, PushPolicy.Classify("PT_Fabian", "Deftness"));
            Assert.AreEqual(RollKind.Combat, PushPolicy.Classify("never-seen", "Str"));
        }

        [Test]
        public void CanPush_Matrix()
        {
            PushCost cost = PushCost.Default;
            Assert.IsTrue(PushPolicy.CanPush(RollKind.Skill, SuccessLevel.Failure, false, false, cost));
            Assert.IsTrue(PushPolicy.CanPush(RollKind.Skill, SuccessLevel.Fumble, false, false, cost));
            Assert.IsFalse(PushPolicy.CanPush(RollKind.Skill, SuccessLevel.Success, false, false, cost), "성공");
            Assert.IsFalse(PushPolicy.CanPush(RollKind.Skill, SuccessLevel.Failure, true, false, cost), "한 번만");
            Assert.IsFalse(PushPolicy.CanPush(RollKind.Skill, SuccessLevel.Failure, false, true, cost), "핵심 단서");
            Assert.IsFalse(PushPolicy.CanPush(RollKind.Skill, SuccessLevel.Failure, false, false, PushCost.None), "none");
            Assert.IsFalse(PushPolicy.CanPush(RollKind.Sanity, SuccessLevel.Failure, false, false, cost));
            Assert.IsFalse(PushPolicy.CanPush(RollKind.Luck, SuccessLevel.Failure, false, false, cost));
            Assert.IsFalse(PushPolicy.CanPush(RollKind.Combat, SuccessLevel.Failure, false, false, cost));
        }

        [Test]
        public void ResolvePushed_FailureBecomesFumble()
        {
            RollResult worse = PushPolicy.ResolvePushed(Fail(70, 55));
            Assert.AreEqual(SuccessLevel.Fumble, worse.Level);
            Assert.AreEqual(70, worse.Value);
            RollResult ok = new RollResult(20, 55, SuccessLevel.Success);
            Assert.AreEqual(SuccessLevel.Success, PushPolicy.ResolvePushed(ok).Level);
        }

        [Test]
        public void PushCost_ParseAndPreview()
        {
            PushCost c;
            Assert.IsTrue(PushCost.TryParse("san:1d3*5", out c));
            Assert.AreEqual(PushCostKind.San, c.Kind);
            Assert.AreEqual(5, c.Min);
            Assert.AreEqual(15, c.Max);
            Assert.AreEqual("SAN -5~15", c.Preview);
            Assert.AreEqual("SAN -5~15", PushCost.Default.Preview);
            Assert.IsTrue(PushCost.TryParse("hp:1d6", out c));
            Assert.AreEqual("HP -1~6", c.Preview);
            Assert.IsTrue(PushCost.TryParse("time:1", out c));
            Assert.AreEqual("Time +1", c.Preview);
            Assert.AreEqual(1, c.Roll(new SeededRng(1)));
            Assert.IsTrue(PushCost.TryParse("none", out c));
            Assert.AreEqual(PushCostKind.None, c.Kind);
            foreach (string bad in new[] { "", "san", "san:xyz", "time:0", "mp:1d3", "hp:" })
            {
                Assert.IsFalse(PushCost.TryParse(bad, out c), bad);
            }
        }

        [Test]
        public void PushCost_RollStaysInRange()
        {
            SeededRng rng = new SeededRng(7);
            PushCost c = PushCost.Default;
            for (int i = 0; i < 200; i++)
            {
                int v = c.Roll(rng);
                Assert.IsTrue(v >= 5 && v <= 15 && v % 5 == 0, v.ToString());
            }
        }

        private const string Json = "{\"id\":\"t\",\"topics\":[{\"id\":\"a\",\"cases\":[{\"node\":\"a\"}]},{\"id\":\"b\",\"cases\":[{\"node\":\"b\"}]},{\"id\":\"c\",\"cases\":[{\"node\":\"c\"}]}],\"nodes\":{"
            + "\"a\":{\"onSuccess\":\"s\",\"onFail\":\"s\",\"pushCost\":\"hp:1d6\"},"
            + "\"b\":{\"onSuccess\":\"s\",\"onFail\":\"s\"},"
            + "\"c\":{\"core\":true,\"onSuccess\":\"s\",\"onFail\":\"s\"},"
            + "\"s\":{}}}";

        [Test]
        public void Node_PushCostField_DefaultsAndOverrides()
        {
            StoryLoadResult lr = StoryScriptLoader.Load(Json);
            Assert.IsTrue(lr.Ok, string.Join("|", lr.Errors));
            GameStateAccess acc = new GameStateAccess(GameState.New());
            StoryNode a = StoryResolver.FindJudgeNode(lr.Script, "a", acc);
            StoryNode b = StoryResolver.FindJudgeNode(lr.Script, "b", acc);
            StoryNode c = StoryResolver.FindJudgeNode(lr.Script, "c", acc);
            Assert.AreEqual(PushCostKind.Hp, a.PushCost.Kind);
            Assert.AreEqual(PushCostKind.San, b.PushCost.Kind, "기본 대가");
            Assert.IsTrue(c.Core);
        }

        [Test]
        public void Node_BadPushCost_IsLoadError()
        {
            StoryLoadResult lr = StoryScriptLoader.Load(Json.Replace("hp:1d6", "gold:5"));
            Assert.IsFalse(lr.Ok);
        }

        [Test]
        public void OldSave_WithoutSpentKey_ReadsZero()
        {
            GameState s = GameState.New();
            Assert.AreEqual(0, s.GetCounter(LuckKeys.Spent));
            s.SetCounter(LuckKeys.Spent, 12);
            GameState copy = s.Clone();
            Assert.AreEqual(12, copy.GetCounter(LuckKeys.Spent));
            Assert.IsFalse(new List<string>(CounterKeys.All).Contains(LuckKeys.Spent), "기존 키 표는 불변");
        }
    }
}
