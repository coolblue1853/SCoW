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
    }
}
