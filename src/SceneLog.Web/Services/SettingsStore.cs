using Microsoft.JSInterop;

namespace SceneLog.Web.Services;

/// <summary>화면에서 고른 설정을 이 브라우저에 저장한다.</summary>
public sealed class SettingsStore(IJSRuntime js)
{
    private const string Prefix = "scenelog.settings.";

    private readonly IJSInProcessRuntime _js = (IJSInProcessRuntime)js;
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
        try
        {
            var saved = _js.Invoke<string?>("localStorage.getItem", Prefix + key);
            return _values[key] = bool.TryParse(saved, out var value) ? value : defaultValue;
        }
        catch (JSException)
        {
            return defaultValue;
        }
    }

    private void Set(string key, bool value)
    {
        _values[key] = value;
        try
        {
            _js.InvokeVoid("localStorage.setItem", Prefix + key, value ? "true" : "false");
        }
        catch (JSException)
        {
            // 저장소가 막힌 브라우저에서는 열려 있는 동안만 기억한다.
        }
    }
}
