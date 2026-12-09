using SCoW.Core.Rules;
using SCoW.Core.State;
using SCoW.Core.Ui;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public partial class Rollet : MonoBehaviour
{
    bool activeCheck = false;
    bool activeCheck2 = false;
    string subject;
    string subDialog;
    public GameObject rolletSetUi;
    public GameObject rolletCheckUI;
    public GameObject rolletRollUI;
    public GameObject bad1;
    public GameObject bad10;
    public GameObject good1;
    public GameObject good10;
    public GameObject bad1Rollet;
    public GameObject bad10Rollet;
    public GameObject good1Rollet;
    public GameObject good10Rollet;

    public GameObject setUI;
    public GameObject activeUI;
    public float skillPoint1;
    public float skillPoint10;
    public float succesProbability;
    public TextMeshProUGUI skill;
    public TextMeshProUGUI point;
    public TextMeshProUGUI conditon;
    public TextMeshProUGUI expect;
    public TextMeshProUGUI nomalRollet1Txt;
    public TextMeshProUGUI nomalRollet10Txt;
    public TextMeshProUGUI badRollet1Txt;
    public TextMeshProUGUI badRollet10Txt;
    public TextMeshProUGUI goodRollet1Txt;
    public TextMeshProUGUI goodRollet10Txt;
    int skillPoint;
    int resultInt;
    public TextMeshProUGUI resultString;
    public TextMeshProUGUI resultEnd;
    public string enemySubject;
    public bool isClick;
    public bool isActiveRollet;
    private static Rollet instance = null;
    public GameObject endButton;
    string @string;
    // PT-4 탐색 보조(도움 보너스 다이스 / 대신 판정). 도움 0개면 기존 판정과 난수 소비·결과가 같다.
    private string pointName;
    private int fabianPoint;
    private int assistDice;
    private readonly int[] assistTens = new int[SkillCheck.MaxAssistDice];
    private AssistOption assistChoice;
    private Condition ActiveCondition
    {
        get { return assistChoice != null && assistChoice.Mode == AssistMode.Swap ? Condition.Nomal : SkillCheck.ParseCondition(DataBaseManager.condition); }
    }
    public GameObject rolletUI;
    private void Update()
    {
        OverheadTick();
        if (rolletUI.activeSelf == true && setUI.activeSelf == true && UiGate.TryCancel(PanelKind.Rollet) && (subDialog != "SAN : Check" || subDialog != "Fabian : Sneak Out"))
        {
            activeCheck = false;
            DataBaseManager.cancelJudge = true;
            if (BattleManager.Instance.playerAction == "PlayerMarkmen")
            {
                BattleManager.Instance.enemySelectUI.SetActive(true);
                BattleManager.Instance.battleState = BattlePhase.SelectEnemy;
                BattleManager.Instance.PlayerSetMarkmenship();
            }
            else if (BattleManager.Instance.playerAction == "PlayerDeftness")
            {
                BattleManager.Instance.enemySelectUI.SetActive(true);
                BattleManager.Instance.battleState = BattlePhase.SelectEnemy;
                BattleManager.Instance.PlayerSetDeftness();
            }
            AssistChipsView.CloseIfAny();
            if (subject == "LimbAid")
            {
                LimbAidFlow.OnCancel(); // LIMB-1 L5: Esc 로 응급처치 판정을 취소하면 대기 상태를 비운다
            }
            rolletSetUi.SetActive(false);
            DataBaseManager.isRollet = false;
            DataBaseManager.isActiveDialog1 = false;
            DataBaseManager.isDirecting = false;
            UiGate.Remove(PanelKind.Rollet);
        }
        if (setUI.activeSelf == true && GameInput.InteractDown && activeCheck == true && !ChipsUnderPointer())
        {
            activeCheck = false;
            ActiveRollet();
        }
        if (endButton.activeSelf == true && GameInput.InteractDown)
        {
            EndRollet();
        }
        {
            if (isClick == false && isActiveRollet == true)
            {
                if ((GameInput.AdvanceDown || GameInput.InteractDown) && HoldGuardPassed)
                {
                    StopRollet(SettingsService.Current.FastRoll ? 0f : 0.5f);
                }
            }
        }
        if (sanRollet.activeSelf == true && GameInput.InteractDown && activeCheck2 == true)
        {
            activeCheck2 = false;
            ActiveSanRollet();
        }
        if (endButton2.activeSelf == true && GameInput.InteractDown)
        {
            EndSanRollet();
        }
    }
    private void OnDestroy()
    {
        AssistChipsView.CloseIfAny();
    }
    void Awake()
    {
        isClick = false;
        if (null == instance)
        {
            instance = this;
        }
        else
        {
            Destroy(this.gameObject);
        }
    }
    public static Rollet Instance
    {
        get
        {
            if (null == instance)
            {
                return null;
            }
            return instance;
        }
    }
    public void SetRollet(string skill, string point_sting, int point_int, string subject, string Enemy = "", int weaponHands = 0)
    {
        AssistChipsView.CloseIfAny();
        // 신체 손상 보정(LimbLoss.md 2-2)은 목표치 산출 직후 이 한 곳에서만 더한다. 상한·하한 클램프는 합산 뒤. 끔이면 0, "???" 판정(적 기능)은 대상 아님.
        int limbMod = skill.StartsWith("???", System.StringComparison.Ordinal) ? 0 : SCoW.Core.State.LimbRuntime.WeaponSkillMod(GameRoot.Instance.State, point_sting, weaponHands);
        // GP-3: 성장 보너스(일차 끝 판정으로 오른 기능치)는 기능 판정(Skill)에만 더한다. 체크 기록용 목표치도 여기서 정한다.
        growthSkill = null;
        growthTarget = 0;
        growthSwapped = false;
        if (PushPolicy.Classify(subject, point_sting) == RollKind.Skill && GrowthRuntime.Eligible(point_sting) && !skill.StartsWith("???", System.StringComparison.Ordinal))
        {
            point_int += GrowthRuntime.Bonus(GameRoot.Instance.State, point_sting) + DifficultyProfile.Active.RollBonus;
            growthSkill = point_sting;
            growthTarget = SkillCheck.ClampTarget(point_int); // 부상 보정(limbMod) 전 값: 일시적 보정이 성장 기준 기능치를 깎지 않게
        }
        point_int = SkillCheck.ClampTarget(point_int + limbMod);
        enemySubject = Enemy;
        SoundManager.Instance.PaperClipPlay();
        DataBaseManager.isRollet = true;
        UiGate.Push(PanelKind.Rollet);
        this.subject = subject;
        subDialog = skill; // 나중에 다이얼로그 결과 전송시 사용
        ConfigureLuckPush(subject, point_sting, skill);
        rollLuckSpent = 0;
        ResetString();
        rolletSetUi.SetActive(true);
        this.skill.text = skill;
        if (skill != "??? : Deftness")
        {
            point.text = SCoW.Core.Ui.SkillLabel.Of(point_sting, false) + " : " + point_int;
        }
        else
        {
            point.text = SCoW.Core.Ui.SkillLabel.Of(point_sting, false) + " : ???";
        }
        skillPoint = point_int;
        @string = point_sting;
        pointName = point_sting;
        fabianPoint = point_int;
        assistChoice = null;
        assistDice = 0;
        if (DataBaseManager.condition == "Nomal")
        {
            ResetRolletDice();
            conditon.text = "Condition : Normal";
            skillPoint1 = point_int % 10;
            skillPoint10 = point_int / 10;
        }
        else if (DataBaseManager.condition == "Good")
        {
            ResetRolletDice();
            conditon.text = "Condition : Good";
            good1.SetActive(true);
            good1Rollet.SetActive(true);
            skillPoint1 = point_int % 10;
            skillPoint10 = point_int / 10;
        }
        else if (DataBaseManager.condition == "Best")
        {
            ResetRolletDice();
            conditon.text = "Condition : Best";
            good10.SetActive(true);
            good10Rollet.SetActive(true);
            skillPoint1 = point_int % 10;
            skillPoint10 = point_int / 10;
        }
        else if (DataBaseManager.condition == "Bad")
        {
            ResetRolletDice();
            conditon.text = "Condition : Bad";
            bad1.SetActive(true);
            bad1Rollet.SetActive(true);
            skillPoint1 = point_int % 10;
            skillPoint10 = point_int / 10;
        }
        else if (DataBaseManager.condition == "Worst")
        {
            ResetRolletDice();
            conditon.text = "Condition : Worst";
            bad10.SetActive(true);
            bad10Rollet.SetActive(true);
            skillPoint1 = point_int % 10;
            skillPoint10 = point_int / 10;
        }
        RefreshExpect();
        bool assistOpen = OpenAssist(subject);
        OverheadBegin(assistOpen);
        Invoke("WaitOneSec", 0.1f);
    }
    /// <summary>
    /// 광기 단계 3 발현 직후(LimbLoss.md 1-2 광기 자해): 신체 손상이 켜져 있으면 낮은 확률로 HP -5 와 함께 팔·다리 하나가 Hurt.
    /// 끔이면 난수도 쓰지 않는다. 부위 토스트는 LimbToast 가 상태 변화를 보고 띄운다.
    /// </summary>
    private void TrySelfHarmOnMadness()
    {
        LimbHit hit;
        if (!LimbRuntime.TrySelfHarm(GameRoot.Instance.State, UnityRng.Instance, out hit))
        {
            return;
        }
        int hp = Mathf.Min(LimbRules.SelfHarmHp, Mathf.Max(0, DataBaseManager.nowHP - 1)); // 자해로는 죽지 않는다
        if (hp > 0)
        {
            DataBaseManager.nowHP -= hp;
            BillowUIManager.Instance.HpDown(hp);
        }
    }

    // 성공 확률은 Core SkillCheck 가 Evaluate 로 센 값 하나만 쓴다(표시·구간 문구 모두). 도움·대신을 고르면 다시 센다.
    private void RefreshExpect()
    {
        double chance = SkillCheck.SuccessChance(ActiveCondition, skillPoint, DataBaseManager.isDebuffPerfectionism, assistDice);
        succesProbability = (float)chance;
        expect.text = "Probability : " + ProbabilityLabel(succesProbability) + PercentSuffix(subDialog, chance);
        RefreshOddsPanel();
    }
    // GP-1 G1: 보통/어려움/극단 % 와 보너스·페널티 칩. expect 를 복제해 바로 아래 한 줄로 둔다(글꼴·크기 상속). ShowHints 와 ??? 판정은 숨긴다.
    private TextMeshProUGUI oddsText;
    private RollOdds oddsCache;
    private bool oddsCached;
    private Condition oddsCond;
    private int oddsTarget;
    private bool oddsPerfect;
    private int oddsAssist;
    private void RefreshOddsPanel()
    {
        if (oddsText == null)
        {
            oddsText = Instantiate(expect, expect.transform.parent);
            oddsText.name = "OddsText";
            oddsText.raycastTarget = false;
            RectTransform rt = oddsText.rectTransform;
            rt.anchoredPosition = expect.rectTransform.anchoredPosition + new Vector2(0f, -expect.rectTransform.rect.height - 4f);
        }
        bool hidden = !SettingsService.Current.ShowHints || (subDialog != null && subDialog.StartsWith("???", System.StringComparison.Ordinal));
        oddsText.gameObject.SetActive(!hidden);
        if (hidden)
        {
            return;
        }
        Condition cond = ActiveCondition;
        bool perfectionism = DataBaseManager.isDebuffPerfectionism;
        if (!oddsCached || oddsCond != cond || oddsTarget != skillPoint || oddsPerfect != perfectionism || oddsAssist != assistDice)
        {
            oddsCache = RollOdds.Compute(cond, skillPoint, perfectionism, assistDice); // 최대 10^6 번 세므로 입력이 같으면 다시 세지 않는다
            oddsCached = true;
            oddsCond = cond;
            oddsTarget = skillPoint;
            oddsPerfect = perfectionism;
            oddsAssist = assistDice;
        }
        RollOdds o = oddsCache;
        // 보통 % 는 위 Probability 줄에 이미 있다. 이 룰렛 UI 는 영문 픽셀 글꼴(한글 글리프 없음)이라 문구도 영문(옆 Condition/Probability 와 동일).
        string line = "Hard " + o.HardPercent + "%  Ext " + o.ExtremePercent + "%";
        if (o.BonusDice > 0)
        {
            line += "  Bonus +" + o.BonusDice;
        }
        if (o.PenaltyDice > 0)
        {
            line += "  Pen -" + o.PenaltyDice;
        }
        oddsText.text = line;
    }
    private static bool ChipsUnderPointer()
    {
        return AssistChipsView.ClickOnAnyChip;
    }
    private bool OpenAssist(string subj)
    {
        if (subDialog != null && subDialog.StartsWith("???", System.StringComparison.Ordinal))
        {
            return false; // 기능치를 가린 판정은 칩이 수치를 드러내지 않게 열지 않는다
        }
        GameState state = GameRoot.Instance.State;
        System.Collections.Generic.List<AssistOption> options = PartyAssist.Options(state, subj, pointName, fabianPoint);
        if (options.Count == 0)
        {
            return false;
        }
        AssistChipsView.Get().Open(options, OnAssistChanged);
        return true;
    }
    private void OnAssistChanged(AssistOption choice)
    {
        assistChoice = choice;
        assistDice = choice != null && choice.Mode == AssistMode.Assist ? 1 : 0;
        bool swap = choice != null && choice.Mode == AssistMode.Swap;
        growthSwapped = swap; // 동료 기능으로 바꿔 굴린 판정은 내 기능 체크로 치지 않는다
        skillPoint = swap ? SkillCheck.ClampTarget(choice.Skill) : fabianPoint;
        point.text = SCoW.Core.Ui.SkillLabel.Of(pointName, false) + " : " + skillPoint + (swap ? " (" + choice.Def.DisplayName + ")" : string.Empty);
        RefreshExpect();
        if (_overhead)
        {
            OverheadRetarget();
        }
    }
    private static System.Collections.Generic.IList<SCoW.Core.Story.StoryLine> partyLines;
    private static string ReactionText(string companionId, ReactionKind kind, bool success)
    {
        if (partyLines == null)
        {
            TextAsset ta = Resources.Load<TextAsset>("Party");
            partyLines = ta != null ? SCoW.Core.Story.StoryCsvParser.Parse(ta.text).Lines : new System.Collections.Generic.List<SCoW.Core.Story.StoryLine>();
        }
        return PartyAssist.FindReactionText(partyLines, PartyAssist.ReactionId(companionId, kind, success));
    }
    // 판정 결과에 대한 동료 반응: 도움·대신 한 줄, 또는 공유 SAN 장면의 동료 자동 판정(Party.md 3-4). 합류 동료가 없으면 아무 일도 없다.
    private void ReactToResult()
    {
        GameState state = GameRoot.Instance.State;
        if (state == null)
        {
            return;
        }
        string line = null;
        if (assistChoice != null)
        {
            bool swap = assistChoice.Mode == AssistMode.Swap;
            string text = ReactionText(assistChoice.Def.Id, swap ? ReactionKind.Swap : ReactionKind.Assist, IsResultSuccess);
            line = assistChoice.Def.DisplayName + ": " + text;
            if (swap && !IsResultSuccess)
            {
                int lost = PartyAssist.ApplySwapPenalty(state, assistChoice.Def, resultLevel);
                line += lost > 0 ? " (HP -" + lost + ")" : string.Empty;
            }
        }
        else if (@string == "Sanity" && PartyAssist.IsSharedSanSubject(subject))
        {
            System.Collections.Generic.List<SanAutoResult> results = PartyAssist.AutoSanChecks(state, UnityRng.Instance);
            for (int i = 0; i < results.Count; i++)
            {
                SanAutoResult r = results[i];
                string part = r.Def.DisplayName + ": " + ReactionText(r.Def.Id, ReactionKind.San, r.Success) + (r.Loss > 0 ? " (SAN -" + r.Loss + ")" : string.Empty);
                line = line == null ? part : line + "   " + part;
            }
        }
        if (line != null)
        {
            AssistChipsView.Get().ShowReaction(line);
        }
    }
    static string ProbabilityLabel(float chance)
    {
        if (chance < 0.20f)
        {
            return "Very Hard";
        }
        if (chance < 0.40f)
        {
            return "Hard";
        }
        if (chance < 0.60f)
        {
            return "Nomal";
        }
        if (chance < 0.80f)
        {
            return "Easy";
        }
        return "Very Easy";
    }
    // Q-UX2 임시 가정: 룰렛이 열린 뒤 성공 확률(n%)을 공개하고 ShowHints 로 숨긴다. 기능치를 가린 판정(??? : Deftness)은 확률도 가린다. TODO I2
    static string PercentSuffix(string skillName, double chance)
    {
        if (!SettingsService.Current.ShowHints || skillName == "??? : Deftness")
        {
            return string.Empty;
        }
        return " (" + SkillCheck.PercentOf(chance) + "%)";
    }
    public void WaitOneSec()
    {
        activeCheck = true;
        OverheadOnReady();
    }
    public void ActiveRollet()
    {
        AssistChipsView.LockIfAny();
        setUI.SetActive(false);
        activeUI.SetActive(true);
        if (_overhead)
        {
            OverheadStartRoll();
            return;
        }
        if (SettingsService.Current.FastRoll)
        {
            // 빠른 판정(UX-6): 굴림 0.3초 뒤 자동 정지, 결과는 지연 없이. 규칙·눈 굴리는 방식은 그대로다.
            InvokeRepeating("ChangeRollet", 0f, 0.05f);
            Invoke("DiceSound", 0f);
            Invoke("FastStop", FastRollSec);
            return;
        }
        InvokeRepeating("ChangeRollet", 0.5f, 0.05f);
        Invoke("DiceSound", 0.5f);
    }
    const float FastRollSec = 0.3f;
    void FastStop()
    {
        if (isClick == false && isActiveRollet == true)
        {
            StopRollet(0f);
        }
    }
    void StopRollet(float resultDelay)
    {
        if (_overhead)
        {
            resultDelay = OverheadStopDelay();
        }
        SoundManager.Instance.EndDice();
        CancelInvoke();
        isClick = true;
        isActiveRollet = false;
        Invoke("GetIntResult", resultDelay);
    }
    void DiceSound()
    {
        SoundManager.Instance.PlayDice();
    }
    void ChangeRollet()
    {
        isActiveRollet = true;
        DiceFaces f = SkillCheck.RollFaces(UnityRng.Instance);
        // 도움 다이스는 기존 눈 6개 뒤에 이어 굴린다(도움 0개면 난수 소비 동일).
        for (int i = 0; i < assistDice; i++)
        {
            assistTens[i] = UnityRng.Instance.Next(0, 10) * 10;
        }
        if (assistDice > 0)
        {
            AssistChipsView.Get().ShowAssistDie(assistTens, assistDice);
        }
        nomalRollet1Txt.text = f.Units.ToString();
        nomalRollet10Txt.text = TensText(f.Tens);
        badRollet1Txt.text = f.BadUnits.ToString();
        badRollet10Txt.text = TensText(f.BadTens);
        goodRollet1Txt.text = f.GoodUnits.ToString();
        goodRollet10Txt.text = TensText(f.GoodTens);
        if (_overhead)
        {
            OverheadRolling(f);
        }
    }
    static string TensText(int tens)
    {
        return tens != 0 ? tens.ToString() : "00";
    }
    void GetIntResult()
    {
        SoundManager.Instance.PenLine();
        DiceFaces faces = new DiceFaces(int.Parse(nomalRollet1Txt.text), int.Parse(nomalRollet10Txt.text),
            int.Parse(badRollet1Txt.text), int.Parse(badRollet10Txt.text),
            int.Parse(goodRollet1Txt.text), int.Parse(goodRollet10Txt.text));
        resultInt = SkillCheck.ResolveValueWithBonus(ActiveCondition, faces, assistDice, assistTens);
        resultString.text = "Dice : " + resultInt.ToString();
        Invoke("GetStringResult", _overhead ? OverheadResultDelay() : (SettingsService.Current.FastRoll ? 0f : 0.5f));
    }
    // 판정 결과. 분기는 문자열이 아니라 이 값으로 한다(resultEnd.text 는 표시와 옛 콜백 전달용).
    SuccessLevel resultLevel;
    bool IsResultSuccess
    {
        get { return resultLevel == SuccessLevel.Success || resultLevel == SuccessLevel.CriticalSuccess; }
    }
    void GetStringResult()
    {
        SoundManager.Instance.PenCircle();
        resultLevel = SkillCheck.Evaluate(resultInt, skillPoint, DataBaseManager.isDebuffPerfectionism);
        if (pushed)
        {
            ResolvePushedRoll();
        }
        resultEnd.text = SkillCheck.ToLegacyString(resultLevel);
        if (_overhead)
        {
            OverheadShowResult();
        }
        if (@string == "Sanity")
        {
            ReactToResult();
            Invoke("OpenSanRollet", 1f);
        }
        else
        {
            OfferChoices();
        }
    }
    // GP-2: 실패 직후 행운 소모 / 밀어붙이기 / 받아들이기. 규칙은 Core(SkillCheck.SpendLuck·PushPolicy), 여기는 표시·입력 연결만.
    private RollChoicePanel choicePanel;
    private RollChoicePanel choicePanelOverhead;
    private bool pushed;
    private string growthSkill;
    private int growthTarget;
    private bool growthSwapped;
    private bool coreClue;
    private PushCost pushCost = PushCost.Default;
    private RollKind rollKind = RollKind.Combat;
    private void ConfigureLuckPush(string subj, string pointName, string skillName)
    {
        pushed = false;
        rollKind = PushPolicy.Classify(subj, pointName);
        coreClue = false;
        pushCost = PushCost.Default;
        if (subj == "dialog")
        {
            StoryDatabase.GetJudgeRules(skillName, out coreClue, out pushCost);
        }
        if (choicePanel != null)
        {
            choicePanel.Hide();
        }
        if (choicePanelOverhead != null)
        {
            choicePanelOverhead.Hide();
        }
    }
    private void OfferChoices()
    {
        RollResult cur = new RollResult(resultInt, skillPoint, resultLevel);
        bool perfectionism = DataBaseManager.isDebuffPerfectionism;
        int luck = DataBaseManager.luk;
        int need = SkillCheck.LuckNeeded(cur, luck, rollKind, pushed, perfectionism);
        bool canPush = PushPolicy.CanPush(rollKind, resultLevel, pushed, coreClue, pushCost);
        if (IsResultSuccess || rollKind != RollKind.Skill || pushed || (need < 0 && !canPush))
        {
            ShowEndButton();
            return;
        }
        RollChoicePanel panel = ChoicePanelFor();
        RollChoicePanel.Choice[] choices = new RollChoicePanel.Choice[3];
        string[] labels = new string[3];
        bool[] enabled = new bool[3];
        int n = 0;
        choices[n] = RollChoicePanel.Choice.Luck;
        enabled[n] = need > 0;
        labels[n] = need > 0 ? "1 Luck -" + need + " : Success  (Luck " + luck + ")"
            : "1 Luck : need " + (resultInt - skillPoint) + ", limit " + DifficultyProfile.Active.LuckCap + ", have " + luck;
        n++;
        if (canPush)
        {
            choices[n] = RollChoicePanel.Choice.Push;
            enabled[n] = true;
            labels[n] = (n + 1) + " Push : reroll, if fail " + pushCost.Preview;
            n++;
        }
        choices[n] = RollChoicePanel.Choice.Accept;
        enabled[n] = true;
        labels[n] = (n + 1) + " Accept";
        n++;
        panel.Show(n, choices, labels, enabled, OnChoice);
    }
    private void OnChoice(RollChoicePanel.Choice c)
    {
        if (c == RollChoicePanel.Choice.Luck)
        {
            int luck = DataBaseManager.luk;
            int beforeValue = resultInt;
            RollResult after;
            int spent = SkillCheck.SpendLuck(new RollResult(resultInt, skillPoint, resultLevel), ref luck, rollKind, pushed, DataBaseManager.isDebuffPerfectionism, out after);
            if (spent > 0)
            {
                DataBaseManager.luk = luck;
                GameState state = GameRoot.Instance.State;
                if (state != null)
                {
                    state.SetCounter(LuckKeys.Spent, state.GetCounter(LuckKeys.Spent) + spent);
                }
                rollLuckSpent += spent;
                resultInt = after.Value;
                resultLevel = after.Level;
                resultString.text = "Dice : " + resultInt;
                resultEnd.text = SkillCheck.ToLegacyString(resultLevel);
                SoundManager.Instance.PenCircle();
                if (_overhead)
                {
                    OverheadLuck(beforeValue);
                }
            }
            Invoke("ShowEndButton", 0.3f);
        }
        else if (c == RollChoicePanel.Choice.Push)
        {
            pushed = true;
            isClick = false;
            resultString.text = "Dice : --";
            resultEnd.text = "Result : --";
            ActiveRollet();
            if (!SettingsService.Current.FastRoll)
            {
                Invoke("FastStop", 0.9f); // 짧은 연출(자동 정지). 빠른 굴림은 ActiveRollet 이 이미 예약한다
            }
        }
        else
        {
            Invoke("ShowEndButton", 0.15f);
        }
    }
    // 결과가 확정된 뒤(행운·밀어붙이기 선택이 끝난 뒤) 동료 반응·교환 페널티를 한 번만 적용하고 끝 버튼을 연다.
    private void ShowEndButton()
    {
        ReactToResult();
        endButton.SetActive(true);
        OverheadEndPrompt();
    }
    // 밀어붙인 재굴림: 실패면 더 나쁜 결과(대실패)로 격상하고 대가를 치른다. 대가는 판정 없이 직접 깎는다(SAN 판정·광기와 이중 적용 금지).
    private void ResolvePushedRoll()
    {
        RollResult second = PushPolicy.ResolvePushed(new RollResult(resultInt, skillPoint, resultLevel));
        resultLevel = second.Level;
        resultString.text = "Dice : " + resultInt;
        if (second.IsSuccess)
        {
            return;
        }
        int amount = pushCost.Roll(UnityRng.Instance);
        switch (pushCost.Kind)
        {
            case PushCostKind.San:
                amount = Mathf.Min(amount, Mathf.Max(0, DataBaseManager.nowSan - 1)); // 대가로는 죽거나 미치지 않는다
                if (amount > 0)
                {
                    BillowUIManager.Instance.SanDown(amount);
                }
                break;
            case PushCostKind.Hp:
                amount = Mathf.Min(amount, Mathf.Max(0, DataBaseManager.nowHP - 1));
                if (amount > 0)
                {
                    BillowUIManager.Instance.HpDown(amount);
                }
                break;
            case PushCostKind.Time:
                SCoW.Core.Story.GameStateAccess acc = new SCoW.Core.Story.GameStateAccess(GameRoot.Instance.State);
                new SCoW.Core.Story.AdvanceTime(amount).Apply(acc, acc, null);
                break;
        }
    }
    private int rollLuckSpent;
    // GP-4: 확정된 판정 한 줄을 수첩 기록 탭에 남긴다. 가려진 판정("???")과 아이템 사용 굴림은 남기지 않는다.
    private void RecordActionLog()
    {
        if (GameRoot.Instance == null || string.IsNullOrEmpty(subDialog) || subject == "Item" || subDialog.StartsWith("???", System.StringComparison.Ordinal))
        {
            return;
        }
        SCoW.Core.State.LogEntry e = new SCoW.Core.State.LogEntry();
        e.Kind = SCoW.Core.State.LogKind.Check;
        e.Label = subDialog;
        e.Skill = pointName ?? string.Empty;
        e.Roll = resultInt;
        e.Target = skillPoint;
        e.Level = (int)resultLevel;
        e.Pushed = pushed;
        e.LuckSpent = rollLuckSpent;
        SCoW.Core.State.ActionLog.Add(GameRoot.Instance.State, e);
    }
    public void EndRollet()
    {
        RecordActionLog();
        if (growthSkill != null && !growthSwapped && IsResultSuccess)
        {
            GrowthRuntime.RecordCheck(GameRoot.Instance.State, growthSkill, growthTarget); // 행운·밀어붙이기로 얻은 성공도 체크(7판, Q-GP-9)
        }
        growthSkill = null;
        if (choicePanel != null)
        {
            choicePanel.Hide();
        }
        pushed = false;
        AssistChipsView.CloseIfAny();
        assistChoice = null;
        assistDice = 0;
        SoundManager.Instance.EndDice();
        UiGate.Remove(PanelKind.Rollet);
        DataBaseManager.isRollet = false;
        activeCheck = false;
        DataBaseManager.isRollet = false;
        isClick = false;
        rolletSetUi.SetActive(false);
        rolletCheckUI.SetActive(true);
        rolletRollUI.SetActive(false);
        endButton.SetActive(false);

        // 결과값을 전달하는 함수 필요
        if (subject == "dialog")
        {
            InteractionController.Instance.RetrunDialogResult(subDialog, resultEnd.text, enemySubject);
        }
        if (subject == "Item")
        {
            if (DataBaseManager.nowItem == "First aid kit")
            {
                DataBaseManager.firstaidkit -= 1;
                if (IsResultSuccess)
                {
                    BillowUIManager.Instance.HpUp((Random.Range(1, 7)) * 5);
                }
            }
            if (DataBaseManager.nowItem == "Bandages")
            {
                DataBaseManager.bandages -= 1;
                if (IsResultSuccess)
                {
                    BillowUIManager.Instance.HpUp((Random.Range(1, 4)) * 5);
                }
            }
            if (DataBaseManager.nowItem == "Painkillers")
            {
                DataBaseManager.painkillers -= 1;
                if (IsResultSuccess)
                {
                    BillowUIManager.Instance.SanUp((Random.Range(1, 4)) * 5);
                }
            }
            if (DataBaseManager.nowItem == "Safe")
            {
                InteractionController.Instance.RetrunDialogResult(subDialog, resultEnd.text);
            }
            if (DataBaseManager.nowItem == "Coat")
            {
                InteractionController.Instance.RetrunDialogResult(subDialog, resultEnd.text);
            }
        }

        if (subject == "MS_attack")
        {
            if (enemySubject == "DeepOneHybrid")
            {
                BattleManager.Instance.RetrunRolletResult(subject, resultEnd.text, enemySubject);
                if (DataBaseManager.battleWeapon == "SmallPistol")
                {
                    DataBaseManager.nowSmallPistol -= 1;
                }
                if (DataBaseManager.battleWeapon == "Rifle")
                {
                    DataBaseManager.nowRifle -= 1;
                }
                if (DataBaseManager.battleWeapon == "Shotgun")
                {
                    DataBaseManager.nowShotgun -= 1;
                }
                if (DataBaseManager.battleWeapon == "Revolver")
                {
                    DataBaseManager.nowRevolver -= 1;
                }
            }
            if (enemySubject == "DeepOne")
            {
                BattleManager.Instance.RetrunRolletResult(subject, resultEnd.text, enemySubject);
                if (DataBaseManager.battleWeapon == "SmallPistol")
                {
                    DataBaseManager.nowSmallPistol -= 1;
                }
                if (DataBaseManager.battleWeapon == "Rifle")
                {
                    DataBaseManager.nowRifle -= 1;
                }
                if (DataBaseManager.battleWeapon == "Shotgun")
                {
                    DataBaseManager.nowShotgun -= 1;
                }
                if (DataBaseManager.battleWeapon == "Revolver")
                {
                    DataBaseManager.nowRevolver -= 1;
                }
            }
        }
        if (subject == "Deftness_attack")
        {
            if (enemySubject == "DeepOneHybrid")
            {
                BattleManager.Instance.RetrunRolletResult(subject, resultEnd.text, enemySubject);
                if (DataBaseManager.battleWeapon == "Molotov")
                {
                    DataBaseManager.molotov -= 1;
                }
            }
            if (enemySubject == "DeepOne")
            {
                BattleManager.Instance.RetrunRolletResult(subject, resultEnd.text, enemySubject);
                if (DataBaseManager.battleWeapon == "Molotov")
                {
                    DataBaseManager.molotov -= 1;
                }
            }
        }
        if (subject == "LimbAid") // LIMB-1 L5: 수첩 몸 탭의 응급처치 판정
        {
            LimbAidFlow.OnResult(IsResultSuccess);
        }
        if (subject == "PT_Fabian") // PT-5: 다인원 전투 View 가 기다리는 파비안 판정
        {
            PartyBattleDirector.OnLeaderRoll(resultLevel, resultInt);
        }
        if (subject == "EnemyDeftness")
        {
            BattleManager.Instance.RetrunRolletResult(subject, resultEnd.text, enemySubject);
        }
        if (subject == "DeepOneDeftness")
        {
            BattleManager.Instance.RetrunRolletResult(subject, resultEnd.text, enemySubject);
        }
        if (subject == "Case2IntCheck") // 이성판정 광련
        {
            InteractionController.Instance.RetrunDialogResult("Case2IntCheck", resultEnd.text);
        }
    }

    public GameObject endButton2;
    public TextMeshProUGUI sanName;
    public TextMeshProUGUI slot1Name;
    public TextMeshProUGUI slot1Percent;
    public TextMeshProUGUI slot2Name;
    public TextMeshProUGUI slot2Percent;
    public TextMeshProUGUI slot3Name;
    public TextMeshProUGUI slot3Percent;
    public TextMeshProUGUI sanRolletText;
    public GameObject sanRollet;
    int slot1Int;
    int slot2Int;
    int slot3Int;
    public GameObject sanM10;
    public GameObject sanM5;

    //Level - 1 Debuff
    public GameObject thinWallets;
    public GameObject carelessness;
    public GameObject debilitation;
    public GameObject dizziness;
    public GameObject sprains;
    public GameObject unlucky;
    public GameObject musclePain;
    public GameObject migraines;
    public GameObject eyeDisease;

    //Level - 2 Debuff
    public GameObject masochism;
    public GameObject careless;
    public GameObject mentalWeakness;
    public GameObject helplessness;
    public GameObject extravagant;
    public GameObject panicAttack;
    public GameObject medicaldistrust;
    public GameObject hallucinations;
    public GameObject tightwad;

    //Level - 3 Debuff
    public GameObject nightPhobia;
    public GameObject deafness;
    public GameObject visionLoss;
    public GameObject shortTempered;
    public GameObject dyslexia;
    public GameObject drugPhobia;
    public GameObject cognitiveDisorder;
    public GameObject cognitiveBreakdown;
    public GameObject homicidalImpulse;
    public GameObject perfectionism;

    //condition
    public GameObject best;
    public GameObject good;
    public GameObject nomal;
    public GameObject bad;
    public GameObject worst;
    public TextMeshProUGUI detailSan;
    public void OpenSanRollet()
    {
        activeButton.SetActive(true);
        SoundManager.Instance.PaperClipPlay();
        sanRollet.SetActive(true);
        Invoke("WaitOneSec2", 0.1f);
        if (resultLevel == SuccessLevel.Fumble || resultLevel == SuccessLevel.Failure)
        {
            SanCheck.FailurePercents(DataBaseManager.debuff, DataBaseManager.condition == "Worst", out int p1, out int p2, out int p3);
            sanName.text = "!Sanity check failed!";
            slot1Name.text = "Sanity Decline";
            slot1Percent.text = p1 + "%";
            slot2Name.text = "Manifest Insanity";
            slot2Percent.text = p2 > 0 ? p2 + "%" : "---";
            slot3Name.text = "Deconditioning";
            slot3Percent.text = p3 > 0 ? p3 + "%" : "---";
        }
        else
        {
            sanName.text = "Sanity check Success";
            slot1Name.text = "No change";
            slot1Percent.text = SanCheck.SuccessNoChangePct + "%";
            slot2Name.text = "Rise sanity";
            slot2Percent.text = SanCheck.SuccessRisePct + "%";
            slot3Name.text = "Raise Condition";
            slot3Percent.text = SanCheck.SuccessRaiseConditionPct + "%";
        }
    }
    public GameObject activeButton;
    public void ActiveSanRollet()
    {
        activeButton.SetActive(false);
        ChangeSanRollet();
    }
    public void WaitOneSec2()
    {
        activeCheck2 = true;
    }
    void ChangeSanRollet()
    {
        SoundManager.Instance.PenLine();
        if (sanName.text == "!Sanity check failed!")
        {
            SanFailOutcome o = SanCheck.RollFailure(UnityRng.Instance, DataBaseManager.debuff, DataBaseManager.condition == "Worst");
            sanRolletText.text = o == SanFailOutcome.Decline ? "Sanity Decline" : (o == SanFailOutcome.Insanity ? "Manifest Insanity" : "Deconditioning");
        }
        else if (sanName.text == "Sanity check Success")
        {
            SanSuccessOutcome o = SanCheck.RollSuccess(UnityRng.Instance);
            sanRolletText.text = o == SanSuccessOutcome.NoChange ? "No change" : (o == SanSuccessOutcome.Rise ? "Rise sanity" : "Raise Condition");
        }
        Invoke("ResultRollet", 1);
    }
    void ResultRollet()
    {
        SoundManager.Instance.PenCircle();
        if (sanRolletText.text == "Sanity Decline")
        {
            int declineBase = SanCheck.RollLoss(UnityRng.Instance); // 난수는 한 번(출시판과 같음), 난이도 배율만 뒤에 곱한다(Q-GP-13)
            int decline = DifficultyProfile.Active.ScaleSanLoss(declineBase);
            detailSan.text = "Sanity Decline : " + decline + "\n\nThe current sanity reduced by " + decline + " Point.";
            BillowUIManager.Instance.SanDown(decline);
            if (declineBase == 10)
            {
                sanM10.SetActive(true);
            }
            else
            {
                sanM5.SetActive(true);
            }
        }
        else if (sanRolletText.text == "Manifest Insanity")
        {
            if (DataBaseManager.debuff == 0)
            {
                DataBaseManager.debuff += 1;
                int DebuffRollet = (Random.Range(1, 10));
                switch (DebuffRollet)
                {
                    case 1:
                        detailSan.text = "Level 1 : ThinWallets\n\nYou lose 5 of your wealth Point.";
                        DataBaseManager.thinWallets = true;

                        thinWallets.SetActive(true);
                        if (DataBaseManager.weal > 5)
                        {
                            DataBaseManager.weal -= 5;
                        }
                        else
                        {
                            DataBaseManager.weal = 0;
                        }
                        SIS_UIManager.Instance.ThinWalletsOpen();
                        break;
                    case 2:
                        carelessness.SetActive(true);
                        DataBaseManager.hp -= 5;
                        DataBaseManager.nowHP -= 5;
                        BillowUIManager.Instance.ResetHp();
                        BillowUIManager.Instance.HpDown(5);
                        detailSan.text = "Level 1 : Carelessness\n\nYou lose 5 HP and max HP Point.";
                        DataBaseManager.carelessness = true;
                        SIS_UIManager.Instance.CarelessnessOpen();
                        break;
                    case 3:
                        debilitation.SetActive(true);
                        DataBaseManager.str -= 10;
                        detailSan.text = "Level 1 : Debilitation\n\nYou lose 10 Str Point";
                        DataBaseManager.debilitation = true;
                        SIS_UIManager.Instance.DebilitationOpen();
                        break;
                    case 4:
                        dizziness.SetActive(true);
                        DataBaseManager.intl -= 10;
                        detailSan.text = "Level 1 : Dizziness\n\nYou lose 10 Int Point";
                        DataBaseManager.dizziness = true;
                        SIS_UIManager.Instance.DizzinessOpen();
                        break;
                    case 5:
                        sprains.SetActive(true);
                        DataBaseManager.dex -= 10;
                        detailSan.text = "Level 1 : Sprains\n\nYou lose 10 Dex Point";
                        DataBaseManager.sprains = true;
                        SIS_UIManager.Instance.SprainsOpen();
                        break;
                    case 6:
                        unlucky.SetActive(true);
                        DataBaseManager.luk -= 10;
                        detailSan.text = "Level 1 : Unlucky\n\nYou lose 10 Luk Point";
                        DataBaseManager.unlucky = true;
                        SIS_UIManager.Instance.UnluckyOpen();
                        break;
                    case 7:
                        musclePain.SetActive(true);
                        DataBaseManager.gunShotPoint -= 10;
                        DataBaseManager.martialArtsPoint -= 10;
                        DataBaseManager.swimingPoint -= 10;
                        DataBaseManager.swordPoint -= 10;
                        DataBaseManager.observationPoint -= 10;
                        detailSan.text = "Level 1 : MusclePain\n\nAll skills based on Str are reduced by 10 Point.";
                        DataBaseManager.musclePain = true;
                        SIS_UIManager.Instance.MusclePainOpen();
                        break;
                    case 8:
                        migraines.SetActive(true);
                        DataBaseManager.medicinePoint -= 10;
                        DataBaseManager.analysisPoint -= 10;
                        DataBaseManager.listeningPoint -= 10;
                        if (DataBaseManager.psychotherapyPoint > 10)
                        {
                            DataBaseManager.psychotherapyPoint -= 10;
                        }
                        else
                        {
                            DataBaseManager.psychotherapyPoint = 0;
                        }
                        if (DataBaseManager.occultPoint > 10)
                        {
                            DataBaseManager.occultPoint -= 10;
                        }
                        else
                        {
                            DataBaseManager.occultPoint = 0;
                        }
                        detailSan.text = "Level 1 : Migraines\n\nAll skills based on Int are reduced by 10 Point.";
                        DataBaseManager.migraines = true;
                        SIS_UIManager.Instance.MigrainesOpen();
                        break;
                    case 9:
                        eyeDisease.SetActive(true);
                        DataBaseManager.evasionPoint -= 10;
                        DataBaseManager.deftnessPoint -= 10;
                        DataBaseManager.rhetoricPoint -= 10;
                        DataBaseManager.stealthPoint -= 10;
                        DataBaseManager.disguisePoint -= 10;
                        detailSan.text = "Level 1 : EyeDisease\n\nAll skills based on Dex are reduced by 10 Point.";
                        DataBaseManager.eyeDisease = true;
                        SIS_UIManager.Instance.EyeDiseaseOpen();
                        break;
                }
            }
            else if (DataBaseManager.debuff == 1)
            {
                DataBaseManager.debuff += 1;
                int DebuffRollet = (Random.Range(1, 8));
                switch (DebuffRollet)
                {
                    case 1:
                        detailSan.text = "Level 2 : Masochism\n\nThe player takes an additional 5 HP damage when hit.(100%)";
                        masochism.SetActive(true);
                        DataBaseManager.masochism = true;
                        SIS_UIManager.Instance.MasochismOpen();
                        break;
                    case 2:
                        detailSan.text = "Level 2 : Careless\n\nYou lose one of the items you're currently carrying.";
                        careless.SetActive(true);
                        DataBaseManager.nowItem = "";
                        DataBaseManager.careless = true;
                        SIS_UIManager.Instance.CareLessActive();
                        SIS_UIManager.Instance.CarelessOpen();
                        break;
                    case 3:
                        detailSan.text = "Level 2 : MentalWeakness\n\nThe player takes an additional 5 SAN damage when hit.(100%)";
                        mentalWeakness.SetActive(true);
                        DataBaseManager.mentalWeakness = true;
                        SIS_UIManager.Instance.MentalWeaknessOpen();
                        break;
                    case 4:
                        detailSan.text = "Level 2 : Helplessness\n\nMovement speed is reduced by 30%.";
                        helplessness.SetActive(true);
                        DataBaseManager.helplessness = true;
                        SIS_UIManager.Instance.HelplessnessOpen();
                        break;
                    case 5:
                        detailSan.text = "Level 2 : Extravagant\n\nThe cost of store purchases increases.";
                        extravagant.SetActive(true);
                        ShopUI.Instance.ExtravoltON();
                        DataBaseManager.extravagant = true;
                        SIS_UIManager.Instance.ExtravagantOpen();
                        break;
                    case 6:
                        detailSan.text = "Level 2 : PanicAttack\n\nChance to 5 HP damage when traveling through an area.(50%)";
                        panicAttack.SetActive(true);
                        DataBaseManager.panicAttack = true;
                        SIS_UIManager.Instance.PanicAttackOpen();
                        break;
                    case 7:
                        detailSan.text = "Level 2 : Tightwad\n\nThe store is no longer available.";
                        tightwad.SetActive(true);
                        DataBaseManager.tightwad = true;
                        SIS_UIManager.Instance.TightwadOpen();
                        break;
                    case 8:
                        hallucinations.SetActive(true);      // 나중에 연출로 해서 넣기~~~~~~~~~~~~
                        SIS_UIManager.Instance.HallucinationsOpen();
                        break;
                    case 9:
                        medicaldistrust.SetActive(true);   // 나중에 상점 추가된 뒤에 해서 넣기~~~~~~~~~~~~
                        SIS_UIManager.Instance.MedicaldistrustOpen();
                        break;
                }
            }
            else if (DataBaseManager.debuff == 2)
            {
                DataBaseManager.debuff += 1;
                int DebuffRollet = (Random.Range(1, 10));
                switch (DebuffRollet)
                {
                    case 1:
                        detailSan.text = "Level 3 : NightPhobia\n\nThe player can't walk around at night anymore.";
                        nightPhobia.SetActive(true);
                        DataBaseManager.isDebuffNightPhobia = true;
                        SIS_UIManager.Instance.NightPhobiaOpen();
                        break;
                    case 2:
                        detailSan.text = "Level 3 : Deafness\n\nThe player can no longer hear the sound.";
                        deafness.SetActive(true);
                        DataBaseManager.isDebuffDeftness = true;
                        SIS_UIManager.Instance.DeafnessOpen();
                        break;
                    case 3:
                        detailSan.text = "Level 3 : VisionLoss\n\nThe player narrows the field of view.";
                        visionLoss.SetActive(true);
                        DataBaseManager.isDebuffVisionLoss = true;
                        SIS_UIManager.Instance.VisionLossOpen();
                        break;
                    case 4:
                        detailSan.text = "Level 3 : Short-Tempered\n\nThe player can't run away from the battle.";
                        shortTempered.SetActive(true);
                        DataBaseManager.isDebuffShortTempred = true;
                        SIS_UIManager.Instance.ShortTemperedOpen();
                        break;
                    case 5:
                        detailSan.text = "Level 3 : Dyslexia\n\nThe Detective Notebook is no longer available.";
                        dyslexia.SetActive(true);
                        DataBaseManager.isDebuffDyslexia = true;
                        SIS_UIManager.Instance.DyslexiaOpen();
                        break;
                    case 6:
                        detailSan.text = "Level 3 : DrugPhobia\n\nCure items are no longer available.";
                        drugPhobia.SetActive(true);
                        DataBaseManager.isDebuffDrugPhobia = true;
                        SIS_UIManager.Instance.DrugPhobiaOpen();
                        break;
                    case 7:
                        detailSan.text = "Level 3 : CognitiveDisorder\n\nThe player will be taken to a random place when using the map.";
                        cognitiveDisorder.SetActive(true);
                        DataBaseManager.isDebuffCognitiveDisorder = true;
                        SIS_UIManager.Instance.CognitiveDisorderOpen();
                        break;
                    case 8:
                        detailSan.text = "Level 3 : CognitiveBreakdown\n\nThe Player information is no longer available.";
                        cognitiveBreakdown.SetActive(true);
                        SIS_UIManager.Instance.CognitiveBreakdownOpen();
                        DataBaseManager.isDebuffCognitiveBreakdown = true;
                        break;
                    case 9:
                        detailSan.text = "Level 3 : Perfectionism\n\nUnless it's an Critical Success, the judgment will fail.";
                        perfectionism.SetActive(true);
                        SIS_UIManager.Instance.PerfectionismOpen();
                        DataBaseManager.isDebuffPerfectionism = true;
                        break;
                    case 10:
                        detailSan.text = "Level 3 : NightPhobia\n\n";
                        homicidalImpulse.SetActive(true);
                        SIS_UIManager.Instance.HomicidalImpulseOpen();
                        break;
                }
                TrySelfHarmOnMadness();
            }
        }
        else if (sanRolletText.text == "Deconditioning")
        {
            if (DataBaseManager.condition == "Best")
            {
                good.SetActive(true);
                detailSan.text = "Deconditioning : Good\n\nCondition has dropped to (Good).";
                DataBaseManager.condition = "Good";
            }
            else if (DataBaseManager.condition == "Good")
            {
                nomal.SetActive(true);
                detailSan.text = "Deconditioning : Normal\n\nCondition has dropped to (Normal).";
                DataBaseManager.condition = "Nomal";
            }
            else if (DataBaseManager.condition == "Nomal")
            {
                bad.SetActive(true);
                detailSan.text = "Deconditioning : Bad\n\nCondition has dropped to (Bad).";
                DataBaseManager.condition = "Bad";
            }
            else if (DataBaseManager.condition == "Bad")
            {
                worst.SetActive(true);
                detailSan.text = "Deconditioning : Worst   \n\nCondition has dropped to (Worst).";
                DataBaseManager.condition = "Worst";
            }
            else if (DataBaseManager.condition == "Worst")
            {
            }
        }
        else if (sanRolletText.text == "Rise sanity")
        {
            int sanUp = SanCheck.RollLoss(UnityRng.Instance);
            if (sanUp == 10)
            {
                detailSan.text = "Rise sanity : 10\n\nThe current sanity rised by 10 Point.";
                BillowUIManager.Instance.SanUp(10);
                sanM10.SetActive(true);
            }
            else
            {
                detailSan.text = "Rise sanity : 5\n\nThe current sanity rised by 5 Point.";
                BillowUIManager.Instance.SanUp(5);
                sanM5.SetActive(true);
            }
        }
        else if (sanRolletText.text == "Raise Condition")
        {
            if (DataBaseManager.condition == "Best")
            {
            }
            else if (DataBaseManager.condition == "Good")
            {
                detailSan.text = "Raise Condition : Best\n\nCondition has raised to (Best).";
                best.SetActive(true);
                DataBaseManager.condition = "Best";
            }
            else if (DataBaseManager.condition == "Nomal")
            {
                detailSan.text = "Raise Condition : Good\n\nCondition has raised to (Good).";
                good.SetActive(true);
                DataBaseManager.condition = "Good";
            }
            else if (DataBaseManager.condition == "Bad")
            {
                detailSan.text = "Raise Condition : Normal\n\nCondition has raised to (Normal).";
                nomal.SetActive(true);
                DataBaseManager.condition = "Nomal";
            }
            else if (DataBaseManager.condition == "Worst")
            {
                detailSan.text = "Raise Condition : Bad\n\nCondition has raised to (Bad).";
                bad.SetActive(true);
                DataBaseManager.condition = "Bad";
            }
        }
        else if (sanRolletText.text == "No change")
        {
        }
        endButton2.SetActive(true);
    }
    public void EndSanRollet()
    {
        SoundManager.Instance.EndDice();
        rolletSetUi.SetActive(false);
        rolletCheckUI.SetActive(true);
        rolletRollUI.SetActive(false);

        activeCheck = false;
        UiGate.Remove(PanelKind.Rollet);
        DataBaseManager.isRollet = false;
        isClick = false;
        sanRollet.SetActive(false);
        endButton2.SetActive(false);
        ResetSanRollet();
        // 결과값을 전달하는 함수 필요
        if (subject == "RoadBattle1")
        {
            InteractionController.Instance.RetrunDialogResult(subDialog, resultEnd.text);
        }
        if (subject == "Fab_Case1")
        {
            InteractionController.Instance.RetrunDialogResult(subDialog, resultEnd.text);
        }
        if (subject == "NoonEvent")
        {
            InteractionController.Instance.RetrunDialogResult(subDialog, resultEnd.text, "NoonEvent_FirstDoor");
        }
        if (subject == "KaneSan")
        {
            InteractionController.Instance.RetrunDialogResult(subDialog, resultEnd.text, "KaneSan");
        }
        if (subject == "DrinkSan")
        {
            InteractionController.Instance.RetrunDialogResult(subDialog, resultEnd.text, "DrinkSan");
        }
        if (subject == "ThirdDayStartSan")
        {
            InteractionController.Instance.RetrunDialogResult(subDialog, resultEnd.text, "ThirdDayStartSan");
        }
        if (subject == "DayTwoCase2San")
        {
            InteractionController.Instance.RetrunDialogResult(subDialog, resultEnd.text, "DayTwoCase2San");
        }
        if (subject == "JournalSan")
        {
            InteractionController.Instance.RetrunDialogResult(subDialog, resultEnd.text, "JournalSan");
        }
        if (subject == "BookSan")

        {
            InteractionController.Instance.RetrunDialogResult(subDialog, resultEnd.text, "BookSan");
        }
        if (subject == "FourthDayStartSan")
        {
            InteractionController.Instance.RetrunDialogResult(subDialog, resultEnd.text, "FourthDayStartSan");
        }
        if (subject == "Fab_4th_QuestO_SanCheck")
        {
            InteractionController.Instance.RetrunDialogResult(subDialog, resultEnd.text, "Fab_4th_QuestO_SanCheck");
        }
        if (subject == "SymbolStrSan")
        {
            InteractionController.Instance.RetrunDialogResult(subDialog, resultEnd.text, "SymbolStrSan");
        }
        if (subject == "BattleSan_DeepOne1")
        {
            BattleManager.Instance.EndDeepOneSanAttack();
        }
        if (subject == "DeepOneFirstSan")
        {
            InteractionController.Instance.RetrunDialogResult(subDialog, resultEnd.text, "DeepOneFirstSan");
        }
        if (subject == "Sewer_FirstInSan")
        {
            InteractionController.Instance.RetrunDialogResult(subDialog, resultEnd.text, "Sewer_FirstInSan");
        }
        if (subject == "EndingLedderSan")
        {
            InteractionController.Instance.RetrunDialogResult(subDialog, resultEnd.text, "EndingLedderSan");
        }
    }
    void ResetSanRollet()
    {
        endButton2.SetActive(false);
        detailSan.text = "";
        sanName.text = "";
        slot1Name.text = "";
        slot1Percent.text = "";
        slot2Name.text = "";
        slot2Percent.text = "";
        slot3Name.text = "";
        slot3Percent.text = "";
        sanRolletText.text = "";

        slot1Int = 0;
        slot2Int = 0;
        slot3Int = 0;

        sanM10.SetActive(false);
        sanM5.SetActive(false);

        //Level - 1 Debuff
        thinWallets.SetActive(false);
        carelessness.SetActive(false);
        debilitation.SetActive(false);
        dizziness.SetActive(false);
        sprains.SetActive(false);
        unlucky.SetActive(false);
        musclePain.SetActive(false);
        migraines.SetActive(false);
        eyeDisease.SetActive(false);

        masochism.SetActive(false);
        careless.SetActive(false);
        mentalWeakness.SetActive(false);
        helplessness.SetActive(false);
        extravagant.SetActive(false);
        panicAttack.SetActive(false);
        medicaldistrust.SetActive(false);
        hallucinations.SetActive(false);
        tightwad.SetActive(false);

        //Level - 3 Debuff
        nightPhobia.SetActive(false);
        deafness.SetActive(false);
        visionLoss.SetActive(false);
        shortTempered.SetActive(false);
        dyslexia.SetActive(false);
        drugPhobia.SetActive(false);
        cognitiveDisorder.SetActive(false);
        cognitiveBreakdown.SetActive(false);
        homicidalImpulse.SetActive(false);
        perfectionism.SetActive(false);
        best.SetActive(false);
        good.SetActive(false);
        nomal.SetActive(false);
        bad.SetActive(false);
        worst.SetActive(false);
    }

    // 중요!!!!!!!
    private void ResetString()
    {
        nomalRollet1Txt.text = "-";
        nomalRollet10Txt.text = "--";
        badRollet1Txt.text = "-";
        badRollet10Txt.text = "--";
        goodRollet1Txt.text = "-";
        goodRollet10Txt.text = "--";
        resultString.text = "Dice : --";
        resultEnd.text = "Result : --";
        resultLevel = SuccessLevel.Fumble;
    }
    private void ResetRolletDice()
    {
        good1.SetActive(false);
        good10.SetActive(false);
        bad1.SetActive(false);
        bad10.SetActive(false);
        good1Rollet.SetActive(false);
        good10Rollet.SetActive(false);
        bad1Rollet.SetActive(false);
        bad10Rollet.SetActive(false);
    }
}
