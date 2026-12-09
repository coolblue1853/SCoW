using SCoW.Core.Rules;
using UnityEngine;

/// <summary>
/// 파티 전투 무대 파비안의 결손 상태별 대기 그림 고르기(LimbLoss.md 5절, 월드 LimbSpriteView 와 같은 LimbSpriteTable·LimbSpriteSets 재사용).
/// 정상(Sound)이거나 그림 칸이 비면 false 를 돌려 호출자가 기존 스프라이트를 그대로 쓴다. 무대 인물은 오른쪽을 본다(좌우 반전 없음).
/// </summary>
public static class LimbStageLook
{
    public static bool PickIdle(LimbSet set, LimbSpriteSets sets, out Sprite[] frames, out int frameMs, out string setKey)
    {
        frames = null;
        frameMs = 0;
        setKey = "Sound";
        if (set == null || sets == null)
        {
            return false;
        }
        LimbVisual v = LimbSpriteTable.ResolveVisual(set, Gait.Idle, false);
        setKey = v.SetKey;
        if (v.SetKey == "Sound")
        {
            return false;
        }
        LimbSpriteSets.Slot slot = sets.Find(v.SetKey, LimbPose.Idle);
        if (!LimbSpriteSets.HasArt(slot))
        {
            return false;
        }
        frames = slot.frames;
        frameMs = slot.frameMs;
        return true;
    }
}
