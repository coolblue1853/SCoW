using System.Collections.Generic;

namespace SCoW.Core.State
{
    /// <summary>
    /// 핵심 단서 지점 표지 규칙(GP-4, Docs/Playtest/CoreClues.md 의 핵심 4곳). 월드 오브젝트 이름 -> 그 오브젝트의 핵심 판정 이름들.
    /// 핵심 판정은 실패해도 단서가 전진하므로, 기록(ActionLog)에 그 판정이 한 번이라도 있으면 "조사 끝"으로 본다. 순수 C#.
    /// </summary>
    public static class ClueMarkers
    {
        private static readonly Dictionary<string, string[]> ByObject = new Dictionary<string, string[]>
        {
            { "Sewer", new[] { "Sewer : Picking" } },
            { "DeadBody", new[] { "DeadBody : Diagnosis", "DeadBody : Look" } },
            { "Accident Site", new[] { "Accident Site : Check" } },
        };

        /// <summary>오브젝트가 핵심 단서 지점이면 true 와 핵심 판정 이름들.</summary>
        public static bool TryGetLabels(string objectName, out string[] labels)
        {
            labels = null;
            return !string.IsNullOrEmpty(objectName) && ByObject.TryGetValue(objectName, out labels);
        }

        /// <summary>핵심 단서 지점이고 아직 안 한 핵심 판정이 하나라도 있으면 true.</summary>
        public static bool IsPending(GameState s, string objectName)
        {
            string[] labels;
            if (s == null || !TryGetLabels(objectName, out labels))
            {
                return false;
            }
            List<LogEntry> all = ActionLog.Load(s);
            for (int i = 0; i < labels.Length; i++)
            {
                if (!Done(all, labels[i]))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool Done(List<LogEntry> all, string label)
        {
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].Kind == LogKind.Check && all[i].Label == label)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
