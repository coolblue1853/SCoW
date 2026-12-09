using NUnit.Framework;
using SCoW.Core.Rules;
using SCoW.Core.Ui;

namespace SCoW.Tests
{
    /// <summary>DX-S0: 전투 무대 6칸 배치 순수 계산(좌표·단차·밝기·정렬·카메라 크기).</summary>
    public class BattleStageLayoutTests
    {
        [Test]
        public void AlliesLeftEnemiesRight_Mirrored()
        {
            for (int r = 0; r < 3; r++)
            {
                StagePlacement a = BattleStageLayout.SlotWorldPos(Side.Ally, r);
                StagePlacement e = BattleStageLayout.SlotWorldPos(Side.Enemy, r);
                Assert.Less(a.X, 0f);
                Assert.AreEqual(-a.X, e.X, 0.0001f);
                Assert.AreEqual(a.FootY, e.FootY, 0.0001f);
            }
        }

        [Test]
        public void FrontRankNearestCenter_StepsOutward()
        {
            float prev = 0f;
            for (int r = 0; r < 3; r++)
            {
                float d = -BattleStageLayout.SlotWorldPos(Side.Ally, r).X;
                Assert.Greater(d, prev);
                prev = d;
            }
        }

        [Test]
        public void FeetStaggered_AlternatingRows()
        {
            float f0 = BattleStageLayout.SlotWorldPos(Side.Ally, 0).FootY;
            float f1 = BattleStageLayout.SlotWorldPos(Side.Ally, 1).FootY;
            float f2 = BattleStageLayout.SlotWorldPos(Side.Ally, 2).FootY;
            Assert.AreNotEqual(f0, f1);
            Assert.AreEqual(f0, f2, 0.0001f);
            Assert.AreEqual(BattleStageLayout.StaggerWorld * 2f, System.Math.Abs(f1 - f0), 0.0001f);
        }

        [Test]
        public void BackRowDimmer()
        {
            StagePlacement front = BattleStageLayout.SlotWorldPos(Side.Ally, 0);
            StagePlacement back = BattleStageLayout.SlotWorldPos(Side.Ally, 1);
            Assert.Greater(back.FootY, front.FootY);
            Assert.AreEqual(1f, front.Brightness, 0.0001f);
            Assert.AreEqual(0.82f, back.Brightness, 0.0001f);
        }

        [Test]
        public void LowerFeetDrawOnTop()
        {
            StagePlacement front = BattleStageLayout.SlotWorldPos(Side.Ally, 0);
            StagePlacement back = BattleStageLayout.SlotWorldPos(Side.Ally, 1);
            Assert.Greater(front.SortOrder, back.SortOrder);
        }

        [Test]
        public void SortOrder_UniqueAcrossSlots()
        {
            System.Collections.Generic.HashSet<int> seen = new System.Collections.Generic.HashSet<int>();
            for (int s = 0; s < 2; s++)
            {
                for (int r = 0; r < 3; r++)
                {
                    Assert.IsTrue(seen.Add(BattleStageLayout.SlotWorldPos(s == 0 ? Side.Ally : Side.Enemy, r).SortOrder));
                }
            }
        }

        [Test]
        public void AllSixFit_AtDefaultCameraSize()
        {
            float half = BattleStageLayout.CameraSize(3) * BattleStageLayout.AspectRatio;
            for (int r = 0; r < 3; r++)
            {
                Assert.LessOrEqual(System.Math.Abs(BattleStageLayout.SlotWorldPos(Side.Enemy, r).X) + BattleStageLayout.ActorHalfWidth, half + 0.0001f);
            }
        }

        [Test]
        public void CameraSize_NeverBelowMin_AndGrowsWithRanks()
        {
            Assert.GreaterOrEqual(BattleStageLayout.CameraSize(1), BattleStageLayout.MinCameraSize);
            Assert.GreaterOrEqual(BattleStageLayout.CameraSize(3), BattleStageLayout.CameraSize(2));
            Assert.GreaterOrEqual(BattleStageLayout.CameraSize(2), BattleStageLayout.CameraSize(1));
        }

        [Test]
        public void RankOutOfRange_IsClamped()
        {
            Assert.AreEqual(BattleStageLayout.SlotWorldPos(Side.Ally, 2).X, BattleStageLayout.SlotWorldPos(Side.Ally, 9).X, 0.0001f);
            Assert.AreEqual(BattleStageLayout.SlotWorldPos(Side.Ally, 0).X, BattleStageLayout.SlotWorldPos(Side.Ally, -3).X, 0.0001f);
        }

        [Test]
        public void FitScale_ShrinksOnlyOversized()
        {
            Assert.AreEqual(1f, BattleStageLayout.FitScale(4.9f, 8.8f, BattleStageLayout.SlotWorldPos(Side.Ally, 1).FootY), 0.0001f);
            Assert.AreEqual(1f, BattleStageLayout.FitScale(BattleStageLayout.MaxActorWidth, BattleStageLayout.MaxActorHeight, BattleStageLayout.HeadTopLimitY - BattleStageLayout.MaxActorHeight), 0.0001f);
            float k = BattleStageLayout.FitScale(18.94f, 14.9f, BattleStageLayout.BaseFootY);
            Assert.Less(k, 1f);
            Assert.LessOrEqual(18.94f * k, BattleStageLayout.MaxActorWidth + 0.0001f);
            Assert.LessOrEqual(14.9f * k, BattleStageLayout.MaxHeightAt(BattleStageLayout.BaseFootY) + 0.0001f);
            Assert.AreEqual(BattleStageLayout.MaxHeightAt(BattleStageLayout.BaseFootY) / 20f, BattleStageLayout.FitScale(2f, 20f, BattleStageLayout.BaseFootY), 0.0001f);
        }

        [Test]
        public void BackRowHeadStaysInsideFrame_ForGiantEnemy()
        {
            for (int r = 0; r < 3; r++)
            {
                float footY = BattleStageLayout.SlotWorldPos(Side.Enemy, r).FootY;
                float k = BattleStageLayout.FitScale(9f, 14f, footY);
                Assert.LessOrEqual(footY + 14f * k, BattleStageLayout.HeadTopLimitY + 0.0001f);
                Assert.LessOrEqual(BattleStageLayout.HeadTopLimitY, BattleStageLayout.MinCameraSize * 0.8f);
            }
            Assert.Less(BattleStageLayout.MaxHeightAt(BattleStageLayout.SlotWorldPos(Side.Enemy, 1).FootY),
                BattleStageLayout.MaxHeightAt(BattleStageLayout.SlotWorldPos(Side.Enemy, 0).FootY));
        }

        [Test]
        public void ClashCamera_NeverShowsBelowBackdropFloor()
        {
            for (int ar = 0; ar < 3; ar++)
            {
                for (int er = 0; er < 3; er++)
                {
                    float x, y;
                    BattleStageLayout.ClashFocus(BattleStageLayout.SlotWorldPos(Side.Ally, ar), BattleStageLayout.SlotWorldPos(Side.Enemy, er), out x, out y);
                    Assert.GreaterOrEqual(y - BattleStageLayout.ClashCameraSize, BattleStageLayout.BackdropFloorY - 0.0001f);
                }
            }
        }

        [Test]
        public void ClashPoint_IsMidpoint_ZoomTighterThanFrame()
        {
            StagePlacement a = BattleStageLayout.SlotWorldPos(Side.Ally, 1);
            StagePlacement e = BattleStageLayout.SlotWorldPos(Side.Enemy, 2);
            float x, y;
            BattleStageLayout.ClashFocus(a, e, out x, out y);
            Assert.AreEqual((a.X + e.X) * 0.5f, x, 0.0001f);
            Assert.AreEqual(System.Math.Max((a.FootY + e.FootY) * 0.5f + BattleStageLayout.BodyCenterLift, BattleStageLayout.BackdropFloorY + BattleStageLayout.ClashCameraSize), y, 0.0001f);
            Assert.Less(BattleStageLayout.ClashCameraSize, BattleStageLayout.CameraSize(3));
        }
    

        [Test]
        public void WideFrame_CharactersSmallerThanBefore()
        {
            // 12-09 림버스 뷰: 직교 10.0125 -> 13 이상(인물 화면 비율 약 23% 감소), 솔로 원래 14.52 이하.
            float s = BattleStageLayout.CameraSize(3, BattleStageLayout.AspectRatio);
            Assert.GreaterOrEqual(s, 10.0125f * 1.2f);
            Assert.LessOrEqual(s, 14.5216f);
            Assert.AreEqual(0.75f, BattleStageLayout.ClashCameraSize / BattleStageLayout.MinCameraSize, 0.0001f);
        }

        [Test]
        public void BackdropMinScale_SewerNumbers_CoverFrame()
        {
            // 하수도 실측(무대 중심 기준): 아래 -6.35 위 15.35 왼 -26.6 오른 29.8
            float s = BattleStageLayout.CameraSize(3, 16f / 9f);
            float k = BattleStageLayout.BackdropMinScale(-6.35f, 15.35f, -26.6f, 29.8f, s, 16f / 9f);
            Assert.Greater(k, 1f);
            float bottom = BattleStageLayout.ScaledBackdropBottom(-6.35f, k);
            Assert.LessOrEqual(bottom, -s * (1f - 2f * BattleStageLayout.UiBottomFraction) + 0.0001f);
            Assert.GreaterOrEqual(BattleStageLayout.BaseFootY + (15.35f - BattleStageLayout.BaseFootY) * k, s - 0.0001f);
        }

        [Test]
        public void BackdropMinScale_AlreadyCovering_IsOne()
        {
            Assert.AreEqual(1f, BattleStageLayout.BackdropMinScale(-30f, 40f, -80f, 80f, 13f, 16f / 9f), 0.0001f);
        }

        [Test]
        public void BackdropMinScale_UltraWide_GrowsForWidth()
        {
            float k169 = BattleStageLayout.BackdropMinScale(-30f, 40f, -26f, 26f, 13f, 16f / 9f);
            float k219 = BattleStageLayout.BackdropMinScale(-30f, 40f, -26f, 26f, 13f, 64f / 27f);
            Assert.AreEqual(1f, k169, 0.0001f);
            Assert.Greater(k219, 1f);
        }

        [Test]
        public void SnapBackdropScale_RoundsUpToWholePixelsWithinTolerance()
        {
            Assert.AreEqual(3f / 1.9f, BattleStageLayout.SnapBackdropScale(1.5f, 1.9f), 0.0001f); // 2.85 -> 3
            Assert.AreEqual(1f, BattleStageLayout.SnapBackdropScale(1f, 1.35f), 0.0001f);      // 1.35 -> 2 는 너무 커서 배율 그대로(근사 유지)
            Assert.AreEqual(1f, BattleStageLayout.SnapBackdropScale(1f, 0.5f), 0.0001f);       // 1 도트 미만은 건드리지 않음
        }

        [Test]
        public void ClashFocus_UsesGivenFloor()
        {
            StagePlacement a = BattleStageLayout.SlotWorldPos(Side.Ally, 0);
            StagePlacement e = BattleStageLayout.SlotWorldPos(Side.Enemy, 0);
            float x, y;
            BattleStageLayout.ClashFocus(a, e, -3f, out x, out y);
            Assert.GreaterOrEqual(y - BattleStageLayout.ClashCameraSize, -3f - 0.0001f);
        }
    }
}
