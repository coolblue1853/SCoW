using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

/// <summary>
/// persistent 이벤트 감사(에디터 전용, 읽기만). 빌드 씬 전부와 프리팹의 모든 UnityEvent 영속 호출을 돌며
/// 대상 null·대상 유실·메서드 없음·인자 타입 불일치를 모은다. 씬·프리팹은 저장하지 않는다.
/// 열린 씬은 그대로 읽고, 안 열린 빌드 씬은 additive 로 열었다가 저장 없이 닫는다.
/// 메뉴 SCoW/Audit/Persistent Events, 결과 Logs/audit_persistent_events.txt.
/// </summary>
public static class PersistentEventAudit
{
    public sealed class Row
    {
        public string Asset;
        public string Path;
        public string Component;
        public string Kind;
        public string Target;
        public string Method;
        public string Detail;

        public override string ToString()
        {
            return Kind + " | " + Asset + " | " + Path + " | " + Component + " | " + Target + "." + Method + " | " + Detail;
        }
    }

    private const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    [MenuItem("SCoW/Audit/Persistent Events")]
    public static void RunMenu()
    {
        Debug.Log(Run());
    }

    /// <summary>전수 감사. 반환: 요약 + 깨진 행 목록(전체는 Logs 파일).</summary>
    public static string Run()
    {
        List<Row> rows;
        int calls;
        int assets;
        Scan(out rows, out calls, out assets);
        var sb = new StringBuilder();
        sb.AppendLine("persistent 이벤트 감사: 자산 " + assets + "개, 호출 " + calls + "개, 문제 " + rows.Count + "건");
        foreach (var r in rows)
        {
            sb.AppendLine(r.ToString());
        }
        string text = sb.ToString();
        string file = Path.GetFullPath(Path.Combine(Application.dataPath, "../Logs/audit_persistent_events.txt"));
        Directory.CreateDirectory(Path.GetDirectoryName(file));
        File.WriteAllText(file, text);
        return text;
    }

    public static int CountBroken()
    {
        List<Row> rows;
        int calls;
        int assets;
        Scan(out rows, out calls, out assets);
        return rows.Count;
    }

    private static void Scan(out List<Row> rows, out int calls, out int assets)
    {
        rows = new List<Row>();
        calls = 0;
        assets = 0;
        // 씬
        foreach (var s in EditorBuildSettings.scenes)
        {
            if (!s.enabled)
            {
                continue;
            }
            Scene scene = SceneManager.GetSceneByPath(s.path);
            bool opened = false;
            if (!scene.isLoaded)
            {
                scene = EditorSceneManager.OpenScene(s.path, OpenSceneMode.Additive);
                opened = true;
            }
            assets++;
            try
            {
                foreach (var root in scene.GetRootGameObjects())
                {
                    ScanObject(root, s.path, rows, ref calls);
                }
            }
            finally
            {
                if (opened)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }
        // 프리팹(서드파티 Plugins 제외)
        foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (path.StartsWith("Assets/Plugins/", StringComparison.Ordinal))
            {
                continue;
            }
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (go == null)
            {
                continue;
            }
            assets++;
            ScanObject(go, path, rows, ref calls);
        }
    }

    private static void ScanObject(GameObject root, string asset, List<Row> rows, ref int calls)
    {
        foreach (var comp in root.GetComponentsInChildren<Component>(true))
        {
            if (comp == null)
            {
                continue;
            }
            ScanComponent(comp, asset, rows, ref calls);
        }
    }

    private static void ScanComponent(Component comp, string asset, List<Row> rows, ref int calls)
    {
        var so = new SerializedObject(comp);
        var it = so.GetIterator();
        bool enter = true;
        while (it.Next(enter))
        {
            enter = true;
            if (!it.isArray || !it.propertyPath.EndsWith(".m_PersistentCalls.m_Calls", StringComparison.Ordinal))
            {
                continue;
            }
            enter = false;
            string evPath = it.propertyPath.Substring(0, it.propertyPath.Length - ".m_PersistentCalls.m_Calls".Length);
            Type[] eventArgs = EventArgTypes(so, evPath);
            for (int i = 0; i < it.arraySize; i++)
            {
                calls++;
                var call = it.GetArrayElementAtIndex(i);
                Check(comp, asset, evPath, call, eventArgs, rows);
            }
        }
    }

    private static Type[] EventArgTypes(SerializedObject so, string evPath)
    {
        try
        {
            object ev = so.FindProperty(evPath).boxedValue;
            Type t = ev == null ? null : ev.GetType();
            while (t != null && t != typeof(UnityEventBase))
            {
                if (t.IsGenericType)
                {
                    return t.GetGenericArguments();
                }
                t = t.BaseType;
            }
        }
        catch (Exception)
        {
            return null;
        }
        return Type.EmptyTypes;
    }

    private static void Check(Component comp, string asset, string evPath, SerializedProperty call, Type[] eventArgs, List<Row> rows)
    {
        var targetProp = call.FindPropertyRelative("m_Target");
        string method = call.FindPropertyRelative("m_MethodName").stringValue;
        int mode = call.FindPropertyRelative("m_Mode").enumValueIndex;
        UnityEngine.Object target = targetProp.objectReferenceValue;
        string hp = HierarchyPath(comp.transform);
        string ctype = comp.GetType().Name + "." + evPath;

        if (string.IsNullOrEmpty(method))
        {
            // 호출 안 함(Unity 가 무시) — 대상만 있으면 미지정 슬롯
            if (target != null || targetProp.objectReferenceInstanceIDValue != 0)
            {
                rows.Add(new Row { Asset = asset, Path = hp, Component = ctype, Kind = "빈 메서드", Target = Name(target), Method = "", Detail = "대상은 있고 메서드 미지정" });
            }
            return;
        }
        if (target == null)
        {
            bool missing = targetProp.objectReferenceInstanceIDValue != 0;
            rows.Add(new Row { Asset = asset, Path = hp, Component = ctype, Kind = missing ? "대상 유실" : "대상 null", Target = "(null)", Method = method, Detail = "삭제된 컴포넌트/에셋 참조" });
            return;
        }

        Type tt = target.GetType();
        Type[] args;
        string argDesc;
        switch (mode)
        {
            case 1: args = Type.EmptyTypes; argDesc = "void"; break;
            case 2:
                string tn = call.FindPropertyRelative("m_Arguments.m_ObjectArgumentAssemblyTypeName").stringValue;
                Type ot = string.IsNullOrEmpty(tn) ? null : Type.GetType(tn, false);
                args = new[] { ot ?? typeof(UnityEngine.Object) };
                argDesc = "Object(" + args[0].Name + ")";
                break;
            case 3: args = new[] { typeof(int) }; argDesc = "int"; break;
            case 4: args = new[] { typeof(float) }; argDesc = "float"; break;
            case 5: args = new[] { typeof(string) }; argDesc = "string"; break;
            case 6: args = new[] { typeof(bool) }; argDesc = "bool"; break;
            default:
                if (eventArgs == null)
                {
                    return; // 이벤트 시그니처를 못 구함 — 판정 보류
                }
                args = eventArgs;
                argDesc = "이벤트정의(" + args.Length + ")";
                break;
        }
        if (FindMethod(tt, method, args, mode == 0 || mode == 2))
        {
            return;
        }
        // 이름만은 있는지로 원인 구분
        string kind = HasName(tt, method) ? "인자 불일치" : "메서드 없음";
        rows.Add(new Row { Asset = asset, Path = hp, Component = ctype, Kind = kind, Target = tt.Name, Method = method, Detail = "기대 인자 " + argDesc });
    }

    // UnityEventBase.GetValidMethodInfo 와 같은 규칙: 상속 사슬을 따라 이름·인자로 찾는다(비공개 포함).
    private static bool FindMethod(Type type, string name, Type[] args, bool assignable)
    {
        for (Type t = type; t != null && t != typeof(object); t = t.BaseType)
        {
            foreach (var m in t.GetMethods(Flags))
            {
                if (m.Name != name)
                {
                    continue;
                }
                var ps = m.GetParameters();
                if (ps.Length != args.Length)
                {
                    continue;
                }
                bool ok = true;
                for (int i = 0; i < ps.Length && ok; i++)
                {
                    ok = assignable ? ps[i].ParameterType.IsAssignableFrom(args[i]) : ps[i].ParameterType == args[i];
                }
                if (ok)
                {
                    return true;
                }
            }
        }
        return false;
    }

    private static bool HasName(Type type, string name)
    {
        for (Type t = type; t != null && t != typeof(object); t = t.BaseType)
        {
            foreach (var m in t.GetMethods(Flags))
            {
                if (m.Name == name)
                {
                    return true;
                }
            }
        }
        return false;
    }

    private static string Name(UnityEngine.Object o)
    {
        return o == null ? "(null)" : o.GetType().Name;
    }

    private static string HierarchyPath(Transform t)
    {
        var sb = new StringBuilder(t.name);
        for (var p = t.parent; p != null; p = p.parent)
        {
            sb.Insert(0, p.name + "/");
        }
        return sb.ToString();
    }
}
