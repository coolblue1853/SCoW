using DG.Tweening;
using SCoW.Core.Rules;
using SCoW.Core.Ui;
using UnityEngine;

/// <summary>
/// d100 대결 연출(DX-S4, View). 대결 순간 두 인물 중점으로 카메라가 조이고(클로즈업 7.5), 결과에 따라 몸짓을 한다:
/// 공격 승 = 히트스톱 + 카메라·승자 기울기 + 피격 휘청, 회피 승 = 방어자 뒤로 물러남, 반격 승 = 되받아치는 돌진(InBack) + 더 긴 히트스톱, 빗나감 = 공격자 휘청.
/// 값(기울기 크기·시간)은 Core BattleDuelPlan 표와 EnemyFxProfiles(RotateDeg) 재사용. 설정 ReduceFlash 면 히트스톱·기울기를 끈다. 솔로 Play* 는 건드리지 않는다.
/// </summary>
public sealed class BattleDuelFx
{
    private const float StageClashGap = 2.4f;
    private const float EvadeDistance = 1.5f;
    private const float HitSeconds = 0.25f;

    private readonly BattleStage _stage;
    private StageActor _focusA;
    private StageActor _focusB;
    private LimbusFxLayer _layer;

    public BattleDuelFx(BattleStage stage)
    {
        _stage = stage;
    }

    public BattleStage Stage
    {
        get { return _stage; }
    }

    private static bool Reduce
    {
        get { return SettingsService.Current.ReduceFlash; }
    }

    private static bool Limbus
    {
        get { return SettingsService.Current.LimbusFx; }
    }

    private static bool Flash
    {
        get { return LimbusFxPlan.FlashOn(Limbus, Reduce); }
    }

    private LimbusFxLayer Layer
    {
        get { return _layer ?? (_layer = new LimbusFxLayer(_stage)); }
    }

    private static bool Fast
    {
        get { return SettingsService.Current.FastRoll; }
    }

    /// <summary>d100 를 굴리는 동안 충돌점 클로즈업으로 붙는다. 같은 두 사람이면 다시 걸지 않는다.</summary>
    public void Focus(StageActor a, StageActor b)
    {
        if (a == null || b == null || (_focusA == a && _focusB == b))
        {
            return;
        }
        _focusA = a;
        _focusB = b;
        _stage.FocusClash(a, b);
        if (LimbusFxPlan.DimOn(Limbus))
        {
            DimOthers(a, b, true);
            Layer.Backdrop(true);
        }
    }

    /// <summary>비참가자 눌림(밝기 0.5). 번쩍임이 아니라 ReduceFlash 에도 유지.</summary>
    private void DimOthers(StageActor a, StageActor b, bool on)
    {
        foreach (StageActor s in _stage.Actors)
        {
            if (s != a && s != b && !s.Gone)
            {
                s.FocusDim(on, LimbusFxPlan.DimSeconds);
            }
        }
    }

    /// <summary>한 번 재생이 끝나 카메라가 풀렸으면 기억도 지운다.</summary>
    public void Forget()
    {
        if (_layer != null)
        {
            _layer.Clear();
        }
        foreach (StageActor s in _stage.Actors)
        {
            s.FocusDim(false, LimbusFxPlan.DimSeconds);
        }
        _focusA = null;
        _focusB = null;
    }

    /// <summary>돌진 박자(접근·충돌·복귀). 결과 종류에 따라 접근 곡선·회피·휘청임을 얹는다. 돌려주는 값 = 박자 길이(초).</summary>
    public float Lunge(Sequence beat, StageActor actor, StageActor target, DuelOutcome outcome)
    {
        if (actor == null || target == null || actor == target)
        {
            return 0f;
        }
        Focus(actor, target);
        Vector3 home = actor.HomeWorld(_stage.Center);
        Vector3 there = target.HomeWorld(_stage.Center);
        float dir = actor.Side == Side.Ally ? 1f : -1f;
        Vector3 clash = new Vector3(there.x - dir * StageClashGap, home.y, home.z);
        float inSec = BattleDuelPlan.LungeInSeconds;
        actor.Root.DOKill();
        actor.ClearTilt();
        Sequence s = DOTween.Sequence();
        s.Append(actor.Root.DOMove(clash, inSec).SetEase(outcome == DuelOutcome.Counter ? Ease.InBack : Ease.OutQuad));
        s.AppendInterval(BattleDuelPlan.LungeHoldSeconds);
        s.Append(actor.Root.DOMove(home, BattleDuelPlan.LungeOutSeconds).SetEase(Ease.InQuad));
        beat.Insert(0f, s);
        AddLungeFx(beat, actor, home, clash, dir, outcome);
        if (outcome == DuelOutcome.Evade)
        {
            AddEvade(beat, target, dir, there);
        }
        else if (outcome == DuelOutcome.Miss && !Reduce)
        {
            beat.Insert(inSec, actor.TiltPulse(dir > 0f ? -10f : 10f, 0.2f));
        }
        float length = inSec + BattleDuelPlan.LungeHoldSeconds + BattleDuelPlan.LungeOutSeconds;
        // 회피·빗나감은 결과 글자가 돌진과 같은 박자에 붙어 박자가 짧아진다. 타격의 결과 칸(0.35초)만큼 더 두어 박자 총합(약 1.5초)을 맞춘다.
        return outcome == DuelOutcome.Evade || outcome == DuelOutcome.Miss ? length + BattleDuelPlan.ResultSeconds : length;
    }

    /// <summary>접근 속도선과 도착 순간 잔상(DX-S5). 강화가 꺼지거나 ReduceFlash 면 아무것도 안 한다.</summary>
    private void AddLungeFx(Sequence beat, StageActor actor, Vector3 home, Vector3 clash, float dir, DuelOutcome outcome)
    {
        bool flash = Flash;
        int lines = LimbusFxPlan.SpeedLines(outcome, flash);
        if (lines > 0)
        {
            Layer.SpeedLines(beat, actor, home, clash, dir, LimbusFxPlan.SpeedLineSeconds, lines);
        }
        if (LimbusFxPlan.Afterimage(outcome, flash))
        {
            Layer.Afterimage(beat, actor, clash, BattleDuelPlan.LungeInSeconds);
        }
    }

    private static void AddEvade(Sequence beat, StageActor target, float dir, Vector3 there)
    {
        target.Root.DOKill();
        Sequence hop = DOTween.Sequence();
        hop.AppendInterval(BattleDuelPlan.LungeInSeconds * 0.6f);
        hop.Append(target.Root.DOMove(there + new Vector3(dir * EvadeDistance, 0f, 0f), 0.1f).SetEase(Ease.OutQuad));
        hop.AppendInterval(0.03f);
        hop.Append(target.Root.DOMove(there, 0.1f).SetEase(Ease.InOutQuad));
        beat.Insert(0f, hop);
        float lean = BattleDuelPlan.WinnerTilt(DuelOutcome.Evade, target.Side == Side.Ally, Reduce);
        if (lean != 0f)
        {
            beat.Insert(BattleDuelPlan.LungeInSeconds * 0.6f, target.TiltPulse(lean, 0.25f));
        }
    }

    /// <summary>타격·반격 결과 박자: 번쩍·흔들림 + 히트스톱 + 카메라·승자·패자 기울기. victim = 맞은 쪽, attacker = 친 쪽.</summary>
    public float Strike(Sequence beat, StageActor victim, StageActor attacker, DuelOutcome outcome, int level, int tier = -1)
    {
        if (victim == null)
        {
            return 0f;
        }
        beat.Insert(0f, victim.FlashRed(HitSeconds));
        beat.Insert(0f, victim.Shake(HitSeconds, 0.5f));
        if (attacker != null && (outcome == DuelOutcome.Strike || outcome == DuelOutcome.Counter))
        {
            bool allyAttacks = attacker.Side == Side.Ally;
            float body = BattleDuelPlan.WinnerTilt(outcome, allyAttacks, Reduce);
            if (body != 0f)
            {
                beat.Insert(0f, attacker.TiltPulse(body, HitSeconds));
                beat.Insert(0f, victim.TiltPulse(-body * 0.8f, HitSeconds));
            }
            StageActor enemy = allyAttacks ? victim : attacker;
            int slot = Mathf.Clamp(enemy.Rank, 0, EnemyFxProfiles.All.Length - 1);
            _stage.Tilt(BattleDuelPlan.CameraTilt(outcome, EnemyFxProfiles.All[slot].RotateDeg, allyAttacks, Reduce), 0.1f);
            AddHitStop(beat, LimbusFxPlan.HitStop(outcome, level, tier, Fast, Limbus, Reduce));
            AddImpactFx(beat, victim, attacker, outcome, level, tier);
        }
        return HitSeconds;
    }

    /// <summary>타격 순간 방사선과 대성공 컷인(DX-S5). 방사선은 맞은 쪽 몸 중앙에서 퍼진다.</summary>
    private void AddImpactFx(Sequence beat, StageActor victim, StageActor attacker, DuelOutcome outcome, int level, int tier)
    {
        bool flash = Flash;
        int rays = LimbusFxPlan.BurstRays(outcome, level, tier, flash);
        if (rays > 0)
        {
            Layer.Burst(beat, victim.BodyBounds.center, rays, LimbusFxPlan.BurstSeconds);
        }
        if (attacker != null && LimbusFxPlan.CutIn(outcome, level, tier, flash))
        {
            Layer.CutIn(beat, attacker, 0.01f);
        }
    }

    /// <summary>임팩트 직후 박자를 잠깐 멈춘다(실시간 초). 지연 호출은 시간 배율을 무시한다.</summary>
    private static void AddHitStop(Sequence beat, float seconds)
    {
        if (seconds <= 0f)
        {
            return;
        }
        float scale = beat.timeScale;
        beat.InsertCallback(0.04f, () =>
        {
            beat.timeScale = 0f;
            DOVirtual.DelayedCall(seconds, () =>
            {
                if (beat.IsActive())
                {
                    beat.timeScale = scale;
                }
            });
        });
    }
}
