using System;
using SCoW.Core.State;

namespace SCoW.Core.Rules
{
    /// <summary>전투 중 쓰는 소모품(GP-6b). 효과·소모는 옛 인벤토리 사용(UseItemBox/Rollet "Item")과 같다.</summary>
    public enum BattleItemKind { FirstAidKit = 0, Bandages = 1, Painkillers = 2 }

    /// <summary>
    /// 전투 아이템 규칙(순수). 응급처치 키트 = 의술+20 판정, 성공 시 HP 1d6x5. 붕대 = 의술+20 판정, 성공 시 HP 1d3x5.
    /// 진통제 = 판정 없이 SAN 1d3x5. 쓰면 판정 결과와 상관없이 1개 소모. 키트·붕대 성공은 출혈(신체 손상 Lost 직후)도 멈춘다.
    /// </summary>
    public static class BattleItems
    {
        public const int RollBonus = 20;

        public static readonly BattleItemKind[] All = { BattleItemKind.FirstAidKit, BattleItemKind.Bandages, BattleItemKind.Painkillers };

        /// <summary>이름 문자열 -> 종류. 숫자 문자열("7")이나 없는 이름은 거부한다.</summary>
        public static bool TryParse(string id, out BattleItemKind kind)
        {
            return Enum.TryParse(id, out kind) && Enum.IsDefined(typeof(BattleItemKind), kind);
        }

        public static string CounterKey(BattleItemKind kind)
        {
            switch (kind)
            {
                case BattleItemKind.FirstAidKit: return CounterKeys.firstaidkit;
                case BattleItemKind.Bandages: return CounterKeys.bandages;
                default: return CounterKeys.painkillers;
            }
        }

        public static string Label(BattleItemKind kind)
        {
            switch (kind)
            {
                case BattleItemKind.FirstAidKit: return "Kit";
                case BattleItemKind.Bandages: return "Bandages";
                default: return "Pills";
            }
        }

        public static string Tip(BattleItemKind kind)
        {
            switch (kind)
            {
                case BattleItemKind.FirstAidKit: return "Medicine+20 check. Heals 5-30 HP, stops bleeding, or stabilizes.";
                case BattleItemKind.Bandages: return "Medicine+20 check. Heals 5-15 HP, stops bleeding, or stabilizes.";
                default: return "No roll. Recovers 5-15 SAN.";
            }
        }

        public static bool NeedsRoll(BattleItemKind kind)
        {
            return kind != BattleItemKind.Painkillers;
        }

        public static bool HealsSan(BattleItemKind kind)
        {
            return kind == BattleItemKind.Painkillers;
        }

        /// <summary>회복량 굴림(난수 1회). 키트 1d6x5, 붕대·진통제 1d3x5.</summary>
        public static int RollAmount(BattleItemKind kind, IRng rng)
        {
            return (kind == BattleItemKind.FirstAidKit ? rng.Next(1, 7) : rng.Next(1, 4)) * 5;
        }
    }

    /// <summary>전투 시작 때 인벤토리에서 옮겨 온 소모품 개수. 쓸 때마다 줄고, 호출 쪽이 WriteBack 으로 원본(GameState 카운터)에 되돌린다.</summary>
    public sealed class BattleItemStock
    {
        private readonly int[] _counts = new int[3];

        public static BattleItemStock FromState(GameState s)
        {
            BattleItemStock stock = new BattleItemStock();
            for (int i = 0; i < BattleItems.All.Length; i++)
            {
                stock.Set(BattleItems.All[i], s.GetCounter(BattleItems.CounterKey(BattleItems.All[i])));
            }
            return stock;
        }

        public int Get(BattleItemKind kind)
        {
            return _counts[(int)kind];
        }

        public void Set(BattleItemKind kind, int count)
        {
            _counts[(int)kind] = Math.Max(0, count);
        }

        public bool Take(BattleItemKind kind)
        {
            if (_counts[(int)kind] <= 0)
            {
                return false;
            }
            _counts[(int)kind]--;
            return true;
        }

        public bool Any()
        {
            return _counts[0] > 0 || _counts[1] > 0 || _counts[2] > 0;
        }

        public void WriteBack(GameState s)
        {
            for (int i = 0; i < BattleItems.All.Length; i++)
            {
                s.SetCounter(BattleItems.CounterKey(BattleItems.All[i]), Get(BattleItems.All[i]));
            }
        }
    }
}
