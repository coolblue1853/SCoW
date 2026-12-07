using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>스프라이트 세트 한 벌 안의 자세 칸(LimbLoss.md 5-2 열). Still = 정지(대화·조작 불가), Idle = 대기, Walk = 걷기, Fast = 빠른 걷기, Run = 달리기.</summary>
public enum LimbPose
{
    Still,
    Idle,
    Walk,
    Fast,
    Run,
}

/// <summary>
/// 결손 상태별 통짜 스프라이트 세트의 그림 칸(LIMB-1 L6 데이터). 칸 하나 = (세트 키, 자세) -> 프레임 배열 + 프레임 간격(ms).
/// 그림이 비어 있는(frames 가 비었거나 null 이 섞인) 칸은 LimbSpriteView 가 기존 정상 스프라이트로 대신한다.
/// 세트 키는 LimbSpriteTable(5-2 표)의 SetKey, 근/원(near/far)은 키 이름의 N/F 이며 스프라이트는 오른쪽을 본 그림 기준이다.
/// 사용자가 합격 그림(Docs/ArtCandidates/Fabian/limb/ 아래, 칸의 note 가 원본 이름)을 손본 뒤 이 에셋의 frames 에 넣고 frameMs 를 맞춘다.
/// 에셋 위치: Assets/Resources/Limb/LimbSpriteSets.asset (Resources.Load("Limb/LimbSpriteSets")).
/// </summary>
public sealed class LimbSpriteSets : ScriptableObject
{
    public const string ResourcePath = "Limb/LimbSpriteSets";

    [Serializable]
    public sealed class Slot
    {
        /// <summary>LimbSpriteTable 의 SetKey (ArmsOut, ArmN, LegB_N, LegB_F, LegA_N, LegA_F, LegC, LegW, ArmLeg_B, HandLeg_B, HandN, HandF, ArmF, ArmLeg_A_F).</summary>
        public string setKey;
        public LimbPose pose;
        /// <summary>비워 둔다(그림 칸). 한 장이면 정지 그림으로 쓴다.</summary>
        public Sprite[] frames;
        /// <summary>프레임 간격(밀리초). 0 이하면 View 가 150 으로 본다.</summary>
        public int frameMs;
        /// <summary>원본 합격 그림 이름과 RECIPE 기준 ms (Docs/ArtCandidates/Fabian/limb/). 참고용.</summary>
        public string note;
    }

    [SerializeField] private Slot[] _slots = new Slot[0];

    public int SlotCount
    {
        get { return _slots != null ? _slots.Length : 0; }
    }

    public Slot SlotAt(int index)
    {
        return _slots[index];
    }

    public Slot Find(string setKey, LimbPose pose)
    {
        if (_slots == null)
        {
            return null;
        }
        for (int i = 0; i < _slots.Length; i++)
        {
            Slot s = _slots[i];
            if (s != null && s.pose == pose && s.setKey == setKey)
            {
                return s;
            }
        }
        return null;
    }

    /// <summary>그림이 실제로 들어 있는가(1장 이상, null 없음).</summary>
    public static bool HasArt(Slot slot)
    {
        if (slot == null || slot.frames == null || slot.frames.Length == 0)
        {
            return false;
        }
        for (int i = 0; i < slot.frames.Length; i++)
        {
            if (slot.frames[i] == null)
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>기본 칸을 채운다(5-2 합격 세트 목록의 자세별 칸). 이미 있는 칸의 그림·ms 는 보존한다.</summary>
    [ContextMenu("기본 칸 채우기")]
    public void FillDefaults()
    {
        List<Slot> list = new List<Slot>();
        if (_slots != null)
        {
            list.AddRange(_slots);
        }
        string[] d = DefaultRows;
        for (int i = 0; i + 3 < d.Length; i += 4)
        {
            LimbPose pose = (LimbPose)Enum.Parse(typeof(LimbPose), d[i + 1]);
            if (Find(d[i], pose) != null)
            {
                continue;
            }
            Slot s = new Slot();
            s.setKey = d[i];
            s.pose = pose;
            s.frames = new Sprite[0];
            s.frameMs = int.Parse(d[i + 2]);
            s.note = d[i + 3];
            list.Add(s);
            _slots = list.ToArray();
        }
        _slots = list.ToArray();
    }

    // 4개씩: 세트 키, 자세, 프레임 간격(ms, 0 = 정지 그림), 원본 이름(Docs/ArtCandidates/Fabian/limb/, LimbLoss.md 5-2). "추정" = RECIPE 에 ms 가 없어 임시값.
    private static readonly string[] DefaultRows =
    {
        "ArmsOut", "Still", "0", "arm2_still",
        "ArmsOut", "Idle", "170", "a2idle_1",
        "ArmsOut", "Walk", "120", "a2walk_1",
        "ArmsOut", "Run", "90", "a2run_2 (달리기 데이터만, 월드 달리기 입력 없음 Q-LIMB-19)",
        "ArmN", "Still", "0", "limb/grab_1/f4",
        "ArmN", "Idle", "150", "limb/idle_1 (ms 추정)",
        "ArmN", "Walk", "150", "limb/walk_1 8프레임 (ms 추정)",
        "ArmN", "Run", "90", "run_2 f1-8",
        "LegB_N", "Still", "0", "legB_still",
        "LegB_N", "Idle", "170", "lidle_7 6프레임",
        "LegB_N", "Walk", "120", "lwalk_2 8프레임",
        "LegB_F", "Still", "0", "legF_still",
        "LegB_F", "Idle", "170", "fidle_1 7프레임",
        "LegB_F", "Walk", "120", "fwalk_1 8프레임",
        "LegA_N", "Still", "0", "legA_still",
        "LegA_N", "Idle", "150", "aidle_3 8프레임",
        "LegA_N", "Walk", "130", "awalk_5c 7프레임",
        "LegA_N", "Fast", "100", "afast_2c 8프레임 (월드 빠른 걷기 입력 없음, 데이터만)",
        "LegA_F", "Still", "0", "legFA_still2",
        "LegA_F", "Idle", "150", "faidle_2",
        "LegA_F", "Walk", "150", "fawalk_5c",
        "LegA_F", "Fast", "100", "fawalk_3c (월드 빠른 걷기 입력 없음, 데이터만)",
        "LegC", "Still", "0", "leg2_still",
        "LegC", "Idle", "150", "l2idle_4 (ms 추정)",
        "LegC", "Walk", "140", "l2crawl_1c 기기",
        "LegW", "Still", "0", "wheel_still",
        "LegW", "Idle", "170", "widle_6",
        "LegW", "Walk", "130", "wroll_5 굴리기(제자리)",
        "ArmLeg_B", "Still", "0", "armleg_still",
        "ArmLeg_B", "Idle", "170", "alidle_1",
        "ArmLeg_B", "Walk", "120", "alwalk_1 깡충",
        "HandLeg_B", "Still", "0", "handleg_still2",
        "HandLeg_B", "Idle", "170", "hlidle_2",
        "HandLeg_B", "Walk", "120", "hlwalk_2 깡충",
        "HandN", "Still", "0", "hgrab_1/f4",
        "HandN", "Idle", "170", "hidle_1 (ms 추정)",
        "HandN", "Walk", "120", "hwalk_1 (ms 추정)",
        "HandN", "Run", "90", "hrun_2 (ms 추정)",
        "HandF", "Still", "0", "handL_still",
        "HandF", "Idle", "170", "lhidle_1 f2-8",
        "HandF", "Walk", "120", "lhwalk_1",
        "HandF", "Run", "90", "lhrun_2",
        "ArmF", "Still", "0", "armL_still",
        "ArmF", "Idle", "170", "lidleA_1",
        "ArmF", "Walk", "120", "lwalkA_1",
        "ArmF", "Run", "90", "lrunA_2",
        "ArmLeg_A_F", "Still", "0", "alc_still",
        "ArmLeg_A_F", "Idle", "170", "acidle_1",
        "ArmLeg_A_F", "Walk", "150", "acwalk_1",
    };
}
