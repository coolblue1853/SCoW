using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 격리 세이브 모드(에디터 전용). 켜면 플레이 중 모든 세이브 쓰기가 Temp/PlaytestSaves/ 로 간다(사용자 슬롯 불변).
/// 상태는 SessionState(에디터 세션 동안 유지, 재시작하면 꺼짐). 플레이 진입 직전과 도메인 리로드 뒤에 다시 적용한다.
/// execute_code: PlaytestSaveSandbox.Enable(true)(true = 폴더 비우기) / Disable() / Status().
/// </summary>
[InitializeOnLoad]
public static class PlaytestSaveSandbox
{
    private const string StateKey = "SCoW.PlaytestSaveSandbox";

    static PlaytestSaveSandbox()
    {
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
        EditorApplication.delayCall += ApplyFromState;
    }

    public static string Directory
    {
        get { return Path.GetFullPath(Path.Combine(Application.dataPath, "../Temp/PlaytestSaves")).Replace((char)92, '/'); }
    }

    public static string Enable(bool clean)
    {
        if (EditorApplication.isPlaying)
        {
            return "플레이 중에는 켜지 않는다(캐시가 이미 실제 파일에서 읽혔을 수 있음).";
        }
        if (clean && System.IO.Directory.Exists(Directory))
        {
            try
            {
                System.IO.Directory.Delete(Directory, true);
            }
            catch (System.IO.IOException e)
            {
                return "폴더 비우기 실패: " + e.Message;
            }
        }
        SessionState.SetBool(StateKey, true);
        SaveSandbox.Apply(Directory);
        return Status();
    }

    public static string Disable()
    {
        SessionState.SetBool(StateKey, false);
        SaveSandbox.Apply(null);
        return Status();
    }

    public static string Status()
    {
        string files = string.Empty;
        if (SaveSandbox.IsActive && System.IO.Directory.Exists(Directory))
        {
            foreach (string f in System.IO.Directory.GetFiles(Directory))
            {
                files += Path.GetFileName(f) + ";";
            }
        }
        return "sandbox=" + SaveSandbox.IsActive + " dir=" + (SaveSandbox.Directory ?? "-") + " files=" + files;
    }

    private static void ApplyFromState()
    {
        SaveSandbox.Apply(SessionState.GetBool(StateKey, false) ? Directory : null);
    }

    private static void OnPlayModeChanged(PlayModeStateChange change)
    {
        if (change == PlayModeStateChange.ExitingEditMode)
        {
            ApplyFromState();
            if (SaveSandbox.IsActive)
            {
                Debug.Log("[PlaytestSaveSandbox] 격리 세이브 모드 ON: " + SaveSandbox.Directory);
            }
        }
    }
}
