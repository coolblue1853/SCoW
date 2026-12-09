using System;
using System.Collections.Generic;
using DG.Tweening;
using SCoW.Core.Rules;
using SCoW.Core.Ui;
using UnityEngine;

/// <summary>
/// 파티 전투 무대(DX-S1~S3, View). 원래 전투 월드 무대(BattleCameraMove 카메라·배경)에 6칸을 BattleStageLayout 대로 세운다.
/// 옛 솔로 오브젝트(player·적 슬롯)는 건드리지 않고(PartyBattleOldUi 가 렌더러만 가림) 인물마다 StageActor 를 새로 만든다.
/// 카메라는 옛 BattleCameraMove(battleState 로 자동 줌)를 끄고 이 무대가 직접 쥔다. 끝나면 카메라를 원래 값으로 되돌린다.
/// </summary>
public sealed class BattleStage
{
    private const float FrameSeconds = 0.3f;
    private const float ClashSeconds = 0.25f;
    private const string TiltId = "StageTilt";

    private readonly GameObject _root;
    private readonly Dictionary<string, StageActor> _actors = new Dictionary<string, StageActor>();
    private readonly Camera _cam;
    private readonly BattleCameraMove _mover;
    private readonly Vector3 _camPos;
    private readonly float _camSize;
    private readonly Quaternion _camRot;
    private readonly float _frameSize;
    private readonly BattleStageBackdrop _backdrop;
    private bool _ended;

    public Vector2 Center { get; private set; }

    public Transform Root
    {
        get { return _root.transform; }
    }

    public Camera Cam
    {
        get { return _cam; }
    }

    public float FrameSize
    {
        get { return _frameSize; }
    }

    /// <summary>무대 중심 월드 좌표. 옛 전투 카메라 원점(길: -774.6,120.1 · 하수도: 실측 -776.8,119.8)을 따른다.</summary>
    public static Vector2 CenterFor(string place)
    {
        return place == "InSewer" ? new Vector2(-776.8f, 119.8f) : new Vector2(-774.6f, 120.1f);
    }

    /// <summary>무대를 연다. 전투 카메라를 찾지 못하면 null(호출 쪽은 패널형으로 간다).</summary>
    public static BattleStage Begin(BattleField field, Func<IBattleUnit, ActorLook> lookOf)
    {
        BattleCameraMove mover = BattleCameraMove.Instance;
        Camera cam = mover != null ? mover.GetComponent<Camera>() : null;
        if (cam == null)
        {
            return null;
        }
        return new BattleStage(field, lookOf, cam, mover);
    }

    private BattleStage(BattleField field, Func<IBattleUnit, ActorLook> lookOf, Camera cam, BattleCameraMove mover)
    {
        _cam = cam;
        _mover = mover;
        _camPos = cam.transform.position;
        _camSize = cam.orthographicSize;
        _camRot = cam.transform.rotation;
        Center = CenterFor(DataBaseManager.nowPlace);
        _root = new GameObject("BattleStage");
        int ranks = 1;
        for (int side = 0; side < 2; side++)
        {
            BattleSlot[] slots = side == 0 ? field.Allies : field.Enemies;
            for (int i = 0; i < BattleField.Ranks; i++)
            {
                IBattleUnit u = slots[i].Unit;
                if (u == null)
                {
                    continue;
                }
                ranks = Mathf.Max(ranks, i + 1);
                _actors[u.Id] = new StageActor(_root.transform, u, lookOf(u), Center);
            }
        }
        _frameSize = BattleStageLayout.CameraSize(ranks, cam.aspect);
        _mover.enabled = false; // 옛 BattleCameraMove.Update 가 battleState 로 줌·리셋을 부르지 않게
        DOTween.Kill(_cam);
        DOTween.Kill(_cam.transform);
        _cam.orthographicSize = _frameSize;
        _cam.transform.rotation = Quaternion.identity;
        _cam.transform.position = new Vector3(Center.x, Center.y, _camPos.z);
        _backdrop = BattleStageBackdrop.Begin(Center, _frameSize, _cam);
    }

    public StageActor ActorOf(string id)
    {
        StageActor a;
        return id != null && _actors.TryGetValue(id, out a) ? a : null;
    }

    public IEnumerable<StageActor> Actors
    {
        get { return _actors.Values; }
    }

    /// <summary>대결 클로즈업 중이면 true(유닛 이름표·막대를 숨겨 전투 로그와 겹치지 않게 한다).</summary>
    public bool Zoomed { get; private set; }

    /// <summary>대결 클로즈업: 두 인물의 중점으로 팬하고 조인다.</summary>
    public void FocusClash(StageActor a, StageActor b, float seconds = ClashSeconds)
    {
        if (a == null || b == null || _ended)
        {
            return;
        }
        Zoomed = true;
        float x;
        float y;
        BattleStageLayout.ClashFocus(a.Place, b.Place, _backdrop.Bottom, out x, out y);
        MoveCamera(new Vector3(Center.x + x, Center.y + y, _camPos.z), BattleStageLayout.ClashCameraSize, seconds);
    }

    /// <summary>6칸이 다 보이는 기본 틀로 복귀. 카메라 기울기·인물 기울기도 푼다.</summary>
    public void ResetFrame(float seconds = FrameSeconds)
    {
        if (_ended)
        {
            return;
        }
        Zoomed = false;
        MoveCamera(new Vector3(Center.x, Center.y, _camPos.z), _frameSize, seconds);
        foreach (KeyValuePair<string, StageActor> kv in _actors)
        {
            kv.Value.ClearTilt();
        }
    }

    /// <summary>대결 카메라 기울기(도, z). 줌·팬 트윈은 건드리지 않는다. ResetFrame 이 풀어 준다.</summary>
    public void Tilt(float degrees, float seconds)
    {
        if (_ended || Mathf.Approximately(degrees, 0f))
        {
            return;
        }
        _cam.transform.DORotate(new Vector3(0f, 0f, degrees), seconds).SetEase(Ease.OutQuad).SetId(TiltId);
    }

    private void MoveCamera(Vector3 pos, float size, float seconds)
    {
        DOTween.Kill(_cam);
        DOTween.Kill(_cam.transform);
        _cam.transform.DOMove(pos, seconds).SetEase(Ease.OutQuad).SetTarget(_cam.transform);
        _cam.DOOrthoSize(size, seconds).SetEase(Ease.OutQuad).SetTarget(_cam);
        _cam.transform.DORotate(Vector3.zero, seconds).SetEase(Ease.OutQuad).SetTarget(_cam.transform); // 대결 기울기는 다음 이동에서 풀린다
    }

    /// <summary>무대를 닫고 카메라와 옛 이동 스크립트를 원래대로.</summary>
    public void End()
    {
        if (_ended)
        {
            return;
        }
        _ended = true;
        DOTween.Kill(_cam);
        DOTween.Kill(_cam.transform);
        foreach (KeyValuePair<string, StageActor> kv in _actors)
        {
            if (kv.Value.Root != null)
            {
                kv.Value.Root.DOKill();
            }
        }
        _backdrop.Restore();
        _cam.orthographicSize = _camSize;
        _cam.transform.position = _camPos;
        _cam.transform.rotation = _camRot;
        if (_mover != null)
        {
            _mover.enabled = true;
        }
        if (_root != null)
        {
            UnityEngine.Object.Destroy(_root);
        }
        _actors.Clear();
    }
}
