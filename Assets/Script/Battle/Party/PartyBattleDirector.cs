using System;
using System.Collections;
using System.Collections.Generic;
using SCoW.Core.Rules;
using SCoW.Core.State;
using UnityEngine;

/// <summary>
/// 다인원 전투 진행(PT-5, View). BattleField(Core)를 돌린다: 차례 -> BeginTurn -> 행동 선택(메뉴·대상) -> 해결 -> 이벤트 재생.
/// 파비안의 판정은 기존 룰렛(Rollet.SetRollet, 주제 "PT_Fabian")을 거쳐 PreRolled 로 주입하고, 동료·적은 Core 가 자동으로 굴린다.
/// 동료가 없으면(명단 1명) 시작하지 않는다: 솔로 전투는 옛 BattleManager 경로 그대로다.
/// </summary>
public sealed class PartyBattleDirector : MonoBehaviour
{
    public static PartyBattleDirector Instance { get; private set; }

    public static bool Running
    {
        get { return Instance != null && Instance._running; }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
    }

    private bool _running;
    private bool _waitingRoll;
    private bool _rollDone;
    private SuccessLevel _rollLevel;
    private BattleField _field;
    private LimbBattle _limb;
    private PartyBattleView _view;
    private BattleEventPlayer _player;
    private List<PartyMember> _roster;
    private List<int> _enemyIndices;
    private BattleManager _manager;
    private Action<BattleOutcome> _onEnd;
    private readonly List<BattleEvent> _events = new List<BattleEvent>();
    private readonly Dictionary<string, int> _enemyIndexById = new Dictionary<string, int>();

    /// <summary>플레이 확인용 한 줄 요약.</summary>
    public string DebugState
    {
        get { return "running=" + _running + " rolling=" + _waitingRoll + " view={" + (_view == null ? "-" : _view.DebugSummary() + " " + _view.DebugMode) + "}"; }
    }

    public BattleField Field
    {
        get { return _field; }
    }

    public PartyBattleView View
    {
        get { return _view; }
    }

    /// <summary>룰렛이 끝났을 때 Rollet.EndRollet 이 부른다(주제 PT_Fabian). 기다리는 전투가 없으면 무시한다.</summary>
    public static void OnLeaderRoll(SuccessLevel level)
    {
        if (Instance != null && Instance._waitingRoll)
        {
            Instance._rollLevel = level;
            Instance._rollDone = true;
        }
    }

    /// <summary>
    /// 옛 전투가 막 시작될 때 부른다. 명단(파비안 + 합류한 동료)이 2명 이상이면 View 가 전투를 넘겨받고 true.
    /// 솔로이거나 이미 돌고 있으면 false(돌고 있을 때는 Running 으로 먼저 거른다).
    /// </summary>
    public static bool TryStart(BattleManager manager)
    {
        if (Running || GameRoot.Instance == null)
        {
            return false;
        }
        GameState s = GameRoot.Instance.State;
        List<PartyMember> roster = PartyBattleBridge.BuildRoster(s, BuildLeader(s), DataBaseManager.timeCount);
        if (roster.Count < 2)
        {
            return false;
        }
        List<int> indices = new List<int>();
        List<EnemyState> states = manager.PartyEnemies(indices);
        if (states.Count == 0)
        {
            return false;
        }
        List<EnemyUnit> enemies = new List<EnemyUnit>();
        for (int i = 0; i < states.Count; i++)
        {
            enemies.Add(new EnemyUnit(states[i]));
        }
        if (Instance == null)
        {
            GameObject go = new GameObject("PartyBattleDirector");
            Persist.Keep(go);
            Instance = go.AddComponent<PartyBattleDirector>();
        }
        Instance.Begin(roster, enemies, indices, manager, null);
        return true;
    }

    /// <summary>명단·적으로 전투를 시작한다(플레이 확인·테스트용 직접 입구). onEnd 는 정산 뒤 한 번.</summary>
    public void Begin(List<PartyMember> roster, List<EnemyUnit> enemies, List<int> enemyIndices, BattleManager manager, Action<BattleOutcome> onEnd)
    {
        if (_running)
        {
            return;
        }
        _roster = roster;
        _enemyIndices = enemyIndices ?? new List<int>();
        _manager = manager;
        _onEnd = onEnd;
        _field = new BattleField(roster, enemies, new BattleOptions { ManualLeaderDefense = true });
        _field.ActionGate = LeaderActionGate;
        _field.GaugeFactorOf = LeaderGaugeFactor;
        _limb = LimbRuntime.BeginBattle(GameRoot.Instance.State); // 끔이면 null(난수 없음)
        _field.Limb = _limb;
        LimbRuntime.AttachCompanions(GameRoot.Instance.State, _limb, CompanionIds(roster));
        LimbToast.SetBattle(true); // 전투 중에는 신체 손상 토스트를 미룬다
        _enemyIndexById.Clear();
        for (int i = 0; i < enemies.Count && i < _enemyIndices.Count; i++)
        {
            _enemyIndexById[enemies[i].Id] = _enemyIndices[i];
        }
        if (_view == null)
        {
            _view = PartyBattleView.Create();
        }
        _player = new BattleEventPlayer(_view);
        _view.Setup(_field, SpriteOf);
        PartyBattleOldUi.Hide(manager); // BATTLE-UI-1: 옛 전투 스프라이트·날짜 박스·턴 게이지는 파티 화면 뒤로 비치지 않게 감춘다
        _running = true;
        StartCoroutine(Run());
    }

    private static PartyMember BuildLeader(GameState s)
    {
        Dictionary<string, int> skills = new Dictionary<string, int>();
        for (int i = 0; i < CompanionDefs.SkillKeys.Length; i++)
        {
            skills[CompanionDefs.SkillKeys[i]] = s.GetCounter(CompanionDefs.SkillKeys[i]);
        }
        List<string> weapons = new List<string>();
        AddIf(weapons, s, CounterKeys.dagger, "Dagger");
        AddIf(weapons, s, CounterKeys.bat, "Bat");
        AddIf(weapons, s, CounterKeys.axe, "Axe");
        AddIf(weapons, s, CounterKeys.nowSmallPistol, "SmallPistol");
        AddIf(weapons, s, CounterKeys.nowRevolver, "Revolver");
        AddIf(weapons, s, CounterKeys.nowRifle, "Rifle");
        AddIf(weapons, s, CounterKeys.nowShotgun, "Shotgun");
        int maxHp = Mathf.Max(1, s.GetCounter(CounterKeys.hp));
        int maxSan = Mathf.Max(1, s.GetCounter(CounterKeys.san));
        return PartyMember.CreateLeader(CompanionDefs.LeaderId, s.GetCounter(CounterKeys.dex), s.GetCounter(CounterKeys.intl), maxHp,
            Mathf.Clamp(s.GetCounter(CounterKeys.nowHP), 0, maxHp), maxSan, Mathf.Clamp(s.GetCounter(CounterKeys.nowSan), 0, maxSan), skills, weapons);
    }

    private static void AddIf(List<string> list, GameState s, string key, string weapon)
    {
        if (s.GetCounter(key) > 0)
        {
            list.Add(weapon);
        }
    }

    /// <summary>기존 스프라이트 재사용: 파비안 = 전투 맵 플레이어, 적 = 전투 맵 적 오브젝트. 동료는 임시 사각형.</summary>
    private Sprite SpriteOf(IBattleUnit u)
    {
        if (_manager == null)
        {
            return null;
        }
        PartyMember m = u as PartyMember;
        if (m != null)
        {
            return m.IsLeader ? _manager.PlayerSprite() : null;
        }
        int index;
        return _enemyIndexById.TryGetValue(u.Id, out index) ? _manager.EnemySprite(index) : null;
    }

    // ---------- 진행 ----------

    private IEnumerator Run()
    {
        BattleOutcome outcome;
        int guard = 0;
        while (!_field.IsOver(out outcome) && guard++ < 500)
        {
            _field.PlanIntents(UnityRng.Instance); // GP-5: 의도는 차례 전에 미리 정한다(방금 행동한 적도 곧바로 다음 의도를 갖는다)
            _view.RefreshIntents();
            IBattleUnit actor = _field.NextActor();
            if (actor == null)
            {
                break;
            }
            _view.SetActiveUnit(actor.Id);
            _events.Clear();
            bool acts = _field.BeginTurn(actor, UnityRng.Instance, _events);
            yield return _player.Play(_events);
            if (!acts || _field.IsOver(out outcome))
            {
                continue;
            }
            EnemyUnit enemy = actor as EnemyUnit;
            yield return enemy != null ? EnemyTurn(enemy) : AllyTurn((PartyMember)actor);
        }
        _field.IsOver(out outcome);
        if (outcome == BattleOutcome.None)
        {
            Debug.LogWarning("PartyBattleDirector: 전투가 끝나지 않은 채 반복 한도에 닿아 도주로 정산한다.");
            outcome = BattleOutcome.Fled;
        }
        _events.Clear();
        _field.Settle(_events);
        yield return _player.Play(_events);
        yield return new WaitForSeconds(0.6f);
        Finish(outcome);
    }

    private IEnumerator EnemyTurn(EnemyUnit enemy)
    {
        _events.Clear();
        BattleCommand cmd = _field.DecideEnemy(enemy, UnityRng.Instance);
        _field.Resolve(cmd, UnityRng.Instance, _events);
        yield return _player.Play(_events);
        while (_field.HasPendingResponse)
        {
            PartyMember leader = _field.Leader;
            ViewPick pick = new ViewPick();
            List<ActionOption> options = new List<ActionOption>
            {
                new ActionOption { Label = "Dodge", Tip = "Evasion check. Guard gives a bonus.", Enabled = true },
                new ActionOption { Label = "Counter", Tip = "Strike back. Success hits the foe, failure takes the blow.", Enabled = true },
            };
            _view.OpenMenu(leader, options, pick);
            yield return new WaitUntil(() => pick.Done);
            DefenseChoice choice = pick.Index == 1 ? DefenseChoice.Counter : DefenseChoice.Evasion;
            string key = choice == DefenseChoice.Counter ? PartyBattleRules.AttackSkillKey(leader, false) : CounterKeys.evasionPoint;
            SuccessLevel level = SuccessLevel.Failure;
            yield return RollLeader(choice == DefenseChoice.Counter ? "Fabian : Counter" : "Fabian : Dodge", key, leader.GetSkill(key),
                Condition.Nomal, l => level = l, choice == DefenseChoice.Counter ? LeaderWeaponHands(leader, ActionKind.Melee) : 0);
            _events.Clear();
            _field.ResolveResponse(choice, level, UnityRng.Instance, _events);
            yield return _player.Play(_events);
        }
    }

    private IEnumerator AllyTurn(PartyMember actor)
    {
        _view.SetActiveUnit(actor.Id);
        while (true)
        {
            List<ActionOption> options = BuildOptions(actor);
            ViewPick menu = new ViewPick();
            _view.OpenMenu(actor, options, menu);
            yield return new WaitUntil(() => menu.Done);
            ActionOption opt = options[menu.Index];
            int rank = actor.Rank;
            EnemyPart? aim = null;
            if (menu.QuickRank >= 0)
            {
                rank = menu.QuickRank;
            }
            else if (!opt.NoTarget)
            {
                ViewPick target = new ViewPick();
                _view.OpenTargets(actor, opt.Kind, PartyBattleRules.TargetSideOf(Side.Ally, opt.Kind), opt.Aim ? _field.AimTargets(actor, opt.Kind) : _field.ValidTargets(actor, opt.Kind), target);
                yield return new WaitUntil(() => target.Done);
                if (target.Cancelled)
                {
                    continue;
                }
                rank = target.Rank;
            }
            if (opt.Aim)
            {
                List<ActionOption> partOptions = BuildPartOptions(_field.At(Side.Enemy, rank) as EnemyUnit);
                ViewPick partMenu = new ViewPick();
                _view.OpenMenu(actor, partOptions, partMenu);
                yield return new WaitUntil(() => partMenu.Done);
                if (partMenu.Index < 0 || partMenu.Index >= partOptions.Count - 1)
                {
                    continue; // 마지막 줄 Back
                }
                aim = (EnemyPart)partOptions[partMenu.Index].PartValue;
            }
            SuccessLevel? pre = null;
            if (actor.IsLeader && NeedsRoll(opt.Kind))
            {
                SuccessLevel level = SuccessLevel.Failure;
                string key = SkillKeyOf(actor, opt.Kind);
                Condition cond = opt.Kind == ActionKind.Melee || opt.Kind == ActionKind.Ranged ? _field.PreviewAttack(actor, opt.Kind, rank).Condition : Condition.Nomal;
                int target = opt.Kind == ActionKind.Run
                    ? LimbRuntime.FleeTarget(GameRoot.Instance.State, actor.Dex / Mathf.Max(1, _field.CountOn(Side.Enemy)) + _field.RunBonus())
                    : actor.GetSkill(key);
                if (aim.HasValue)
                {
                    target = EnemyPartRules.AimTarget(target); // 조준: 기능 목표치의 절반(룰렛이 신체 손상 보정을 그 위에 더한다)
                }
                yield return RollLeader("Fabian : " + opt.Label, key, target, cond, l => level = l, LeaderWeaponHands(actor, opt.Kind));
                pre = level;
                if (opt.Kind == ActionKind.Ranged)
                {
                    SpendAmmo(actor);
                }
            }
            _events.Clear();
            _field.Resolve(new BattleCommand(actor, opt.Kind, rank, pre, null, aim), UnityRng.Instance, _events);
            yield return _player.Play(_events);
            yield break;
        }
    }

    private static bool NeedsRoll(ActionKind kind)
    {
        return kind == ActionKind.Melee || kind == ActionKind.Ranged || kind == ActionKind.FirstAid || kind == ActionKind.Calm || kind == ActionKind.Run;
    }

    private static string SkillKeyOf(PartyMember actor, ActionKind kind)
    {
        switch (kind)
        {
            case ActionKind.Melee: return PartyBattleRules.AttackSkillKey(actor, false);
            case ActionKind.Ranged: return PartyBattleRules.AttackSkillKey(actor, true);
            case ActionKind.FirstAid: return CounterKeys.medicinePoint;
            case ActionKind.Calm: return CounterKeys.psychotherapyPoint;
            default: return CounterKeys.dex;
        }
    }

    private static void SpendAmmo(PartyMember actor)
    {
        string weapon = PartyBattleRules.FindWeapon(actor, true);
        string key = weapon == "SmallPistol" ? CounterKeys.nowSmallPistol : weapon == "Revolver" ? CounterKeys.nowRevolver
            : weapon == "Rifle" ? CounterKeys.nowRifle : weapon == "Shotgun" ? CounterKeys.nowShotgun : null;
        if (key != null && GameRoot.Instance != null)
        {
            GameRoot.Instance.State.SetCounter(key, Mathf.Max(0, GameRoot.Instance.State.GetCounter(key) - 1));
        }
    }

    // ---------- 신체 손상(LimbLoss.md 2-3): 파비안만 적용. 모드 끔이면 전부 통과 ----------

    private static int LeaderWeaponHands(PartyMember m, ActionKind kind)
    {
        if (kind == ActionKind.Ranged)
        {
            return LimbDefs.WeaponHands(PartyBattleRules.FindWeapon(m, true));
        }
        return kind == ActionKind.Melee ? LimbDefs.WeaponHands(PartyBattleRules.FindWeapon(m, false)) : 0;
    }

    private static bool LeaderActionGate(IBattleUnit actor, ActionKind kind)
    {
        PartyMember m = actor as PartyMember;
        if (m == null || !m.IsLeader)
        {
            return true;
        }
        return LimbRuntime.CanUse(GameRoot.Instance.State, kind, LeaderWeaponHands(m, kind));
    }

    private static float LeaderGaugeFactor(IBattleUnit unit)
    {
        PartyMember m = unit as PartyMember;
        return m != null && m.IsLeader ? LimbRuntime.GaugeFactor(GameRoot.Instance.State) : 1f;
    }

    private List<ActionOption> BuildOptions(PartyMember a)
    {
        List<ActionOption> list = new List<ActionOption>();
        Add(list, a, ActionKind.Melee, "Attack", "Close combat. Front and middle rank only; reaches the foe's front and middle.", false);
        if (PartyBattleRules.FindWeapon(a, true) != null)
        {
            Add(list, a, ActionKind.Ranged, "Shoot", "Fire at any foe. A front-rank shooter has a penalty.", false);
        }
        Add(list, a, ActionKind.Guard, "Guard", "Bonus to evade until your next turn.", true);
        Add(list, a, ActionKind.FirstAid, "First Aid", "Medicine check: stabilize a downed ally or heal 5 HP.", false);
        Add(list, a, ActionKind.Calm, "Calm", "Calm a panicking ally. Middle or back rank only.", false);
        Add(list, a, ActionKind.Swap, "Swap", "Trade places with a neighbor. Uses your turn.", false);
        if (a.IsLeader)
        {
            Add(list, a, ActionKind.Run, "Run", "Dex check to flee for the whole party.", true);
        }
        AddAimed(list, a);
        return list;
    }

    /// <summary>조준 메뉴(LIMB-1 L8). 끔 모드·부위가 없는 적뿐이면 줄 자체를 만들지 않는다(출시판 메뉴와 같다).</summary>
    private void AddAimed(List<ActionOption> list, PartyMember a)
    {
        AddAimedKind(list, a, ActionKind.Melee, LimbText.AimedLabel(false), LimbText.AimedTip());
        if (PartyBattleRules.FindWeapon(a, true) != null)
        {
            AddAimedKind(list, a, ActionKind.Ranged, LimbText.AimedLabel(true), LimbText.AimedTip());
        }
    }

    private void AddAimedKind(List<ActionOption> list, PartyMember a, ActionKind kind, string label, string tip)
    {
        if (!_field.AimAvailable(a, kind) || !AnyAimableEnemy())
        {
            return;
        }
        bool blocked = !LeaderActionGate(a, kind);
        list.Add(new ActionOption { Label = label, Tip = blocked ? "Your injuries prevent this." : tip, Kind = kind, Aim = true, Enabled = !blocked && _field.AimTargets(a, kind).Count > 0 });
    }

    private bool AnyAimableEnemy()
    {
        for (int i = 0; i < BattleField.Ranks; i++)
        {
            EnemyUnit e = _field.At(Side.Enemy, i) as EnemyUnit;
            if (e != null && EnemyPartRules.CanAim(e.State.Def))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>노릴 부위 고르기: 대상 적이 가진 부위 + 맨 끝 Back. PartValue 에 부위 값을 싣는다.</summary>
    private static List<ActionOption> BuildPartOptions(EnemyUnit target)
    {
        List<ActionOption> list = new List<ActionOption>();
        for (int i = 0; i < EnemyPartRules.AllParts.Length; i++)
        {
            EnemyPart p = EnemyPartRules.AllParts[i];
            if (target != null && EnemyPartRules.Has(target.State.Def, p))
            {
                bool done = EnemyPartRules.IsHit(target.State, p);
                list.Add(new ActionOption { Label = LimbText.EnemyPartName(p), Tip = LimbText.EnemyPartTip(p), Enabled = !done, PartValue = (int)p });
            }
        }
        list.Add(new ActionOption { Label = "Back", Tip = string.Empty, Enabled = true, PartValue = -1 });
        return list;
    }

    private void Add(List<ActionOption> list, PartyMember a, ActionKind kind, string label, string tip, bool noTarget)
    {
        bool blocked = !LeaderActionGate(a, kind);
        list.Add(new ActionOption { Label = label, Tip = blocked ? "Your injuries prevent this." : tip, Kind = kind, NoTarget = noTarget, Enabled = !blocked && _field.ValidTargets(a, kind).Count > 0 });
    }

    // ---------- 룰렛 ----------

    /// <summary>파비안 판정은 기존 룰렛 한 번. 보너스·페널티 컨디션은 룰렛이 읽는 DataBaseManager.condition 을 잠깐 바꿔 반영한다.</summary>
    private IEnumerator RollLeader(string label, string pointName, int point, Condition condition, Action<SuccessLevel> result, int weaponHands = 0)
    {
        string keep = DataBaseManager.condition;
        if (condition == Condition.Best || condition == Condition.Worst)
        {
            DataBaseManager.condition = condition.ToString();
        }
        _view.SetInputBlocked(true);
        _waitingRoll = true;
        _rollDone = false;
        try
        {
            // 룰렛을 취소(Esc)로 닫으면 EndRollet 이 오지 않으므로 같은 판정을 다시 연다.
            while (!_rollDone)
            {
                Rollet.Instance.SetRollet(label, pointName, point, "PT_Fabian", "", weaponHands);
                yield return new WaitUntil(() => _rollDone || !DataBaseManager.isRollet);
            }
        }
        finally
        {
            _waitingRoll = false;
            DataBaseManager.condition = keep;
            _view.SetInputBlocked(false);
        }
        result(_rollLevel);
    }

    /// <summary>파비안을 뺀 동료 id(신체 손상 동료 LimbSet 을 붙일 대상).</summary>
    private static List<string> CompanionIds(List<PartyMember> roster)
    {
        List<string> ids = new List<string>();
        for (int i = 0; i < roster.Count; i++)
        {
            if (!roster[i].IsLeader)
            {
                ids.Add(roster[i].Id);
            }
        }
        return ids;
    }

    // ---------- 종료 ----------

    /// <summary>
    /// 전투 중 설정창의 "to Main" 처럼 전투 결과 없이 씬을 떠날 때 부른다. 진행 코루틴을 멈추고 View 를 닫는다(정산·저장은 하지 않는다).
    /// 이 객체는 Persist.Keep 이라 씬이 바뀌어도 남아, 그대로 두면 파티 전투 화면이 타이틀·생성 화면 위에 남아 입력을 가로챈다(12-04 실플레이).
    /// </summary>
    public static void AbortForSceneExit()
    {
        if (Instance != null && Instance._running)
        {
            Instance.Abort();
        }
    }

    private void Abort()
    {
        StopAllCoroutines();
        _waitingRoll = false;
        _rollDone = false;
        _limb = null;
        LimbToast.SetBattle(false);
        if (_view != null)
        {
            _view.SetInputBlocked(false);
            _view.Close();
        }
        _running = false;
    }

    private void Finish(BattleOutcome outcome)
    {
        GameState s = GameRoot.Instance.State;
        PartyBattleBridge.WriteBack(s, _roster, DataBaseManager.timeCount);
        LimbRuntime.EndBattle(s, _limb);
        _limb = null;
        LimbToast.SetBattle(false);
        PartyMember leader = _field.Leader;
        if (leader != null)
        {
            DataBaseManager.nowHP = outcome == BattleOutcome.Loss ? Mathf.Min(0, leader.Hp) : leader.Hp;
            DataBaseManager.nowSan = leader.San;
        }
        _view.Close();
        _running = false;
        if (_manager != null)
        {
            _manager.PartyBattleEnd(_enemyIndices, outcome);
        }
        if (_onEnd != null)
        {
            _onEnd(outcome);
        }
    }
}
