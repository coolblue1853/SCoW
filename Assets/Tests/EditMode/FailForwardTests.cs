using System.Collections.Generic;
using NUnit.Framework;
using SCoW.Core.State;
using SCoW.Core.Story;

namespace SCoW.Tests
{
    /// <summary>GP-1 G2: 핵심 단서 판정 실패 시 전진. core 노드는 실패해도 성공 가지의 효과·줄을 얻고 대가를 치른다.</summary>
    public sealed class FailForwardTests
    {
        private const string Json = "{\"id\":\"t\",\"topics\":[{\"id\":\"j\",\"cases\":[{\"node\":\"j\"}]},{\"id\":\"p\",\"cases\":[{\"node\":\"p\"}]}],\"nodes\":{"
            + "\"j\":{\"core\":true,\"onSuccess\":\"s\",\"onFail\":\"f\",\"onEnter\":\"set:always\"},"
            + "\"p\":{\"onSuccess\":\"s\",\"onFail\":\"f\"},"
            + "\"s\":{\"onEnter\":\"set:clue\"},\"f\":{\"onEnter\":\"set:failed\"}}}";

        private static StoryScript Load(string json)
        {
            StoryLoadResult lr = StoryScriptLoader.Load(json);
            Assert.IsTrue(lr.Ok, string.Join("|", lr.Errors));
            return lr.Script;
        }

        private static GameState Run(StoryScript script, string topic, JudgeOutcome outcome)
        {
            GameState gs = GameState.New();
            GameStateAccess acc = new GameStateAccess(gs);
            StoryResolution r = StoryResolver.ResolveJudge(script, topic, outcome, acc, acc, DialogPilotEquivalenceTests.Csv, new List<string>());
            Assert.IsNotNull(r);
            return gs;
        }

        [Test]
        public void CoreNode_Fail_GivesClueAndPaysDefaultTimeCost()
        {
            GameState gs = Run(Load(Json), "j", JudgeOutcome.Fail);
            Assert.IsTrue(gs.GetFlag("failed"), "실패 가지 효과도 그대로");
            Assert.IsTrue(gs.GetFlag("clue"), "단서는 얻는다");
            Assert.AreEqual(GameState.New().GetCounter(CounterKeys.timeCount) + 1, gs.GetCounter(CounterKeys.timeCount));
        }

        [Test]
        public void CoreNode_CritFail_AlsoFailsForward()
        {
            GameState gs = Run(Load(Json), "j", JudgeOutcome.CritFail);
            Assert.IsTrue(gs.GetFlag("clue"));
        }

        [Test]
        public void CoreNode_Success_NoCost()
        {
            GameState gs = Run(Load(Json), "j", JudgeOutcome.Success);
            Assert.IsTrue(gs.GetFlag("clue"));
            Assert.IsFalse(gs.GetFlag("failed"));
            Assert.AreEqual(GameState.New().GetCounter(CounterKeys.timeCount), gs.GetCounter(CounterKeys.timeCount));
        }

        [Test]
        public void NonCoreNode_Fail_Unchanged()
        {
            GameState gs = Run(Load(Json), "p", JudgeOutcome.Fail);
            Assert.IsTrue(gs.GetFlag("failed"));
            Assert.IsFalse(gs.GetFlag("clue"));
            Assert.AreEqual(GameState.New().GetCounter(CounterKeys.timeCount), gs.GetCounter(CounterKeys.timeCount));
        }

        [Test]
        public void CustomFailCost_ReplacesDefault()
        {
            string json = Json.Replace("\"core\":true,", "\"core\":true,\"failCost\":\"set:paid\",");
            GameState gs = Run(Load(json), "j", JudgeOutcome.Fail);
            Assert.IsTrue(gs.GetFlag("paid"));
            Assert.AreEqual(GameState.New().GetCounter(CounterKeys.timeCount), gs.GetCounter(CounterKeys.timeCount), "기본 시간 대가는 빠진다");
        }

        [Test]
        public void BadFailCost_IsLoadError()
        {
            string json = Json.Replace("\"core\":true,", "\"core\":true,\"failCost\":\"nope:1\",");
            Assert.IsFalse(StoryScriptLoader.Load(json).Ok);
        }

        // 판정 데이터: 핵심 단서 4곳(Docs/Playtest/CoreClues.md). 실패 줄 → 전진 한 줄(9001) → 성공 줄 순, 단서 효과, 시간 +1.
        [TestCase("Sewer : Picking", "1st_Riverside:71|2nd_NoonEvent:9001|1st_Riverside:70")]
        [TestCase("Accident Site : Check", "2nd_NoonEvent:187|2nd_NoonEvent:9001|2nd_NoonEvent:180|2nd_NoonEvent:181|2nd_NoonEvent:182|2nd_NoonEvent:183")]
        [TestCase("DeadBody : Diagnosis", "2nd_NoonEvent:155|2nd_NoonEvent:156|2nd_NoonEvent:9001|2nd_NoonEvent:147|2nd_NoonEvent:148|2nd_NoonEvent:149|2nd_NoonEvent:150|2nd_NoonEvent:151|2nd_NoonEvent:152|2nd_NoonEvent:153|2nd_NoonEvent:154")]
        [TestCase("DeadBody : Look", "2nd_NoonEvent:161|2nd_NoonEvent:9001|2nd_NoonEvent:157|2nd_NoonEvent:158|2nd_NoonEvent:159|2nd_NoonEvent:160")]
        public void JudgeJson_CoreNodes_FailForward_ExactLinesAndCost(string topic, string expectedLines)
        {
            StoryScript script = DialogPilotEquivalenceTests.Script("Judge");
            foreach (JudgeOutcome outcome in new[] { JudgeOutcome.Fail, JudgeOutcome.CritFail })
            {
                GameState gs = GameState.New();
                int t0 = gs.GetCounter(CounterKeys.timeCount);
                GameStateAccess acc = new GameStateAccess(gs);
                List<string> errors = new List<string>();
                StoryResolution r = StoryResolver.ResolveJudge(script, topic, outcome, acc, acc, DialogPilotEquivalenceTests.Csv, errors);
                Assert.AreEqual(0, errors.Count, string.Join("|", errors.ToArray()));
                List<string> lines = new List<string>();
                for (int i = 0; i < r.Lines.Count; i++) { lines.Add(r.Lines[i].ToString()); }
                Assert.AreEqual(expectedLines, string.Join("|", lines.ToArray()), topic);
                Assert.IsTrue(r.FailedForward);
                Assert.AreEqual(t0 + 1, gs.GetCounter(CounterKeys.timeCount), topic);
            }
        }

        [Test]
        public void JudgeJson_SewerPicking_Fail_GivesKeyFlag()
        {
            GameState gs = Run(DialogPilotEquivalenceTests.Script("Judge"), "Sewer : Picking", JudgeOutcome.Fail);
            Assert.IsTrue(gs.GetFlag("sewerPicingSucc"));
        }

        [Test]
        public void TimeCost_NeverPassesLastSlot()
        {
            GameState gs = GameState.New();
            gs.SetCounter(CounterKeys.timeCount, SCoW.Core.World.WorldClock.LastSlot);
            GameStateAccess acc = new GameStateAccess(gs);
            StoryResolver.ResolveJudge(Load(Json), "j", JudgeOutcome.Fail, acc, acc, DialogPilotEquivalenceTests.Csv, new List<string>());
            Assert.AreEqual(SCoW.Core.World.WorldClock.LastSlot, gs.GetCounter(CounterKeys.timeCount));
            gs.SetCounter(CounterKeys.timeCount, SCoW.Core.World.WorldClock.LastSlot - 1);
            StoryResolver.ResolveJudge(Load(Json), "j", JudgeOutcome.Fail, acc, acc, DialogPilotEquivalenceTests.Csv, new List<string>());
            Assert.AreEqual(SCoW.Core.World.WorldClock.LastSlot, gs.GetCounter(CounterKeys.timeCount));
        }

        [Test]
        public void NonCore_WithFailCost_IsLoadError()
        {
            string json = Json.Replace("\"p\":{", "\"p\":{\"failCost\":\"set:x\",");
            Assert.IsFalse(StoryScriptLoader.Load(json).Ok);
        }

        [Test]
        public void JudgeJson_CoreSet_IsExactlyTheDocumentedFour()
        {
            StoryScript script = DialogPilotEquivalenceTests.Script("Judge");
            List<string> core = new List<string>();
            foreach (KeyValuePair<string, StoryNode> kv in script.Nodes)
            {
                if (kv.Value.Core) { core.Add(kv.Key); }
            }
            core.Sort();
            Assert.AreEqual("Accident Site : Check@0|DeadBody : Diagnosis@0|DeadBody : Look@0|Sewer : Picking@0", string.Join("|", core.ToArray()));
        }
    }
}
