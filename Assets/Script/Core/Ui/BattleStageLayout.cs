using System;
using SCoW.Core.Rules;

namespace SCoW.Core.Ui
{
    /// <summary>무대 칸 하나의 배치(DiceUX 3A-4). 좌표는 무대 중심(카메라 중심) 기준 월드 단위.</summary>
    public readonly struct StagePlacement
    {
        public readonly float X;
        public readonly float FootY;
        public readonly float Brightness;
        public readonly int SortOrder;

        public StagePlacement(float x, float footY, float brightness, int sortOrder)
        {
            X = x;
            FootY = footY;
            Brightness = brightness;
            SortOrder = sortOrder;
        }
    }

    /// <summary>
    /// 파티 전투 무대 6칸 배치 순수 계산(DX-S0, DiceUX 3A-4). 엔진 타입을 모른다.
    /// 아군은 왼쪽·적은 오른쪽(좌우 반전), 앞 칸(Rank 0)이 중앙에 가깝다. 발 y 를 칸마다 엇갈리게 하고(단차),
    /// 위로 올라간 뒷줄은 어둡게, 발이 낮은(화면 아래 = 앞) 쪽이 위에 그려지도록 정렬 순서를 낸다.
    /// </summary>
    public static class BattleStageLayout
    {
        public const int Ranks = 3;
        /// <summary>16:9 기준 가로/세로. 무대는 이 비율로 6명이 다 들어오게 잡는다.</summary>
        public const float AspectRatio = 16f / 9f;
        /// <summary>앞 칸(Rank 0)의 중심 거리.</summary>
        public const float CenterGap = 6.5f;
        public const float RankStep = 5f;
        /// <summary>발 기준선(무대 중심 아래, 월드 단위). 아래 UI(메뉴·막대) 위에 발이 오게.</summary>
        public const float BaseFootY = -2.4f;
        /// <summary>발 y 엇갈림 한쪽 크기(320x180 기준 약 7px = 월드 0.8).</summary>
        public const float StaggerWorld = 0.8f;
        public const float BackRowBrightness = 0.82f;
        /// <summary>인물 반폭 + 여백 가늠(모든 칸이 화면에 들어오는지 계산용).</summary>
        public const float ActorHalfWidth = 2.6f;
        public const float FrameMargin = 0.8f;
        /// <summary>기본 직교 크기 하한(12-09 림버스 뷰: 10.0125 에서 1.3배 넓혀 인물이 화면에서 약 23% 작아진다. 솔로 원래 화면은 14.52).</summary>
        public const float MinCameraSize = 13f;
        /// <summary>대결 클로즈업 직교 크기(기본 틀보다 조여 든다).</summary>
        public const float ClashCameraSize = 9.75f;
        /// <summary>발 y 에서 몸통 중심까지 높이(대결 카메라 초점용).</summary>
        public const float BodyCenterLift = 3f;
        /// <summary>인물 한 명이 차지할 수 있는 최대 월드 폭·높이(거대한 적이 이웃을 가리지 않게).</summary>
        public const float MaxActorWidth = 9f;
        public const float MaxActorHeight = 10.5f;
        /// <summary>머리 꼭대기가 넘지 않을 y(무대 중심 기준 위쪽). 화면 위쪽 약 14%는 순서 바·안내 글·의도 칩 자리로 비운다.</summary>
        public const float HeadTopLimitY = 7.2f;
        /// <summary>전투 배경 바닥 y(무대 중심 기준). 카메라 아랫단이 이보다 내려가면 검은 빈칸이 보인다(하수도·길 실측 약 -6.2).</summary>
        public const float BackdropFloorY = -6.1f;
        /// <summary>화면 아래쪽 이 비율(높이 기준)은 하단 UI(안내·4칸 메뉴·검은 띠)가 덮는다. 배경은 그 위 경계까지만 채우면 된다.</summary>
        public const float UiBottomFraction = 0.19f;
        /// <summary>배경 확대 도트 배율 맞춤 허용 오차(화면 도트 수 정수로 올릴 때 이 비율 안이면 올린다).</summary>
        public const float BackdropSnapTolerance = 0.12f;
        /// <summary>정렬 순서 바닥(배경 스프라이트 순서보다 위).</summary>
        public const int SortBase = 100;

        public static StagePlacement SlotWorldPos(Side side, int rank)
        {
            int r = Math.Max(0, Math.Min(Ranks - 1, rank));
            float dist = CenterGap + r * RankStep;
            bool backRow = (r & 1) == 1;
            float footY = BaseFootY + (backRow ? StaggerWorld : -StaggerWorld);
            int row = (int)Math.Round(-footY * 10f);
            int order = SortBase + row * 10 + r * 2 + (side == Side.Enemy ? 1 : 0);
            return new StagePlacement(side == Side.Ally ? -dist : dist, footY, backRow ? BackRowBrightness : 1f, order);
        }

        /// <summary>한 편에 쓰는 칸 수(1~3)에 맞춘 기본 직교 크기. 최솟값 아래로는 내려가지 않는다(인물 크기 일정).</summary>
        public static float CameraSize(int ranksUsed)
        {
            int n = Math.Max(1, Math.Min(Ranks, ranksUsed));
            float half = CenterGap + (n - 1) * RankStep + ActorHalfWidth + FrameMargin;
            return Math.Max(MinCameraSize, half / AspectRatio);
        }

        /// <summary>
        /// 실제 화면 비율을 쓴 직교 크기(DX-9). 16:9 보다 넓은 화면(21:9)은 16:9 로 잡아 인물 크기를 일정하게 두고(좌우 여백만 늘어남),
        /// 좁은 화면(4:3)은 가로 폭에 맞춰 키워 6칸이 모두 들어오게 한다.
        /// </summary>
        public static float CameraSize(int ranksUsed, float aspect)
        {
            int n = Math.Max(1, Math.Min(Ranks, ranksUsed));
            float half = CenterGap + (n - 1) * RankStep + ActorHalfWidth + FrameMargin;
            float a = aspect > 0f ? Math.Min(aspect, AspectRatio) : AspectRatio;
            return Math.Max(MinCameraSize, half / a);
        }

        /// <summary>
        /// 전투 UI 캔버스 스케일러 matchWidthOrHeight(DX-9). 무대는 16:9 보다 넓으면 높이에, 좁으면 폭에 맞춰 잡히므로 UI 도 같은 쪽에 맞춰
        /// (넓음 = 1 높이 기준, 좁음 = 0 폭 기준) 무대와 UI 의 상대 크기·겹침이 16:9 와 같게 한다.
        /// </summary>
        public static float UiMatch(float aspect)
        {
            return aspect >= AspectRatio ? 1f : 0f;
        }

        /// <summary>발 y 에서 서 있는 키 상한. 뒷줄은 발이 높으니 더 낮다(머리가 화면 위로 잘리지 않게).</summary>
        public static float MaxHeightAt(float footY)
        {
            return Math.Min(MaxActorHeight, HeadTopLimitY - footY);
        }

        /// <summary>스프라이트의 월드 크기(폭, 높이)가 상한(발 y 별 키 포함)을 넘으면 줄일 배율(1 이하). 넘지 않으면 1.</summary>
        public static float FitScale(float width, float height, float footY)
        {
            float maxHeight = MaxHeightAt(footY);
            float k = 1f;
            if (width > MaxActorWidth && width > 0f)
            {
                k = Math.Min(k, MaxActorWidth / width);
            }
            if (height > maxHeight && height > 0f)
            {
                k = Math.Min(k, maxHeight / height);
            }
            return k;
        }

        /// <summary>대결 초점: 두 칸의 중점(x, 몸통 높이 y). 카메라 아랫단이 배경 바닥 아래로 내려가지 않게 y 를 끌어올린다.</summary>
        public static void ClashFocus(StagePlacement a, StagePlacement b, out float x, out float y)
        {
            ClashFocus(a, b, BackdropFloorY, out x, out y);
        }

        /// <summary>대결 초점(배경 바닥을 실제 값으로 줄 때). floorY = 무대 중심 기준 확대된 배경 바닥.</summary>
        public static void ClashFocus(StagePlacement a, StagePlacement b, float floorY, out float x, out float y)
        {
            x = (a.X + b.X) * 0.5f;
            y = Math.Max((a.FootY + b.FootY) * 0.5f + BodyCenterLift, floorY + ClashCameraSize);
        }

        /// <summary>
        /// 배경 확대 배율(12-09 림버스 뷰). 배경은 발 기준선(BaseFootY, x 는 중심)을 고정점으로 키운다(인물이 서 있는 바닥 위치 유지).
        /// 값은 전부 무대 중심 기준 월드 좌표. 카메라가 화면 아래(하단 UI 위 경계)·위·좌우를 배경으로 빈틈없이 덮는 최소 배율(1 이상).
        /// </summary>
        public static float BackdropMinScale(float bottom, float top, float left, float right, float frameSize, float aspect)
        {
            float k = 1f;
            float visBottom = -frameSize * (1f - 2f * UiBottomFraction);
            float below = bottom - BaseFootY;
            if (below < 0f && bottom > visBottom)
            {
                k = Math.Max(k, (visBottom - BaseFootY) / below);
            }
            float above = top - BaseFootY;
            if (above > 0f && top < frameSize)
            {
                k = Math.Max(k, (frameSize - BaseFootY) / above);
            }
            float halfW = frameSize * (aspect > 0f ? aspect : AspectRatio);
            if (left < 0f && -left < halfW)
            {
                k = Math.Max(k, halfW / -left);
            }
            if (right > 0f && right < halfW)
            {
                k = Math.Max(k, halfW / right);
            }
            return k;
        }

        /// <summary>
        /// 배경 도트 한 개가 화면에서 차지하는 픽셀 수(screenPxPerBgPx = 배율 1 일 때)를 정수로 맞춘다(최근접 도트 블러 방지).
        /// 올림으로 정수가 되는 증가가 허용 오차 안이면 그 배율, 아니면 원래 배율(근사).
        /// </summary>
        public static float SnapBackdropScale(float k, float screenPxPerBgPx)
        {
            float x = k * screenPxPerBgPx;
            if (x < 1f || screenPxPerBgPx <= 0f)
            {
                return k;
            }
            double n = Math.Ceiling(x - 0.0001f);
            return (n - x) / x <= BackdropSnapTolerance ? (float)n / screenPxPerBgPx : k;
        }

        /// <summary>확대 뒤 배경 바닥 y(무대 중심 기준).</summary>
        public static float ScaledBackdropBottom(float bottom, float k)
        {
            return BaseFootY + (bottom - BaseFootY) * k;
        }
    }
}
