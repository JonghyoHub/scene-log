using SceneLog.Core;

namespace SceneLog.Web.Services;

/// <summary>화면에서 고른 설정을 이 브라우저에 저장한다.</summary>
public sealed class SettingsStore(BrowserStorage storage)
{
    private const string Prefix = "scenelog.settings.";

    private readonly Dictionary<string, bool> _values = [];

    /// <summary>0이면 전체.</summary>
    private int? _bingeDays;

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

    /// <summary>카테고리를 모두 펼칠지. 기본은 접힘이다.</summary>
    public bool ShowAllCategories
    {
        get => Get("showAllCategories", defaultValue: false);
        set => Set("showAllCategories", value);
    }

    /// <summary>몰아보기에 쇼츠를 섞을지. 기본은 꺼짐이다.</summary>
    public bool BingeShorts
    {
        get => Get("bingeShorts", defaultValue: false);
        set => Set("bingeShorts", value);
    }

    /// <summary>몰아보기에 다 본 영상도 넣을지. 기본은 꺼짐이다.</summary>
    public bool BingeCompleted
    {
        get => Get("bingeCompleted", defaultValue: false);
        set => Set("bingeCompleted", value);
    }

    /// <summary>몰아보기에서 최근 며칠을 볼지. 전체면 null. 기본은 7일이다.</summary>
    public int? BingeDays
    {
        get
        {
            _bingeDays ??= int.TryParse(storage.Get(Prefix + "bingeDays"), out var saved)
                && saved is >= 0 and <= VideoList.MaxRecentDays ? saved : KoreanTime.WeekDays;
            return _bingeDays is 0 ? null : _bingeDays;
        }
        set
        {
            _bingeDays = value ?? 0;
            storage.Set(Prefix + "bingeDays", $"{_bingeDays}");
        }
    }

    /// <summary>몰아보기를 오래된 영상부터 볼지. 기본은 켜짐이다.</summary>
    public bool BingeOldestFirst
    {
        get => Get("bingeOldestFirst", defaultValue: true);
        set => Set("bingeOldestFirst", value);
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
