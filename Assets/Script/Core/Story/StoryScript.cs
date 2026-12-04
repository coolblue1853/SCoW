using System.Collections.Generic;

namespace SCoW.Core.Story
{
    public sealed class StoryScript
    {
        public string Id = "";
        public List<StoryTopic> Topics = new List<StoryTopic>();
        public Dictionary<string, StoryNode> Nodes = new Dictionary<string, StoryNode>();

        /// <summary>이 id 의 Topic 이 있는가(Case 가 맞는지는 보지 않는다). 키워드 대사의 "NPC/*" 기본 토픽 대체 판단용.</summary>
        public bool HasTopic(string topicId)
        {
            for (int i = 0; i < Topics.Count; i++)
            {
                if (Topics[i].Id == topicId) { return true; }
            }
            return false;
        }

        /// <summary>위에서부터 첫 번째로 맞는 Case 의 노드 id. 없으면 null.</summary>
        public StoryCase Pick(string topicId, IStateReader s)
        {
            for (int i = 0; i < Topics.Count; i++)
            {
                if (Topics[i].Id != topicId) { continue; }
                List<StoryCase> cases = Topics[i].Cases;
                for (int j = 0; j < cases.Count; j++)
                {
                    if (cases[j].When.Eval(s)) { return cases[j]; }
                }
            }
            return null;
        }
    }

    public sealed class StoryTopic
    {
        public string Id = "";
        public List<StoryCase> Cases = new List<StoryCase>();
    }

    public sealed class StoryCase
    {
        public Condition When = Condition.Always;
        public Effect[] Pre = new Effect[0];
        public string NodeId = "";
    }

    public sealed class StoryChoice
    {
        public string TextKey = "";
        public Condition When = Condition.Always;
        public string Next = "";
    }

    public sealed class StoryNode
    {
        public string Id = "";
        public string Speaker = "";
        /// <summary>대사 본문 CSV 의 ID(파일은 StoryScript.Id 와 같은 이름 또는 TextFile).</summary>
        public string TextKey = "";
        public string Sprite = "";
        public Effect[] OnEnter = new Effect[0];
        public StoryChoice[] Choices = new StoryChoice[0];
        public string Next = "";
        /// <summary>판정이 있으면 "skill,difficulty".</summary>
        public string CheckId = "";
        /// <summary>
        /// 판정 노드의 결과별 다음(노드 id 또는 Topic id. Topic 이면 Case 조건으로 다시 고른다). 하나라도 있으면 판정 노드다(StoryResolver.ResolveJudge).
        /// 대성공/대실패 칸이 비면 각각 OnSuccess/OnFail 로 간다(옛 InteractionController.RetrunDialogResult 는 대성공=성공, 대실패=실패로 같이 다뤘다).
        /// </summary>
        public string OnSuccess = "";
        public string OnFail = "";
        public string OnCritSuccess = "";
        public string OnCritFail = "";
        /// <summary>
        /// 핵심 단서 판정(GP-1 G2). 실패·대실패여도 성공 가지의 효과와 줄을 이어 얻고(실패 줄 → FailText → 성공 줄), FailCost 를 치른다.
        /// 기존 노드는 false 라 동작이 변하지 않는다.
        /// </summary>
        public bool Core;
        /// <summary>Core 실패 대가 효과. JSON "failCost" 가 없으면 시간 +1(add:timeCount,1).</summary>
        public Effect[] FailCost = new Effect[0];
        /// <summary>Core 실패 시 실패 줄과 성공 줄 사이에 끼는 한 줄(CSV 참조, 비면 없음).</summary>
        public string FailText = "";
        /// <summary>
        /// 밀어붙이기 대가(GP-2). JSON "pushCost"("none"/"san:1d3*5"/"hp:1d6"/"time:1"), 없으면 기본(SAN 1d3*5). 판정 노드에서만 쓴다.
        /// 핵심 단서(Core)는 실패 시 전진이 있으므로 밀어붙이기를 열지 않는다(PushPolicy.CanPush).
        /// </summary>
        public SCoW.Core.Rules.PushCost PushCost = SCoW.Core.Rules.PushCost.Default;

        public bool IsJudge
        {
            get { return OnSuccess.Length > 0 || OnFail.Length > 0 || OnCritSuccess.Length > 0 || OnCritFail.Length > 0; }
        }
    }
}
