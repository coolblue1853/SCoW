using System.IO;
using System.Text;
using SCoW.Core.Rules;
using SCoW.Core.Sewer;
using SCoW.Core.State;
using UnityEngine;

/// <summary>
/// LIMB-1 L9 통합 검증 도구(에디터 플레이 모드 전용). FlowPlaytestDriver 위에 하수도 걷기와 신체 손상 주입을 얹는다.
/// 메모리 GameState 만 바꾸고 세이브 슬롯은 쓰지 않는다. execute_code 에서 LimbFlowDriver.* 를 부른다.
/// </summary>
public static class LimbFlowDriver
{
    private static GameState State { get { return GameRoot.Instance.State; } }

    /// <summary>시드를 고정하고 하수도 입구에 선 뒤 난이도를 정한다(LimbMode 정수: 0 끔, 1 표준, 2 순화).</summary>
    public static string Prep(int seed, int mode)
    {
        Random.InitState(seed);
        string r = FlowPlaytestDriver.SewerSetup(60, 65);
        LimbStore.SetMode(State, (LimbMode)mode);
        return r + " mode=" + LimbStore.GetMode(State);
    }

    /// <summary>문을 steps 번 지난다(가운데, 오른쪽, 왼쪽 순). 방마다 조사 포인트를 하나씩 조사한다. 한 줄씩 로그를 모아 파일에 쓴다.</summary>
    public static string Walk(int steps, string tag)
    {
        StringBuilder sb = new StringBuilder();
        string[] doors = { "Sewer_Middle", "Sewer_Right", "Sewer_Left" };
        for (int i = 0; i < steps; i++)
        {
            string line = null;
            for (int d = 0; d < doors.Length && line == null; d++)
            {
                string r = FlowPlaytestDriver.Door(doors[d]);
                if (!r.StartsWith("NO_POTAL") && !r.StartsWith("BLOCKED") && !r.StartsWith("POTAL_INACTIVE"))
                {
                    line = r;
                }
            }
            sb.Append(i).Append(": ").Append(line == null ? "STUCK " + FlowPlaytestDriver.Info() : line).Append('\n');
            if (line == null)
            {
                break;
            }
            LimbRuntime.OnTimeAdvanced(State);
        }
        sb.Append("limbKeys=").Append(LimbKeys()).Append('\n').Append("save=").Append(FlowPlaytestDriver.SaveSnapshot()).Append('\n');
        Directory.CreateDirectory("Logs/playtest");
        File.WriteAllText("Logs/playtest/limb_flow_" + tag + ".log", sb.ToString());
        return sb.ToString();
    }

    /// <summary>상태에 든 limb.* 키 목록(끔 모드에서 비어야 한다).</summary>
    public static string LimbKeys()
    {
        GameState s = State;
        StringBuilder sb = new StringBuilder();
        foreach (string k in s.Flags) { if (k.IndexOf("limb.", System.StringComparison.Ordinal) >= 0) { sb.Append(k).Append(','); } }
        foreach (string k in s.Counters.Keys) { if (k.IndexOf("limb.", System.StringComparison.Ordinal) >= 0) { sb.Append(k).Append(','); } }
        foreach (string k in s.Texts.Keys) { if (k.IndexOf("limb.", System.StringComparison.Ordinal) >= 0) { sb.Append(k).Append(','); } }
        return sb.ToString();
    }

    /// <summary>다리를 다치게 한다. kind: crutch(한 다리 Lost + 목발), wheel(양다리 Lost + 휠체어), peg(한 다리 Lost + 의족).</summary>
    public static string Injure(string kind)
    {
        LimbSet set = LimbStore.Load(State);
        if (kind == "crutch")
        {
            set.Set(LimbPart.LegL, LimbState.Lost, 1);
            set.HasCrutch = true;
        }
        else if (kind == "wheel")
        {
            set.Set(LimbPart.LegL, LimbState.Lost, 1);
            set.Set(LimbPart.LegR, LimbState.Lost, 1);
            set.HasWheelchair = true;
        }
        else
        {
            set.Set(LimbPart.LegL, LimbState.Lost, 1);
        }
        LimbStore.Save(State, set);
        return Status();
    }

    public static string Status()
    {
        LimbSet set = LimbStore.Load(State);
        MoveProfile m = LimbRules.Move(set);
        return "on=" + LimbRuntime.IsOn(State) + " legMode=" + m.Mode + " speed=" + LimbRuntime.SpeedFactor(State).ToString("F2")
            + " canFlee=" + m.CanFlee + " guard=" + LimbRuntime.CanUse(State, ActionKind.Guard, 0) + " melee=" + LimbRuntime.CanUse(State, ActionKind.Melee, 1);
    }
}
