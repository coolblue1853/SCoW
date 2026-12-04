using System.Collections.Generic;
using System.Globalization;
using SCoW.Core.Rules;
using SCoW.Core.State;

namespace SCoW.Core.Story
{
    public abstract class Effect
    {
        public abstract void Apply(IStateWriter w, IStateReader r, IStoryHost host);
    }

    public sealed class SetFlag : Effect
    {
        public readonly string Key;
        public readonly bool Value;
        public SetFlag(string key, bool value) { Key = key; Value = value; }
        public override void Apply(IStateWriter w, IStateReader r, IStoryHost host) { w.SetFlag(Key, Value); }
    }

    public sealed class AddCounter : Effect
    {
        public readonly string Key;
        public readonly int Delta;
        public AddCounter(string key, int delta) { Key = key; Delta = delta; }
        public override void Apply(IStateWriter w, IStateReader r, IStoryHost host)
        {
            w.SetCounter(Key, r.GetCounter(Key) + Delta);
        }
    }

    public sealed class SetCounter : Effect
    {
        public readonly string Key;
        public readonly int Value;
        public SetCounter(string key, int value) { Key = key; Value = value; }
        public override void Apply(IStateWriter w, IStateReader r, IStoryHost host) { w.SetCounter(Key, Value); }
    }

    /// <summary>
    /// 시간을 n 칸 흘린다(time:n). 마지막 칸(WorldClock.LastSlot)을 넘기지 않는다(DirectingManager 가 == LastSlot 로 엔딩을 가르므로 건너뛰면 안 된다).
    /// 이미 마지막 칸이면 아무 일도 없다. 실패 시 전진 대가(GP-1 G2)의 기본값.
    /// </summary>
    public sealed class AdvanceTime : Effect
    {
        public readonly int Slots;
        public AdvanceTime(int slots) { Slots = slots; }
        public override void Apply(IStateWriter w, IStateReader r, IStoryHost host)
        {
            int now = r.GetCounter(CounterKeys.timeCount);
            int next = now + Slots;
            if (next > SCoW.Core.World.WorldClock.LastSlot) { next = SCoW.Core.World.WorldClock.LastSlot; }
            if (next > now) { w.SetCounter(CounterKeys.timeCount, next); }
        }
    }

    public sealed class GotoNode : Effect
    {
        public readonly string NodeId;
        public GotoNode(string nodeId) { NodeId = nodeId; }
        public override void Apply(IStateWriter w, IStateReader r, IStoryHost host)
        {
            if (host != null) { host.Goto(NodeId); }
        }
    }

    public sealed class StartBattle : Effect
    {
        public readonly string BattleId;
        public StartBattle(string battleId) { BattleId = battleId; }
        public override void Apply(IStateWriter w, IStateReader r, IStoryHost host)
        {
            if (host != null) { host.StartBattle(BattleId); }
        }
    }

    public sealed class RunCheck : Effect
    {
        public readonly string Skill;
        public readonly string Difficulty;
        public readonly string OkNode;
        public readonly string FailNode;
        public RunCheck(string skill, string difficulty, string okNode, string failNode)
        {
            Skill = skill; Difficulty = difficulty; OkNode = okNode; FailNode = failNode;
        }
        public override void Apply(IStateWriter w, IStateReader r, IStoryHost host)
        {
            if (host != null) { host.RequestCheck(Skill, Difficulty, OkNode, FailNode); }
        }
    }

    /// <summary>동료 합류(join:id). 이미 합류했으면 아무것도 하지 않는다(체력 재충전 방지). 모르는 id 는 무시한다.</summary>
    public sealed class JoinParty : Effect
    {
        public readonly string CompanionId;
        public JoinParty(string id) { CompanionId = id; }
        public override void Apply(IStateWriter w, IStateReader r, IStoryHost host)
        {
            CompanionDef def = CompanionDefs.Get(CompanionId);
            if (def == null || r.GetFlag(PartyKeys.Joined(def.Id))) { return; }
            PartyState.Join(r, w, def);
        }
    }

    /// <summary>
    /// 신체 손상 이벤트 효과(limb.step:부위,n). 지정 부위를 n 단계 올린다(LimbLoss.md 1-2). 필수 진행 장면에는 쓰지 않는다.
    /// GameStateAccess 로 감싼 실제 상태에서만 동작하고, 끔 모드·다른 상태 구현에서는 아무것도 하지 않는다.
    /// </summary>
    public sealed class LimbStep : Effect
    {
        public readonly LimbPart Part;
        public readonly int Steps;
        public LimbStep(LimbPart part, int steps) { Part = part; Steps = steps; }
        public override void Apply(IStateWriter w, IStateReader r, IStoryHost host)
        {
            GameStateAccess access = w as GameStateAccess;
            if (access != null) { LimbRuntime.StepPart(access.State, Part, Steps); }
        }
    }

    public static class EffectRunner
    {
        public static void ApplyAll(Effect[] effects, IStateWriter w, IStateReader r, IStoryHost host)
        {
            if (effects == null) { return; }
            for (int i = 0; i < effects.Length; i++)
            {
                effects[i].Apply(w, r, host);
            }
        }
    }

    /// <summary>
    /// 효과 DSL. ';' 로 여러 개 구분. set:flag, clear:flag, add:counter,정수, setc:counter,정수,
    /// join:동료id, goto:node, battle:id, check:skill,difficulty,okNode,failNode, limb.step:부위,정수(1~3). 빈 문자열은 효과 없음.
    /// </summary>
    public static class EffectParser
    {
        public static ParseOutcome<Effect[]> Parse(string src)
        {
            ParseOutcome<Effect[]> r = new ParseOutcome<Effect[]>();
            List<Effect> list = new List<Effect>();
            if (!string.IsNullOrWhiteSpace(src))
            {
                string[] parts = src.Split(';');
                for (int i = 0; i < parts.Length; i++)
                {
                    string p = parts[i].Trim();
                    if (p.Length == 0) { continue; }
                    string err = ParseOne(p, list);
                    if (err != null)
                    {
                        r.Error = err + ": " + p;
                        return r;
                    }
                }
            }
            r.Value = list.ToArray();
            return r;
        }

        private static string ParseOne(string p, List<Effect> list)
        {
            int colon = p.IndexOf(':');
            if (colon <= 0) { return "':' 없음"; }
            string verb = p.Substring(0, colon);
            string[] a = p.Substring(colon + 1).Split(',');
            for (int i = 0; i < a.Length; i++) { a[i] = a[i].Trim(); }
            int n;
            switch (verb)
            {
                case "set":
                    if (a.Length != 1 || a[0].Length == 0) { return "set 인자 1개 필요"; }
                    list.Add(new SetFlag(a[0], true));
                    return null;
                case "clear":
                    if (a.Length != 1 || a[0].Length == 0) { return "clear 인자 1개 필요"; }
                    list.Add(new SetFlag(a[0], false));
                    return null;
                case "add":
                    if (a.Length != 2 || a[0].Length == 0 || !TryInt(a[1], out n)) { return "add:이름,정수 형식"; }
                    list.Add(new AddCounter(a[0], n));
                    return null;
                case "time":
                    if (a.Length != 1 || !TryInt(a[0], out n) || n < 1) { return "time:칸수(1 이상) 형식"; }
                    list.Add(new AdvanceTime(n));
                    return null;
                case "setc":
                    if (a.Length != 2 || a[0].Length == 0 || !TryInt(a[1], out n)) { return "setc:이름,정수 형식"; }
                    list.Add(new SetCounter(a[0], n));
                    return null;
                case "join":
                    if (a.Length != 1 || CompanionDefs.Get(a[0]) == null) { return "join 인자는 동료 id(albert, maeve)"; }
                    list.Add(new JoinParty(a[0]));
                    return null;
                case "limb.step":
                    if (a.Length != 2 || !LimbKeys.TryParsePart(a[0], out LimbPart lp) || !TryInt(a[1], out n) || n < 1 || n > 3)
                    {
                        return "limb.step:부위(handr..tongue),1~3 형식";
                    }
                    list.Add(new LimbStep(lp, n));
                    return null;
                case "goto":
                    if (a.Length != 1 || a[0].Length == 0) { return "goto 인자 1개 필요"; }
                    list.Add(new GotoNode(a[0]));
                    return null;
                case "battle":
                    if (a.Length != 1 || a[0].Length == 0) { return "battle 인자 1개 필요"; }
                    list.Add(new StartBattle(a[0]));
                    return null;
                case "check":
                    if (a.Length != 4 || a[0].Length == 0 || a[2].Length == 0 || a[3].Length == 0)
                    {
                        return "check:skill,difficulty,okNode,failNode 형식";
                    }
                    list.Add(new RunCheck(a[0], a[1], a[2], a[3]));
                    return null;
            }
            return "알 수 없는 효과 '" + verb + "'";
        }

        private static bool TryInt(string s, out int n)
        {
            return int.TryParse(s, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out n);
        }
    }
}
