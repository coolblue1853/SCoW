using SCoW.Core.State;
using SCoW.Core.Story;

namespace SCoW.Core.Sewer
{
    /// <summary>판정 실패로 치를 대가 한 건(순수 값). Kind 가 None 이면 대가 없음.</summary>
    public struct PointPenalty
    {
        public readonly CostKind Kind;
        public readonly int Amount;

        public PointPenalty(CostKind kind, int amount)
        {
            Kind = kind;
            Amount = amount;
        }

        public bool IsNone
        {
            get { return Kind == CostKind.None || Amount <= 0; }
        }
    }

    /// <summary>
    /// 조사 지점 실패 대가 규칙(GP-10 후속, Q-GP-15, 순수 C#). 성공 보상(Knowledge·Story·Gear)은 기존 대사 노드의 단서 플래그가
    /// 이미 처리하므로 여기서 다시 주지 않는다(동작 불변). 실패(Fail·CritFail)일 때만 표의 대가를 돌려준다.
    /// 세이브 키는 추가 없음: 시간은 기존 Counters `timeCount`, SAN 은 `nowSan` 을 쓴다.
    /// </summary>
    public static class RiskPenalties
    {
        /// <summary>결과에 따른 대가. 성공·판정 아님·표 없음은 항상 None.</summary>
        public static PointPenalty Plan(RiskRewardDef def, JudgeOutcome outcome)
        {
            if (def == null || !def.HasRisk || !JudgeOutcomes.IsFail(outcome))
            {
                return new PointPenalty(CostKind.None, 0);
            }
            return new PointPenalty(def.Cost, def.CostAmount);
        }

        /// <summary>방 안에서 판정 이름(토픽)으로 조사 지점을 찾는다. 판정 없는 지점은 대상이 아니다. 없으면 null.</summary>
        public static SewerPoint FindByTopic(SewerRoomDef room, string topic)
        {
            if (room == null || string.IsNullOrEmpty(topic))
            {
                return null;
            }
            for (int i = 0; i < room.Points.Count; i++)
            {
                SewerPoint p = room.Points[i];
                if (p.Check != SewerCheck.None && p.Topic == topic)
                {
                    return p;
                }
            }
            return null;
        }

        /// <summary>시간 칸을 amount 만큼 흘린다(timeCount 증가).</summary>
        public static void AdvanceTime(GameState s, int amount)
        {
            if (amount > 0)
            {
                s.SetCounter(CounterKeys.timeCount, s.GetCounter(CounterKeys.timeCount) + amount);
            }
        }

        /// <summary>SAN 을 깎는다(0 아래로 내려가지 않음). 실제로 깎은 양을 돌려준다.</summary>
        public static int LoseSan(GameState s, int amount)
        {
            int now = s.GetCounter(CounterKeys.nowSan);
            int lost = amount < now ? amount : now;
            if (lost <= 0)
            {
                return 0;
            }
            s.SetCounter(CounterKeys.nowSan, now - lost);
            return lost;
        }

        /// <summary>매복으로 싸울 조우 번호: 아직 만나지 않은 다음 조우(전부 만났으면 마지막). 순서·보상은 건드리지 않는다.</summary>
        public static int AmbushEncounter(GameState s)
        {
            int no = SewerState.MaxEncounter(s) + 1;
            return no > SewerGraph.EncounterCount ? SewerGraph.EncounterCount : no;
        }
    }
}
