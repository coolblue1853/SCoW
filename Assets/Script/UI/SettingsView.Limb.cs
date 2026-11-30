using SCoW.Core.Rules;
using SCoW.Core.State;

/// <summary>
/// 설정창 "신체 손상" 난이도 행(LIMB-1 L4). 값은 설정 파일이 아니라 슬롯(GameState)의 limb.mode 다(LimbLoss.md 4절).
/// 진행 중 슬롯은 더 쉬운 쪽으로만(막힌 쪽은 건너뛰고 가능한 다음 값으로), 끔에서는 켤 수 있다. 캐릭터 생성 화면은 자유.
/// 타이틀처럼 진행 중인 게임이 없으면 값 칸에 "-" 를 보이고 바꾸지 않는다. 슬롯 파일은 건드리지 않는다.
/// </summary>
public sealed partial class SettingsView
{
    private static bool LimbInGame
    {
        get { return GameRoot.Instance != null && (SceneRouter.ActiveId == SceneIds.Main || SceneRouter.ActiveId == SceneIds.SetCharacter); }
    }

    private static LimbMode CurrentLimbMode()
    {
        return LimbStore.GetMode(GameRoot.Instance.State);
    }

    private void BuildLimbRow(int tab)
    {
        string[] names = new string[LimbModeRules.ModeCount];
        for (int i = 0; i < names.Length; i++)
        {
            names[i] = LimbText.Mode(LimbModeRules.At(i), true);
        }
        AddChoice(tab, LimbText.SettingLabel, names, () => LimbInGame ? LimbModeRules.IndexOf(CurrentLimbMode()) : 0, i => ChangeLimbMode(i));
        Row row = _tabRows[tab][_tabRows[tab].Count - 1];
        row.ValueText = () => LimbInGame ? "< " + names[LimbModeRules.IndexOf(CurrentLimbMode())] + " >" : "-";
    }

    // AddChoice 가 돌려 준 새 번호(i) 쪽으로 가되, 막힌 값은 건너뛰어 같은 방향의 다음 값을 시도한다.
    private void ChangeLimbMode(int newIndex)
    {
        if (!LimbInGame)
        {
            return;
        }
        GameState s = GameRoot.Instance.State;
        LimbMode from = LimbStore.GetMode(s);
        int cur = LimbModeRules.IndexOf(from);
        int dir = newIndex == (cur + 1) % LimbModeRules.ModeCount ? 1 : -1;
        bool free = SceneRouter.ActiveId == SceneIds.SetCharacter;
        for (int step = 0; step < LimbModeRules.ModeCount - 1; step++)
        {
            LimbMode to = LimbModeRules.At(cur + dir * (step + 1));
            if (LimbRuntime.TrySetMode(s, to, free) == LimbRuntime.ModeChange.Changed)
            {
                if (from == LimbMode.Off)
                {
                    LimbToast.Post(LimbText.ModeTurnedOn);
                }
                return;
            }
        }
    }
}
