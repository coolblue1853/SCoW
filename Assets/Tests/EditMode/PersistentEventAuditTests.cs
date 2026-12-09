using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace SCoW.Tests
{
    /// <summary>
    /// 씬·프리팹 persistent 이벤트 감사. 빌드 씬을 열어야 하므로 Explicit(수동 실행).
    /// 에디터 도구 PersistentEventAudit(Assembly-CSharp-Editor)을 리플렉션으로 부른다.
    /// 허용 목록: 의도적으로 죽은 것(Architecture.md "persistent 이벤트 감사")은 허용 개수로 센다.
    /// </summary>
    public sealed class PersistentEventAuditTests
    {
        // 의도적 잔존: RightSide.prefab 107(미사용 구 프리팹) + 사운드 슬라이더 8(Update 폴링). 늘어나면 새 깨짐이다.
        private const int AllowedMissingMethod = 107 + 8;

        [Test, Explicit("빌드 씬 3개를 additive 로 열었다 닫는다(저장 안 함). 에디터 비플레이에서만.")]
        public void 메서드_없는_persistent_호출은_허용_개수_이하다()
        {
            Type t = Type.GetType("PersistentEventAudit, Assembly-CSharp-Editor");
            Assert.IsNotNull(t, "PersistentEventAudit 타입을 못 찾음");
            string text = (string)t.GetMethod("Run", BindingFlags.Public | BindingFlags.Static).Invoke(null, null);
            int missing = 0;
            foreach (string line in text.Split('\n'))
            {
                if (line.StartsWith("메서드 없음", StringComparison.Ordinal) || line.StartsWith("인자 불일치", StringComparison.Ordinal) || line.StartsWith("대상", StringComparison.Ordinal))
                {
                    missing++;
                }
            }
            Assert.LessOrEqual(missing, AllowedMissingMethod, text);
        }
    }
}
