using System;
using System.Collections;
using System.Collections.Generic;
using SCoW.Core.Rules;
using SCoW.Core.Save;
using SCoW.Core.State;
using SCoW.Core.Ui;
using UnityEngine;

/// <summary>
/// 다인원 전투 진행(PT-5, View). BattleField(Core)를 돌린다: 차례 -> BeginTurn -> 행동 선택(메뉴·대상) -> 해결 -> 이벤트 재생.
/// 파비안의 판정은 기존 룰렛(Rollet.SetRollet, 주제 "PT_Fabian")을 거쳐 PreRolled 로 주입하고, 동료·적은 Core 가 자동으로 굴린다.
/// 동료가 없어도(명단 1명) 1인 파티로 시작한다(GP-7). 설정 "옛 룰렛 전투"(LegacyRoulette)를 켰을 때만 솔로가 옛 BattleManager 경로로 간다.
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
    private int _rollValue = -1; // 룰렛이 낸 최종 d100 값(표시용, DX-6)
    private bool _rollDone;
    private SuccessLevel _rollLevel;
    private BattleField _field;
    private LimbBattle _limb;
    private PartyBattleView _view;
    private BattleStage _stage;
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
    public static void OnLeaderRoll(SuccessLevel level, int value = -1)
    {
        if (Instance != null && Instance._waitingRoll)
        {
            Instance._rollLevel = level;
            Instance._rollValue = value;
            Instance._rollDone = true;
        }
    }

    /// <summary>
    /// 옛 전투가 막 시작될 때 부른다. 명단(파비안 + 합류한 동료)이 2명 이상이거나, 솔로인데 옛 룰렛 옵션이 꺼져 있으면 View 가 전투를 넘겨받고 true.
    /// 옛 룰렛 옵션이 켜진 솔로이거나 이미 돌고 있으면 false(돌고 있을 때는 Running 으로 먼저 거른다).
    /// </summary>
    public static bool TryStart(BattleManager manager)
    {
        if (Running || GameRoot.Instance == null)
        {
            return false;
        }
        GameState s = GameRoot.Instance.State;
        List<PartyMember> roster = PartyBattleBridge.BuildRoster(s, BuildLeader(s), DataBaseManager.timeCount);
        if (!PartyBattleBridge.UsesPartyView(SettingsService.Current.LegacyRoulette, roster.Count))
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
        _field = new BattleField(roster, enemies, new BattleOptions { ManualLeaderDefense = true, StressEnabled = true });
        _field.ActionGate = LeaderActionGate;
        _field.Items = BattleItemStock.FromState(GameRoot.Instance.State); // GP-6b: 인벤토리 소모품을 전투 재고로(쓸 때마다 되돌려 쓴다)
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
        _stage = SettingsService.Current.StageView ? BattleStage.Begin(_field, LookOf) : null; // DX-S1: 원래 전투 무대에 6칸을 세운다(카메라 못 찾으면 패널형)
        _view.Setup(_field, SpriteOf, _stage);
        _leaderArtKey = null;
        RefreshLeaderLimbArt();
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

    private static readonly Color AlbertTint = new Color(0.6f, 0.7f, 1f, 1f);
    private static readonly Color MaeveTint = new Color(1f, 0.65f, 0.65f, 1f);

    /// <summary>무대 인물 겉모습: 파비안·적은 옛 전투 오브젝트의 스프라이트·배율·좌우를 그대로, 동료는 파비안 스프라이트 색 틴트 임시 실루엣.</summary>
    private ActorLook LookOf(IBattleUnit u)
    {
        ActorLook look = new ActorLook { Scale = Vector3.one * 2f, Tint = Color.white };
        if (_manager == null)
        {
            return look;
        }
        PartyMember m = u as PartyMember;
        if (m != null)
        {
            look.Sprite = _manager.PlayerSprite();
            look.Scale = _manager.player.transform.lossyScale;
            look.FlipX = _manager.playerRender != null && _manager.playerRender.flipX;
            look.Tint = m.IsLeader ? Color.white : (m.Id == CompanionDefs.AlbertId ? AlbertTint : MaeveTint);
            return look;
        }
        int index;
        if (_enemyIndexById.TryGetValue(u.Id, out index))
        {
            GameObject[] obs = { _manager.deepOneHybrid1Ob, _manager.deepOneHybrid2Ob, _manager.deepOneHybrid3Ob, _manager.deepOneHybrid4Ob, _manager.deepOne1Ob };
            GameObject ob = index >= 0 && index < obs.Length ? obs[index] : null;
            SpriteRenderer r = ob != null ? ob.GetComponentInChildren<SpriteRenderer>(true) : null;
            look.Sprite = _manager.EnemySprite(index);
            if (ob != null)
            {
                look.Scale = ob.transform.lossyScale;
            }
            look.FlipX = r != null && r.flipX;
        }
        return look;
    }

    private LimbSpriteSets _limbSets;
    private string _leaderArtKey;

    /// <summary>검증용: 지금 무대 파비안에 적용된 결손 세트 키(정상·그림 없음이면 "Sound").</summary>
    public string LeaderArtKey
    {
        get { return _leaderArtKey ?? "Sound"; }
    }

    /// <summary>무대 파비안을 전투 중 결손 상태(LimbBattle.Set)에 맞는 대기 그림으로 바꾼다. 끔·정상·그림 칸 비면 기존 스프라이트 유지. 동료·적은 대상 아님.</summary>
    private void RefreshLeaderLimbArt()
    {
        PartyMember leader = _field != null ? _field.Leader : null;
        StageActor actor = _stage != null && leader != null ? _stage.ActorOf(leader.Id) : null;
        if (actor == null || _limb == null || !_limb.Active)
        {
            return;
        }
        if (_limbSets == null)
        {
            _limbSets = Resources.Load<LimbSpriteSets>(LimbSpriteSets.ResourcePath);
        }
        Sprite[] frames;
        int ms;
        string key;
        bool art = LimbStageLook.PickIdle(_limb.Set, _limbSets, out frames, out ms, out key);
        string applied = art ? key : "Sound";
        if (applied == _leaderArtKey)
        {
            return;
        }
        _leaderArtKey = applied;
        actor.SetLimbArt(art ? frames : null, ms);
    }

    // ---------- 진행 ----------

    private IEnumerator Run()
    {
        BattleOutcome outcome;
        int guard = 0;
        while (!_field.IsOver(out outcome) && guard++ < 500)
        {
            RefreshLeaderLimbArt(); // 이번 전투에서 새로 다친 부위 반영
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
            string key = choice == DefenseChoice.Counter ? PartyBattleRules.AttackSkillKey(leader, false, _field.Disarmed(leader)) : CounterKeys.evasionPoint;
            SuccessLevel level = SuccessLevel.Failure;
            yield return RollLeader(choice == DefenseChoice.Counter ? "Fabian : Counter" : "Fabian : Dodge", key, leader.GetSkill(key),
                Condition.Nomal, l => level = l, choice == DefenseChoice.Counter ? LeaderWeaponHands(leader, ActionKind.Melee) : 0);
            _events.Clear();
            _field.PreRolledValue = _rollValue;
            _field.ResolveResponse(choice, level, UnityRng.Instance, _events);
            _field.PreRolledValue = -1;
            yield return _player.Play(_events);
        }
    }

    private IEnumerator AllyTurn(PartyMember actor)
    {
        _view.SetActiveUnit(actor.Id);
        while (true)
        {
            List<ActionOption> all = BuildOptions(actor);
            // GP-6: 행동은 4묶음(공격·돕기·버티기·물러서기)을 먼저 고르고 세부를 고른다(깊이 2). Q/R·LB/RB 교체는 묶음 메뉴에서 바로 된다.
            List<ActionOption> groups = BuildGroupOptions(all);
            ViewPick groupPick = new ViewPick();
            _view.OpenMenu(actor, groups, groupPick, true);
            yield return new WaitUntil(() => groupPick.Done);
            ActionOption opt;
            int quickRank = groupPick.QuickRank;
            if (quickRank >= 0)
            {
                opt = SwapOption(all);
            }
            else
            {
                List<ActionOption> sub = BuildSubOptions(all, ActionGroups.MenuOrder[groupPick.Index]);
                ViewPick subPick = new ViewPick();
                _view.OpenMenu(actor, sub, subPick, false, true);
                yield return new WaitUntil(() => subPick.Done);
                if (subPick.Cancelled || subPick.Index < 0 || subPick.Index >= sub.Count - 1)
                {
                    continue; // 뒤로(마지막 줄 Back)
                }
                quickRank = subPick.QuickRank;
                opt = quickRank >= 0 ? SwapOption(all) : sub[subPick.Index];
                if (quickRank < 0 && (opt.Kind == ActionKind.Item || opt.Kind == ActionKind.Special))
                {
                    // 아이템·특수기: 목록을 한 번 더 고른다(부위 조준 메뉴와 같은 3단째, 맨 끝 Back).
                    List<ActionOption> choices = BuildChoiceOptions(actor, opt.Kind);
                    ViewPick choicePick = new ViewPick();
                    _view.OpenMenu(actor, choices, choicePick, false, true);
                    yield return new WaitUntil(() => choicePick.Done);
                    if (choicePick.Cancelled || choicePick.Index < 0 || choicePick.Index >= choices.Count - 1)
                    {
                        continue;
                    }
                    opt = choices[choicePick.Index];
                }
            }
            int rank = actor.Rank;
            EnemyPart? aim = null;
            if (quickRank >= 0)
            {
                rank = quickRank;
            }
            else if (opt.FixedRankPlusOne > 0)
            {
                rank = opt.FixedRankPlusOne - 1;
            }
            else if (!opt.NoTarget)
            {
                ViewPick target = new ViewPick();
                Side targetSide = PartyBattleRules.TargetSideOf(Side.Ally, opt.Kind);
                List<int> targetRanks = opt.Aim ? _field.AimTargets(actor, opt.Kind) : _field.ValidTargets(actor, opt.Kind);
                if (opt.Special != null)
                {
                    targetSide = ChoiceTargetSide(opt);
                    targetRanks = ChoiceRanks(actor, opt);
                }
                _view.OpenTargets(actor, opt.Kind, targetSide, targetRanks, target);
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
                _view.OpenMenu(actor, partOptions, partMenu, false, true);
                yield return new WaitUntil(() => partMenu.Done);
                if (partMenu.Cancelled || partMenu.Index < 0 || partMenu.Index >= partOptions.Count - 1)
                {
                    continue; // 마지막 줄 Back
                }
                aim = (EnemyPart)partOptions[partMenu.Index].PartValue;
            }
            SuccessLevel? pre = null;
            if (actor.IsLeader && NeedsRoll(opt))
            {
                SuccessLevel level = SuccessLevel.Failure;
                string key = SkillKeyOf(actor, opt.Kind);
                Condition cond = opt.Kind == ActionKind.Melee || opt.Kind == ActionKind.Ranged ? _field.PreviewAttack(actor, opt.Kind, rank).Condition : Condition.Nomal;
                int target = opt.Kind == ActionKind.Run
                    ? LimbRuntime.FleeTarget(GameRoot.Instance.State, actor.Dex / Mathf.Max(1, _field.CountOn(Side.Enemy)) + _field.RunBonus())
                    : actor.GetSkill(key) + (opt.Kind == ActionKind.Item ? BattleItems.RollBonus : 0);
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
            _field.PreRolledValue = pre.HasValue ? _rollValue : -1;
            _field.Resolve(new BattleCommand(actor, opt.Kind, rank, pre, opt.Special, aim), UnityRng.Instance, _events);
            _field.PreRolledValue = -1;
            if (opt.Kind == ActionKind.Item)
            {
                _field.Items.WriteBack(GameRoot.Instance.State); // 소모는 판정과 상관없이 바로 인벤토리에 반영
            }
            yield return _player.Play(_events);
            yield break;
        }
    }

    /// <summary>묶음 메뉴 4줄(공격·돕기·버티기·물러서기). 줄 하나는 그 묶음의 세부가 하나라도 켜져 있으면 켜진다.</summary>
    private static List<ActionOption> BuildGroupOptions(List<ActionOption> all)
    {
        List<ActionOption> groups = new List<ActionOption>();
        for (int i = 0; i < ActionGroups.MenuOrder.Length; i++)
        {
            ActionGroup g = ActionGroups.MenuOrder[i];
            bool enabled = false;
            bool quickSwap = false;
            for (int k = 0; k < all.Count; k++)
            {
                if (GroupOfOption(all[k]) == g && all[k].Enabled)
                {
                    enabled = true;
                    quickSwap |= all[k].Kind == ActionKind.Swap && all[k].FixedRankPlusOne == 0;
                }
            }
            groups.Add(new ActionOption { Label = ActionGroups.Label(g), Tip = ActionGroups.Tip(g), Enabled = enabled, QuickSwap = quickSwap && g == ActionGroup.Assist });
        }
        return groups;
    }

    /// <summary>한 묶음의 세부 줄들 + 맨 끝 Back.</summary>
    private static List<ActionOption> BuildSubOptions(List<ActionOption> all, ActionGroup group)
    {
        List<ActionOption> list = new List<ActionOption>();
        for (int i = 0; i < all.Count; i++)
        {
            if (GroupOfOption(all[i]) == group)
            {
                list.Add(all[i]);
            }
        }
        list.Add(new ActionOption { Label = "Back", Tip = string.Empty, Enabled = true, PartValue = -1 });
        return list;
    }

    private static ActionGroup GroupOfOption(ActionOption o)
    {
        return o.FixedRankPlusOne > 0 ? ActionGroup.Withdraw : ActionGroups.GroupOf(o.Kind);
    }

    private static ActionOption SwapOption(List<ActionOption> all)
    {
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i].Kind == ActionKind.Swap && all[i].FixedRankPlusOne == 0)
            {
                return all[i];
            }
        }
        return default;
    }

    private static bool NeedsRoll(ActionOption o)
    {
        ActionKind kind = o.Kind;
        BattleItemKind item;
        if (kind == ActionKind.Item)
        {
            return Enum.TryParse(o.Special, out item) && BattleItems.NeedsRoll(item);
        }
        return kind == ActionKind.Melee || kind == ActionKind.Ranged || kind == ActionKind.FirstAid || kind == ActionKind.Calm || kind == ActionKind.Run;
    }

    private static Side ChoiceTargetSide(ActionOption o)
    {
        SpecialKind sp;
        return o.Kind == ActionKind.Special && Enum.TryParse(o.Special, out sp) && BattleSpecials.TargetsEnemy(sp) ? Side.Enemy : Side.Ally;
    }

    private List<int> ChoiceRanks(PartyMember actor, ActionOption o)
    {
        BattleItemKind item;
        SpecialKind sp;
        if (o.Kind == ActionKind.Item && Enum.TryParse(o.Special, out item))
        {
            return _field.ItemTargets(actor, item);
        }
        return o.Kind == ActionKind.Special && Enum.TryParse(o.Special, out sp) ? _field.SpecialTargets(actor, sp) : new List<int>();
    }

    /// <summary>아이템·특수기 목록(GP-6b): 쓸 수 있는 것만 켜지고, 맨 끝은 Back. 아이템은 이름 뒤에 남은 개수를 붙인다.</summary>
    private List<ActionOption> BuildChoiceOptions(PartyMember a, ActionKind kind)
    {
        List<ActionOption> list = new List<ActionOption>();
        if (kind == ActionKind.Item)
        {
            for (int i = 0; i < BattleItems.All.Length; i++)
            {
                BattleItemKind k = BattleItems.All[i];
                int have = _field.Items == null ? 0 : _field.Items.Get(k);
                if (have > 0)
                {
                    list.Add(new ActionOption { Label = BattleItems.Label(k), Tip = BattleItems.Tip(k) + " Left: " + have + ".", Kind = ActionKind.Item, Special = k.ToString(), Enabled = _field.ItemTargets(a, k).Count > 0 });
                }
            }
        }
        else
        {
            for (int i = 0; i < BattleSpecials.All.Length; i++)
            {
                SpecialKind k = BattleSpecials.All[i];
                if (BattleSpecials.Has(a.Id, k))
                {
                    int left = BattleSpecials.MaxUses(k) - a.SpecialUses[(int)k];
                    list.Add(new ActionOption { Label = BattleSpecials.Label(k), Tip = BattleSpecials.Tip(k) + " Left: " + Mathf.Max(0, left) + ".", Kind = ActionKind.Special, Special = k.ToString(), Enabled = _field.SpecialTargets(a, k).Count > 0 });
                }
            }
        }
        list.Add(new ActionOption { Label = "Back", Tip = string.Empty, Enabled = true, PartValue = -1 });
        return list;
    }

    private string SkillKeyOf(PartyMember actor, ActionKind kind)
    {
        switch (kind)
        {
            case ActionKind.Melee: return PartyBattleRules.AttackSkillKey(actor, false, _field.Disarmed(actor));
            case ActionKind.Ranged: return PartyBattleRules.AttackSkillKey(actor, true);
            case ActionKind.FirstAid:
            case ActionKind.Item: return CounterKeys.medicinePoint;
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

    private int LeaderWeaponHands(PartyMember m, ActionKind kind)
    {
        if (kind == ActionKind.Melee && _field.Disarmed(m))
        {
            return 0; // 양손 불가: 근접은 맨몸 공격(무기 없음 취급)
        }
        if (kind == ActionKind.Ranged)
        {
            return LimbDefs.WeaponHands(PartyBattleRules.FindWeapon(m, true));
        }
        return kind == ActionKind.Melee ? LimbDefs.WeaponHands(PartyBattleRules.FindWeapon(m, false)) : 0;
    }

    private bool LeaderActionGate(IBattleUnit actor, ActionKind kind)
    {
        PartyMember m = actor as PartyMember;
        if (m == null)
        {
            return true;
        }
        if (!m.IsLeader)
        {
            LimbSet c = CompanionLimb(m);
            return c == null || LimbRules.CanUse(c, kind, LeaderWeaponHands(m, kind));
        }
        return LimbRuntime.CanUse(GameRoot.Instance.State, kind, LeaderWeaponHands(m, kind));
    }

    /// <summary>동료 신체 상태(모드 끔·전투 밖이면 null).</summary>
    private LimbSet CompanionLimb(PartyMember m)
    {
        LimbSet c;
        return _limb != null && _limb.Active && _limb.Companions.TryGetValue(m.Id, out c) ? c : null;
    }

    /// <summary>양손을 못 써 맨몸 공격만 되는가(LimbLoss.md 2-3a). 파비안·동료 공통, 끔이면 null.</summary>
    private bool TryBodyStrike(PartyMember m, out BodyStrike strike)
    {
        strike = BodyStrike.Kick;
        if (m.IsLeader)
        {
            if (!LimbRuntime.NeedsBodyStrike(GameRoot.Instance.State))
            {
                return false;
            }
            strike = LimbRuntime.BodyStrikeOf(GameRoot.Instance.State);
            return true;
        }
        LimbSet c = CompanionLimb(m);
        if (c == null || !LimbRules.NeedsBodyStrike(c))
        {
            return false;
        }
        strike = LimbRules.BodyStrikeOf(c);
        return true;
    }

    private static float LeaderGaugeFactor(IBattleUnit unit)
    {
        PartyMember m = unit as PartyMember;
        return m != null && m.IsLeader ? LimbRuntime.GaugeFactor(GameRoot.Instance.State) : 1f;
    }

    private List<ActionOption> BuildOptions(PartyMember a)
    {
        List<ActionOption> list = new List<ActionOption>();
        Add(list, a, ActionKind.Melee, UiTerms.Get("Battle_Act_Attack"), UiTerms.Get("Battle_Act_Attack_Tip"), false);
        if (PartyBattleRules.FindWeapon(a, true) != null)
        {
            Add(list, a, ActionKind.Ranged, UiTerms.Get("Battle_Act_Shoot"), UiTerms.Get("Battle_Act_Shoot_Tip"), false);
        }
        Add(list, a, ActionKind.Guard, UiTerms.Get("Battle_Act_Guard"), UiTerms.Get("Battle_Act_Guard_Tip"), true);
        Add(list, a, ActionKind.Breathe, UiTerms.Get("Battle_Act_Breathe"), UiTerms.Get("Battle_Act_Breathe_Tip"), true);
        Add(list, a, ActionKind.FirstAid, UiTerms.Get("Battle_Act_FirstAid"), UiTerms.Get("Battle_Act_FirstAid_Tip"), false);
        Add(list, a, ActionKind.Calm, UiTerms.Get("Battle_Act_Calm"), UiTerms.Get("Battle_Act_Calm_Tip"), false);
        AddChoiceRows(list, a);
        Add(list, a, ActionKind.Swap, UiTerms.Get("Battle_Act_Swap"), UiTerms.Get("Battle_Act_Swap_Tip"), false);
        if (a.IsLeader)
        {
            Add(list, a, ActionKind.Run, UiTerms.Get("Battle_Act_Run"), UiTerms.Get("Battle_Act_Run_Tip"), true);
        }
        AddRetreat(list, a);
        AddAimed(list, a);
        return list;
    }

    /// <summary>돕기 하위의 아이템·특수기 줄(GP-6b). 재고가 없거나 쓸 특수기가 없으면 줄 자체를 만들지 않는다(출시판 메뉴와 같다).</summary>
    private void AddChoiceRows(List<ActionOption> list, PartyMember a)
    {
        if (_field.Items != null && _field.Items.Any())
        {
            Add(list, a, ActionKind.Item, UiTerms.Get("Battle_Act_Item"), UiTerms.Get("Battle_Act_Item_Tip"), false);
        }
        for (int i = 0; i < BattleSpecials.All.Length; i++)
        {
            if (BattleSpecials.Has(a.Id, BattleSpecials.All[i]))
            {
                Add(list, a, ActionKind.Special, UiTerms.Get("Battle_Act_Special"), UiTerms.Get("Battle_Act_Special_Tip"), false);
                return;
            }
        }
    }

    /// <summary>개인 후퇴(물러서기 하위): 바로 뒤 칸과 자리를 바꾼다. 그 턴은 공격하지 못한다. 맨 뒤거나 뒤 칸이 비면 꺼진다.</summary>
    private void AddRetreat(List<ActionOption> list, PartyMember a)
    {
        int back = a.Rank + 1;
        bool ok = back < BattleField.Ranks && LeaderActionGate(a, ActionKind.Swap) && _field.ValidTargets(a, ActionKind.Swap).Contains(back);
        list.Add(new ActionOption { Label = UiTerms.Get("Battle_Act_Retreat"), Tip = UiTerms.Get("Battle_Act_Retreat_Tip"), Kind = ActionKind.Swap, NoTarget = true, Enabled = ok, FixedRankPlusOne = back + 1 });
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
        bool shaken = _field.StressEnabled && StressRules.BlocksAction(_field.TierOf(a), kind);
        bool hotHeaded = kind == ActionKind.Run && a.IsLeader && DataBaseManager.isDebuffShortTempred; // 옛 솔로 도주 버튼과 같은 규칙: 성급함 디버프 중에는 도주 불가
        BodyStrike strike;
        bool body = TryBodyStrike(a, out strike) && (kind == ActionKind.Melee || kind == ActionKind.Ranged);
        if (body && kind == ActionKind.Melee)
        {
            label = LimbText.BodyStrikeLabel(strike);
            tip = LimbText.WeaponLockedEn; // 사유 한 줄(솔로 LimbReason 과 같은 문구). 원래 설명보다 짧아 툴팁이 힌트 줄을 넘지 않는다
        }
        string why = blocked ? (body ? LimbText.WeaponLockedEn : "Your injuries prevent this.") : (shaken ? "Too shaken to aim." : (hotHeaded ? "Too hot-headed to run." : tip));
        list.Add(new ActionOption { Label = label, Tip = why, Kind = kind, NoTarget = noTarget, Enabled = !blocked && !hotHeaded && _field.ValidTargets(a, kind).Count > 0 });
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
        Rollet.BattleAnchor = LeaderDiceAnchor();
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
            Rollet.BattleAnchor = null;
            DataBaseManager.condition = keep;
            _view.SetInputBlocked(false);
        }
        result(_rollLevel);
    }

    /// <summary>
    /// 파비안 판정을 머리 위 d100 으로 굴릴 앵커. 모달이어야 하면(Classic·패널형 전투·광기 발현 중) null(DiceUX 3A-9b).
    /// 광기 발현 = 파비안 SAN 위기 구간 또는 완벽주의 광기가 걸린 상태.
    /// </summary>
    private DiceAnchor LeaderDiceAnchor()
    {
        PartyMember leader = _field.Leader;
        bool madness = DataBaseManager.isDebuffPerfectionism || (leader != null && StressRules.TierOf(leader.San, leader.MaxSan) == StressTier.Crisis);
        bool classic = SettingsService.Current.DiceStyle != SettingsData.DiceStyleOverhead;
        if (DiceModalPolicy.WantsModal(classic, _stage != null, madness) || leader == null)
        {
            return null;
        }
        StageActor actor = _stage.ActorOf(leader.Id);
        return actor != null ? new DiceAnchor(actor.Root) : null;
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
            DataBaseManager.nowHP = outcome == BattleOutcome.Loss ? SCoW.Core.Rules.DeathRules.HpAfterLoss(leader.Hp, leader.San) : leader.Hp;
            DataBaseManager.nowSan = leader.San;
        }
        _view.Close();
        if (_stage != null)
        {
            _stage.End();
            _stage = null;
        }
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
