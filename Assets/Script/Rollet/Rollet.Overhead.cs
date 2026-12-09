using SCoW.Core.Rules;
using SCoW.Core.Save;
using SCoW.Core.Ui;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 탐색 판정의 머리 위 d100 연결(DX-2, DiceUX.md). 규칙·난수 소비는 Rollet.cs 그대로이고(ChangeRollet 이 0.05초마다 RollFaces),
/// 여기는 그 값을 DiceOverhead 에 표시만 한다. DiceStyle=Classic·전투·SAN 판정은 옛 패널을 그대로 쓴다.
/// </summary>
public partial class Rollet
{
    private const float OverheadAutoStartSec = 0.35f;
    private const float OverheadRollSec = 0.5f;
    private const float OverheadFastRollSec = 0.2f;
    private const float HoldGuardSec = 0.3f;

    /// <summary>
    /// 파티 전투(PT_Fabian)의 머리 위 d100 앵커. 전투 감독이 평소(모달 아님)에만 넣는다(DiceUX 3A-9b, DiceModalPolicy).
    /// null 이면 PT_Fabian 은 옛 큰 룰렛 창(광기 발현·Classic·패널형 전투).
    /// </summary>
    public static DiceAnchor BattleAnchor;

    private const float BattleAutoEndSec = 0.55f;

    private bool _overhead;
    private bool _overheadAutoStart;
    private DiceShow _lastShow;
    private bool _hasLastShow;
    private float _rollStartTime;
    private CanvasGroup _panelGroup;

    private static bool IsBattleSubject(string subj)
    {
        return subj != null && (subj.StartsWith("PT_", System.StringComparison.Ordinal) || subj.StartsWith("MS_", System.StringComparison.Ordinal)
            || subj.StartsWith("Deftness", System.StringComparison.Ordinal) || subj.StartsWith("DeepOne", System.StringComparison.Ordinal)
            || subj.StartsWith("Enemy", System.StringComparison.Ordinal) || subj.StartsWith("Battle", System.StringComparison.Ordinal));
    }

    private bool WantsOverhead(string skillName)
    {
        if (subject == "PT_Fabian")
        {
            return BattleAnchor != null && SettingsService.Current.DiceStyle == SettingsData.DiceStyleOverhead;
        }
        return SettingsService.Current.DiceStyle == SettingsData.DiceStyleOverhead && !IsBattleSubject(subject)
            && @string != "Sanity" && !(skillName != null && skillName.StartsWith("???", System.StringComparison.Ordinal));
    }

    private string OverheadHint()
    {
        if (!SettingsService.Current.ShowHints)
        {
            return string.Empty;
        }
        return "Hard " + skillPoint / RollOdds.HardDivisor + " / Ext " + skillPoint / RollOdds.ExtremeDivisor + "  " + SkillCheck.PercentOf(succesProbability) + "%";
    }

    private static string StartPrompt()
    {
        return GameInput.LastDevice == InputDeviceKind.Gamepad ? "[A] Roll" : (GameInput.LastDevice == InputDeviceKind.Mouse ? "Click: Roll" : "[E] Roll");
    }

    private static string ConfirmPrompt()
    {
        return GameInput.LastDevice == InputDeviceKind.Gamepad ? "[A]" : (GameInput.LastDevice == InputDeviceKind.Mouse ? "Click" : "[E]");
    }

    // SetRollet 끝: 이번 판정을 머리 위로 보일지 정하고 큰 패널은 투명하게 둔다(꺼 버리면 끝 버튼·선택지 입력이 막힌다).
    private void OverheadBegin(bool assistOpen)
    {
        _overhead = WantsOverhead(subDialog);
        _overheadAutoStart = false;
        _hasLastShow = false;
        SetPanelAlpha(_overhead ? 0f : 1f);
        if (!_overhead)
        {
            DiceOverhead.Get().Close();
            return;
        }
        _overheadAutoStart = !assistOpen; // 도움 칩이 있으면 고르는 동안 기다린다(옛 흐름처럼 확인 입력으로 시작)
        DiceOverhead.Get().Open(SCoW.Core.Ui.SkillLabel.Of(pointName, false), skillPoint, OverheadHint(), subject == "PT_Fabian" ? BattleAnchor : DiceAnchor.ForPlayer(), resultEnd.font, _overheadAutoStart ? string.Empty : StartPrompt());
    }

    private void SetPanelAlpha(float a)
    {
        if (_panelGroup == null)
        {
            _panelGroup = rolletSetUi.GetComponent<CanvasGroup>();
            if (_panelGroup == null)
            {
                _panelGroup = rolletSetUi.AddComponent<CanvasGroup>();
            }
        }
        _panelGroup.alpha = a;
    }

    private void OverheadOnReady()
    {
        if (_overhead && _overheadAutoStart)
        {
            CancelInvoke("OverheadAutoStart");
            Invoke("OverheadAutoStart", OverheadAutoStartSec);
        }
    }

    private void OverheadAutoStart()
    {
        if (_overhead && rolletSetUi.activeSelf && setUI.activeSelf && activeCheck)
        {
            activeCheck = false;
            ActiveRollet();
        }
    }

    private void OverheadStartRoll()
    {
        SetPanelAlpha(0f);
        _hasLastShow = false;
        _rollStartTime = Time.unscaledTime;
        DiceOverhead.Get().BeginRoll();
        InvokeRepeating("ChangeRollet", 0f, 0.05f);
        Invoke("DiceSound", 0f);
        if (!SettingsService.Current.DiceHold)
        {
            Invoke("FastStop", SettingsService.Current.FastRoll ? OverheadFastRollSec : OverheadRollSec);
        }
    }

    private void OverheadRolling(DiceFaces f)
    {
        _lastShow = DiceShowBuilder.From(f, ActiveCondition, skillPoint, assistDice, assistTens, DataBaseManager.isDebuffPerfectionism);
        _hasLastShow = true;
        DiceOverhead.Get().ShowRolling(_lastShow);
    }

    // 정지 입력: 십의 자리 -> 일의 자리 순으로 서는 동안(약 0.3초) 결과 확정을 미룬다.
    private float OverheadStopDelay()
    {
        if (!_hasLastShow)
        {
            ChangeRollet();
        }
        bool fast = SettingsService.Current.FastRoll;
        DiceOverhead.Get().Settle(_lastShow, fast);
        return fast ? 0.05f : 0.3f;
    }

    private float OverheadResultDelay()
    {
        return SettingsService.Current.FastRoll ? 0.1f : 0.25f;
    }

    private void OverheadShowResult()
    {
        DiceShow s = (_hasLastShow ? _lastShow : DiceShowBuilder.FromValue(resultInt, skillPoint, resultLevel)).WithLevel(resultLevel);
        DiceOverhead.Get().ShowResult(s, null, SettingsService.Current.ReduceFlash);
    }

    private void OverheadLuck(int from)
    {
        DiceShow s = DiceShowBuilder.FromValue(resultInt, skillPoint, resultLevel);
        _lastShow = s;
        _hasLastShow = true;
        DiceOverhead.Get().ShowLuck(from, s, null, SettingsService.Current.ReduceFlash);
    }

    private void OverheadRetarget()
    {
        DiceOverhead.Get().SetTarget(SCoW.Core.Ui.SkillLabel.Of(pointName, false), skillPoint, OverheadHint());
    }

    // 선택지(행운·밀어붙이기·받아들이기)는 DX-4 칩 전까지 같은 줄 목록을 주사위 밑에 띄운다(큰 액자 없이).
    private RollChoicePanel ChoicePanelFor()
    {
        if (_overhead)
        {
            if (choicePanelOverhead == null)
            {
                choicePanelOverhead = RollChoicePanel.CreateIn(DiceOverhead.Get().ChoiceHost, resultEnd);
            }
            return choicePanelOverhead;
        }
        if (choicePanel == null)
        {
            choicePanel = RollChoicePanel.Create(resultEnd);
        }
        return choicePanel;
    }

    private void OverheadEndPrompt()
    {
        if (_overhead && subject == "PT_Fabian")
        {
            // 전투는 확인 입력 없이 결과를 잠깐 보인 뒤 닫는다(대결 연출이 바로 이어진다).
            CancelInvoke("OverheadBattleEnd");
            Invoke("OverheadBattleEnd", SettingsService.Current.FastRoll ? BattleAutoEndSec * 0.5f : BattleAutoEndSec);
        }
        else if (_overhead)
        {
            DiceOverhead.Get().SetPrompt(ConfirmPrompt());
        }
    }

    private void OverheadBattleEnd()
    {
        if (_overhead && endButton.activeSelf && rolletSetUi.activeSelf)
        {
            EndRollet();
        }
    }

    private bool OverheadSkipPressed()
    {
        Keyboard k = Keyboard.current;
        Mouse m = Mouse.current;
        Gamepad g = Gamepad.current;
        return (k != null && k.shiftKey.wasPressedThisFrame) || (m != null && m.rightButton.wasPressedThisFrame) || (g != null && g.rightTrigger.wasPressedThisFrame);
    }

    // 매 프레임: 패널이 닫히면 주사위도 닫고, 굴리는 중 스킵 입력과 직접 멈춤(DiceHold)의 오입력 보호를 처리한다.
    private void OverheadTick()
    {
        if (!_overhead)
        {
            return;
        }
        if (!rolletSetUi.activeSelf)
        {
            _overhead = false;
            CancelInvoke("OverheadAutoStart");
            DiceOverhead.Get().Close();
            return;
        }
        if (isClick == false && isActiveRollet == true && OverheadSkipPressed())
        {
            StopRollet(0f);
        }
    }

    private bool HoldGuardPassed
    {
        get { return !_overhead || Time.unscaledTime - _rollStartTime > HoldGuardSec; }
    }
}
