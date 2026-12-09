using System.IO;

/// <summary>
/// 세이브 파일 위치 격리(플레이테스트용). 켜면 슬롯·settings·endings·readlog 파일을 지정한 절대 폴더에 쓴다.
/// 기본은 꺼짐(접두 비어 있음 = persistentDataPath 그대로). 에디터 드라이버(PlaytestSaveSandbox)만 켠다.
/// ES3 는 절대 경로를 그대로 받는다(ES3Settings.IsAbsolute). 켜기·끄기는 캐시가 비어 있는 플레이 진입 전에 한다.
/// </summary>
public static class SaveSandbox
{
    private static string _directory;

    /// <summary>현재 격리 폴더(꺼져 있으면 null).</summary>
    public static string Directory
    {
        get { return _directory; }
    }

    public static bool IsActive
    {
        get { return _directory != null; }
    }

    /// <summary>directory 가 null 이면 끈다. 켜면 폴더를 만들고 네 저장 서비스의 파일명 접두를 바꾼다.</summary>
    public static void Apply(string directory)
    {
        string prefix = string.Empty;
        if (string.IsNullOrEmpty(directory))
        {
            _directory = null;
        }
        else
        {
            _directory = directory.Replace((char)92, '/').TrimEnd('/');
            System.IO.Directory.CreateDirectory(_directory);
            prefix = _directory + "/";
        }
        SaveService.FilePrefix = prefix;
        SettingsService.FilePrefix = prefix;
        EndingService.FilePrefix = prefix;
        ReadLogService.FilePrefix = prefix;
    }
}
