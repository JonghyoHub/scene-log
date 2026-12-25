namespace SceneLog.Web.Services;

/// <summary>화면에서 고른 설정을 이 브라우저에 저장한다.</summary>
public sealed class SettingsStore(BrowserStorage storage)
{
    private const string Prefix = "scenelog.settings.";

    private readonly Dictionary<string, bool> _values = [];

    /// <summary>쇼츠를 끝나면 처음부터 반복할지. 기본은 켜짐이다.</summary>
    public bool LoopShorts
    {
        get => Get("loopShorts", defaultValue: true);
        set => Set("loopShorts", value);
    }

    /// <summary>영상이 끝나면 목록의 다음 영상을 이어서 재생할지. 기본은 켜짐이다.</summary>
    public bool AutoNext
    {
        get => Get("autoNext", defaultValue: true);
        set => Set("autoNext", value);
    }

    /// <summary>몰아보기에 쇼츠를 섞을지. 기본은 꺼짐이다.</summary>
    public bool BingeShorts
    {
        get => Get("bingeShorts", defaultValue: false);
        set => Set("bingeShorts", value);
    }

    private bool Get(string key, bool defaultValue)
    {
        if (_values.TryGetValue(key, out var known)) return known;
        return _values[key] = bool.TryParse(storage.Get(Prefix + key), out var saved) ? saved : defaultValue;
    }

    private void Set(string key, bool value)
    {
        _values[key] = value;
        storage.Set(Prefix + key, value ? "true" : "false");
    }
}
