namespace SCoW.Core.State
{
    /// <summary>
    /// 게임 시간(timeCount)이 앞으로 갈 때 신체 손상 시계를 1회만 돌린다(LIMB-1 L5, LimbLoss.md 6절 "Tick 1회").
    /// GameState 변경 통지의 키를 넘겨 주면 timeCount 가 실제로 바뀐 때만 LimbRuntime.OnTimeAdvanced 를 부른다.
    /// 새 게임·불러오기(키 null)는 기준만 다시 잡고 돌리지 않는다. 시간이 뒤로 가도(타임 되돌리기) 돌리지 않는다.
    /// </summary>
    public sealed class LimbTimeKeeper
    {
        private int _last;
        private bool _seeded;

        /// <summary>Tick 을 실제로 부른 횟수(검증용).</summary>
        public int TickCount { get; private set; }

        public void Reseed(GameState s)
        {
            _last = s != null ? s.GetCounter(CounterKeys.timeCount) : 0;
            _seeded = s != null;
        }

        /// <summary>GameRoot.StateChanged 의 키를 그대로 넘긴다.</summary>
        public void OnKey(GameState s, string key)
        {
            if (s == null)
            {
                return;
            }
            if (key == null || !_seeded)
            {
                Reseed(s);
                return;
            }
            if (key != CounterKeys.timeCount)
            {
                return;
            }
            int now = s.GetCounter(CounterKeys.timeCount);
            if (now == _last)
            {
                return;
            }
            bool forward = now > _last;
            _last = now;
            if (forward)
            {
                TickCount++;
                LimbRuntime.OnTimeAdvanced(s);
            }
        }
    }
}
